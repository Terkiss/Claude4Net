using System;
using System.Collections.Generic;

namespace Claude4Net.SDK.Run
{
    /// <summary>
    /// 결정론적 8단계 상태 전이 규칙을 강제하는 AgentRun 라이프사이클 엔진입니다.
    /// </summary>
    public class AgentRunStateTransitionEngine
    {
        private readonly object _lock = new();
        private readonly AgentRunDescriptor _run;
        private static readonly HashSet<RunStatus> _terminalStates = new()
        {
            RunStatus.Completed,
            RunStatus.Rejected,
            RunStatus.Failed,
            RunStatus.Cancelled
        };

        public AgentRunDescriptor Run => _run;
        public event Action<AgentRunDescriptor, RunStatus, RunStatus>? StateChanged;

        public AgentRunStateTransitionEngine(AgentRunDescriptor run)
        {
            _run = run ?? throw new ArgumentNullException(nameof(run));
        }

        public bool IsTerminal => _terminalStates.Contains(_run.Status);

        public bool CanTransitionTo(RunStatus targetStatus)
        {
            lock (_lock)
            {
                if (IsTerminal) return false;

                return (_run.Status, targetStatus) switch
                {
                    (RunStatus.Created, RunStatus.Planning) => true,
                    (RunStatus.Created, RunStatus.Failed) => true,
                    (RunStatus.Created, RunStatus.Cancelled) => true,

                    (RunStatus.Planning, RunStatus.AwaitingApproval) => true,
                    (RunStatus.Planning, RunStatus.Executing) => true,
                    (RunStatus.Planning, RunStatus.Completed) => true, // Read-only path
                    (RunStatus.Planning, RunStatus.Failed) => true,
                    (RunStatus.Planning, RunStatus.Cancelled) => true,

                    (RunStatus.AwaitingApproval, RunStatus.Executing) => true,
                    (RunStatus.AwaitingApproval, RunStatus.Rejected) => true,
                    (RunStatus.AwaitingApproval, RunStatus.Failed) => true,
                    (RunStatus.AwaitingApproval, RunStatus.Cancelled) => true,

                    (RunStatus.Executing, RunStatus.AwaitingApproval) => true,
                    (RunStatus.Executing, RunStatus.Verifying) => true,
                    (RunStatus.Executing, RunStatus.Failed) => true,
                    (RunStatus.Executing, RunStatus.Cancelled) => true,

                    (RunStatus.Verifying, RunStatus.Completed) => true,
                    (RunStatus.Verifying, RunStatus.Failed) => true,
                    (RunStatus.Verifying, RunStatus.Cancelled) => true,

                    _ => false
                };
            }
        }

        public void TransitionTo(RunStatus targetStatus, string? reason = null)
        {
            RunStatus oldStatus;
            lock (_lock)
            {
                if (!CanTransitionTo(targetStatus))
                {
                    throw new InvalidOperationException(
                        $"Illegal state transition from {_run.Status} to {targetStatus} for Run '{_run.RunId}'.");
                }

                oldStatus = _run.Status;
                _run.Status = targetStatus;
                _run.SequenceNumber++;

                if (_terminalStates.Contains(targetStatus))
                {
                    _run.Outcome = new RunOutcome
                    {
                        RunId = _run.RunId,
                        Status = targetStatus,
                        FinishedAt = DateTimeOffset.UtcNow,
                        Duration = DateTimeOffset.UtcNow - _run.CreatedAt,
                        TerminalReason = reason ?? $"Reached terminal state {targetStatus}"
                    };
                }
            }

            StateChanged?.Invoke(_run, oldStatus, targetStatus);
        }

        public void RecordPolicyDecision(PolicyDecisionRecord decision)
        {
            lock (_lock)
            {
                _run.PolicyDecisions.Add(decision);
            }
        }

        public void RecordVerification(VerificationOutcome verification)
        {
            lock (_lock)
            {
                _run.Verifications.Add(verification);
            }
        }
    }
}
