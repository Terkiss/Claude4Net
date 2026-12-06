using System;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Claude4Net.Cli.Ui;
using Claude4Net.Cli.Ui.Events;
using Claude4Net.Cli.Ui.Rendering.HistoryCells;
using Claude4Net.Runtime.Actors;
using Claude4Net.SDK.Actors;
using Xunit;

namespace Claude4Net.Tests
{
    public class SubagentRolePresetTests
    {
        [Fact]
        public void RalphLoop_6_Presets_Are_Correctly_Registered()
        {
            var presets = SubagentRolePresets.GetAllPresets();
            Assert.Equal(6, presets.Count);

            var roles = presets.Select(p => p.Role).ToHashSet(StringComparer.OrdinalIgnoreCase);
            Assert.Contains(SubagentRolePresets.TerukirdoPlan, roles);
            Assert.Contains(SubagentRolePresets.AgyWorker, roles);
            Assert.Contains(SubagentRolePresets.FirstReviewer, roles);
            Assert.Contains(SubagentRolePresets.TechExpert, roles);
            Assert.Contains(SubagentRolePresets.UniversalFinalController, roles);
            Assert.Contains(SubagentRolePresets.FinalApproachControl, roles);

            // Exactly AGY-Worker is write-enabled; the other 5 are strictly Read-Only
            var writeRoles = presets.Where(p => !p.IsReadOnly).ToList();
            Assert.Single(writeRoles);
            Assert.Equal(SubagentRolePresets.AgyWorker, writeRoles[0].Role);

            var readOnlyRoles = presets.Where(p => p.IsReadOnly).ToList();
            Assert.Equal(5, readOnlyRoles.Count);
        }

        [Theory]
        [InlineData("First-Reviewer", "write_file", false)]
        [InlineData("First-Reviewer", "edit_file", false)]
        [InlineData("First-Reviewer", "read_file", true)]
        [InlineData("Final-Approach-Control", "write_file", false)]
        [InlineData("Final-Approach-Control", "bash", true)]
        [InlineData("AGY-Worker", "write_file", true)]
        [InlineData("AGY-Worker", "edit_file", true)]
        [InlineData("AGY-Worker", "read_file", true)]
        [InlineData("AGY-Worker", "subagents", false)] // Recursion block
        [InlineData("Terukirdo-Plan", "subagent", false)] // Recursion block
        public void Role_Tool_Permissions_Enforce_ReadOnly_And_Recursion_Bounds(string role, string toolName, bool expectedAllowed)
        {
            bool allowed = SubagentRolePresets.IsToolAllowedForRole(role, toolName);
            Assert.Equal(expectedAllowed, allowed);
        }

        [Fact]
        public void SubagentActorEngine_Spawn_Populates_Preset_Defaults()
        {
            var engine = new SubagentActorEngine();
            var desc = new SubagentActorDescriptor
            {
                Name = "Auditor",
                Role = SubagentRolePresets.FirstReviewer
            };

            var actor = engine.Spawn(desc);
            Assert.NotNull(actor);
            Assert.Equal(SubagentRolePresets.FirstReviewer, actor.Role);
            Assert.True(actor.Descriptor.IsReadOnly);
            Assert.Equal(15, actor.Descriptor.MaxTurns);
            Assert.Contains("read_file", actor.Descriptor.AllowedTools);
            Assert.DoesNotContain("write_file", actor.Descriptor.AllowedTools);
            Assert.Contains("First Reviewer", actor.Descriptor.SystemPrompt);

            // Validate tool execution guards
            Assert.True(actor.CanExecuteTool("read_file"));
            Assert.False(actor.CanExecuteTool("write_file"));

            var ex = Assert.Throws<InvalidOperationException>(() => actor.ValidateToolExecution("write_file"));
            Assert.Contains("Security policy violation", ex.Message);
        }

