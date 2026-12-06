using System;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using Claude4Net.Runtime.Actors;
using Claude4Net.SDK.Actors;
using Xunit;

namespace Claude4Net.Tests
{
    public class WorkerCancellationTests
    {
        [Fact]
        public async Task WorkerAgentTask_Cancellation_Terminates_Within_500ms_And_Isolates_State()
        {
            var hub = new AgentRunObserverHub();
            var desc = new SubagentActorDescriptor
            {
                Id = "w_fast_cancel",
                Name = "CancellableWorker",
                Role = SubagentRolePresets.AgyWorker
            };

            using var cts = new CancellationTokenSource();
            var worker = new WorkerAgentTask(desc, observerHub: hub);

            var sw = Stopwatch.StartNew();
            var task = worker.StartAsync("Run background task", cts.Token);

            // Trigger cancellation
            cts.Cancel();

            var result = await task;
            sw.Stop();

            Assert.False(result.IsSuccess);
            Assert.Equal(SubagentState.Cancelled, worker.State);
            Assert.True(sw.ElapsedMilliseconds < 500, $"Expected termination within 500ms, but took {sw.ElapsedMilliseconds}ms");
        }

        [Fact]
        public async Task Peer_Worker_Tasks_Are_Isolated_When_One_Is_Cancelled()
        {
            var hub = new AgentRunObserverHub();

            var descA = new SubagentActorDescriptor { Id = "w_peer_a", Name = "WorkerA", Role = SubagentRolePresets.AgyWorker };
            var descB = new SubagentActorDescriptor { Id = "w_peer_b", Name = "WorkerB", Role = SubagentRolePresets.FirstReviewer };

            using var ctsA = new CancellationTokenSource();
            using var ctsB = new CancellationTokenSource();

            var workerA = new WorkerAgentTask(descA, observerHub: hub);
            var workerB = new WorkerAgentTask(descB, observerHub: hub);

            var taskA = workerA.StartAsync("Task for A", ctsA.Token);
            var taskB = workerB.StartAsync("Task for B", ctsB.Token);

            // Cancel only Worker A
            ctsA.Cancel();

            var resultA = await taskA;
            var resultB = await taskB;

            // Worker A cancelled
            Assert.False(resultA.IsSuccess);
            Assert.Equal(SubagentState.Cancelled, workerA.State);

            // Worker B completed successfully and independently
            Assert.True(resultB.IsSuccess);
            Assert.Equal(SubagentState.Completed, workerB.State);
            Assert.Contains("Task for B", resultB.Output);
        }
    }
}
