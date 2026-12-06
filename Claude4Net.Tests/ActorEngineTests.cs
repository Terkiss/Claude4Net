using System;
using System.Threading.Tasks;
using Claude4Net.Runtime.Actors;
using Claude4Net.SDK.Actors;
using Xunit;

namespace Claude4Net.Tests
{
    public class ActorEngineTests
    {
        [Fact]
        public async Task SubagentActorEngine_Lifecycle_And_Channel_Messaging_Works()
        {
            var engine = new SubagentActorEngine();

            // 1. Spawn Actor
            var descriptor = new SubagentActorDescriptor
            {
                Name = "CodeResearcher",
                Role = "Researcher"
            };

            var actor = engine.Spawn(descriptor);
            Assert.NotNull(actor);
            Assert.Equal("CodeResearcher", actor.Name);
            Assert.Equal(SubagentState.Idle, actor.State);

            // 2. Dispatch Task
            var taskResult = await engine.DispatchAsync(actor.Id, "Analyze dependencies", async (a, prompt, ct) =>
            {
                Assert.Equal(SubagentState.Running, a.State);
                await Task.Delay(10, ct);
                return new SubagentTaskResult
                {
                    IsSuccess = true,
                    Output = "Found 5 dependencies."
                };
            });

            Assert.True(taskResult.IsSuccess);
            Assert.Equal("Found 5 dependencies.", taskResult.Output);
            Assert.Equal(SubagentState.Completed, actor.State);

            // 3. Channel Messaging
            bool sent = await engine.SendMessageAsync("MainAgent", actor.Id, "Hello Subagent!");
            Assert.True(sent);

            var receivedMsg = await actor.ReadNextMessageAsync();
            Assert.NotNull(receivedMsg);
            Assert.Equal("MainAgent", receivedMsg.SenderId);
            Assert.Equal("Hello Subagent!", receivedMsg.Content);

            // 4. Kill Actor
            bool killed = engine.Kill(actor.Id);
            Assert.True(killed);
            Assert.Equal(SubagentState.Cancelled, actor.State);
        }
    }
}
