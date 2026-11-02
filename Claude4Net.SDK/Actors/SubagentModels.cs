using System;
using System.Collections.Generic;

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