        [Fact]
        public async Task SubagentActorEngine_Recursion_Guard_Blocks_Nested_Dispatch()
        {
            var engine = new SubagentActorEngine();
            var desc = new SubagentActorDescriptor
            {
                Name = "NestedWorker",
                Role = SubagentRolePresets.AgyWorker,
                RecursionDepth = 1 // Already child
            };

            var actor = engine.Spawn(desc);
            var result = await engine.DispatchAsync(actor.Id, "Nested subtask");

            Assert.False(result.IsSuccess);
            Assert.Contains("recursion prohibited", result.ErrorMessage, StringComparison.OrdinalIgnoreCase);
        }

        [Fact]
        public async Task SubagentTool_ExecuteAsync_Lifecycle_And_ToolValidation()
        {
            var tool = new SubagentTool();

            // 1. Spawn
            string spawnArgs = JsonSerializer.Serialize(new
            {
                action = "spawn",
                role = "First-Reviewer",
                name = "MyReviewer"
            });
            var spawnRes = await tool.ExecuteAsync(spawnArgs, null!);
            Assert.NotNull(spawnRes);

            // Extract actorId via serialization
            var spawnJson = JsonSerializer.Serialize(spawnRes);
            using var doc = JsonDocument.Parse(spawnJson);
            string actorId = doc.RootElement.GetProperty("actorId").GetString()!;
            Assert.False(string.IsNullOrEmpty(actorId));

            // 2. Validate Tool Action
            string validateWriteArgs = JsonSerializer.Serialize(new
            {
                action = "validate_tool",
                actor_id = actorId,
                tool_name = "write_file"
            });
            var valWriteRes = await tool.ExecuteAsync(validateWriteArgs, null!);
            using var valDoc = JsonDocument.Parse(JsonSerializer.Serialize(valWriteRes));
            Assert.Equal("error", valDoc.RootElement.GetProperty("status").GetString());
            Assert.False(valDoc.RootElement.GetProperty("allowed").GetBoolean());

            // 3. Dispatch Task
            string dispatchArgs = JsonSerializer.Serialize(new
            {
                action = "dispatch",
                actor_id = actorId,
                prompt = "Check diff for security vulnerabilities"
            });
            var dispatchRes = await tool.ExecuteAsync(dispatchArgs, null!);
            using var dispDoc = JsonDocument.Parse(JsonSerializer.Serialize(dispatchRes));
            Assert.Equal("success", dispDoc.RootElement.GetProperty("status").GetString());
            var resObj = dispDoc.RootElement.GetProperty("result");
            bool isSuccess = false;
            if (resObj.TryGetProperty("IsSuccess", out var p1)) isSuccess = p1.GetBoolean();
            else if (resObj.TryGetProperty("isSuccess", out var p2)) isSuccess = p2.GetBoolean();
            Assert.True(isSuccess);
        }

        [Fact]
        public void Lumen_SubagentRunCell_And_Reducer_State_Transitions_Work()
        {
            var cell = new SubagentRunCell("act123", "AGY-Worker", "Implement feature card 1", "Running");
            Assert.True(cell.IsActive);
            Assert.True(cell.IsExpanded);

            var plainText = cell.ToPlainText();
            Assert.Contains("AGY-Worker", plainText);
            Assert.Contains("act123", plainText);
            Assert.Contains("Implement feature card 1", plainText);

            var renderable = cell.GetRenderable();
            Assert.NotNull(renderable);

            // Test Reducer
            var initialState = new LumenState();
            var runEvent = new SubagentRunEvent("act123", "AGY-Worker", "Implement feature card 1", "Running");
            var stateAfterSpawn = LumenReducer.Reduce(initialState, runEvent);

            Assert.Single(stateAfterSpawn.History);
            var historyCell = Assert.IsType<SubagentRunCell>(stateAfterSpawn.History[0]);
            Assert.Equal("act123", historyCell.ActorId);
            Assert.Equal("Running", historyCell.Status);
            Assert.True(historyCell.IsActive);

            // Test Reducer Update to Completed
            var updateEvent = new SubagentRunEvent("act123", "AGY-Worker", "Implement feature card 1", "Completed", "Done 100%");
            var stateAfterUpdate = LumenReducer.Reduce(stateAfterSpawn, updateEvent);

            Assert.Single(stateAfterUpdate.History); // Does not duplicate cell
            var updatedCell = Assert.IsType<SubagentRunCell>(stateAfterUpdate.History[0]);
            Assert.Equal("Completed", updatedCell.Status);
            Assert.False(updatedCell.IsActive);
            Assert.Equal("Done 100%", updatedCell.Output);

            // Test RunCompletedEvent deactivates active cells
            var activeCell = new SubagentRunCell("act999", "Tech-Expert", "Analyze bounds", "Running");
            var runningState = stateAfterUpdate with
            {
                IsRunning = true,
                History = new System.Collections.Generic.List<HistoryCell>(stateAfterUpdate.History) { activeCell }
            };
            var completedState = LumenReducer.Reduce(runningState, new RunCompletedEvent());
            Assert.False(completedState.IsRunning);
            var cell999 = completedState.History.OfType<SubagentRunCell>().First(c => c.ActorId == "act999");
            Assert.False(cell999.IsActive);
        }

