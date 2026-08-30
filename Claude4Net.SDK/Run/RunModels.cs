using System;
using System.Collections.Generic;

namespace Claude4Net.SDK.Run
{
    public enum RunStatus
    {
        Created,
        Planning,
        AwaitingApproval,
        Executing,
        Verifying,
        Completed,
        Rejected,
        Failed,
        Cancelled
    }

    public enum VerificationStatus
    {
        NotRun,
        Running,
        Passed,
        Failed,
        Skipped
    }

    public enum PolicySubjectKind
    {
        Tool,
        Command,
        Path,
        Mcp,
        Verifier
    }

    public class PolicyDecisionRecord
    {
        public string DecisionId { get; set; } = Guid.NewGuid().ToString("N")[..8];
        public string RunId { get; set; } = string.Empty;
        public PolicySubjectKind SubjectKind { get; set; } = PolicySubjectKind.Tool;
        public string SubjectId { get; set; } = string.Empty;
        public string Decision { get; set; } = "Allow"; // Allow, Ask, Deny
        public string ReasonCode { get; set; } = "PolicyEvaluated";
        public string SafeDisplayReason { get; set; } = string.Empty;
        public DateTimeOffset DecidedAt { get; set; } = DateTimeOffset.UtcNow;
    }

    public class VerificationOutcome
    {
        public string RunId { get; set; } = string.Empty;
        public string CheckId { get; set; } = Guid.NewGuid().ToString("N")[..8];
        public string DisplayCommand { get; set; } = string.Empty;
        public VerificationStatus Status { get; set; } = VerificationStatus.NotRun;
        public int? ExitCode { get; set; }
        public TimeSpan Duration { get; set; }
        public string Summary { get; set; } = string.Empty;
    }

    public class RunOutcome
    {
        public string RunId { get; set; } = string.Empty;
        public RunStatus Status { get; set; }
        public DateTimeOffset FinishedAt { get; set; } = DateTimeOffset.UtcNow;
        public TimeSpan Duration { get; set; }
        public int FilesModifiedCount { get; set; }
        public string VerificationSummary { get; set; } = string.Empty;
        public string? TerminalReason { get; set; }
        public bool IsSuccess => Status == RunStatus.Completed;
    }

    public class AgentRunDescriptor
    {
        public string RunId { get; set; } = Guid.NewGuid().ToString("N")[..8];
        public string SessionId { get; set; } = string.Empty;
        public string WorkspaceRoot { get; set; } = string.Empty;
        public RunStatus Status { get; set; } = RunStatus.Created;
        public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
        public string RequestedProvider { get; set; } = string.Empty;
        public string RequestedModel { get; set; } = string.Empty;
        public string EffectiveProvider { get; set; } = string.Empty;
        public string EffectiveModel { get; set; } = string.Empty;
        public string PermissionMode { get; set; } = "prompt";
        public string UserRequest { get; set; } = string.Empty;
        public long SequenceNumber { get; set; } = 0;
        public List<PolicyDecisionRecord> PolicyDecisions { get; set; } = new();
        public List<VerificationOutcome> Verifications { get; set; } = new();
        public RunOutcome? Outcome { get; set; }
    }
}
