using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Claude4Net.SDK;
using Claude4Net.SDK.Actors;

namespace Claude4Net.Runtime.Actors
{
    /// <summary>
    /// In-Process 다중 서브에이전트 액터를 스폰, 관리 및 채널 메시징 통신을 조율하는 액터 런타임 엔진입니다.
    /// </summary>
    public class SubagentActorEngine
    {
        private static readonly Lazy<SubagentActorEngine> _instance = new(() => new SubagentActorEngine());
        public static SubagentActorEngine Instance => _instance.Value;

        private readonly ConcurrentDictionary<string, SubagentActor> _actors = new(StringComparer.OrdinalIgnoreCase);

        public int ActiveActorCount => _actors.Count(a => a.Value.State == SubagentState.Running || a.Value.State == SubagentState.Idle);

        public static Func<SubagentActor, string, CancellationToken, Task<SubagentTaskResult>>? DefaultRunner { get; set; }

        public SubagentActor Spawn(SubagentActorDescriptor descriptor)
        {
            if (descriptor == null) throw new ArgumentNullException(nameof(descriptor));

            if (string.IsNullOrWhiteSpace(descriptor.Id))
            {
                descriptor.Id = Guid.NewGuid().ToString("N")[..8];
            }

            var preset = SubagentRolePresets.TryGetPreset(descriptor.Role);
            if (preset != null)
            {
                descriptor.Role = preset.Role;
                descriptor.IsReadOnly = preset.IsReadOnly;
                descriptor.SlashOnly = preset.SlashOnly;
                descriptor.MaxTurns = preset.MaxTurns;
                if (descriptor.AllowedTools == null || descriptor.AllowedTools.Count == 0)
                {
                    descriptor.AllowedTools = new List<string>(preset.AllowedTools);
                }
                if (string.IsNullOrWhiteSpace(descriptor.Provider))
                {
                    descriptor.Provider = preset.Provider;
                }
                if (string.IsNullOrWhiteSpace(descriptor.Model))
                {
                    descriptor.Model = preset.Model;
                }
                if (string.IsNullOrWhiteSpace(descriptor.SystemPrompt))
                {
                    descriptor.SystemPrompt = preset.SystemPrompt;
                }
            }

            // Enforce Slash-Only Lock (e.g., Legion-Commander requires /agent-legion or /legion)
            if (descriptor.SlashOnly && !LegionExecutionScope.IsAuthorized)
            {
                throw new InvalidOperationException(
                    $"Security policy violation: Role '{descriptor.Role}' requires an explicit /agent-legion or /legion slash command.");
            }

            // Dynamic inherit resolution from parent AppState
            if (string.Equals(descriptor.Provider, "inherit", StringComparison.OrdinalIgnoreCase))
            {
                descriptor.Provider = AppState.ActiveProvider;
            }
            if (string.Equals(descriptor.Model, "inherit", StringComparison.OrdinalIgnoreCase))
            {
                descriptor.Model = AppState.ActiveModel;
            }

            var actor = new SubagentActor(descriptor);
            _actors[actor.Id] = actor;
            return actor;
        }

        public SubagentActor? GetActor(string id)
        {
            _actors.TryGetValue(id, out var actor);
            return actor;
        }

        public List<SubagentActorDescriptor> ListActors()
        {
            return _actors.Values.Select(a => a.Descriptor).ToList();
        }

        public async Task<bool> SendMessageAsync(string senderId, string recipientId, string content, CancellationToken ct = default)
        {
            if (_actors.TryGetValue(recipientId, out var recipient))
            {
                var msg = new SubagentMessage
                {
                    SenderId = senderId,
                    RecipientId = recipientId,
                    Content = content
                };
                await recipient.SendMessageAsync(msg, ct);
                return true;
            }
            return false;
        }

        public async Task<SubagentTaskResult> DispatchAsync(string actorId, string taskPrompt, Func<SubagentActor, string, CancellationToken, Task<SubagentTaskResult>>? runner = null, CancellationToken ct = default)
        {
            if (!_actors.TryGetValue(actorId, out var actor))
            {
                return new SubagentTaskResult
                {
                    SubagentId = actorId,
                    IsSuccess = false,
                    ErrorMessage = $"Actor with ID '{actorId}' not found."
                };
            }

            if (actor.State == SubagentState.Cancelled)
            {
                return new SubagentTaskResult
                {
                    SubagentId = actorId,
                    IsSuccess = false,
                    ErrorMessage = $"Actor '{actorId}' has been cancelled."
                };
            }

            if (actor.Descriptor.RecursionDepth > 0)
            {
                return new SubagentTaskResult
                {
                    SubagentId = actorId,
                    IsSuccess = false,
                    ErrorMessage = "Subagent recursion prohibited (MaxRecursionDepth = 1)."
                };
            }

            var effectiveRunner = runner ?? DefaultRunner ?? (async (a, p, token) =>
            {
                await Task.CompletedTask;
                return new SubagentTaskResult
                {
                    SubagentId = a.Id,
                    IsSuccess = true,
                    Output = $"[Actor {a.Name} ({a.Role})] Task completed: {p}",
                    ExecutedTurns = 1,
                    ToolCallCount = 0
                };
            });

            var result = await actor.ExecuteTaskAsync(taskPrompt, effectiveRunner, ct);
            if (result.IsSuccess)
            {
                SharedContextBlackboard.Instance.CommitMilestone(actorId, result);
            }
            return result;
        }

        public bool ValidateToolExecution(string actorId, string toolName, out string? errorMessage)
        {
            if (!_actors.TryGetValue(actorId, out var actor))
            {
                errorMessage = $"Actor with ID '{actorId}' not found.";
                return false;
            }

            if (!actor.CanExecuteTool(toolName))
            {
                errorMessage = $"Security policy violation: Role '{actor.Role}' (ReadOnly={actor.Descriptor.IsReadOnly}) is not permitted to execute tool '{toolName}'.";
                return false;
            }

            errorMessage = null;
            return true;
        }

        public bool Kill(string id)
        {
            if (_actors.TryRemove(id, out var actor))
            {
                actor.Cancel();
                return true;
            }
            return false;
        }

        public void KillAll()
        {
            foreach (var kvp in _actors)
            {
                kvp.Value.Cancel();
            }
            _actors.Clear();
        }
    }
}
