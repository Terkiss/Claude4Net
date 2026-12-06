using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Channels;
using System.Threading.Tasks;
using Claude4Net.SDK;
using Claude4Net.SDK.Actors;

namespace Claude4Net.Runtime.Actors
{
    /// <summary>
    /// 독립된 컨텍스트, 전용 LLM 세션 핸들(SessionProvider), 인메모리 메시징 채널을 보유한 개별 서브에이전트 액터 인스턴스입니다.
    /// </summary>
    public class SubagentActor
    {
        private readonly SubagentActorDescriptor _descriptor;
        private readonly Channel<SubagentMessage> _inbox = Channel.CreateUnbounded<SubagentMessage>();
        private readonly CancellationTokenSource _cts = new();
        private SubagentState _state = SubagentState.Idle;

        public string Id => _descriptor.Id;
        public string Name => _descriptor.Name;
        public string Role => _descriptor.Role;
        public SubagentState State => _state;
        public SubagentActorDescriptor Descriptor => _descriptor;

        /// <summary>
        /// Dedicated isolated <see cref="ILLMProvider"/> bound to this actor across multi-turn dispatches and Rework cycles.
        /// </summary>
        public ILLMProvider? SessionProvider { get; set; }

        /// <summary>
        /// Identifier of the provider currently bound to <see cref="SessionProvider"/>.
        /// </summary>
        public string? SessionProviderId { get; set; }

        public SubagentActor(SubagentActorDescriptor descriptor)
        {
            _descriptor = descriptor ?? throw new ArgumentNullException(nameof(descriptor));
        }

        public bool CanExecuteTool(string toolName)
        {
            return SubagentRolePresets.IsToolAllowedForRole(Role, toolName);
        }

        public void ValidateToolExecution(string toolName)
        {
            if (!CanExecuteTool(toolName))
            {
                throw new InvalidOperationException($"Security policy violation: Role '{Role}' (ReadOnly={Descriptor.IsReadOnly}) is not permitted to execute tool '{toolName}'.");
            }
        }

        public async Task SendMessageAsync(SubagentMessage message, CancellationToken ct = default)
        {
            await _inbox.Writer.WriteAsync(message, ct);
        }

        public async Task<SubagentTaskResult> ExecuteTaskAsync(string taskPrompt, Func<SubagentActor, string, CancellationToken, Task<SubagentTaskResult>> runner, CancellationToken ct = default)
        {
            if (_state == SubagentState.Cancelled)
            {
                return new SubagentTaskResult
                {
                    SubagentId = Id,
                    IsSuccess = false,
                    ErrorMessage = "Actor has been cancelled."
                };
            }

            using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(_cts.Token, ct);
            _state = SubagentState.Running;
            var sw = System.Diagnostics.Stopwatch.StartNew();

            try
            {
                var result = await runner(this, taskPrompt, linkedCts.Token);
                sw.Stop();
                result.Duration = sw.Elapsed;
                result.SubagentId = Id;
                _state = result.IsSuccess ? SubagentState.Completed : SubagentState.Failed;
                return result;
            }
            catch (OperationCanceledException)
            {
                sw.Stop();
                _state = SubagentState.Cancelled;
                return new SubagentTaskResult
                {
                    SubagentId = Id,
                    IsSuccess = false,
                    ErrorMessage = "Task was cancelled.",
                    Duration = sw.Elapsed
                };
            }
            catch (Exception ex)
            {
                sw.Stop();
                _state = SubagentState.Failed;
                return new SubagentTaskResult
                {
                    SubagentId = Id,
                    IsSuccess = false,
                    ErrorMessage = ex.Message,
                    Duration = sw.Elapsed
                };
            }
        }

        public async Task<SubagentMessage?> ReadNextMessageAsync(CancellationToken ct = default)
        {
            if (await _inbox.Reader.WaitToReadAsync(ct))
            {
                if (_inbox.Reader.TryRead(out var msg))
                {
                    return msg;
                }
            }
            return null;
        }

        public void Cancel()
        {
            _cts.Cancel();
            _state = SubagentState.Cancelled;
            if (SessionProvider is IDisposable disp)
            {
                try { disp.Dispose(); } catch { }
            }
            SessionProvider = null;
            SessionProviderId = null;
        }
    }
}
