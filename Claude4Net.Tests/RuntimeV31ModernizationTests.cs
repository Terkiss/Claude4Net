using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Claude4Net.Api;
using Claude4Net.Cli.Bootstrap;
using Claude4Net.Commands;
using Claude4Net.Runtime;
using Claude4Net.Runtime.Actors;
using Claude4Net.Runtime.ApiServer;
using Claude4Net.SDK;
using Claude4Net.SDK.Actors;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Claude4Net.Tests
{
    [Collection("AppState")]
    public sealed class RuntimeV31ModernizationTests : IDisposable
    {
        private readonly string _tempRoot;
        private readonly string? _origCwd;
        private readonly string _origSystemBaseDir;
        private readonly string _origActiveProvider;
        private readonly string _origActiveModel;
        private readonly string? _origActiveEffort;
        private readonly bool _origIsExplicit;
        private readonly string? _origEffortEnv;
        private readonly Func<string> _origUserProvidersResolver;

        public RuntimeV31ModernizationTests()
        {
            _origCwd = AppState.CurrentCwd;
            _origSystemBaseDir = AppState.SystemBaseDir;
            _origActiveProvider = AppState.ActiveProvider;
            _origActiveModel = AppState.ActiveModel;
            _origActiveEffort = AppState.ActiveEffort;
            _origIsExplicit = AppState.IsProviderExplicitlySet;
            _origEffortEnv = Environment.GetEnvironmentVariable("CLAUDE4NET_EFFORT_LEVEL");
            _origUserProvidersResolver = ProviderRegistry.UserProvidersDirResolver;

            _tempRoot = Path.Combine(Path.GetTempPath(), "c4n_runtime_v31_" + Guid.NewGuid().ToString("N")[..10]);
            Directory.CreateDirectory(_tempRoot);
            AppState.CurrentCwd = _tempRoot;
            AppState.ActiveEffort = null;

            SubagentActorEngine.DefaultRunner = null;
            SubagentActorEngine.Instance.KillAll();
            SharedContextBlackboard.Instance.Clear();
        }

        public void Dispose()
        {
            SubagentActorEngine.DefaultRunner = null;
            SubagentActorEngine.Instance.KillAll();
            SharedContextBlackboard.Instance.Clear();

            AppState.CurrentCwd = _origCwd;
            AppState.SystemBaseDir = _origSystemBaseDir;
            AppState.ActiveProvider = _origActiveProvider;
            AppState.ActiveModel = _origActiveModel;
            AppState.ActiveEffort = _origActiveEffort;
            AppState.IsProviderExplicitlySet = _origIsExplicit;
            Environment.SetEnvironmentVariable("CLAUDE4NET_EFFORT_LEVEL", _origEffortEnv);
            ProviderRegistry.UserProvidersDirResolver = _origUserProvidersResolver;

            try
            {
                if (Directory.Exists(_tempRoot))
                {
                    Directory.Delete(_tempRoot, recursive: true);
                }
            }
            catch { }
        }

        // =====================================================================
        // AC-1: Full-Stack EffortLevel (xhigh), EffortScope, /effort, Gemini & Claude Extended Thinking
        // =====================================================================

        [Fact]
        public async Task CliOptions_EffortScope_And_EffortCommand_SupportXHighNestingAndAutoReset()
        {
            var parsedXHigh = CliOptions.Parse(new[] { "--effort", "XHIGH" });
            Assert.Equal("xhigh", parsedXHigh.EffortLevel);
            Assert.Null(parsedXHigh.ValidationError);

            var parsedInvalid = CliOptions.Parse(new[] { "--effort", "ultra" });
            Assert.NotNull(parsedInvalid.ValidationError);
            Assert.Contains("xhigh", parsedInvalid.ValidationError, StringComparison.Ordinal);

            AppState.ActiveModel = "gemini-4-neon-medium";
            AppState.ActiveEffort = null;
            Assert.Equal("medium", EffortScope.ResolveEffectiveEffort(AppState.ActiveModel));

            using (EffortScope.Begin("xhigh"))
            {
                Assert.Equal("xhigh", EffortScope.Current);
                Assert.Equal("xhigh", EffortScope.ResolveEffectiveEffort(AppState.ActiveModel));

                using (EffortScope.Begin("low"))
                {
                    Assert.Equal("low", EffortScope.Current);
                    Assert.Equal("low", EffortScope.ResolveEffectiveEffort(AppState.ActiveModel));
                }

                Assert.Equal("xhigh", EffortScope.Current);
            }

            Assert.Null(EffortScope.Current);

            using var sp = new ServiceCollection().BuildServiceProvider();
            string statusAuto = await CommandRegistry.ExecuteCommandAsync("/effort", "", sp);
            Assert.Contains("auto (model default)", statusAuto);
            Assert.Contains("medium", statusAuto);

            string setXHigh = await CommandRegistry.ExecuteCommandAsync("/effort", "xhigh", sp);
            Assert.Equal("xhigh", AppState.ActiveEffort);
            Assert.Contains("xhigh", setXHigh);

            string resetOut = await CommandRegistry.ExecuteCommandAsync("/effort", "auto", sp);
            Assert.Null(AppState.ActiveEffort);
            Assert.Contains("auto (model default)", resetOut);

            string invalidOut = await CommandRegistry.ExecuteCommandAsync("/effort", "extreme", sp);
            Assert.Contains("Valid values: low, medium, high, xhigh, max, auto", invalidOut);
        }

        [Fact]
        public async Task GeminiProvider_EffortScope_OverridesThinkingLevelAndScalesMaxOutputTokens()
        {
            const string envName = "GEMINI_" + "API_KEY";
            string? prevGeminiVal = Environment.GetEnvironmentVariable(envName);
            Environment.SetEnvironmentVariable(envName, "stub-val");

            try
            {
                var capturedPayloads = new List<string>();
                const string ssePayload =
                    "data: {\"candidates\":[{\"content\":{\"parts\":[{\"thought\":true,\"text\":\"Planning step...\"},{\"text\":\"Final answer\"}]}}]}\n\n";

                using var httpClient = new HttpClient(new ScriptedHttpHandler(_ => ssePayload, capturedPayloads));
                var provider = new GeminiProvider(httpClient, EmptyToolRegistry.Instance);

                var events = new List<LLMStreamEvent>();
                using (EffortScope.Begin("xhigh"))
                {
                    await foreach (var evt in provider.StreamQueryAsync("Solve hard task", "gemini-2.5-pro"))
                    {
                        events.Add(evt);
                    }
                }

                using (EffortScope.Begin("medium"))
                {
                    await foreach (var _ in provider.StreamQueryAsync("Solve medium task", "gemini-4-carbon-high")) { }
                }

                using (EffortScope.Begin("low"))
                {
                    await foreach (var _ in provider.StreamQueryAsync("Solve quick task", "gemini-4-carbon-high")) { }
                }

                Assert.Equal(3, capturedPayloads.Count);
                Assert.Contains("\"thinkingLevel\":\"HIGH\"", capturedPayloads[0]);
                Assert.Contains("\"maxOutputTokens\":65536", capturedPayloads[0]);
                Assert.Contains(events, e => e.Type == LLMStreamEventType.ThinkingDelta && e.Delta == "Planning step...");
                Assert.Contains(events, e => e.Type == LLMStreamEventType.TextDelta && e.Delta == "Final answer");

                Assert.Contains("\"thinkingLevel\":\"MEDIUM\"", capturedPayloads[1]);
                Assert.Contains("\"maxOutputTokens\":16384", capturedPayloads[1]);

                Assert.Contains("\"thinkingLevel\":\"LOW\"", capturedPayloads[2]);
                Assert.Contains("\"maxOutputTokens\":8192", capturedPayloads[2]);
            }
            finally
            {
                Environment.SetEnvironmentVariable(envName, prevGeminiVal);
            }
        }

        [Fact]
        public async Task ClaudeService_ExtendedThinking_StreamsThinkingDeltaPreservesSignatureBeforeToolUse_AndKeepsLegacy35Untouched()
        {
            var capturedPayloads = new List<string>();
            int callIndex = 0;

            string turn1Sse = string.Join("\n", new[]
            {
                "event: message_start",
                "data: {\"type\":\"message_start\",\"message\":{\"usage\":{\"input_tokens\":120}}}",
                "event: content_block_start",
                "data: {\"type\":\"content_block_start\",\"index\":0,\"content_block\":{\"type\":\"thinking\",\"thinking\":\"\",\"signature\":\"\"}}",
                "event: content_block_delta",
                "data: {\"type\":\"content_block_delta\",\"index\":0,\"delta\":{\"type\":\"thinking_delta\",\"thinking\":\"Analyzing repository...\"}}",
                "event: content_block_delta",
                "data: {\"type\":\"content_block_delta\",\"index\":0,\"delta\":{\"type\":\"signature_delta\",\"signature\":\"sig-demo-01\"}}",
                "event: content_block_start",
                "data: {\"type\":\"content_block_start\",\"index\":1,\"content_block\":{\"type\":\"text\",\"text\":\"\"}}",
                "event: content_block_delta",
                "data: {\"type\":\"content_block_delta\",\"index\":1,\"delta\":{\"type\":\"text_delta\",\"text\":\"Let me inspect Program.cs.\"}}",
                "event: content_block_start",
                "data: {\"type\":\"content_block_start\",\"index\":2,\"content_block\":{\"type\":\"tool_use\",\"id\":\"toolu_01\",\"name\":\"read_file\"}}",
                "event: content_block_delta",
                "data: {\"type\":\"content_block_delta\",\"index\":2,\"delta\":{\"type\":\"input_json_delta\",\"partial_json\":\"{\\\"path\\\":\\\"Program.cs\\\"}\"}}",
                "event: message_stop",
                "data: {\"type\":\"message_stop\"}"
            }) + "\n\n";

            string turn2Sse = string.Join("\n", new[]
            {
                "event: message_start",
                "data: {\"type\":\"message_start\",\"message\":{\"usage\":{\"input_tokens\":180}}}",
                "event: content_block_start",
                "data: {\"type\":\"content_block_start\",\"index\":0,\"content_block\":{\"type\":\"text\",\"text\":\"\"}}",
                "event: content_block_delta",
                "data: {\"type\":\"content_block_delta\",\"index\":0,\"delta\":{\"type\":\"text_delta\",\"text\":\"Inspection complete.\"}}",
                "event: message_stop",
                "data: {\"type\":\"message_stop\"}"
            }) + "\n\n";

            using var httpClient = new HttpClient(new ScriptedHttpHandler(_ =>
            {
                int current = Interlocked.Increment(ref callIndex);
                return current == 1 ? turn1Sse : turn2Sse;
            }, capturedPayloads));

            var claude = new ClaudeService(new AnthropicClient(httpClient, baseUrl: "https://api.anthropic.com"), EmptyToolRegistry.Instance);

            var turn1Events = new List<LLMStreamEvent>();
            using (EffortScope.Begin("xhigh"))
            {
                await foreach (var evt in claude.StreamQueryAsync("Inspect entry point", "claude-opus-5-5-high"))
                {
                    turn1Events.Add(evt);
                }
            }

            // Verify Turn 1 request budget & invariant max_tokens > budget_tokens
            using (var req1Doc = JsonDocument.Parse(capturedPayloads[0]))
            {
                int maxTokens = req1Doc.RootElement.GetProperty("max_tokens").GetInt32();
                var thinking = req1Doc.RootElement.GetProperty("thinking");
                int budgetTokens = thinking.GetProperty("budget_tokens").GetInt32();
                Assert.Equal("enabled", thinking.GetProperty("type").GetString());
                Assert.Equal(24000, budgetTokens);
                Assert.Equal(32192, maxTokens);
                Assert.True(maxTokens > budgetTokens);
            }

            Assert.Contains(turn1Events, e => e.Type == LLMStreamEventType.ThinkingDelta && e.Delta == "Analyzing repository...");
            var completedEvt = Assert.Single(turn1Events.Where(e => e.Type == LLMStreamEventType.Completed));
            Assert.Single(completedEvt.FinalResponse!.ToolCalls);
            var toolCall = completedEvt.FinalResponse.ToolCalls[0];
            Assert.Equal("read_file", toolCall.Name);
            var inputElem = Assert.IsType<JsonElement>(toolCall.Input);
            Assert.Equal("Program.cs", inputElem.GetProperty("path").GetString());

            // Append tool_result and execute Turn 2 with empty prompt
            claude.AddMessage(new
            {
                role = "user",
                content = new object[]
                {
                    new { type = "tool_result", tool_use_id = "toolu_01", content = "// Program.cs content", is_error = false }
                }
            });

            await foreach (var _ in claude.StreamQueryAsync("", "claude-opus-5-5-high")) { }

            // Verify Turn 2 request preserved { type: "thinking", signature: "sig-demo-01" } FIRST in assistant content
            using (var req2Doc = JsonDocument.Parse(capturedPayloads[1]))
            {
                var messages = req2Doc.RootElement.GetProperty("messages");
                Assert.Equal(3, messages.GetArrayLength()); // user -> assistant -> user(tool_result)
                var assistantBlocks = messages[1].GetProperty("content");
                Assert.Equal("thinking", assistantBlocks[0].GetProperty("type").GetString());
                Assert.Equal("Analyzing repository...", assistantBlocks[0].GetProperty("thinking").GetString());
                Assert.Equal("sig-demo-01", assistantBlocks[0].GetProperty("signature").GetString());
                Assert.Equal("text", assistantBlocks[1].GetProperty("type").GetString());
                Assert.Equal("tool_use", assistantBlocks[2].GetProperty("type").GetString());
            }

            // Legacy claude-3-5-sonnet omits thinking field even when EffortScope("xhigh") and AppState.ActiveEffort = "high" are active
            var legacyPayloads = new List<string>();
            using var legacyHttp = new HttpClient(new ScriptedHttpHandler(_ => turn2Sse, legacyPayloads));
            var legacyClaude = new ClaudeService(new AnthropicClient(legacyHttp, baseUrl: "https://api.anthropic.com"), EmptyToolRegistry.Instance);
            AppState.ActiveEffort = "high";
            using (EffortScope.Begin("xhigh"))
            {
                await foreach (var _ in legacyClaude.StreamQueryAsync("Hello legacy", "claude-3-5-sonnet-20241022")) { }
            }
            AppState.ActiveEffort = null;

            using var legacyDoc = JsonDocument.Parse(legacyPayloads[0]);
            Assert.False(legacyDoc.RootElement.TryGetProperty("thinking", out _));
            Assert.Equal(8192, legacyDoc.RootElement.GetProperty("max_tokens").GetInt32());
        }

        // =====================================================================
        // AC-2: GeminiCliProvider Hybrid --conversation Delta Session & Stateless API Mode
        // =====================================================================

        [Fact]
        public async Task GeminiCliProvider_HybridConversationDelta_CapturesResumesResetsAndKeepsApiStateless()
        {
            var dummyTools = new SingleToolRegistry(new EchoCountTool());
            var cliProvider = new ScriptedSubprocessGeminiCliProvider(dummyTools);

            using (EffortScope.Begin("xhigh"))
            {
                var psiCold = cliProvider.BuildProcessStartInfo("agy", _tempRoot, "gemini-pro-orchestrator", isApiMode: false, resumeConversationId: null);
                Assert.Contains("--effort", psiCold.ArgumentList);
                Assert.Contains("xhigh", psiCold.ArgumentList);
                Assert.DoesNotContain("--conversation", psiCold.ArgumentList);

                var psiResume = cliProvider.BuildProcessStartInfo("agy", _tempRoot, "gemini-pro-orchestrator", isApiMode: false, resumeConversationId: "conv-xyz-99");
                Assert.Contains("--conversation", psiResume.ArgumentList);
                Assert.Contains("conv-xyz-99", psiResume.ArgumentList);

                var psiApi = cliProvider.BuildProcessStartInfo("agy", _tempRoot, "gemini-pro-orchestrator", isApiMode: true, resumeConversationId: "conv-xyz-99");
                Assert.DoesNotContain("--conversation", psiApi.ArgumentList);
            }

            // End-to-end Turn 1 -> Turn 2 delta -> Turn 3 failed --conversation auto-fallback
            cliProvider.EnqueueRun(exitCode: 0, stdoutLines: new[]
            {
                "{\"event\":\"init\",\"init\":{\"conversation_id\":\"conv-live-001\"}}",
                "{\"event\":\"step_update\",\"step_update\":{\"text_delta\":\"Turn 1 response\"}}"
            });

            await foreach (var _ in cliProvider.StreamQueryAsync("Bootstrap question", "gemini-4-carbon-high")) { }
            Assert.Equal("conv-live-001", cliProvider.CurrentAgyConversationId);
            Assert.Single(cliProvider.CapturedArgs);
            Assert.DoesNotContain("--conversation", cliProvider.CapturedArgs[0]);
            Assert.Contains("[AVAILABLE TOOLS]", cliProvider.CapturedPrompts[0]);

            // Turn 2: resumes with --conversation conv-live-001 and compact delta prompt (no [AVAILABLE TOOLS])
            cliProvider.EnqueueRun(exitCode: 0, stdoutLines: new[]
            {
                "{\"event\":\"step_update\",\"step_update\":{\"text_delta\":\"Turn 2 delta response\"}}"
            });

            await foreach (var _ in cliProvider.StreamQueryAsync("Follow-up question", "gemini-4-carbon-high")) { }
            Assert.Equal(2, cliProvider.CapturedArgs.Count);
            Assert.Contains("--conversation", cliProvider.CapturedArgs[1]);
            Assert.Contains("conv-live-001", cliProvider.CapturedArgs[1]);
            Assert.DoesNotContain("[AVAILABLE TOOLS]", cliProvider.CapturedPrompts[1]);
            Assert.Contains("Follow-up question", cliProvider.CapturedPrompts[1]);

            // Turn 3: simulate deleted conversation fail-fast (exitCode 1) -> transparent retry in cold bootstrap mode
            cliProvider.EnqueueRun(exitCode: 1, stdoutLines: Array.Empty<string>(), stderrText: "Error: unknown conversation conv-live-001");
            cliProvider.EnqueueRun(exitCode: 0, stdoutLines: new[]
            {
                "{\"conversation_id\":\"conv-live-002\"}",
                "{\"event\":\"step_update\",\"step_update\":{\"text_delta\":\"Recovered via bootstrap\"}}"
            });

            var turn3Events = new List<LLMStreamEvent>();
            await foreach (var evt in cliProvider.StreamQueryAsync("Turn 3 after prune", "gemini-4-carbon-high"))
            {
                turn3Events.Add(evt);
            }

            Assert.Equal("conv-live-002", cliProvider.CurrentAgyConversationId);
            Assert.Equal(4, cliProvider.CapturedArgs.Count);
            Assert.Contains("--conversation", cliProvider.CapturedArgs[2]); // Failed attempt 1
            Assert.DoesNotContain("--conversation", cliProvider.CapturedArgs[3]); // Bootstrap retry attempt 2
            Assert.Contains("[AVAILABLE TOOLS]", cliProvider.CapturedPrompts[3]);
            Assert.Contains(turn3Events, e => e.Type == LLMStreamEventType.Completed && e.FinalResponse!.Text.Contains("Recovered via bootstrap"));

            // Turn 4: if init + partial text were ALREADY emitted before non-zero exit, clear session ID without re-assigning or mid-stream duplicate retry
            cliProvider.EnqueueRun(exitCode: 1, stdoutLines: new[]
            {
                "{\"event\":\"init\",\"init\":{\"conversation_id\":\"conv-live-002\"}}",
                "{\"event\":\"step_update\",\"step_update\":{\"text_delta\":\"Partial chunk before crash\"}}"
            }, stderrText: "mid-stream disconnect");
            cliProvider.EnqueueRun(exitCode: 0, stdoutLines: new[]
            {
                "{\"event\":\"step_update\",\"step_update\":{\"text_delta\":\"MUST_NOT_RUN_ON_TURN_4\"}}"
            });

            var turn4Deltas = new List<string>();
            await foreach (var evt in cliProvider.StreamQueryAsync("Turn 4 partial fail", "gemini-4-carbon-high"))
            {
                if (evt.Type == LLMStreamEventType.TextDelta) turn4Deltas.Add(evt.Delta);
            }
            Assert.Null(cliProvider.CurrentAgyConversationId);
            Assert.Equal(5, cliProvider.CapturedArgs.Count); // Did NOT consume the 2nd queued run on Turn 4!
            Assert.Single(turn4Deltas);

            // SetHistory immediately clears bound conversation ID
            cliProvider.SetHistory(Array.Empty<object>());
            Assert.Null(cliProvider.CurrentAgyConversationId);

            // Stateless API mode (EmptyToolRegistry) never stores conversation_id or passes --conversation
            var apiProvider = new ScriptedSubprocessGeminiCliProvider(EmptyToolRegistry.Instance);
            apiProvider.EnqueueRun(exitCode: 0, stdoutLines: new[]
            {
                "{\"conversation_id\":\"conv-should-ignore\"}",
                "{\"event\":\"step_update\",\"step_update\":{\"text_delta\":\"API stateless reply\"}}"
            });
            await foreach (var _ in apiProvider.StreamQueryAsync("Raw API prompt", "gemini-4-carbon-high")) { }
            Assert.Null(apiProvider.CurrentAgyConversationId);
            Assert.Equal("Raw API prompt", apiProvider.CapturedPrompts[0]);
        }

        // =====================================================================
        // AC-3: Zero-Duplication Command Handler Facade Parity & Registry
        // =====================================================================

        [Fact]
        public async Task CommandHandlers_FacadeDelegatesCleanlyToRuntimeSSOT_AndRegistersNewSlashCommands()
        {
            Assert.NotNull(CommandRegistry.FindCommand("/effort"));
            Assert.NotNull(CommandRegistry.FindCommand("/agent-legion"));
            Assert.NotNull(CommandRegistry.FindCommand("/legion"));

            using var sp = new ServiceCollection().BuildServiceProvider();

            string cmdPwd = await Claude4Net.Commands.Handlers.FileCommands.HandlePwd("", sp);
            string rtPwd = await Claude4Net.Runtime.Handlers.FileCommands.HandlePwd("", sp);
            Assert.Equal(rtPwd, cmdPwd);

            string cmdWho = await Claude4Net.Commands.Handlers.SystemCommands.HandleWhoAmI("", sp);
            string rtWho = await Claude4Net.Runtime.Handlers.SystemCommands.HandleWhoAmI("", sp);
            Assert.Equal(rtWho, cmdWho);

            string cmdGoal = await Claude4Net.Commands.Handlers.AgentGoalCommands.HandleGoal("show", sp);
            string rtGoal = await Claude4Net.Runtime.Handlers.AgentGoalCommands.HandleGoal("show", sp);
            Assert.Equal(rtGoal, cmdGoal);

            string cmdSpec = await Claude4Net.Commands.Handlers.SpecVerifyCommands.HandleSpec("", sp);
            string rtSpec = await Claude4Net.Runtime.Handlers.SpecVerifyCommands.HandleSpec("", sp);
            Assert.Equal(rtSpec, cmdSpec);

            string cmdEffort = await Claude4Net.Commands.Handlers.ProviderCommands.HandleEffort("high", sp);
            string rtEffort = await Claude4Net.Runtime.Handlers.ProviderCommands.HandleEffort("high", sp);
            Assert.Equal(rtEffort, cmdEffort);
        }

        // =====================================================================
        // AC-4: Terukirdo v6.0 9-Role Multi-Turn Actor Loop, Handle Reuse, Slash-Lock & Tactical Radio
        // =====================================================================

        [Fact]
        public async Task SubagentPresetsV60_EnforceNineRolesWriteConfinementInheritAndSlashLock()
        {
            // Legacy 0-arg GetAllPresets preserves 6-role Ralph Loop contract
            Assert.Equal(6, SubagentRolePresets.GetAllPresets().Count);

            // Full v6.0 9-role catalog
            var v60Presets = SubagentRolePresets.GetAllV60Presets();
            Assert.Equal(9, v60Presets.Count);

            var writeRoles = v60Presets.Where(p => !p.IsReadOnly).Select(p => p.Role).OrderBy(r => r).ToArray();
            Assert.Equal(new[] { SubagentRolePresets.AgyWorker, SubagentRolePresets.LegionWorker }, writeRoles);
            Assert.Equal(7, v60Presets.Count(p => p.IsReadOnly));

            var slashOnlyRoles = v60Presets.Where(p => p.SlashOnly).Select(p => p.Role).ToArray();
            Assert.Equal(new[] { SubagentRolePresets.LegionCommander }, slashOnlyRoles);

            Assert.False(SubagentRolePresets.IsToolAllowedForRole(SubagentRolePresets.LegionCommander, "write_file"));
            Assert.False(SubagentRolePresets.IsToolAllowedForRole(SubagentRolePresets.RalphOrchestrator, "edit_file"));
            Assert.True(SubagentRolePresets.IsToolAllowedForRole(SubagentRolePresets.LegionWorker, "multi_edit"));

            // Conversational / unauthorized Legion-Commander spawn is deterministically blocked
            var ex = Assert.Throws<InvalidOperationException>(() =>
                SubagentActorEngine.Instance.Spawn(new SubagentActorDescriptor
                {
                    Name = "UnauthorizedCommander",
                    Role = SubagentRolePresets.LegionCommander
                }));
            Assert.Contains("/agent-legion", ex.Message, StringComparison.Ordinal);

            // Authorized /agent-legion slash command succeeds and dynamically resolves inherit -> AppState
            AppState.ActiveProvider = "antigravity-cli";
            AppState.ActiveModel = "gemini-4-neon-xhigh";

            using var sp = new ServiceCollection().BuildServiceProvider();
            string legionOut = await CommandRegistry.ExecuteCommandAsync("/agent-legion", "Execute Parallel Wave A", sp);
            Assert.Contains("Agent Legion Commander Activated", legionOut);
            Assert.Contains("#1", legionOut);
            Assert.Contains("gemini-4-neon-xhigh", legionOut);

            var commanderDesc = Assert.Single(SubagentActorEngine.Instance.ListActors());
            Assert.Equal(SubagentRolePresets.LegionCommander, commanderDesc.Role);
            Assert.Equal("antigravity-cli", commanderDesc.Provider);
            Assert.Equal("gemini-4-neon-xhigh", commanderDesc.Model);
            Assert.True(commanderDesc.IsReadOnly);
            Assert.True(commanderDesc.SlashOnly);
        }

        [Fact]
        public async Task SubagentTool_And_WorkerAgentTask_ExecuteIsolatedMultiTurnToolLoopsAndReuseSessionHandles()
        {
            var echoTool = new EchoCountTool();
            var services = new ServiceCollection();
            services.AddHttpClient();

            var parentSingletonProvider = new GeminiProvider(new HttpClient(), EmptyToolRegistry.Instance);
            services.AddSingleton(parentSingletonProvider);

            var scriptedFactory = new ScriptedActorProviderFactory();
            var registry = ProviderRegistry.CreateWithDefaults(_tempRoot);
            registry.Register(new ProviderDescriptor
            {
                Id = "scripted-v31",
                Label = "Scripted v3.1 Test Provider",
                TransportKind = "scripted-v31",
                DefaultModels = new ProviderDefaultModels { Small = "v31-small", Large = "v31-large" },
                Capabilities = new ProviderCapabilities { ToolCalling = true, Streaming = true }
            });
            registry.RegisterFactory(scriptedFactory);
            services.AddSingleton(registry);

            using var baseSp = services.BuildServiceProvider();
            var orchestrator = ToolOrchestrator.CreateForTest(new ITool[] { echoTool }, null, baseSp);
            services.AddSingleton(orchestrator);
            services.AddSingleton<IToolRegistry>(orchestrator);

            using var sp = services.BuildServiceProvider();
            var subagentTool = new SubagentTool(sp);

            // Spawn AGY-Worker bound to scripted-v31
            var spawnRes = await subagentTool.ExecuteAsync(JsonSerializer.Serialize(new
            {
                action = "spawn",
                name = "MultiTurnWorker",
                role = "AGY-Worker",
                provider = "scripted-v31",
                model = "v31-large"
            }), new { });

            using var spawnDoc = JsonDocument.Parse(JsonSerializer.Serialize(spawnRes));
            string actorId = spawnDoc.RootElement.GetProperty("actorId").GetString()!;

            // Dispatch 1: 3 sequential tool calls across 4 turns -> synthesized output
            var dispatch1Res = await subagentTool.ExecuteAsync(JsonSerializer.Serialize(new
            {
                action = "dispatch",
                actor_id = actorId,
                prompt = "Run 3 sequential read_file inspections"
            }), new { });

            using var disp1Doc = JsonDocument.Parse(JsonSerializer.Serialize(dispatch1Res));
            Assert.Equal("success", disp1Doc.RootElement.GetProperty("status").GetString());
            var res1 = disp1Doc.RootElement.GetProperty("result");
            Assert.Equal(4, res1.GetProperty("ExecutedTurns").GetInt32());
            Assert.Equal(3, res1.GetProperty("ToolCallCount").GetInt32());
            Assert.Contains("Synthesized after 3 tool results", res1.GetProperty("Output").GetString());
            Assert.Equal(3, echoTool.ExecutionCount);

            // Parent singleton GeminiProvider history MUST remain completely empty (zero contamination)
            Assert.Empty(parentSingletonProvider.GetHistory());
            Assert.Single(scriptedFactory.CreatedInstances);

            var boundProvider = scriptedFactory.CreatedInstances[0];
            int historyAfterDispatch1 = boundProvider.GetHistory().Count;
            Assert.True(historyAfterDispatch1 >= 7); // Turn1 user + 3*(assistant + tool_result) + Turn4 assistant

            // Verify canonical tool_result envelope was recorded without duplicate user prompt on Turn 1
            string firstMsgJson = JsonSerializer.Serialize(boundProvider.GetHistory()[0]);
            Assert.Contains("[ROLE SYSTEM DIRECTIVE]", firstMsgJson);
            string secondMsgJson = JsonSerializer.Serialize(boundProvider.GetHistory()[1]);
            Assert.DoesNotContain("Run 3 sequential read_file inspections", secondMsgJson); // Not duplicated!

            // Dispatch 2 (Rework on SAME actorId): reuses existing SessionProvider without creating a 2nd provider
            var dispatch2Res = await subagentTool.ExecuteAsync(JsonSerializer.Serialize(new
            {
                action = "dispatch",
                actor_id = actorId,
                prompt = "Rework follow-up check"
            }), new { });

            using var disp2Doc = JsonDocument.Parse(JsonSerializer.Serialize(dispatch2Res));
            Assert.Equal("success", disp2Doc.RootElement.GetProperty("status").GetString());
            Assert.Single(scriptedFactory.CreatedInstances); // Reused!
            Assert.True(boundProvider.GetHistory().Count > historyAfterDispatch1);

            // Verify WorkerAgentTask also executes multi-turn tool loops cleanly
            var workerProvider = new ScriptedMultiTurnProvider(toolTurnsBeforeCompletion: 2, toolName: "read_file");
            var workerTask = new WorkerAgentTask(
                new SubagentActorDescriptor { Id = "wt-v31", Name = "BgWorker", Role = SubagentRolePresets.LegionWorker, MaxTurns = 10 },
                provider: workerProvider,
                orchestrator: orchestrator);

            var workerResult = await workerTask.StartAsync("Execute 2-tool background sequence");
            Assert.True(workerResult.IsSuccess);
            Assert.Equal(3, workerResult.ExecutedTurns);
            Assert.Equal(2, workerResult.ToolCallCount);
        }

        [Fact]
        public async Task SharedContextBlackboard_And_SubagentTool_TacticalRadio_AssignMonotonicSeqUnderConcurrency()
        {
            SharedContextBlackboard.Instance.ResetRadio();

            const int workerCount = 16;
            const int messagesPerWorker = 5;
            var tasks = Enumerable.Range(0, workerCount).Select(w => Task.Run(() =>
            {
                for (int i = 0; i < messagesPerWorker; i++)
                {
                    SharedContextBlackboard.Instance.PostRadio($"LegionWorker-{w}", $"Contract update {i}", w % 2 == 0 ? "contracts" : "general");
                }
            })).ToArray();

            await Task.WhenAll(tasks);

            var allMsgs = SharedContextBlackboard.Instance.ReadRadioSince(0);
            Assert.Equal(workerCount * messagesPerWorker, allMsgs.Count);
            Assert.Equal(Enumerable.Range(1, workerCount * messagesPerWorker).Select(x => (long)x), allMsgs.Select(m => m.Seq));

            var deltaMsgs = SharedContextBlackboard.Instance.ReadRadioSince(75);
            Assert.Equal(5, deltaMsgs.Count);
            Assert.Equal(76, deltaMsgs[0].Seq);
            Assert.Equal(80, deltaMsgs[^1].Seq);

            var contractMsgs = SharedContextBlackboard.Instance.ReadRadioSince(0, channel: "contracts");
            Assert.Equal(40, contractMsgs.Count);

            var subagentTool = new SubagentTool();
            var postObj = await subagentTool.ExecuteAsync(JsonSerializer.Serialize(new
            {
                action = "radio_post",
                name = "Ralph-1",
                channel = "sync",
                message = "Schema locked at v3.1"
            }), new { });
            using var postDoc = JsonDocument.Parse(JsonSerializer.Serialize(postObj));
            Assert.Equal(81, postDoc.RootElement.GetProperty("seq").GetInt64());

            var readObj = await subagentTool.ExecuteAsync(JsonSerializer.Serialize(new
            {
                action = "radio_read",
                channel = "sync",
                since_seq = 80
            }), new { });
            using var readDoc = JsonDocument.Parse(JsonSerializer.Serialize(readObj));
            Assert.Equal(1, readDoc.RootElement.GetProperty("count").GetInt32());
        }

        [Fact]
        public void RoleScopedToolRegistry_WithRealCliServiceRegistration_MapsPascalCaseToolsAndBlocksLspFalsePositive()
        {
            AppState.SystemBaseDir = Path.Combine(_tempRoot, "di_sys");
            ProviderRegistry.UserProvidersDirResolver = () => Path.Combine(_tempRoot, "di_user_providers");

            var services = new ServiceCollection();
            CliServiceRegistration.ConfigureServices(services);
            using var sp = services.BuildServiceProvider();

            var orchestrator = sp.GetRequiredService<ToolOrchestrator>();

            foreach (string writeRole in new[] { SubagentRolePresets.AgyWorker, SubagentRolePresets.LegionWorker })
            {
                var workerRegistry = new RoleScopedToolRegistry(orchestrator, writeRole);
                var workerToolNames = workerRegistry.GetTools().Select(t => t.Name).ToHashSet(StringComparer.Ordinal);

                Assert.Contains("FileReadTool", workerToolNames);
                Assert.Contains("FileWriteTool", workerToolNames);
                Assert.Contains("FileEditTool", workerToolNames);
                Assert.Contains("MultiEditTool", workerToolNames);
                Assert.Contains("ApplyPatchTool", workerToolNames);
                Assert.Contains("WebFetchTool", workerToolNames);
                Assert.Contains("WebSearchTool", workerToolNames);
                Assert.Contains("LsTool", workerToolNames);
                Assert.Contains("BashTool", workerToolNames);
                Assert.Contains("GrepTool", workerToolNames);
                Assert.Contains("GlobTool", workerToolNames);
                Assert.Contains("TodoTool", workerToolNames);
                Assert.Contains("BackgroundTaskTool", workerToolNames);
                Assert.Contains("codegraph", workerToolNames);

                // Must exclude LspTool (no "ls" substring collision) and SubagentTool (recursion guard)
                Assert.DoesNotContain("LspTool", workerToolNames);
                Assert.DoesNotContain("subagents", workerToolNames);
                Assert.Null(workerRegistry.GetTool("LspTool"));
                Assert.Null(workerRegistry.GetTool("subagents"));
                Assert.NotNull(workerRegistry.GetTool("FileWriteTool"));
            }

            var reviewerRegistry = new RoleScopedToolRegistry(orchestrator, SubagentRolePresets.FirstReviewer);
            var reviewerToolNames = reviewerRegistry.GetTools().Select(t => t.Name).ToHashSet(StringComparer.Ordinal);

            Assert.Contains("FileReadTool", reviewerToolNames);
            Assert.Contains("LsTool", reviewerToolNames);
            Assert.Contains("GrepTool", reviewerToolNames);
            Assert.Contains("GlobTool", reviewerToolNames);
            Assert.Contains("WebFetchTool", reviewerToolNames);
            Assert.Contains("WebSearchTool", reviewerToolNames);
            Assert.Contains("codegraph", reviewerToolNames);

            Assert.DoesNotContain("FileWriteTool", reviewerToolNames);
            Assert.DoesNotContain("FileEditTool", reviewerToolNames);
            Assert.DoesNotContain("MultiEditTool", reviewerToolNames);
            Assert.DoesNotContain("ApplyPatchTool", reviewerToolNames);
            Assert.DoesNotContain("BashTool", reviewerToolNames);
            Assert.DoesNotContain("LspTool", reviewerToolNames);
            Assert.DoesNotContain("subagents", reviewerToolNames);
        }

        [Fact]
        public async Task SubagentTool_Quota429Fallback_ResolvesAlibabaDefaultModelPreservesPriorContextAndKeepsPrimarySessionIntact()
        {
            AppState.ActiveProvider = "gemini";
            AppState.ActiveModel = "gemini-4-carbon-high";

            var geminiQuotaProvider = new QuotaSimulatingProvider("gemini", failFromCall: 2);
            var alibabaFallbackProvider = new QuotaSimulatingProvider("alibaba", failFromCall: int.MaxValue);

            var customFactory = new DualMockProviderFactory(geminiQuotaProvider, alibabaFallbackProvider);
            var registry = ProviderRegistry.CreateWithDefaults(_tempRoot);
            registry.RegisterFactory(customFactory);

            var services = new ServiceCollection();
            services.AddSingleton(registry);
            using var sp = services.BuildServiceProvider();

            var subagentTool = new SubagentTool(sp);

            var spawnRes = await subagentTool.ExecuteAsync(JsonSerializer.Serialize(new
            {
                action = "spawn",
                name = "QuotaResilientWorker",
                role = "AGY-Worker",
                provider = "gemini",
                model = "gemini-4-carbon-high"
            }), new { });
            using var spawnDoc = JsonDocument.Parse(JsonSerializer.Serialize(spawnRes));
            string actorId = spawnDoc.RootElement.GetProperty("actorId").GetString()!;
            var actor = SubagentActorEngine.Instance.GetActor(actorId)!;

            // Dispatch 1: succeeds on primary gemini provider and records Turn 1 context
            var disp1 = await subagentTool.ExecuteAsync(JsonSerializer.Serialize(new
            {
                action = "dispatch",
                actor_id = actorId,
                prompt = "Establish Turn 1 baseline architecture"
            }), new { });
            using var disp1Doc = JsonDocument.Parse(JsonSerializer.Serialize(disp1));
            Assert.Equal("success", disp1Doc.RootElement.GetProperty("status").GetString());
            Assert.Same(geminiQuotaProvider, actor.SessionProvider);
            Assert.Equal("gemini", actor.SessionProviderId);

            // Dispatch 2: primary gemini throws 429 -> ephemeral fallback to alibaba with qwen3.8-max
            var disp2 = await subagentTool.ExecuteAsync(JsonSerializer.Serialize(new
            {
                action = "dispatch",
                actor_id = actorId,
                prompt = "Continue implementation under 429 pressure"
            }), new { });
            using var disp2Doc = JsonDocument.Parse(JsonSerializer.Serialize(disp2));
            Assert.Equal("success", disp2Doc.RootElement.GetProperty("status").GetString());

            // Verify fallback used alibaba's own Large default model ("qwen3.8-max"), NOT "gemini-4-carbon-high"!
            string expectedAlibabaModel = registry.GetDefaultModel("alibaba", preferLarge: true)!;
            Assert.Equal(expectedAlibabaModel, alibabaFallbackProvider.LastObservedModel);
            Assert.NotEqual("gemini-4-carbon-high", alibabaFallbackProvider.LastObservedModel);

            // Verify accumulated Turn 1 context was forwarded to ephemeral fallback provider
            Assert.Contains("[PRIOR ACTOR CONTEXT]", alibabaFallbackProvider.LastObservedPrompt);
            Assert.Contains("Establish Turn 1 baseline architecture", alibabaFallbackProvider.LastObservedPrompt);

            // Verify actor's primary SessionProvider & SessionProviderId were NOT overwritten by ephemeral fallback!
            Assert.Same(geminiQuotaProvider, actor.SessionProvider);
            Assert.Equal("gemini", actor.SessionProviderId);
        }

        // =====================================================================
        // AC-5: :7836 OpenAI reasoning_effort Validation & AsyncLocal Concurrency Isolation
        // =====================================================================

        [Fact]
        public async Task ApiServer_ReasoningEffort_RejectsInvalidValuesAndIsolatesConcurrentAsyncLocalScopes()
        {
            const string bearerVal = "stub-val";
            AppState.ActiveProvider = "effort-probe";
            AppState.ActiveModel = "effort-probe-model";
            AppState.ActiveEffort = "medium"; // Global sentinel that HTTP handlers MUST NOT mutate

            var probeFactory = new EffortProbeProviderFactory();
            var registry = new ProviderRegistry();
            registry.Register(Wave2TestSupport.Descriptor("effort-probe", "effort-probe", "effort-probe-model"));
            registry.RegisterFactory(probeFactory);

            var services = new ServiceCollection();
            services.AddSingleton(registry);
            services.AddSingleton<Claude4NetApiServer>();

            await using var sp = services.BuildServiceProvider();
            var server = sp.GetRequiredService<Claude4NetApiServer>();
            int port = Wave2TestSupport.GetAvailablePort();

            using var client = new HttpClient();
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", bearerVal);

            await server.StartAsync(new Claude4NetApiServerOptions
            {
                Port = port,
                ApiKey = bearerVal,
                MaxConcurrentRequests = 16
            });

            try
            {
                // 1. Invalid reasoning_effort ("ultra" and "") fails fast with HTTP 400 param: "reasoning_effort"
                foreach (string badEffort in new[] { "ultra", "" })
                {
                    string badPayload = JsonSerializer.Serialize(new
                    {
                        model = "effort-probe-model",
                        reasoning_effort = badEffort,
                        messages = new[] { new { role = "user", content = "ping" } }
                    });

                    using var badResp = await client.PostAsync(
                        $"http://127.0.0.1:{port}/v1/chat/completions",
                        new StringContent(badPayload, Encoding.UTF8, "application/json"));

                    Assert.Equal(HttpStatusCode.BadRequest, badResp.StatusCode);
                    using var errDoc = JsonDocument.Parse(await badResp.Content.ReadAsStringAsync());
                    Assert.Equal("invalid_request_error", errDoc.RootElement.GetProperty("error").GetProperty("type").GetString());
                    Assert.Equal("reasoning_effort", errDoc.RootElement.GetProperty("error").GetProperty("param").GetString());
                }
                Assert.Equal(0, probeFactory.RequestCount);

                // 2. 10 concurrent requests (streaming + non-streaming) with distinct reasoning_effort values
                string[] levels = { "low", "medium", "high", "xhigh", "max" };
                var concurrentTasks = Enumerable.Range(0, 10).Select(async idx =>
                {
                    string expectedEffort = levels[idx % levels.Length];
                    bool stream = idx % 2 == 1;
                    string payload = JsonSerializer.Serialize(new
                    {
                        model = "effort-probe-model",
                        reasoning_effort = expectedEffort,
                        stream = stream,
                        messages = new[] { new { role = "user", content = $"req-{idx}" } }
                    });

                    using var resp = await client.PostAsync(
                        $"http://127.0.0.1:{port}/v1/chat/completions",
                        new StringContent(payload, Encoding.UTF8, "application/json"));

                    Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
                    string body = await resp.Content.ReadAsStringAsync();
                    Assert.Contains($"OBSERVED_EFFORT={expectedEffort}", body);
                }).ToArray();

                await Task.WhenAll(concurrentTasks);

                // Global AppState.ActiveEffort sentinel remained untouched throughout concurrent load
                Assert.Equal("medium", AppState.ActiveEffort);
                Assert.Null(EffortScope.Current);
            }
            finally
            {
                await server.StopAsync();
            }
        }

        // =====================================================================
        // Test Doubles & Helpers
        // =====================================================================

        private sealed class SingleToolRegistry : IToolRegistry
        {
            private readonly ITool _tool;
            public SingleToolRegistry(ITool tool) => _tool = tool;
            public IReadOnlyList<ITool> GetTools() => new[] { _tool };
            public ITool? GetTool(string name) => string.Equals(name, _tool.Name, StringComparison.OrdinalIgnoreCase) ? _tool : null;
        }

        private sealed class EchoCountTool : ITool
        {
            private int _count;
            public int ExecutionCount => Volatile.Read(ref _count);
            public string Name => "read_file";
            public string Description => "Test read_file counter tool";
            public object? InputSchema => new { type = "object" };

            public Task<object> ExecuteAsync(string arguments, object context, CancellationToken ct = default)
            {
                int n = Interlocked.Increment(ref _count);
                return Task.FromResult<object>($"file_chunk_{n}:{arguments}");
            }
        }

        private sealed class ScriptedHttpHandler : HttpMessageHandler
        {
            private readonly Func<string, string> _responder;
            private readonly List<string> _capturedBodies;

            public ScriptedHttpHandler(Func<string, string> responder, List<string> capturedBodies)
            {
                _responder = responder;
                _capturedBodies = capturedBodies;
            }

            protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                string body = request.Content != null
                    ? await request.Content.ReadAsStringAsync(cancellationToken)
                    : string.Empty;
                lock (_capturedBodies)
                {
                    _capturedBodies.Add(body);
                }

                string sse = _responder(body);
                return new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent(sse, Encoding.UTF8, "text/event-stream")
                };
            }
        }

        private sealed class ScriptedSubprocessGeminiCliProvider : GeminiCliProvider
        {
            private readonly Queue<(int ExitCode, string[] StdoutLines, string? StderrText)> _runs = new();
            public List<IReadOnlyList<string>> CapturedArgs { get; } = new();
            public List<string> CapturedPrompts { get; } = new();

            public ScriptedSubprocessGeminiCliProvider(IToolRegistry toolRegistry) : base(toolRegistry) { }

            public void EnqueueRun(int exitCode, string[] stdoutLines, string? stderrText = null)
                => _runs.Enqueue((exitCode, stdoutLines, stderrText));

            public override string BuildTurnPrompt(string prompt, string wsPath, IReadOnlyList<ITool>? tools, bool isApiMode, string? resumeConversationId = null, int? syncedHistoryCountOverride = null)
            {
                string built = base.BuildTurnPrompt(prompt, wsPath, tools, isApiMode, resumeConversationId, syncedHistoryCountOverride);
                CapturedPrompts.Add(built);
                return built;
            }

            public override ProcessStartInfo BuildProcessStartInfo(string agyPath, string wsPath, string? model, bool isApiMode, string? resumeConversationId = null)
            {
                var basePsi = base.BuildProcessStartInfo(agyPath, wsPath, model, isApiMode, resumeConversationId);
                if (_runs.Count == 0)
                {
                    return basePsi;
                }

                CapturedArgs.Add(basePsi.ArgumentList.ToList());
                var (exitCode, stdoutLines, stderrText) = _runs.Dequeue();

                string scriptFile = Path.Combine(wsPath, $"fake_agy_{Guid.NewGuid():N}.{(OperatingSystem.IsWindows() ? "cmd" : "sh")}");
                var sb = new StringBuilder();
                if (OperatingSystem.IsWindows())
                {
                    sb.AppendLine("@echo off");
                    foreach (string line in stdoutLines)
                    {
                        string outFile = Path.Combine(wsPath, $"out_{Guid.NewGuid():N}.txt");
                        File.WriteAllText(outFile, line + Environment.NewLine, new UTF8Encoding(false));
                        sb.AppendLine($"type \"{outFile}\"");
                    }
                    if (!string.IsNullOrEmpty(stderrText))
                    {
                        sb.AppendLine($"echo {stderrText} 1>&2");
                    }
                    sb.AppendLine($"exit /b {exitCode}");
                }
                else
                {
                    sb.AppendLine("#!/bin/sh");
                    foreach (string line in stdoutLines)
                    {
                        string outFile = Path.Combine(wsPath, $"out_{Guid.NewGuid():N}.txt");
                        File.WriteAllText(outFile, line + "\n", new UTF8Encoding(false));
                        sb.AppendLine($"cat \"{outFile}\"");
                    }
                    if (!string.IsNullOrEmpty(stderrText))
                    {
                        sb.AppendLine($"echo \"{stderrText}\" >&2");
                    }
                    sb.AppendLine($"exit {exitCode}");
                }
                File.WriteAllText(scriptFile, sb.ToString(), new UTF8Encoding(false));

                var psi = new ProcessStartInfo
                {
                    FileName = OperatingSystem.IsWindows() ? "cmd.exe" : "/bin/sh",
                    WorkingDirectory = wsPath,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    RedirectStandardInput = true,
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    StandardInputEncoding = new UTF8Encoding(false),
                    StandardOutputEncoding = Encoding.UTF8
                };
                if (OperatingSystem.IsWindows())
                {
                    psi.ArgumentList.Add("/c");
                    psi.ArgumentList.Add(scriptFile);
                }
                else
                {
                    psi.ArgumentList.Add(scriptFile);
                }
                return psi;
            }
        }

        private sealed class ScriptedActorProviderFactory : IProviderFactory
        {
            public List<ScriptedMultiTurnProvider> CreatedInstances { get; } = new();
            public bool SupportsApiRequests => true;
            public bool CanCreate(ProviderDescriptor descriptor) => descriptor.TransportKind == "scripted-v31";
            public ILLMProvider Create(ProviderDescriptor descriptor, IServiceProvider serviceProvider) => throw new InvalidOperationException("Singleton Create must not be called for isolated subagent.");
            public ILLMProvider CreateRequestProvider(ProviderDescriptor descriptor, IServiceProvider serviceProvider) => CreateIsolatedProvider(descriptor, serviceProvider, EmptyToolRegistry.Instance);

            public ILLMProvider CreateIsolatedProvider(ProviderDescriptor descriptor, IServiceProvider serviceProvider, IToolRegistry toolRegistry)
            {
                var instance = new ScriptedMultiTurnProvider(toolTurnsBeforeCompletion: 3, toolName: "read_file", toolRegistry: toolRegistry);
                CreatedInstances.Add(instance);
                return instance;
            }
        }

        private sealed class ScriptedMultiTurnProvider : ILLMProvider
        {
            private readonly List<object> _history = new();
            private readonly int _toolTurnsBeforeCompletion;
            private readonly string _toolName;
            private readonly IToolRegistry? _toolRegistry;
            private int _turnCounter;

            public ScriptedMultiTurnProvider(int toolTurnsBeforeCompletion, string toolName, IToolRegistry? toolRegistry = null)
            {
                _toolTurnsBeforeCompletion = toolTurnsBeforeCompletion;
                _toolName = toolName;
                _toolRegistry = toolRegistry;
            }

            public string Name => "scripted-v31";
            public ITokenCounter TokenCounter { get; } = new DefaultTokenCounter();
            public int ContextLimit => 200_000;
            public void AddMessage(object message) => _history.Add(message);
            public IReadOnlyList<object> GetHistory() => _history.AsReadOnly();
            public void SetHistory(IEnumerable<object> history) { _history.Clear(); if (history != null) _history.AddRange(history); }

            public async IAsyncEnumerable<LLMStreamEvent> StreamQueryAsync(string prompt, string? model = null, [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken ct = default)
            {
                if (!string.IsNullOrEmpty(prompt))
                {
                    _history.Add(new { role = "user", content = prompt });
                }

                // Verify role-scoped registry stripped recursive subagents tool
                if (_toolRegistry != null)
                {
                    Assert.DoesNotContain(_toolRegistry.GetTools(), t => t.Name.Equals("subagents", StringComparison.OrdinalIgnoreCase));
                }

                await Task.Yield();
                int currentTurn = ++_turnCounter;

                if (currentTurn <= _toolTurnsBeforeCompletion)
                {
                    var tc = new ToolUseRequest
                    {
                        Id = $"call_{currentTurn}",
                        Name = _toolName,
                        Input = new { step = currentTurn }
                    };
                    _history.Add(new { role = "assistant", content = $"Calling {_toolName} #{currentTurn}" });
                    yield return new LLMStreamEvent { Type = LLMStreamEventType.ToolCallStart, ToolCall = tc };
                    yield return new LLMStreamEvent
                    {
                        Type = LLMStreamEventType.Completed,
                        FinalResponse = new LLMResponse { Text = string.Empty, ToolCalls = new List<ToolUseRequest> { tc } }
                    };
                    yield break;
                }

                string text = $"Synthesized after {_toolTurnsBeforeCompletion} tool results (turn {currentTurn})";
                _history.Add(new { role = "assistant", content = text });
                yield return new LLMStreamEvent { Type = LLMStreamEventType.TextDelta, Delta = text };
                yield return new LLMStreamEvent
                {
                    Type = LLMStreamEventType.Completed,
                    FinalResponse = new LLMResponse { Text = text }
                };
            }
        }

        private sealed class EffortProbeProviderFactory : IProviderFactory
        {
            private int _requestCount;
            public int RequestCount => Volatile.Read(ref _requestCount);
            public bool SupportsApiRequests => true;
            public bool CanCreate(ProviderDescriptor descriptor) => descriptor.TransportKind == "effort-probe";
            public ILLMProvider Create(ProviderDescriptor descriptor, IServiceProvider serviceProvider) => new EffortProbeProvider();

            public ILLMProvider CreateRequestProvider(ProviderDescriptor descriptor, IServiceProvider serviceProvider)
            {
                Interlocked.Increment(ref _requestCount);
                return new EffortProbeProvider();
            }
        }

        private sealed class EffortProbeProvider : ILLMProvider
        {
            private readonly List<object> _history = new();
            public string Name => "effort-probe";
            public ITokenCounter TokenCounter { get; } = new DefaultTokenCounter();
            public int ContextLimit => 128_000;
            public void AddMessage(object message) => _history.Add(message);
            public IReadOnlyList<object> GetHistory() => _history.AsReadOnly();
            public void SetHistory(IEnumerable<object> history) { _history.Clear(); if (history != null) _history.AddRange(history); }

            public async IAsyncEnumerable<LLMStreamEvent> StreamQueryAsync(string prompt, string? model = null, [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken ct = default)
            {
                string? beforeYield = EffortScope.Current;
                await Task.Delay(25, ct);
                string? afterYield = EffortScope.Current;

                Assert.Equal(beforeYield, afterYield);
                string msg = $"OBSERVED_EFFORT={afterYield ?? "null"}";
                yield return new LLMStreamEvent { Type = LLMStreamEventType.TextDelta, Delta = msg };
                yield return new LLMStreamEvent
                {
                    Type = LLMStreamEventType.Completed,
                    FinalResponse = new LLMResponse { Text = msg }
                };
            }
        }

        private sealed class DualMockProviderFactory : IProviderFactory
        {
            private readonly QuotaSimulatingProvider _gemini;
            private readonly QuotaSimulatingProvider _alibaba;

            public DualMockProviderFactory(QuotaSimulatingProvider gemini, QuotaSimulatingProvider alibaba)
            {
                _gemini = gemini;
                _alibaba = alibaba;
            }

            public bool SupportsApiRequests => true;

            public bool CanCreate(ProviderDescriptor descriptor) =>
                descriptor.Id.Equals("gemini", StringComparison.OrdinalIgnoreCase) ||
                descriptor.Id.Equals("alibaba", StringComparison.OrdinalIgnoreCase);

            public ILLMProvider Create(ProviderDescriptor descriptor, IServiceProvider serviceProvider) =>
                throw new InvalidOperationException("Singleton Create must not be called.");

            public ILLMProvider CreateRequestProvider(ProviderDescriptor descriptor, IServiceProvider serviceProvider) =>
                CreateIsolatedProvider(descriptor, serviceProvider, EmptyToolRegistry.Instance);

            public ILLMProvider CreateIsolatedProvider(ProviderDescriptor descriptor, IServiceProvider serviceProvider, IToolRegistry toolRegistry) =>
                descriptor.Id.Equals("gemini", StringComparison.OrdinalIgnoreCase) ? _gemini : _alibaba;
        }

        private sealed class QuotaSimulatingProvider : ILLMProvider
        {
            private readonly List<object> _history = new();
            private readonly int _failFromCall;
            private int _calls;

            public string Name { get; }
            public string? LastObservedModel { get; private set; }
            public string? LastObservedPrompt { get; private set; }
            public ITokenCounter TokenCounter { get; } = new DefaultTokenCounter();
            public int ContextLimit => 200_000;

            public QuotaSimulatingProvider(string name, int failFromCall)
            {
                Name = name;
                _failFromCall = failFromCall;
            }

            public void AddMessage(object message) => _history.Add(message);
            public IReadOnlyList<object> GetHistory() => _history.AsReadOnly();
            public void SetHistory(IEnumerable<object> history) { _history.Clear(); if (history != null) _history.AddRange(history); }

            public async IAsyncEnumerable<LLMStreamEvent> StreamQueryAsync(string prompt, string? model = null, [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken ct = default)
            {
                int callNo = Interlocked.Increment(ref _calls);
                LastObservedModel = model ?? AppState.ActiveModel;
                LastObservedPrompt = prompt;

                await Task.Yield();
                if (callNo >= _failFromCall)
                {
                    throw new HttpRequestException("HTTP 429 Too Many Requests: quota resource exhausted");
                }

                if (!string.IsNullOrEmpty(prompt))
                {
                    _history.Add(new { role = "user", content = prompt });
                }

                string reply = $"[{Name}:{LastObservedModel}] OK #{callNo}";
                _history.Add(new { role = "assistant", content = reply });
                yield return new LLMStreamEvent { Type = LLMStreamEventType.TextDelta, Delta = reply };
                yield return new LLMStreamEvent
                {
                    Type = LLMStreamEventType.Completed,
                    FinalResponse = new LLMResponse { Text = reply }
                };
            }
        }
    }
}
