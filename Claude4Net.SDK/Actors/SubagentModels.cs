using System;
using System.Collections.Generic;
using System.Threading;

namespace Claude4Net.SDK.Actors
{
    public enum SubagentState
    {
        Idle,
        Running,
        WaitingForMessage,
        Completed,
        Failed,
        Cancelled
    }

    public class SubagentMessage
    {
        public string MessageId { get; set; } = Guid.NewGuid().ToString("N");
        public string SenderId { get; set; } = string.Empty;
        public string RecipientId { get; set; } = string.Empty;
        public string Content { get; set; } = string.Empty;
        public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    }

    public class TacticalRadioMessage
    {
        public long Seq { get; set; }
        public string SenderId { get; set; } = string.Empty;
        public string Channel { get; set; } = "general";
        public string Content { get; set; } = string.Empty;
        public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    }

    /// <summary>
    /// Execution-context-isolated authorization gate enforcing the Terukirdo Protocol v6.0 invariant
    /// that <c>Legion-Commander</c> may ONLY be spawned from an explicit <c>/agent-legion</c> or <c>/legion</c> slash command.
    /// </summary>
    public static class LegionExecutionScope
    {
        private static readonly AsyncLocal<bool> _authorized = new();

        public static bool IsAuthorized => _authorized.Value;

        public static IDisposable Authorize()
        {
            bool prior = _authorized.Value;
            _authorized.Value = true;
            return new ScopeLease(prior);
        }

        private sealed class ScopeLease : IDisposable
        {
            private readonly bool _prior;
            private int _disposed;

            public ScopeLease(bool prior)
            {
                _prior = prior;
            }

            public void Dispose()
            {
                if (Interlocked.Exchange(ref _disposed, 1) == 0)
                {
                    _authorized.Value = _prior;
                }
            }
        }
    }

    public class SubagentActorDescriptor
    {
        public string Id { get; set; } = Guid.NewGuid().ToString("N")[..8];
        public string Name { get; set; } = string.Empty;
        public string Role { get; set; } = "Worker";
        public string? Provider { get; set; }
        public string? Model { get; set; }
        public List<string> AllowedTools { get; set; } = new();
        public string? SystemPrompt { get; set; }
        public string? WorkspaceRoot { get; set; }
        public bool IsReadOnly { get; set; } = false;
        public bool SlashOnly { get; set; } = false;
        public int MaxTurns { get; set; } = 25;
        public int RecursionDepth { get; set; } = 0;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }

    public class SubagentTaskResult
    {
        public string SubagentId { get; set; } = string.Empty;
        public bool IsSuccess { get; set; }
        public string Output { get; set; } = string.Empty;
        public int ExecutedTurns { get; set; }
        public int ToolCallCount { get; set; }
        public string? ErrorMessage { get; set; }
        public TimeSpan Duration { get; set; }
    }

    public enum WorkerEventType
    {
        Started,
        ThinkingDelta,
        TokenDelta,
        ToolCallStarted,
        ToolCallCompleted,
        MilestoneCompleted,
        Failed,
        Cancelled
    }

    public class WorkerAgentEvent
    {
        public string WorkerId { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty;
        public WorkerEventType Type { get; set; }
        public string? Payload { get; set; }
        public object? Data { get; set; }
        public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    }
}
