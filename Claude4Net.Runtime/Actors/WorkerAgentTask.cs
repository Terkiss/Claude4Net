using System;
using System.Diagnostics;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Claude4Net.SDK;
using Claude4Net.SDK.Actors;

namespace Claude4Net.Runtime.Actors
{
    /// <summary>
    /// 메인 AgentLoop와 분리되어 독립된 백그라운드 Task(Thread Pool)에서 동작하는 경량 워커 에이전트 태스크입니다.
    /// 독립된 LLM 프로바이더 세션과 도구 실행 파이프라인을 보유하며, 실시간 이벤트를 AgentRunObserverHub로 발행합니다.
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
                string finalOutputText;

                if (_provider != null)
                {
                    if (!string.IsNullOrWhiteSpace(_descriptor.SystemPrompt))
                    {
                        _provider.AddMessage(new { role = "system", content = _descriptor.SystemPrompt });
                    }
                    _provider.AddMessage(new { role = "user", content = taskPrompt });

                    var textBuffer = new StringBuilder();

                    await foreach (var evt in _provider.StreamQueryAsync(taskPrompt, model: _descriptor.Model, ct: token))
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
                            textBuffer.Append(evt.Delta);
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
                            toolCalls++;
                            string toolName = evt.ToolCall.Name;

                            await _observerHub.PublishAsync(new WorkerAgentEvent
                            {
                                WorkerId = WorkerId,
                                Role = Role,
                                Type = WorkerEventType.ToolCallStarted,
                                Payload = toolName,
                                Data = evt.ToolCall.Input
                            }, token);

                            // 엄격한 역할 기반 도구 권한 가드
                            if (!SubagentRolePresets.IsToolAllowedForRole(Role, toolName))
                            {
                                throw new InvalidOperationException($"Security policy violation: Role '{Role}' (ReadOnly={_descriptor.IsReadOnly}) is not permitted to execute tool '{toolName}'.");
                            }

                            if (_orchestrator != null)
                            {
                                var toolRes = await _orchestrator.ExecuteToolAsync(evt.ToolCall, _descriptor.WorkspaceRoot ?? AppState.CurrentCwd ?? "", null, token);
                                _provider.AddMessage(new { role = "tool", tool_use_id = evt.ToolCall.Id, content = toolRes.Content });

                                await _observerHub.PublishAsync(new WorkerAgentEvent
                                {
                                    WorkerId = WorkerId,
                                    Role = Role,
                                    Type = WorkerEventType.ToolCallCompleted,
                                    Payload = toolName,
                                    Data = toolRes.Content
                                }, token);
                            }
                        }
                    }

                    finalOutputText = textBuffer.Length > 0
                        ? textBuffer.ToString().Trim()
                        : $"[Worker {WorkerId} ({Role})] Task completed: {taskPrompt}";
                }
                else
                {
                    // Fallback / 테스트 환경용 결정론적 즉시 처리
                    await Task.Delay(10, token);
                    finalOutputText = $"[Worker {WorkerId} ({Role})] Task completed: {taskPrompt}";
                }

                sw.Stop();
                _state = SubagentState.Completed;

                var result = new SubagentTaskResult
                {
                    SubagentId = WorkerId,
                    IsSuccess = true,
                    Output = finalOutputText,
                    ExecutedTurns = 1,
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
