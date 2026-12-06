using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Claude4Net.Runtime.Actors;
using Claude4Net.SDK;
using Claude4Net.SDK.Actors;
using Xunit;

namespace Claude4Net.Tests
{
    public class WorkerAgentTaskTests
    {
        [Fact]
        public async Task WorkerAgentTask_Runs_Concurrently_And_Emits_Milestone_Events()
        {
            var hub = new AgentRunObserverHub();
            var capturedEvents = new List<WorkerAgentEvent>();

            using var sub = hub.Subscribe(evt =>
            {
                lock (capturedEvents)
                {
                    capturedEvents.Add(evt);
                }
                return Task.CompletedTask;
            });

            var desc = new SubagentActorDescriptor
            {
                Id = "w101",
                Name = "AsyncWorker",
                Role = SubagentRolePresets.AgyWorker
            };

            var worker = new WorkerAgentTask(desc, provider: null, orchestrator: null, observerHub: hub);
            Assert.Equal(SubagentState.Idle, worker.State);

            var executionTask = worker.StartAsync("Implement feature concurrently");
            Assert.NotNull(worker.ExecutionTask);

            var result = await executionTask;

            Assert.True(result.IsSuccess);
            Assert.Equal(SubagentState.Completed, worker.State);
            Assert.Contains("Implement feature concurrently", result.Output);

            // Verify observed events
            lock (capturedEvents)
            {
                Assert.Contains(capturedEvents, e => e.Type == WorkerEventType.Started && e.WorkerId == "w101");
                Assert.Contains(capturedEvents, e => e.Type == WorkerEventType.MilestoneCompleted && e.WorkerId == "w101");
            }
        }

        [Fact]
        public async Task WorkerAgentTask_Recursion_Guard_Blocks_Nested_Worker()
        {
            var hub = new AgentRunObserverHub();
            var desc = new SubagentActorDescriptor
            {
                Id = "w_nested",
                Name = "NestedChild",
                Role = SubagentRolePresets.AgyWorker,
                RecursionDepth = 1 // Child level
            };

            var worker = new WorkerAgentTask(desc, observerHub: hub);
            var result = await worker.StartAsync("Should be blocked");

            Assert.False(result.IsSuccess);
            Assert.Equal(SubagentState.Failed, worker.State);
            Assert.Contains("recursion prohibited", result.ErrorMessage, StringComparison.OrdinalIgnoreCase);
        }

        [Fact]
        public async Task WorkerAgentTask_Cancels_Cleanly_Within_Time_Limit()
        {
            var hub = new AgentRunObserverHub();
            var desc = new SubagentActorDescriptor
            {
                Id = "w_cancel",
                Name = "CancellableWorker",
                Role = SubagentRolePresets.AgyWorker
            };

            using var cts = new CancellationTokenSource();
            var worker = new WorkerAgentTask(desc, observerHub: hub);

            var startTask = worker.StartAsync("Run long task", cts.Token);
            cts.Cancel(); // Cancel immediately

            var result = await startTask;

            Assert.False(result.IsSuccess);
            Assert.Equal(SubagentState.Cancelled, worker.State);
            Assert.Contains("cancelled", result.ErrorMessage, StringComparison.OrdinalIgnoreCase);
        }
    }
}
