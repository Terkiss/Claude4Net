using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Claude4Net.SDK;
using Claude4Net.SDK.Actors;

namespace Claude4Net.Runtime.Actors
{
    /// <summary>
    /// 메인 AgentLoop와 분리되어 독립된 백그라운드 Task(Thread Pool)에서 동작하는 경량 워커 에이전트 태스크입니다.
    /// 독립된 LLM 프로바이더 세션과 멀티턴 도구 실행 파이프라인을 보유하며, 실시간 이벤트를 AgentRunObserverHub로 발행합니다.
    /// </summary>
    public class WorkerAgentTask
    {
        private readonly SubagentActorDescriptor _descriptor;
        private readonly ILLMProvider? _provider;
        private readonly ToolOrchestrator? _orchestrator;
        private readonly AgentRunObserverHub _observerHub;
        private readonly CancellationTokenSource _taskCts = new();
        private SubagentState _state = SubagentState.Idle;

        public string WorkerId => _descriptor.Id;
        public string Role => _descriptor.Role;
        public SubagentState State => _state;
        public SubagentActorDescriptor Descriptor => _descriptor;
        public Task<SubagentTaskResult>? ExecutionTask { get; private set; }

        public WorkerAgentTask(
            SubagentActorDescriptor descriptor,
            ILLMProvider? provider = null,
            ToolOrchestrator? orchestrator = null,
            AgentRunObserverHub? observerHub = null)
        {
            _descriptor = descriptor ?? throw new ArgumentNullException(nameof(descriptor));
            _provider = provider;
            _orchestrator = orchestrator;
            _observerHub = observerHub ?? AgentRunObserverHub.Instance;
        }

        public Task<SubagentTaskResult> StartAsync(string taskPrompt, CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(taskPrompt))
            {
                throw new ArgumentException("Task prompt cannot be empty.", nameof(taskPrompt));
            }

            // Task.Run으로 메인 스레드/루프를 완전히 비블로킹(Non-blocking) 분리
            ExecutionTask = Task.Run(() => RunInternalAsync(taskPrompt, ct));
            return ExecutionTask;
        }

