using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace Claude4Net.Runtime.Telemetry
{
    public class ThinkingBlockSummary
    {
        public string Content { get; set; } = string.Empty;
        public int EstimatedTokens { get; set; }
        public TimeSpan Duration { get; set; }
        public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    }

    /// <summary>
    /// LLM의 스트리밍 출력에서 Thinking/Reasoning 토큰(Gemini 4 Carbon/Neon/Hydrogen Thoughts, Claude 5.5 Thinking, DeepSeek R1 등)과
    /// 최종 본문 텍스트를 실시간으로 분리하여 각각의 전용 채널로 디스패치하는 정규화 분기 엔진입니다.
    /// </summary>
    public class ThinkingStreamSplitter
    {
        private static readonly string[] StartTags = new[] { "<thought>", "<thinking>", "[THOUGHT]", "<reasoning>", "[REASONING]" };
        private static readonly string[] EndTags = new[] { "</thought>", "</thinking>", "[/THOUGHT]", "</reasoning>", "[/REASONING]" };

        private readonly StringBuilder _thinkingBuffer = new();
        private readonly StringBuilder _contentBuffer = new();
        private readonly StringBuilder _pendingBuffer = new();

        private bool _isInsideThinking = false;
        private DateTime _thinkingStartTime = DateTime.UtcNow;

        public event Action<string>? OnThinkingDelta;
        public event Action<string>? OnContentDelta;
        public event Action<ThinkingBlockSummary>? OnThinkingCompleted;

        public bool IsInsideThinking => _isInsideThinking;
        public string FullThinkingContent => _thinkingBuffer.ToString();
        public string FullMainContent => _contentBuffer.ToString();

        public int EstimatedThinkingTokens => EstimateTokenCount(_thinkingBuffer.ToString());
        public int EstimatedContentTokens => EstimateTokenCount(_contentBuffer.ToString());

        public static int EstimateTokenCount(string text)
        {
            if (string.IsNullOrEmpty(text)) return 0;
            // Approximate ~4 chars per token for Latin, ~1.5 chars per token for CJK
            int cjkCount = 0;
            for (int i = 0; i < text.Length; i++)
            {
                if (text[i] >= 0x4E00 && text[i] <= 0x9FFF || text[i] >= 0xAC00 && text[i] <= 0xD7AF)
                {
                    cjkCount++;
                }
            }
            int latinCount = text.Length - cjkCount;
            return (int)Math.Ceiling(latinCount / 3.8 + cjkCount / 1.5);
        }

        public void ProcessChunk(string chunk)
        {
            if (string.IsNullOrEmpty(chunk)) return;

            _pendingBuffer.Append(chunk);
            string current = _pendingBuffer.ToString();

            int cursor = 0;
            while (cursor < current.Length)
            {
                if (!_isInsideThinking)
                {
                    // Look for any start tag
                    int bestStartIdx = -1;
                    string? matchedStartTag = null;

                    foreach (var tag in StartTags)
                    {
                        int idx = current.IndexOf(tag, cursor, StringComparison.OrdinalIgnoreCase);
                        if (idx != -1 && (bestStartIdx == -1 || idx < bestStartIdx))
                        {
                            bestStartIdx = idx;
                            matchedStartTag = tag;
                        }
                    }

                    if (bestStartIdx != -1 && matchedStartTag != null)
                    {
                        // Text before tag is content
                        if (bestStartIdx > cursor)
                        {
                            string contentBefore = current.Substring(cursor, bestStartIdx - cursor);
                            _contentBuffer.Append(contentBefore);
                            OnContentDelta?.Invoke(contentBefore);
                        }

                        // Switch to thinking state
                        _isInsideThinking = true;
                        _thinkingStartTime = DateTime.UtcNow;
                        cursor = bestStartIdx + matchedStartTag.Length;
                    }
                    else
                    {
                        // Check if trailing part could be a partial start tag
                        int potentialPartial = FindPotentialPartialTag(current.Substring(cursor), StartTags);
                        int safeEnd = current.Length - potentialPartial;

                        if (safeEnd > cursor)
                        {
                            string content = current.Substring(cursor, safeEnd - cursor);
                            _contentBuffer.Append(content);
                            OnContentDelta?.Invoke(content);
                            cursor = safeEnd;
                        }
                        break;
                    }
                }
                else
                {
                    // Look for any end tag
                    int bestEndIdx = -1;
                    string? matchedEndTag = null;

                    foreach (var tag in EndTags)
                    {
                        int idx = current.IndexOf(tag, cursor, StringComparison.OrdinalIgnoreCase);
                        if (idx != -1 && (bestEndIdx == -1 || idx < bestEndIdx))
                        {
                            bestEndIdx = idx;
                            matchedEndTag = tag;
                        }
                    }

                    if (bestEndIdx != -1 && matchedEndTag != null)
                    {
                        // Text before end tag is thinking delta
                        if (bestEndIdx > cursor)
                        {
                            string thinkingBefore = current.Substring(cursor, bestEndIdx - cursor);
                            _thinkingBuffer.Append(thinkingBefore);
                            OnThinkingDelta?.Invoke(thinkingBefore);
                        }

                        // Switch back to content state
                        _isInsideThinking = false;
                        var summary = new ThinkingBlockSummary
                        {
                            Content = _thinkingBuffer.ToString(),
                            EstimatedTokens = EstimatedThinkingTokens,
                            Duration = DateTime.UtcNow - _thinkingStartTime
                        };
                        OnThinkingCompleted?.Invoke(summary);

                        cursor = bestEndIdx + matchedEndTag.Length;
                    }
                    else
                    {
                        // Check for partial end tag
                        int potentialPartial = FindPotentialPartialTag(current.Substring(cursor), EndTags);
                        int safeEnd = current.Length - potentialPartial;

                        if (safeEnd > cursor)
                        {
                            string thinking = current.Substring(cursor, safeEnd - cursor);
                            _thinkingBuffer.Append(thinking);
                            OnThinkingDelta?.Invoke(thinking);
                            cursor = safeEnd;
                        }
                        break;
                    }
                }
            }

            // Keep only remaining partial buffer
            if (cursor < current.Length)
            {
                _pendingBuffer.Clear();
                _pendingBuffer.Append(current.Substring(cursor));
            }
            else
            {
                _pendingBuffer.Clear();
            }
        }

        public void Flush()
        {
            if (_pendingBuffer.Length > 0)
            {
                string remaining = _pendingBuffer.ToString();
                _pendingBuffer.Clear();

                if (_isInsideThinking)
                {
                    _thinkingBuffer.Append(remaining);
                    OnThinkingDelta?.Invoke(remaining);
                    _isInsideThinking = false;

                    OnThinkingCompleted?.Invoke(new ThinkingBlockSummary
                    {
                        Content = _thinkingBuffer.ToString(),
                        EstimatedTokens = EstimatedThinkingTokens,
                        Duration = DateTime.UtcNow - _thinkingStartTime
                    });
                }
                else
                {
                    _contentBuffer.Append(remaining);
                    OnContentDelta?.Invoke(remaining);
                }
            }
        }

        private static int FindPotentialPartialTag(string text, string[] tags)
        {
            if (string.IsNullOrEmpty(text)) return 0;

            for (int len = Math.Min(text.Length, 15); len >= 1; len--)
            {
                string suffix = text.Substring(text.Length - len);
                foreach (var tag in tags)
                {
                    if (tag.StartsWith(suffix, StringComparison.OrdinalIgnoreCase))
                    {
                        return len;
                    }
                }
            }
            return 0;
        }
    }
}
