using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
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

        public SubagentActor Spawn(SubagentActorDescriptor descriptor)
        {
            if (string.IsNullOrWhiteSpace(descriptor.Id))
            {
                descriptor.Id = Guid.NewGuid().ToString("N")[..8];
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

        public async Task<SubagentTaskResult> DispatchAsync(string actorId, string taskPrompt, Func<SubagentActor, string, CancellationToken, Task<SubagentTaskResult>> runner, CancellationToken ct = default)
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

            return await actor.ExecuteTaskAsync(taskPrompt, runner, ct);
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
