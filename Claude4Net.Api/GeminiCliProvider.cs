using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Claude4Net.SDK;

namespace Claude4Net.Api
{
    /// <summary>
    /// LLM provider that executes the Antigravity CLI (<c>agy</c>) process in <c>stream-json</c> mode.
    /// Supports stateless API passthrough, hybrid stateful <c>--conversation &lt;id&gt;</c> delta resumption
    /// with transparent cold-bootstrap fallback, and <c>--effort</c> forwarding.
    /// </summary>
    public class GeminiCliProvider : ILLMProvider
    {
        private readonly List<object> _conversationHistory = new();
        private readonly IToolRegistry _toolRegistry;
        private string? _agyConversationId;
        private int _agySyncedHistoryCount;

        public GeminiCliProvider(IToolRegistry toolRegistry)
        {
            _toolRegistry = toolRegistry;
        }

        public virtual string Name => "gemini-cli";

        public ITokenCounter TokenCounter { get; } = new DefaultTokenCounter();

        public int ContextLimit => GeminiProvider.ResolveGeminiContextLimit(AppState.ActiveModel);

        /// <summary>
        /// Gets the active Antigravity CLI native conversation ID bound to this stateful provider instance, if any.
        /// </summary>
        public string? CurrentAgyConversationId => _agyConversationId;

        internal void SetAgyConversationIdForTest(string? conversationId, int? syncedHistoryCount = null)
        {
            _agyConversationId = string.IsNullOrWhiteSpace(conversationId) ? null : conversationId.Trim();
            _agySyncedHistoryCount = _agyConversationId == null
                ? 0
                : (syncedHistoryCount ?? _conversationHistory.Count);
        }

        public void AddMessage(object message)
        {
            if (message != null)
            {
                _conversationHistory.Add(message);
            }
        }

        public IReadOnlyList<object> GetHistory()
        {
            return _conversationHistory.AsReadOnly();
        }

        public void SetHistory(IEnumerable<object> history)
        {
            _conversationHistory.Clear();
            if (history != null) _conversationHistory.AddRange(history);
            _agyConversationId = null;
            _agySyncedHistoryCount = 0;
        }

        public void ClearHistory()
        {
            _conversationHistory.Clear();
            _agyConversationId = null;
            _agySyncedHistoryCount = 0;
        }

        public virtual ProcessStartInfo BuildProcessStartInfo(
            string agyPath,
            string wsPath,
            string? model,
            bool isApiMode,
            string? resumeConversationId = null)
        {
            var processStartInfo = new ProcessStartInfo
            {
                FileName = agyPath,
                WorkingDirectory = wsPath,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                RedirectStandardInput = true,
                UseShellExecute = false,
                CreateNoWindow = true,
                StandardInputEncoding = new UTF8Encoding(false),
                StandardOutputEncoding = Encoding.UTF8
            };

            processStartInfo.ArgumentList.Add("--input-format");
            processStartInfo.ArgumentList.Add("stream-json");
            processStartInfo.ArgumentList.Add("--output-format");
            processStartInfo.ArgumentList.Add("stream-json");
            processStartInfo.ArgumentList.Add("--dangerously-skip-permissions");
            processStartInfo.ArgumentList.Add("--disable-slash-commands");
            processStartInfo.ArgumentList.Add("--print-timeout");
            processStartInfo.ArgumentList.Add("15m");

            string resolvedModel = NormalizeAgyModel(model);
            if (!string.IsNullOrEmpty(resolvedModel))
            {
                processStartInfo.ArgumentList.Add("--model");
                processStartInfo.ArgumentList.Add(resolvedModel);
            }

            string? explicitEffort = EffortScope.ResolveExplicitEffort();
            if (!string.IsNullOrEmpty(explicitEffort))
            {
                processStartInfo.ArgumentList.Add("--effort");
                processStartInfo.ArgumentList.Add(explicitEffort);
            }

            if (!isApiMode && !string.IsNullOrWhiteSpace(resumeConversationId))
            {
                processStartInfo.ArgumentList.Add("--conversation");
                processStartInfo.ArgumentList.Add(resumeConversationId.Trim());
            }

            if (!isApiMode && !string.IsNullOrEmpty(AppState.CurrentCwd))
            {
                processStartInfo.ArgumentList.Add("--add-dir");
                processStartInfo.ArgumentList.Add(AppState.CurrentCwd);
            }

            return processStartInfo;
        }