        [Theory]
        [InlineData("AGY-Worker", "gemini", "gemini-4-carbon-high")]
        [InlineData("Terukirdo-Plan", "gemini", "gemini-4-carbon-high")]
        [InlineData("First-Reviewer", "gemini", "gemini-4-hydrogen-high")]
        [InlineData("Tech-Expert", "gemini", "gemini-4-carbon-high")]
        [InlineData("Universal-Final-Controller", "gemini", "gemini-4-hydrogen-high")]
        [InlineData("Final-Approach-Control", "gemini", "gemini-4-hydrogen-high")]
        public void Presets_Have_Correct_Default_Dynamic_Provider_And_Model_Routing(string role, string expectedProvider, string expectedModel)
        {
            var preset = SubagentRolePresets.TryGetPreset(role);
            Assert.NotNull(preset);
            Assert.Equal(expectedProvider, preset.Provider);
            Assert.Equal(expectedModel, preset.Model);
        }

        [Fact]
        public void SubagentActorEngine_Spawn_Applies_Role_Routing_And_Allows_Explicit_Override()
        {
            var engine = new SubagentActorEngine();

            // Default routing
            var workerActor = engine.Spawn(new SubagentActorDescriptor
            {
                Name = "DevWorker",
                Role = SubagentRolePresets.AgyWorker
            });
            Assert.Equal("gemini", workerActor.Descriptor.Provider);
            Assert.Equal("gemini-4-carbon-high", workerActor.Descriptor.Model);

            var reviewerActor = engine.Spawn(new SubagentActorDescriptor
            {
                Name = "GateReviewer",
                Role = SubagentRolePresets.FirstReviewer
            });
            Assert.Equal("gemini", reviewerActor.Descriptor.Provider);
            Assert.Equal("gemini-4-hydrogen-high", reviewerActor.Descriptor.Model);

            // Explicit override preserves user-specified provider/model
            var customActor = engine.Spawn(new SubagentActorDescriptor
            {
                Name = "CustomWorker",
                Role = SubagentRolePresets.AgyWorker,
                Provider = "claude",
                Model = "claude-3-7-sonnet"
            });
            Assert.Equal("claude", customActor.Descriptor.Provider);
            Assert.Equal("claude-3-7-sonnet", customActor.Descriptor.Model);
        }

        [Theory]
        [InlineData("alibaba", "gemini")]
        [InlineData("Alibaba", "gemini")]
        [InlineData("gemini", "alibaba")]
        [InlineData("gemini-cli", "alibaba")]
        [InlineData("antigravity-cli", "alibaba")]
        [InlineData("claude", "ollama")]
        [InlineData("unknown", "ollama")]
        [InlineData(null, "ollama")]
        public void GetFallbackProvider_Correctly_Resolves_Mutual_Fallback(string? currentProvider, string expectedFallback)
        {
            string actual = SubagentRolePresets.GetFallbackProvider(currentProvider);
            Assert.Equal(expectedFallback, actual);
        }
    }
}
