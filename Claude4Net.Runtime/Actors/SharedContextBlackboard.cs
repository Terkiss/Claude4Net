using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using Claude4Net.SDK.Actors;

namespace Claude4Net.Runtime.Actors
{
    /// <summary>
    /// 동시성 경합 없이 작업자들에게 불변 스냅샷(Immutable Snapshot)을 제공하는 읽기 전용 컨텍스트 뷰입니다.
    /// </summary>
    public class BlackboardSnapshot
    {
        public ReadOnlyDictionary<string, string> Directives { get; }
        public ReadOnlyDictionary<string, SubagentTaskResult> Milestones { get; }
        public ReadOnlyDictionary<string, string> Variables { get; }
        public DateTime Timestamp { get; } = DateTime.UtcNow;

        public BlackboardSnapshot(
            IDictionary<string, string> directives,
            IDictionary<string, SubagentTaskResult> milestones,
            IDictionary<string, string> variables)
        {
            Directives = new ReadOnlyDictionary<string, string>(directives);
            Milestones = new ReadOnlyDictionary<string, SubagentTaskResult>(milestones);
            Variables = new ReadOnlyDictionary<string, string>(variables);
        }

        public string BuildContextSummary()
        {
            var sb = new System.Text.StringBuilder();
            if (Directives.Count > 0)
            {
                sb.AppendLine("[Directives]");
                foreach (var kvp in Directives)
                {
                    sb.AppendLine($"- {kvp.Key}: {kvp.Value}");
                }
            }

            if (Milestones.Count > 0)
            {
                sb.AppendLine("\n[Completed Milestones]");
                foreach (var kvp in Milestones.Where(m => m.Value.IsSuccess))
                {
                    sb.AppendLine($"- Milestone [{kvp.Key}]: {kvp.Value.Output}");
                }
            }

            return sb.ToString().Trim();
        }
    }

    /// <summary>
    /// 분리된 WorkerAgentTask 간에 공유 컨텍스트와 무락(Lock-Free) #seq 전술 무전망(Tactical Radio)을
    /// 스레드 안전하게 조율하는 공유 블랙보드 저장소입니다.
    /// </summary>
    public class SharedContextBlackboard
    {
        private static readonly Lazy<SharedContextBlackboard> _instance = new(() => new SharedContextBlackboard());
        public static SharedContextBlackboard Instance => _instance.Value;

        private readonly ConcurrentDictionary<string, string> _directives = new(StringComparer.OrdinalIgnoreCase);
        private readonly ConcurrentDictionary<string, SubagentTaskResult> _milestones = new(StringComparer.OrdinalIgnoreCase);
        private readonly ConcurrentDictionary<string, string> _variables = new(StringComparer.OrdinalIgnoreCase);
        private readonly ConcurrentQueue<TacticalRadioMessage> _radioLog = new();
        private long _radioSeq;

        public void SetDirective(string key, string directive)
        {
            if (string.IsNullOrWhiteSpace(key)) return;
            _directives[key] = directive ?? string.Empty;
        }

        public string? GetDirective(string key)
        {
            _directives.TryGetValue(key, out var val);
            return val;
        }

        public void SetVariable(string key, string value)
        {
            if (string.IsNullOrWhiteSpace(key)) return;
            _variables[key] = value ?? string.Empty;
        }

        public string? GetVariable(string key)
        {
            _variables.TryGetValue(key, out var val);
            return val;
        }

        public void CommitMilestone(string milestoneKey, SubagentTaskResult result)
        {
            if (string.IsNullOrWhiteSpace(milestoneKey) || result == null) return;
            _milestones[milestoneKey] = result;
        }

        public SubagentTaskResult? GetMilestone(string milestoneKey)
        {
            _milestones.TryGetValue(milestoneKey, out var result);
            return result;
        }

        /// <summary>
        /// Posts a broadcast message onto the lock-free Tactical Radio board with a strictly monotonic <c>#seq</c>.
        /// </summary>
        public TacticalRadioMessage PostRadio(string senderId, string content, string channel = "general")
        {
            long seq = Interlocked.Increment(ref _radioSeq);
            var msg = new TacticalRadioMessage
            {
                Seq = seq,
                SenderId = string.IsNullOrWhiteSpace(senderId) ? "anonymous" : senderId.Trim(),
                Channel = string.IsNullOrWhiteSpace(channel) ? "general" : channel.Trim(),
                Content = content ?? string.Empty,
                Timestamp = DateTime.UtcNow
            };
            _radioLog.Enqueue(msg);
            return msg;
        }

        /// <summary>
        /// Reads all Tactical Radio messages with <c>Seq &gt; sinceSeq</c> ordered monotonically by <c>Seq</c>.
        /// </summary>
        public IReadOnlyList<TacticalRadioMessage> ReadRadioSince(long sinceSeq = 0, string? channel = null)
        {
            string? trimmedChannel = string.IsNullOrWhiteSpace(channel) ? null : channel.Trim();
            return _radioLog
                .Where(m => m.Seq > sinceSeq &&
                            (trimmedChannel == null || string.Equals(m.Channel, trimmedChannel, StringComparison.OrdinalIgnoreCase)))
                .OrderBy(m => m.Seq)
                .ToList();
        }

        /// <summary>
        /// Resets the Tactical Radio log and sequence counter back to 0.
        /// </summary>
        public void ResetRadio()
        {
            while (_radioLog.TryDequeue(out _)) { }
            Interlocked.Exchange(ref _radioSeq, 0);
        }

        public BlackboardSnapshot GetSnapshot()
        {
            return new BlackboardSnapshot(
                new Dictionary<string, string>(_directives),
                new Dictionary<string, SubagentTaskResult>(_milestones),
                new Dictionary<string, string>(_variables)
            );
        }

        public void Clear()
        {
            _directives.Clear();
            _milestones.Clear();
            _variables.Clear();
            ResetRadio();
        }
    }
}
