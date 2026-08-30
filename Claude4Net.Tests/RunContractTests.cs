using System;
using System.Collections.Generic;
using Claude4Net.SDK.Run;
using Xunit;

namespace Claude4Net.Tests
{
    public class RunContractTests
    {
        [Fact]
        public void NormalExecutionFlow_FollowsStateTransitions_AndEmitsEvents()
        {
            // Arrange
            var descriptor = new AgentRunDescriptor
            {
                RunId = "run-001",
                WorkspaceRoot = "D:/Test",
                UserRequest = "Refactor code"
            };
            var engine = new AgentRunStateTransitionEngine(descriptor);
            var history = new List<RunStatus>();

            engine.StateChanged += (run, oldSt, newSt) => history.Add(newSt);

            // Act: Created -> Planning -> AwaitingApproval -> Executing -> Verifying -> Completed
            engine.TransitionTo(RunStatus.Planning);
            engine.TransitionTo(RunStatus.AwaitingApproval);
            engine.TransitionTo(RunStatus.Executing);
            engine.TransitionTo(RunStatus.Verifying);
            engine.TransitionTo(RunStatus.Completed, "All 10 tests passed");

            // Assert
            Assert.Equal(RunStatus.Completed, engine.Run.Status);
            Assert.True(engine.IsTerminal);
            Assert.NotNull(engine.Run.Outcome);
            Assert.True(engine.Run.Outcome.IsSuccess);
            Assert.Equal("All 10 tests passed", engine.Run.Outcome.TerminalReason);
            Assert.Equal(5, history.Count);
            Assert.Equal(5, engine.Run.SequenceNumber);
        }

        [Fact]
        public void VerificationFailure_TransitionsToFailed_AndRecordsTerminalReason()
        {
            // Arrange
            var descriptor = new AgentRunDescriptor { RunId = "run-002" };
            var engine = new AgentRunStateTransitionEngine(descriptor);

            engine.TransitionTo(RunStatus.Planning);
            engine.TransitionTo(RunStatus.Executing);
            engine.TransitionTo(RunStatus.Verifying);

            var verification = new VerificationOutcome
            {
                DisplayCommand = "dotnet test",
                Status = VerificationStatus.Failed,
                ExitCode = 1,
                Summary = "2 tests failed"
            };
            engine.RecordVerification(verification);

            // Act
            engine.TransitionTo(RunStatus.Failed, "Verification failed with exit code 1");

            // Assert
            Assert.Equal(RunStatus.Failed, engine.Run.Status);
            Assert.False(engine.Run.Outcome!.IsSuccess);
            Assert.Single(engine.Run.Verifications);
            Assert.Equal("Verification failed with exit code 1", engine.Run.Outcome.TerminalReason);
        }

        [Fact]
        public void IllegalTransitions_ThrowInvalidOperationException()
        {
            // Arrange
            var descriptor = new AgentRunDescriptor { RunId = "run-003" };
            var engine = new AgentRunStateTransitionEngine(descriptor);

            // Direct jump from Created to Completed is forbidden
            Assert.Throws<InvalidOperationException>(() => engine.TransitionTo(RunStatus.Completed));

            // Move to terminal
            engine.TransitionTo(RunStatus.Cancelled, "User aborted");

            // Attempting to move from terminal state throws
            Assert.Throws<InvalidOperationException>(() => engine.TransitionTo(RunStatus.Planning));
        }
    }
}
