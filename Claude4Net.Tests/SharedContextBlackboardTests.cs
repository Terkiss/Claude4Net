using System;
using System.Threading.Tasks;
using Claude4Net.Runtime.Actors;
using Claude4Net.SDK.Actors;
using Xunit;

namespace Claude4Net.Tests
{
    public class SharedContextBlackboardTests
    {
        [Fact]
        public void SharedContextBlackboard_Provides_Immutable_Snapshots()
        {
            var blackboard = new SharedContextBlackboard();
            blackboard.SetDirective("arch", "Microkernel with Actor runtime");
            blackboard.SetVariable("version", "2.1.0");

            var taskResult = new SubagentTaskResult
            {
                SubagentId = "sub001",
                IsSuccess = true,
                Output = "Plan reviewed and approved."
            };
            blackboard.CommitMilestone("m1_review", taskResult);

            // 1. Take Snapshot
            var snapshot1 = blackboard.GetSnapshot();
            Assert.Equal("Microkernel with Actor runtime", snapshot1.Directives["arch"]);
            Assert.Equal("2.1.0", snapshot1.Variables["version"]);
            Assert.True(snapshot1.Milestones["m1_review"].IsSuccess);

            // 2. Mutate Blackboard
            blackboard.SetDirective("arch", "Monolithic (MUTATED)");
            blackboard.SetVariable("version", "9.9.9");

            // 3. Verify Snapshot 1 remained completely untouched (Immutable)
            Assert.Equal("Microkernel with Actor runtime", snapshot1.Directives["arch"]);
            Assert.Equal("2.1.0", snapshot1.Variables["version"]);

            // 4. Verify Snapshot 2 reflects mutation
            var snapshot2 = blackboard.GetSnapshot();
            Assert.Equal("Monolithic (MUTATED)", snapshot2.Directives["arch"]);
            Assert.Equal("9.9.9", snapshot2.Variables["version"]);
        }

        [Fact]
        public async Task SubagentActorEngine_Dispatch_Automatically_Commits_Milestone_To_Blackboard()
        {
            var engine = new SubagentActorEngine();
            var desc = new SubagentActorDescriptor
            {
                Name = "MilestoneWorker",
                Role = SubagentRolePresets.AgyWorker
            };

            var actor = engine.Spawn(desc);
            var result = await engine.DispatchAsync(actor.Id, "Finish Card 2");

            Assert.True(result.IsSuccess);

            // Verify commitment to blackboard
            var committed = SharedContextBlackboard.Instance.GetMilestone(actor.Id);
            Assert.NotNull(committed);
            Assert.True(committed.IsSuccess);
            Assert.Equal(result.Output, committed.Output);
        }

        [Fact]
        public void BlackboardSnapshot_BuildContextSummary_Renders_Directives_And_Milestones()
        {
            var blackboard = new SharedContextBlackboard();
            blackboard.SetDirective("security", "Read-only enforcement");
            blackboard.CommitMilestone("card_1", new SubagentTaskResult
            {
                IsSuccess = true,
                Output = "Worker engine ready."
            });

            var snapshot = blackboard.GetSnapshot();
            string summary = snapshot.BuildContextSummary();

            Assert.Contains("[Directives]", summary);
            Assert.Contains("security: Read-only enforcement", summary);
            Assert.Contains("[Completed Milestones]", summary);
            Assert.Contains("Milestone [card_1]: Worker engine ready.", summary);
        }
    }
}