        public virtual string BuildTurnPrompt(
            string prompt,
            string wsPath,
            IReadOnlyList<ITool>? tools,
            bool isApiMode,
            string? resumeConversationId = null,
            int? syncedHistoryCountOverride = null)
        {
            if (isApiMode)
            {
                // Stateless LLM passthrough for :7836 OpenAI API clients.
                return prompt;
            }

            if (!string.IsNullOrWhiteSpace(resumeConversationId))
            {
                // Turn 2+ delta mode: omit systemPrompt, [AVAILABLE TOOLS], and full history re-dump.
                int syncedCount = syncedHistoryCountOverride ?? _agySyncedHistoryCount;
                int historyUpperBound = _conversationHistory.Count;
                if (!string.IsNullOrEmpty(prompt) && historyUpperBound > 0)
                {
                    // Exclude the current prompt user message that StreamQueryAsync just appended,
                    // because it is rendered explicitly under [CURRENT USER PROMPT] below.
                    historyUpperBound--;
                }

                var deltaEntries = new List<object>();
                if (syncedCount >= 0 && syncedCount < historyUpperBound)
                {
                    for (int idx = syncedCount; idx < historyUpperBound; idx++)
                    {
                        deltaEntries.Add(_conversationHistory[idx]);
                    }
                }
                else if (string.IsNullOrEmpty(prompt) && _conversationHistory.Count > 0)
                {
                    deltaEntries.Add(_conversationHistory[^1]);
                }

                var deltaBuilder = new StringBuilder();
                if (deltaEntries.Count > 0)
                {
                    deltaBuilder.AppendLine("[TOOL EXECUTION RESULTS]");
                    deltaBuilder.AppendLine(JsonSerializer.Serialize(deltaEntries, new JsonSerializerOptions { WriteIndented = true }));
                    deltaBuilder.AppendLine();
                }

                string effectiveUserPrompt = string.IsNullOrEmpty(prompt)
                    ? "Proceed based on previous tool results."
                    : prompt;

                deltaBuilder.AppendLine("[CURRENT USER PROMPT]:");
                deltaBuilder.Append(effectiveUserPrompt);
                return deltaBuilder.ToString();
            }

            // Turn 1 / Cold Bootstrap mode
            var toolDefs = new StringBuilder();
            toolDefs.AppendLine("[AVAILABLE TOOLS]");
            if (tools != null)
            {
                foreach (var t in tools)
                {
                    string schemaDoc = t.InputSchema != null
                        ? JsonSerializer.Serialize(t.InputSchema, new JsonSerializerOptions { WriteIndented = true })
                        : "{}";
                    toolDefs.AppendLine($"- Name: {t.Name}");
                    toolDefs.AppendLine($"  Description: {t.Description}");
                    toolDefs.AppendLine($"  InputSchema: {schemaDoc}");
                    toolDefs.AppendLine();
                }
            }
            toolDefs.AppendLine(@"[TOOL USE RULES]
You are connected to an external execution loop. DO NOT execute your internal tools or system commands directly.
If you need to use a tool, you MUST respond EXACTLY in this XML format:
<tool_call name=""ToolName"">
{ ""argName"": ""argValue"" }
</tool_call>
You can only call one tool per <tool_call> tag. After outputting a tool call, wait for the result.");

            var historyDump = new StringBuilder();
            if (_conversationHistory.Count > 0)
            {
                historyDump.AppendLine("[CONVERSATION HISTORY]");
                historyDump.AppendLine(JsonSerializer.Serialize(_conversationHistory, new JsonSerializerOptions { WriteIndented = true }));
            }

            var systemPrompt = new SystemPromptBuilder().Build("gemini");

            string workspaceRules = $@"
[ACTIVE WORKSPACE DIRECTORY]
Path: {wsPath}

[CRITICAL WORKSPACE CONFINEMENT RULES]
1. All project files, source code, folders, and resources MUST be created and edited strictly INSIDE the active workspace directory: {wsPath}
2. NEVER create project directories or files in user home (C:\Users\...) or outside {wsPath}.
3. Always use relative paths from the workspace root or absolute paths inside {wsPath}.";

            return $@"{systemPrompt}

[CRITICAL INSTRUCTION]
반드시 모든 사고(Thinking) 과정과 출력, 코드 분석 내용은 한국어(Korean)로 작성하고, 항상 1급 메이드 오케스트레이터 테르키르도로서 주인님을 보좌하십시오.
{workspaceRules}

{toolDefs}

{historyDump}

[CURRENT USER PROMPT]:
{prompt}";
        }

        public static string? TryExtractConversationId(JsonElement root)
        {
            if (root.ValueKind != JsonValueKind.Object) return null;

            if (TryReadNonEmptyString(root, "conversation_id", out string? convId) ||
                TryReadNonEmptyString(root, "conversationId", out convId))
            {
                return convId;
            }

            foreach (string nestedName in new[] { "result", "init", "system", "step_update" })
            {
                if (root.TryGetProperty(nestedName, out var nested) &&
                    nested.ValueKind == JsonValueKind.Object &&
                    (TryReadNonEmptyString(nested, "conversation_id", out convId) ||
                     TryReadNonEmptyString(nested, "conversationId", out convId)))
                {
                    return convId;
                }
            }

            return null;
        }

        private static bool TryReadNonEmptyString(JsonElement obj, string propertyName, out string? value)
        {
            if (obj.TryGetProperty(propertyName, out var prop) && prop.ValueKind == JsonValueKind.String)
            {
                string? raw = prop.GetString();
                if (!string.IsNullOrWhiteSpace(raw))
                {
                    value = raw.Trim();
                    return true;
                }
            }

            value = null;
            return false;
        }

        public async IAsyncEnumerable<LLMStreamEvent> StreamQueryAsync(string prompt, string? model = null, [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken ct = default)
        {
            bool appendedUserPrompt = false;
            if (!string.IsNullOrEmpty(prompt))
            {
                _conversationHistory.Add(new { role = "user", content = prompt });
                appendedUserPrompt = true;
            }

            var tools = _toolRegistry?.GetTools();
            bool isApiMode = (tools == null || tools.Count == 0);

            string wsPath = !string.IsNullOrEmpty(AppState.CurrentCwd)
                ? AppState.CurrentCwd
                : (!string.IsNullOrEmpty(AppState.OriginalCwd) ? AppState.OriginalCwd : Environment.CurrentDirectory);

            string agyPath = ResolveAgyExecutable();
            string? activeResumeConversationId = isApiMode ? null : _agyConversationId;

            const int maxRetries = 1;
            int attempt = 0;
            string finalOutput = "";
            var interceptedTools = new List<ToolUseRequest>();

            while (attempt <= maxRetries)
            {
                attempt++;
                string combinedPrompt = BuildTurnPrompt(prompt, wsPath, tools, isApiMode, activeResumeConversationId);
                var processStartInfo = BuildProcessStartInfo(agyPath, wsPath, model, isApiMode, activeResumeConversationId);
                var inputMessage = new
                {
                    @event = "user",
                    message = new
                    {
                        role = "user",
                        content = combinedPrompt
                    }
                };
                string inputJson = JsonSerializer.Serialize(inputMessage) + "\n";

                var fullText = new StringBuilder();
                var stdErrBuffer = new StringBuilder();
                var toolBuffer = new StringBuilder();
                interceptedTools.Clear();
                bool isBufferingTool = false;
                string currentToolName = "";
                string? capturedConversationId = null;
                bool emittedAnyStreamEvent = false;

                using var process = new Process { StartInfo = processStartInfo };
                process.Start();

                process.ErrorDataReceived += (sender, args) =>
                {
                    if (!string.IsNullOrEmpty(args.Data))
                    {
                        stdErrBuffer.AppendLine(args.Data);
                    }
                };
                process.BeginErrorReadLine();

                try
                {
                    await process.StandardInput.WriteAsync(inputJson);
                    await process.StandardInput.FlushAsync();
                    process.StandardInput.Close();
                }
                catch (Exception ex) when (ex is IOException or ObjectDisposedException or InvalidOperationException)
                {
                    // Child process may exit fail-fast (e.g. invalid/pruned --conversation id) before reading stdin;
                    // allow stdout/stderr drain and ExitCode fallback handling below to proceed normally.
                }

                using var reader = process.StandardOutput;

                while (true)
                {
                    if (ct.IsCancellationRequested)
                    {
                        process.Kill(true);
                        break;
                    }

                    string? line = await reader.ReadLineAsync(ct);
                    if (line == null) break;

                    string cleanLine = line.Trim();
                    if (string.IsNullOrEmpty(cleanLine)) continue;

                    string textToProcess = cleanLine;
                    string? extractedThought = null;
                    bool skipLine = false;

                    // Try parsing stream-json event
                    if (cleanLine.StartsWith("{") && cleanLine.EndsWith("}"))
                    {
                        try
                        {
                            using var doc = JsonDocument.Parse(cleanLine);
                            var root = doc.RootElement;

                            if (!isApiMode)
                            {
                                string? maybeConvId = TryExtractConversationId(root);
                                if (!string.IsNullOrEmpty(maybeConvId))
                                {
                                    capturedConversationId = maybeConvId;
                                }
                            }

                            if (root.TryGetProperty("event", out var eventProp))
                            {
                                string eventType = eventProp.GetString() ?? "";
                                if (eventType == "step_update" && root.TryGetProperty("step_update", out var stepUpdate))
                                {
                                    if (stepUpdate.TryGetProperty("text_delta", out var textDeltaProp))
                                    {
                                        textToProcess = textDeltaProp.GetString() ?? "";
                                    }
                                    else if (stepUpdate.TryGetProperty("thought_delta", out var thoughtDeltaProp) ||
                                             stepUpdate.TryGetProperty("thinking_delta", out thoughtDeltaProp) ||
                                             stepUpdate.TryGetProperty("reasoning_delta", out thoughtDeltaProp) ||
                                             stepUpdate.TryGetProperty("thought", out thoughtDeltaProp))
                                    {
                                        extractedThought = thoughtDeltaProp.GetString();
                                        skipLine = true;
                                    }
                                    else
                                    {
                                        skipLine = true;
                                    }
                                }
                                else if (eventType == "result" && root.TryGetProperty("result", out var resultProp))
                                {
                                    if (resultProp.TryGetProperty("status", out var statusProp) &&
                                        statusProp.GetString() == "ERROR" &&
                                        resultProp.TryGetProperty("error", out var errProp))
                                    {
                                        stdErrBuffer.AppendLine(errProp.GetString());
                                    }
                                    skipLine = true;
                                }
                                else
                                {
                                    skipLine = true;
                                }
                            }
                        }
                        catch
                        {
                            // Fallback to raw line processing
                        }
                    }

                    if (!string.IsNullOrEmpty(extractedThought))
                    {
                        emittedAnyStreamEvent = true;
                        yield return new LLMStreamEvent { Type = LLMStreamEventType.ThinkingDelta, Delta = extractedThought };
                        continue;
                    }
                    if (skipLine) continue;

                    // ANSI 이스케이프 코드 제거
                    textToProcess = System.Text.RegularExpressions.Regex.Replace(textToProcess, @"\x1B(?:[@-Z\\-_]|\[[0-?]*[ -/]*[@~])", "");

                    // 불필요한 알림 문구 배제
                    if (textToProcess.Contains("MCP issues detected"))
                    {
                        textToProcess = textToProcess.Replace("MCP issues detected. ", "")
                                                     .Replace("Run /mcp list for status.", "")
                                                     .Replace("MCP issues detected.", "");
                    }

                    // <tool_call> 태그 감지 및 버퍼링 로직
                    if (!isBufferingTool)
                    {
                        var matchStart = System.Text.RegularExpressions.Regex.Match(textToProcess, @"<tool_call[ \t]+name\s*=\s*""([^""]+)""\s*>");
                        if (matchStart.Success)
                        {
                            isBufferingTool = true;
                            currentToolName = matchStart.Groups[1].Value;
                            string precedingText = textToProcess.Substring(0, matchStart.Index);

                            if (!string.IsNullOrWhiteSpace(precedingText))
                            {
                                emittedAnyStreamEvent = true;
                                fullText.Append(precedingText);
                                yield return new LLMStreamEvent { Type = LLMStreamEventType.TextDelta, Delta = precedingText };
                            }

                            string remainder = textToProcess.Substring(matchStart.Index + matchStart.Length);
                            toolBuffer.Clear();

                            var matchEnd = System.Text.RegularExpressions.Regex.Match(remainder, @"</tool_call>");
                            if (matchEnd.Success)
                            {
                                isBufferingTool = false;
                                toolBuffer.AppendLine(remainder.Substring(0, matchEnd.Index));
                                textToProcess = remainder.Substring(matchEnd.Index + matchEnd.Length);
                            }
                            else
                            {
                                toolBuffer.AppendLine(remainder);
                                continue;
                            }
                        }
                    }
                    else
                    {
                        var matchEnd = System.Text.RegularExpressions.Regex.Match(textToProcess, @"</tool_call>");
                        if (matchEnd.Success)
                        {
                            isBufferingTool = false;
                            toolBuffer.AppendLine(textToProcess.Substring(0, matchEnd.Index));
                            textToProcess = textToProcess.Substring(matchEnd.Index + matchEnd.Length);
                        }
                        else
                        {
                            toolBuffer.AppendLine(textToProcess);
                            continue;
                        }
                    }

                    // 도구 호출 완성 시 이벤트 발생
                    if (!isBufferingTool && toolBuffer.Length > 0 && !string.IsNullOrEmpty(currentToolName))
                    {
                        string jsonArgs = toolBuffer.ToString().Trim();
                        if (string.IsNullOrEmpty(jsonArgs)) jsonArgs = "{}";

                        object? inputObj = null;
                        try
                        {
                            inputObj = JsonSerializer.Deserialize<object>(jsonArgs);
                        }
                        catch (Exception ex)
                        {
                            Console.WriteLine($"\n\x1b[1;31m⚠️ JSON Parse Error (\x1b[33m{currentToolName}\x1b[1;31m):\x1b[0m {ex.Message}");
                        }

                        var toolReq = new ToolUseRequest
                        {
                            Id = "call_" + Guid.NewGuid().ToString("N"),
                            Name = currentToolName,
                            Input = inputObj ?? new { }
                        };
                        interceptedTools.Add(toolReq);
                        emittedAnyStreamEvent = true;

                        yield return new LLMStreamEvent
                        {
                            Type = LLMStreamEventType.ToolCallStart,
                            ToolCall = toolReq
                        };

                        toolBuffer.Clear();
                        currentToolName = "";

                        if (string.IsNullOrEmpty(textToProcess))
                            continue;
                    }

                    if (string.IsNullOrEmpty(textToProcess))
                        continue;

                    fullText.Append(textToProcess);
                    emittedAnyStreamEvent = true;

                    yield return new LLMStreamEvent
                    {
                        Type = LLMStreamEventType.TextDelta,
                        Delta = textToProcess
                    };
                }

                await process.WaitForExitAsync(ct);

                finalOutput = fullText.ToString().TrimEnd();

                // Transparent cold-bootstrap fallback if --conversation <id> resume failed before emitting any partial stream event
                bool resumeExitFailed = !string.IsNullOrWhiteSpace(activeResumeConversationId) &&
                                        (process.ExitCode != 0 || (string.IsNullOrEmpty(finalOutput) && interceptedTools.Count == 0 && stdErrBuffer.Length > 0));
                if (resumeExitFailed)
                {
                    _agyConversationId = null;
                    _agySyncedHistoryCount = 0;
                    activeResumeConversationId = null;
                    if (!emittedAnyStreamEvent && attempt <= maxRetries)
                    {
                        continue;
                    }
                }

                // 타임아웃 등 일시적 지연으로 응답이 없고 에러가 발생한 경우 자동 재시도
                if (string.IsNullOrEmpty(finalOutput) && interceptedTools.Count == 0 && stdErrBuffer.Length > 0)
                {
                    string err = stdErrBuffer.ToString().Trim();
                    if (!emittedAnyStreamEvent && err.Contains("timeout waiting for response", StringComparison.OrdinalIgnoreCase) && attempt <= maxRetries)
                    {
                        yield return new LLMStreamEvent
                        {
                            Type = LLMStreamEventType.TextDelta,
                            Delta = "\n[grey]⏳ Google AI 백엔드 응답 지연 감지 — 1회 자동 재시도를 수행합니다...[/]\n"
                        };
                        await Task.Delay(1500, ct);
                        continue;
                    }

                    if (err.Contains("timeout waiting for response", StringComparison.OrdinalIgnoreCase))
                    {
                        finalOutput = "[Error from agy]: Google AI 백엔드 응답 대기 시간(Timeout)이 초과되었습니다. 잠시 후 다시 질문해 주십시오.";
                    }
                    else
                    {
                        finalOutput = $"[Error from agy]: {err}";
                    }

                    yield return new LLMStreamEvent
                    {
                        Type = LLMStreamEventType.TextDelta,
                        Delta = finalOutput + "\n"
                    };
                }
                else if (!isApiMode && !resumeExitFailed && !string.IsNullOrEmpty(capturedConversationId))
                {
                    _agyConversationId = capturedConversationId;
                }

                break;
            }

            bool isError = finalOutput.StartsWith("[Error from agy]:");
            if (isError)
            {
                // 실패한 턴이 히스토리를 오염시키지 않도록 마지막 사용자 발언 롤백
                if (appendedUserPrompt && _conversationHistory.Count > 0)
                {
                    _conversationHistory.RemoveAt(_conversationHistory.Count - 1);
                }
            }
            else
            {
                if (!string.IsNullOrEmpty(finalOutput))
                {
                    _conversationHistory.Add(new { role = "model", content = finalOutput });
                }

                if (!isApiMode && !string.IsNullOrWhiteSpace(_agyConversationId))
                {
                    _agySyncedHistoryCount = _conversationHistory.Count;
                }
            }

            yield return new LLMStreamEvent
            {
                Type = LLMStreamEventType.Completed,
                FinalResponse = new LLMResponse { Text = finalOutput, ToolCalls = interceptedTools }
            };
        }

        public static string ResolveAgyExecutable()
        {
            string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            string defaultAgy = Path.Combine(localAppData, "agy", "bin", "agy.exe");
            if (File.Exists(defaultAgy))
            {
                return defaultAgy;
            }
            return "agy";
        }

        public static string NormalizeAgyModel(string? model)
        {
            if (string.IsNullOrWhiteSpace(model)) return string.Empty;

            string trimmed = model.Trim();
            bool hadAgyPrefix = false;
            string stripped = trimmed;

            if (stripped.StartsWith("antigravity/", StringComparison.OrdinalIgnoreCase))
            {
                stripped = stripped["antigravity/".Length..].Trim();
                hadAgyPrefix = true;
            }
            else if (stripped.StartsWith("agy/", StringComparison.OrdinalIgnoreCase))
            {
                stripped = stripped["agy/".Length..].Trim();
                hadAgyPrefix = true;
            }

            if (string.IsNullOrWhiteSpace(stripped)) return string.Empty;
            string key = stripped.ToLowerInvariant();

            return key switch
            {
                // Active Antigravity CLI v1.5.23 20-Slug Catalog — Gemini 4 Carbon (3)
                "gemini-4-carbon-high" or "gemini-4-carbon" or "gemini 4 carbon (high)" or "gemini 4 carbon" => "gemini-4-carbon-high",
                "gemini-4-carbon-medium" or "gemini-4-carbon-med" or "gemini 4 carbon (medium)" => "gemini-4-carbon-medium",
                "gemini-4-carbon-low" or "gemini 4 carbon (low)" => "gemini-4-carbon-low",

                // Gemini 4 Neon (4)
                "gemini-4-neon-xhigh" or "gemini 4 neon (xhigh)" => "gemini-4-neon-xhigh",
                "gemini-4-neon-high" or "gemini-4-neon" or "gemini 4 neon (high)" or "gemini 4 neon" => "gemini-4-neon-high",
                "gemini-4-neon-medium" or "gemini-4-neon-med" or "gemini 4 neon (medium)" => "gemini-4-neon-medium",
                "gemini-4-neon-low" or "gemini 4 neon (low)" => "gemini-4-neon-low",

                // Gemini 4 Hydrogen (4)
                "gemini-4-hydrogen-xhigh" or "gemini 4 hydrogen (xhigh)" => "gemini-4-hydrogen-xhigh",
                "gemini-4-hydrogen-high" or "gemini-4-hydrogen" or "gemini 4 hydrogen (high)" or "gemini 4 hydrogen" => "gemini-4-hydrogen-high",
                "gemini-4-hydrogen-medium" or "gemini-4-hydrogen-med" or "gemini 4 hydrogen (medium)" => "gemini-4-hydrogen-medium",
                "gemini-4-hydrogen-low" or "gemini 4 hydrogen (low)" => "gemini-4-hydrogen-low",

                // Orchestrator (3)
                "gemini-pro-orchestrator" or "orchestrator (carbon)" or "gemini-orchestrator" => "gemini-pro-orchestrator",
                "gemini-pro-orchestrator-neon" or "orchestrator (neon)" => "gemini-pro-orchestrator-neon",
                "gemini-pro-orchestrator-argon" or "orchestrator (argon)" => "gemini-pro-orchestrator-argon",

                // External Claude 5.5 Frontier Models (6)
                "claude-opus-5-5-high" or "claude-opus-5-5" or "claude-opus-5.5" or "claude-opus-5.5-high" or "claude opus 5.5 (high)" or "claude opus 5.5" => "claude-opus-5-5-high",
                "claude-opus-5-5-medium" or "claude-opus-5-5-med" or "claude-opus-5.5-medium" or "claude-opus-5.5-med" or "claude opus 5.5 (medium)" => "claude-opus-5-5-medium",
                "claude-opus-5-5-low" or "claude-opus-5.5-low" or "claude opus 5.5 (low)" => "claude-opus-5-5-low",
                "claude-sonnet-5-5-high" or "claude-sonnet-5-5" or "claude-sonnet-5.5" or "claude-sonnet-5.5-high" or "claude sonnet 5.5 (high)" or "claude sonnet 5.5" => "claude-sonnet-5-5-high",
                "claude-sonnet-5-5-medium" or "claude-sonnet-5-5-med" or "claude-sonnet-5.5-medium" or "claude-sonnet-5.5-med" or "claude sonnet 5.5 (medium)" => "claude-sonnet-5-5-medium",
                "claude-sonnet-5-5-low" or "claude-sonnet-5.5-low" or "claude sonnet 5.5 (low)" => "claude-sonnet-5-5-low",

                // Deterministic Legacy Remapping -> Active v1.5.23 Slugs
                "gemini-3.1-pro-low" or "gemini 3.1 pro (low)" or "gemini-3.7-pro-low" or "gemini 3.7 pro (low)" => "gemini-4-carbon-low",
                "gemini-3.1-pro-medium" or "gemini-3.1-pro-med" or "gemini 3.1 pro (medium)" or "gemini-3.7-pro-medium" or "gemini-3.7-pro-med" or "gemini 3.7 pro (medium)" => "gemini-4-carbon-medium",
                "gemini-3.1-pro-high" or "gemini-3.1-pro" or "gemini 3.1 pro (high)" or "gemini 3.1 pro" or "gemini-3.7-pro-high" or "gemini-3.7-pro" or "gemini 3.7 pro (high)" or "gemini 3.7 pro" => "gemini-4-carbon-high",

                "gemini-3.8-flash-medium" or "gemini-3.8-flash-med" or "gemini 3.8 flash (medium)" or
                "gemini-3.7-flash-medium" or "gemini-3.7-flash-med" or "gemini 3.7 flash (medium)" or
                "gemini-3.6-flash-medium" or "gemini-3.6-flash-med" or "gemini 3.6 flash (medium)" or
                "gemini-3.5-flash-medium" or "gemini-3.5-flash-med" or "gemini 3.5 flash (medium)" => "gemini-4-hydrogen-medium",

                "gemini-3.8-flash-low" or "gemini 3.8 flash (low)" or
                "gemini-3.7-flash-low" or "gemini 3.7 flash (low)" or
                "gemini-3.6-flash-low" or "gemini 3.6 flash (low)" or
                "gemini-3.5-flash-low" or "gemini 3.5 flash (low)" => "gemini-4-hydrogen-low",

                "gemini-3.8-flash-high" or "gemini-3.8-flash" or "gemini-3.8-flash-cyber" or "gemini 3.8 flash (high)" or "gemini 3.8 flash" or
                "gemini-3.7-flash-high" or "gemini-3.7-flash" or "gemini 3.7 flash (high)" or "gemini 3.7 flash" or
                "gemini-3.6-flash-high" or "gemini-3.6-flash" or "gemini 3.6 flash (high)" or "gemini 3.6 flash" or
                "gemini-3.5-flash-high" or "gemini-3.5-flash" or "gemini 3.5 flash (high)" or "gemini 3.5 flash" => "gemini-4-hydrogen-high",

                "claude-sonnet-4-6-thinking" or "claude-sonnet-4-6" or "claude-sonnet-4.6" or "claude-sonnet-4.6-thinking" or "claude sonnet 4.6 (thinking)" or "claude sonnet 4.6" => "claude-sonnet-5-5-high",
                "claude-opus-4-6-thinking" or "claude-opus-4-6" or "claude-opus-4.6" or "claude-opus-4.6-thinking" or "claude opus 4.6 (thinking)" or "claude opus 4.6" => "claude-opus-5-5-high",

                "gpt-oss-120b-medium" or "gpt-oss-120b-med" or "gpt-oss 120b (medium)" => "gemini-4-neon-medium",
                "gpt-oss-120b-high" or "gpt-oss-120b" or "gpt-oss 120b (high)" or "gpt-oss 120b" => "gemini-4-neon-high",

                _ => hadAgyPrefix ? stripped : trimmed
            };
        }
    }
}