        private async Task<SubagentTaskResult> RunInternalAsync(string taskPrompt, CancellationToken ct)
        {
            using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(_taskCts.Token, ct);
            var token = linkedCts.Token;

            _state = SubagentState.Running;
            var sw = Stopwatch.StartNew();

            await _observerHub.PublishAsync(new WorkerAgentEvent
            {
                WorkerId = WorkerId,
                Role = Role,
                Type = WorkerEventType.Started,
                Payload = taskPrompt
            }, token);

            // 재귀 호출 차단 가드 (MaxRecursionDepth = 1)
            if (_descriptor.RecursionDepth > 0)
            {
                _state = SubagentState.Failed;
                string recursionError = "Subagent recursion prohibited (MaxRecursionDepth = 1).";
                await _observerHub.PublishAsync(new WorkerAgentEvent
                {
                    WorkerId = WorkerId,
                    Role = Role,
                    Type = WorkerEventType.Failed,
                    Payload = recursionError
                }, CancellationToken.None);

                return new SubagentTaskResult
                {
                    SubagentId = WorkerId,
                    IsSuccess = false,
                    ErrorMessage = recursionError,
                    Duration = sw.Elapsed
                };
            }

            try
            {
                int toolCalls = 0;
                int executedTurns = 0;
                string finalOutputText;

                if (_provider != null)
                {
                    bool hasPriorHistory = (_provider.GetHistory()?.Count ?? 0) > 0;
                    string turnPrompt = !hasPriorHistory && !string.IsNullOrWhiteSpace(_descriptor.SystemPrompt)
                        ? $"[ROLE SYSTEM DIRECTIVE]\n{_descriptor.SystemPrompt}\n\n{taskPrompt}"
                        : taskPrompt;

                    var textBuffer = new StringBuilder();
                    int maxTurns = Math.Max(1, _descriptor.MaxTurns);

                    for (int turn = 0; turn < maxTurns; turn++)
                    {
                        var turnToolCalls = new List<ToolUseRequest>();
                        var seenToolIds = new HashSet<string>(StringComparer.Ordinal);
                        var turnText = new StringBuilder();

                        await foreach (var evt in _provider.StreamQueryAsync(turnPrompt, model: _descriptor.Model, ct: token))
                        {
                            if (evt.Type == LLMStreamEventType.ThinkingDelta && !string.IsNullOrEmpty(evt.Delta))
                            {
                                await _observerHub.PublishAsync(new WorkerAgentEvent
                                {
                                    WorkerId = WorkerId,
                                    Role = Role,
                                    Type = WorkerEventType.ThinkingDelta,
                                    Payload = evt.Delta
                                }, token);
                            }
                            else if (evt.Type == LLMStreamEventType.TextDelta && !string.IsNullOrEmpty(evt.Delta))
                            {
                                turnText.Append(evt.Delta);
                                await _observerHub.PublishAsync(new WorkerAgentEvent
                                {
                                    WorkerId = WorkerId,
                                    Role = Role,
                                    Type = WorkerEventType.TokenDelta,
                                    Payload = evt.Delta
                                }, token);
                            }
                            else if (evt.Type == LLMStreamEventType.ToolCallStart && evt.ToolCall != null)
                            {
                                if (seenToolIds.Add(evt.ToolCall.Id))
                                {
                                    turnToolCalls.Add(evt.ToolCall);
                                }
                            }
                            else if (evt.Type == LLMStreamEventType.Completed && evt.FinalResponse?.ToolCalls != null)
                            {
                                foreach (var tc in evt.FinalResponse.ToolCalls)
                                {
                                    if (seenToolIds.Add(tc.Id))
                                    {
                                        turnToolCalls.Add(tc);
                                    }
                                }
                            }
                        }

                        executedTurns++;
                        if (turnText.Length > 0)
                        {
                            if (textBuffer.Length > 0) textBuffer.AppendLine();
                            textBuffer.Append(turnText);
                        }

                        if (turnToolCalls.Count == 0)
                        {
                            break;
                        }

                        foreach (var tc in turnToolCalls)
                        {
                            toolCalls++;
                            await _observerHub.PublishAsync(new WorkerAgentEvent
                            {
                                WorkerId = WorkerId,
                                Role = Role,
                                Type = WorkerEventType.ToolCallStarted,
                                Payload = tc.Name,
                                Data = tc.Input
                            }, token);

                            if (!SubagentRolePresets.IsToolAllowedForRole(Role, tc.Name))
                            {
                                throw new InvalidOperationException($"Security policy violation: Role '{Role}' (ReadOnly={_descriptor.IsReadOnly}) is not permitted to execute tool '{tc.Name}'.");
                            }
                        }

                        if (_orchestrator == null)
                        {
                            break;
                        }

                        var turnToolResults = new List<object>(turnToolCalls.Count);
                        string wsRoot = _descriptor.WorkspaceRoot ?? AppState.CurrentCwd ?? string.Empty;

                        foreach (var tc in turnToolCalls)
                        {
                            var toolRes = await _orchestrator.ExecuteToolAsync(tc, wsRoot, null, token);
                            string serializedContent = toolRes.Content switch
                            {
                                null => "Success",
                                string s => s,
                                _ => JsonSerializer.Serialize(toolRes.Content)
                            };

                            turnToolResults.Add(new
                            {
                                type = "tool_result",
                                tool_use_id = tc.Id,
                                content = serializedContent,
                                is_error = toolRes.IsError
                            });

                            await _observerHub.PublishAsync(new WorkerAgentEvent
                            {
                                WorkerId = WorkerId,
                                Role = Role,
                                Type = WorkerEventType.ToolCallCompleted,
                                Payload = tc.Name,
                                Data = toolRes.Content
                            }, token);
                        }

                        _provider.AddMessage(new { role = "user", content = turnToolResults });
                        turnPrompt = string.Empty;
                    }

                    finalOutputText = textBuffer.Length > 0
                        ? textBuffer.ToString().Trim()
                        : $"[Worker {WorkerId} ({Role})] Task completed: {taskPrompt}";
                }
                else
                {
                    // Fallback / 테스트 환경용 결정론적 즉시 처리
                    await Task.Delay(10, token);
                    executedTurns = 1;
                    finalOutputText = $"[Worker {WorkerId} ({Role})] Task completed: {taskPrompt}";
                }

                sw.Stop();
                _state = SubagentState.Completed;

                var result = new SubagentTaskResult
                {
                    SubagentId = WorkerId,
                    IsSuccess = true,
                    Output = finalOutputText,
                    ExecutedTurns = executedTurns,
                    ToolCallCount = toolCalls,
                    Duration = sw.Elapsed
                };

                await _observerHub.PublishAsync(new WorkerAgentEvent
                {
                    WorkerId = WorkerId,
                    Role = Role,
                    Type = WorkerEventType.MilestoneCompleted,
                    Payload = finalOutputText,
                    Data = result
                }, CancellationToken.None);

                return result;
            }
            catch (OperationCanceledException)
            {
                sw.Stop();
                _state = SubagentState.Cancelled;

                await _observerHub.PublishAsync(new WorkerAgentEvent
                {
                    WorkerId = WorkerId,
                    Role = Role,
                    Type = WorkerEventType.Cancelled,
                    Payload = "Task was cancelled."
                }, CancellationToken.None);

                return new SubagentTaskResult
                {
                    SubagentId = WorkerId,
                    IsSuccess = false,
                    ErrorMessage = "Task was cancelled.",
                    Duration = sw.Elapsed
                };
            }
            catch (Exception ex)
            {
                sw.Stop();
                _state = SubagentState.Failed;

                await _observerHub.PublishAsync(new WorkerAgentEvent
                {
                    WorkerId = WorkerId,
                    Role = Role,
                    Type = WorkerEventType.Failed,
                    Payload = ex.Message
                }, CancellationToken.None);

                return new SubagentTaskResult
                {
                    SubagentId = WorkerId,
                    IsSuccess = false,
                    ErrorMessage = ex.Message,
                    Duration = sw.Elapsed
                };
            }
        }

        public void Cancel()
        {
            _taskCts.Cancel();
            _state = SubagentState.Cancelled;
        }
    }
}
