using System;
using System.Collections.Concurrent;
using System.Threading;
using System.Threading.Tasks;
using Claude4Net.SDK.Actors;

namespace Claude4Net.Runtime.Actors
{
    /// <summary>
    /// 백그라운드 WorkerAgentTask와 관제/UI(Lumen TUI) 간의 비동기 리액티브 이벤트 중계를 담당하는 옵저버 허브입니다.
    /// 구독자의 예외가 워커 태스크 루프를 중단시키지 않도록 장애 격리(Fault Isolation)를 보장합니다.
    /// </summary>
    public class AgentRunObserverHub
    {
        private static readonly Lazy<AgentRunObserverHub> _instance = new(() => new AgentRunObserverHub());
        public static AgentRunObserverHub Instance => _instance.Value;

        private readonly ConcurrentDictionary<Guid, Func<WorkerAgentEvent, Task>> _subscribers = new();

        public int SubscriberCount => _subscribers.Count;

        public IDisposable Subscribe(Func<WorkerAgentEvent, Task> handler)
        {
            if (handler == null) throw new ArgumentNullException(nameof(handler));
            var id = Guid.NewGuid();
            _subscribers[id] = handler;
            return new SubscriptionToken(() => _subscribers.TryRemove(id, out _));
        }

        public async Task PublishAsync(WorkerAgentEvent @event, CancellationToken ct = default)
        {
            if (@event == null) return;

            foreach (var subscriber in _subscribers.Values)
            {
                if (ct.IsCancellationRequested) break;

                try
                {
                    await subscriber(@event);
                }
                catch
                {
                    // Fail-safe: 개별 옵저버/구독자의 예외가 워커 루프에 전파되지 않도록 완전 격리
                }
            }
        }

        public void Clear()
        {
            _subscribers.Clear();
        }

        private sealed class SubscriptionToken : IDisposable
        {
            private readonly Action _unsubscribe;
            private bool _disposed;

            public SubscriptionToken(Action unsubscribe)
            {
                _unsubscribe = unsubscribe;
            }

            public void Dispose()
            {
                if (!_disposed)
                {
                    _disposed = true;
                    _unsubscribe();
                }
            }
        }
    }
}
