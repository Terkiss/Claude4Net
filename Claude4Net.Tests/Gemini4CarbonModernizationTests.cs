using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Claude4Net.Api;
using Claude4Net.Cli.Bootstrap;
using Claude4Net.Runtime;
using Claude4Net.Runtime.Actors;
using Claude4Net.Runtime.ApiServer;
using Claude4Net.Runtime.Services;
using Claude4Net.Runtime.Telemetry;
using Claude4Net.SDK;
using Claude4Net.SDK.Terukirdo;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Claude4Net.Tests
{
    [Collection("AppState")]
    public class Gemini4CarbonModernizationTests : IDisposable
    {
        private readonly string _tempRoot;
        private readonly string? _origCwd;
        private readonly string _origSystemBaseDir;
        private readonly string _origActiveProvider;
        private readonly string _origActiveModel;
        private readonly bool _origIsExplicit;
        private readonly Func<string> _origUserProvidersResolver;

        public Gemini4CarbonModernizationTests()
        {
            _origCwd = AppState.CurrentCwd;
            _origSystemBaseDir = AppState.SystemBaseDir;
            _origActiveProvider = AppState.ActiveProvider;
            _origActiveModel = AppState.ActiveModel;
            _origIsExplicit = AppState.IsProviderExplicitlySet;
            _origUserProvidersResolver = ProviderRegistry.UserProvidersDirResolver;

            _tempRoot = Path.Combine(Path.GetTempPath(), "c4n_gemini4_modernization_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_tempRoot);
        }

        public void Dispose()
        {
            AppState.CurrentCwd = _origCwd;
            AppState.SystemBaseDir = _origSystemBaseDir;
            AppState.ActiveProvider = _origActiveProvider;
            AppState.ActiveModel = _origActiveModel;
            AppState.IsProviderExplicitlySet = _origIsExplicit;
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

        [Theory]
        // Gemini 4 Carbon (3)
        [InlineData("gemini-4-carbon-high", "gemini-4-carbon-high")]
        [InlineData("antigravity/gemini-4-carbon-high", "gemini-4-carbon-high")]
        [InlineData("agy/gemini-4-carbon-high", "gemini-4-carbon-high")]
        [InlineData("Gemini 4 Carbon (High)", "gemini-4-carbon-high")]
        [InlineData("gemini-4-carbon", "gemini-4-carbon-high")]
        [InlineData("gemini-4-carbon-medium", "gemini-4-carbon-medium")]
        [InlineData("antigravity/gemini-4-carbon-medium", "gemini-4-carbon-medium")]
        [InlineData("Gemini 4 Carbon (Medium)", "gemini-4-carbon-medium")]
        [InlineData("gemini-4-carbon-low", "gemini-4-carbon-low")]
        [InlineData("antigravity/gemini-4-carbon-low", "gemini-4-carbon-low")]
        [InlineData("Gemini 4 Carbon (Low)", "gemini-4-carbon-low")]
        // Gemini 4 Neon (4)
        [InlineData("gemini-4-neon-xhigh", "gemini-4-neon-xhigh")]
        [InlineData("antigravity/gemini-4-neon-xhigh", "gemini-4-neon-xhigh")]
        [InlineData("Gemini 4 Neon (XHigh)", "gemini-4-neon-xhigh")]
        [InlineData("gemini-4-neon-high", "gemini-4-neon-high")]
        [InlineData("antigravity/gemini-4-neon-high", "gemini-4-neon-high")]
        [InlineData("Gemini 4 Neon (High)", "gemini-4-neon-high")]
        [InlineData("gemini-4-neon", "gemini-4-neon-high")]
        [InlineData("gemini-4-neon-medium", "gemini-4-neon-medium")]
        [InlineData("antigravity/gemini-4-neon-medium", "gemini-4-neon-medium")]
        [InlineData("Gemini 4 Neon (Medium)", "gemini-4-neon-medium")]
        [InlineData("gemini-4-neon-low", "gemini-4-neon-low")]
        [InlineData("antigravity/gemini-4-neon-low", "gemini-4-neon-low")]
        [InlineData("Gemini 4 Neon (Low)", "gemini-4-neon-low")]
        // Gemini 4 Hydrogen (4)
        [InlineData("gemini-4-hydrogen-xhigh", "gemini-4-hydrogen-xhigh")]
        [InlineData("antigravity/gemini-4-hydrogen-xhigh", "gemini-4-hydrogen-xhigh")]
        [InlineData("Gemini 4 Hydrogen (XHigh)", "gemini-4-hydrogen-xhigh")]
        [InlineData("gemini-4-hydrogen-high", "gemini-4-hydrogen-high")]
        [InlineData("antigravity/gemini-4-hydrogen-high", "gemini-4-hydrogen-high")]
        [InlineData("Gemini 4 Hydrogen (High)", "gemini-4-hydrogen-high")]
        [InlineData("gemini-4-hydrogen", "gemini-4-hydrogen-high")]
        [InlineData("gemini-4-hydrogen-medium", "gemini-4-hydrogen-medium")]
        [InlineData("antigravity/gemini-4-hydrogen-medium", "gemini-4-hydrogen-medium")]
        [InlineData("Gemini 4 Hydrogen (Medium)", "gemini-4-hydrogen-medium")]
        [InlineData("gemini-4-hydrogen-low", "gemini-4-hydrogen-low")]
        [InlineData("antigravity/gemini-4-hydrogen-low", "gemini-4-hydrogen-low")]
        [InlineData("Gemini 4 Hydrogen (Low)", "gemini-4-hydrogen-low")]
        // Orchestrator (3)
        [InlineData("gemini-pro-orchestrator", "gemini-pro-orchestrator")]
        [InlineData("antigravity/gemini-pro-orchestrator", "gemini-pro-orchestrator")]
        [InlineData("Orchestrator (Carbon)", "gemini-pro-orchestrator")]
        [InlineData("gemini-pro-orchestrator-neon", "gemini-pro-orchestrator-neon")]
        [InlineData("antigravity/gemini-pro-orchestrator-neon", "gemini-pro-orchestrator-neon")]
        [InlineData("Orchestrator (Neon)", "gemini-pro-orchestrator-neon")]
        [InlineData("gemini-pro-orchestrator-argon", "gemini-pro-orchestrator-argon")]
        [InlineData("antigravity/gemini-pro-orchestrator-argon", "gemini-pro-orchestrator-argon")]
        [InlineData("Orchestrator (Argon)", "gemini-pro-orchestrator-argon")]
        // Claude 5.5 Frontier (6)
        [InlineData("claude-opus-5-5-high", "claude-opus-5-5-high")]
        [InlineData("antigravity/claude-opus-5-5-high", "claude-opus-5-5-high")]
        [InlineData("Claude Opus 5.5 (High)", "claude-opus-5-5-high")]
        [InlineData("claude-opus-5-5-medium", "claude-opus-5-5-medium")]
        [InlineData("antigravity/claude-opus-5-5-medium", "claude-opus-5-5-medium")]
        [InlineData("Claude Opus 5.5 (Medium)", "claude-opus-5-5-medium")]
        [InlineData("claude-opus-5-5-low", "claude-opus-5-5-low")]
        [InlineData("antigravity/claude-opus-5-5-low", "claude-opus-5-5-low")]
        [InlineData("Claude Opus 5.5 (Low)", "claude-opus-5-5-low")]
        [InlineData("claude-sonnet-5-5-high", "claude-sonnet-5-5-high")]
        [InlineData("antigravity/claude-sonnet-5-5-high", "claude-sonnet-5-5-high")]
        [InlineData("Claude Sonnet 5.5 (High)", "claude-sonnet-5-5-high")]
        [InlineData("claude-sonnet-5-5-medium", "claude-sonnet-5-5-medium")]
        [InlineData("antigravity/claude-sonnet-5-5-medium", "claude-sonnet-5-5-medium")]
        [InlineData("Claude Sonnet 5.5 (Medium)", "claude-sonnet-5-5-medium")]
        [InlineData("claude-sonnet-5-5-low", "claude-sonnet-5-5-low")]
        [InlineData("antigravity/claude-sonnet-5-5-low", "claude-sonnet-5-5-low")]
        [InlineData("Claude Sonnet 5.5 (Low)", "claude-sonnet-5-5-low")]
        public void NormalizeAgyModel_ResolvesAll20ActiveV1523ModelsToCanonicalSlugs(string input, string expectedSlug)
        {
            Assert.Equal(expectedSlug, GeminiCliProvider.NormalizeAgyModel(input));
        }

        [Theory]
        [InlineData("gemini-3.1-pro-low", "gemini-4-carbon-low")]
        [InlineData("Gemini 3.1 Pro (Low)", "gemini-4-carbon-low")]
        [InlineData("gemini-3.1-pro-high", "gemini-4-carbon-high")]
        [InlineData("gemini-3.1-pro", "gemini-4-carbon-high")]
        [InlineData("Gemini 3.1 Pro (High)", "gemini-4-carbon-high")]
        [InlineData("gemini-3.7-pro", "gemini-4-carbon-high")]
        [InlineData("gemini-3.8-flash-high", "gemini-4-hydrogen-high")]
        [InlineData("antigravity/gemini-3.8-flash-high", "gemini-4-hydrogen-high")]
        [InlineData("gemini-3.8-flash-cyber", "gemini-4-hydrogen-high")]
        [InlineData("Gemini 3.8 Flash (High)", "gemini-4-hydrogen-high")]
        [InlineData("gemini-3.8-flash-medium", "gemini-4-hydrogen-medium")]
        [InlineData("gemini-3.8-flash-med", "gemini-4-hydrogen-medium")]
        [InlineData("gemini-3.8-flash-low", "gemini-4-hydrogen-low")]
        [InlineData("gemini-3.7-flash-high", "gemini-4-hydrogen-high")]
        [InlineData("gemini-3.6-flash-medium", "gemini-4-hydrogen-medium")]
        [InlineData("gemini-3.5-flash-low", "gemini-4-hydrogen-low")]
        [InlineData("claude-sonnet-4-6-thinking", "claude-sonnet-5-5-high")]
        [InlineData("antigravity/claude-sonnet-4-6-thinking", "claude-sonnet-5-5-high")]
        [InlineData("Claude Sonnet 4.6 (Thinking)", "claude-sonnet-5-5-high")]
        [InlineData("claude-opus-4-6-thinking", "claude-opus-5-5-high")]
        [InlineData("Claude Opus 4.6 (Thinking)", "claude-opus-5-5-high")]
        [InlineData("gpt-oss-120b-medium", "gemini-4-neon-medium")]
        [InlineData("GPT-OSS 120B (Medium)", "gemini-4-neon-medium")]
        [InlineData("gpt-oss-120b-high", "gemini-4-neon-high")]
        [InlineData("gpt-oss-120b", "gemini-4-neon-high")]
        [InlineData("antigravity/custom-experimental-v9", "custom-experimental-v9")]
        [InlineData("custom-model-passthrough", "custom-model-passthrough")]
        [InlineData("", "")]
        [InlineData(null, "")]
        public void NormalizeAgyModel_RemapsRetiredLegacyIdentifiersAndPreservesCustomSlugs(string? input, string expectedSlug)
        {
            Assert.Equal(expectedSlug, GeminiCliProvider.NormalizeAgyModel(input));
        }

        [Fact]
        public void ApiModelCatalog_Build_ExposesGemini4Claude55AndLegacyCompatibilityRoutes()
        {
            AppState.SystemBaseDir = Path.Combine(_tempRoot, "sys");
            ProviderRegistry.UserProvidersDirResolver = () => Path.Combine(_tempRoot, "user-providers");

            var services = new ServiceCollection();
            CliServiceRegistration.ConfigureServices(services);
            using var sp = services.BuildServiceProvider();

            var registry = ProviderRegistry.CreateWithDefaults(Path.Combine(_tempRoot, "ws"));
            var catalog = ApiModelCatalog.Build(sp, registry, Array.Empty<IEmbeddingProvider>());

            Assert.True(catalog.TryGetChatRoute("antigravity/gemini-4-carbon-high", out var agyCarbonRoute));
            Assert.Equal("antigravity-cli", agyCarbonRoute.ProviderId);

            Assert.True(catalog.TryGetChatRoute("antigravity/gemini-4-neon-high", out var agyNeonRoute));
            Assert.Equal("antigravity-cli", agyNeonRoute.ProviderId);

            Assert.True(catalog.TryGetChatRoute("antigravity/gemini-pro-orchestrator", out var agyOrchRoute));
            Assert.Equal("antigravity-cli", agyOrchRoute.ProviderId);

            Assert.True(catalog.TryGetChatRoute("google/gemini-4-carbon-high", out var googleCarbonRoute));
            Assert.Equal("gemini", googleCarbonRoute.ProviderId);

            Assert.True(catalog.TryGetChatRoute("google/gemini-4-hydrogen-high", out var googleHydrogenRoute));
            Assert.Equal("gemini", googleHydrogenRoute.ProviderId);

            Assert.True(catalog.TryGetChatRoute("anthropic/claude-opus-5-5-high", out var anthropicOpusRoute));
            Assert.Equal("claude", anthropicOpusRoute.ProviderId);

            Assert.True(catalog.TryGetChatRoute("anthropic/claude-sonnet-5-5-high", out var anthropicSonnetRoute));
            Assert.Equal("claude", anthropicSonnetRoute.ProviderId);

            // Deterministic bare route ownership (native HTTP providers precede CLI providers)
            Assert.True(catalog.TryGetChatRoute("gemini-4-carbon-high", out var bareCarbonRoute));
            Assert.Equal("gemini", bareCarbonRoute.ProviderId);
            Assert.True(catalog.TryGetChatRoute("claude-opus-5-5-high", out var bareOpusRoute));
            Assert.Equal("claude", bareOpusRoute.ProviderId);
            Assert.True(catalog.TryGetChatRoute("gemini-pro-orchestrator", out var bareOrchRoute));
            Assert.Equal("antigravity-cli", bareOrchRoute.ProviderId);

            // Legacy backward compatibility aliases remain exposed
            Assert.True(catalog.TryGetModel("antigravity/gemini-3.8-flash-high", out _));
            Assert.True(catalog.TryGetModel("gemini-3.8-flash-high", out _));
            Assert.True(catalog.TryGetModel("claude-3-5-sonnet-20241022", out _));
        }

        [Fact]
        public async Task ProviderCommands_HandleModel_SwitchesCleanlyAcrossBothHandlers()
        {
            var services = new ServiceCollection();
            CliServiceRegistration.ConfigureServices(services);
            using var sp = services.BuildServiceProvider();

            string prevProvider = AppState.ActiveProvider;
            string prevModel = AppState.ActiveModel;
            bool prevExplicit = AppState.IsProviderExplicitlySet;

            try
            {
                // 1. Commands.Handlers.ProviderCommands -> gemini-4-carbon-high
                AppState.ActiveProvider = "claude";
                string res1 = await Claude4Net.Commands.Handlers.ProviderCommands.HandleModel("gemini-4-carbon-high", sp);
                Assert.Equal("gemini", AppState.ActiveProvider);
                Assert.Equal("gemini-4-carbon-high", AppState.ActiveModel);
                Assert.True(AppState.IsProviderExplicitlySet);
                Assert.Contains("gemini-4-carbon-high", res1);

                // 2. Commands.Handlers.ProviderCommands -> antigravity/gemini-4-neon-high
                string res2 = await Claude4Net.Commands.Handlers.ProviderCommands.HandleModel("antigravity/gemini-4-neon-high", sp);
                Assert.Equal("antigravity-cli", AppState.ActiveProvider);
                Assert.Equal("gemini-4-neon-high", AppState.ActiveModel);
                Assert.Contains("antigravity-cli", res2);

                // 3. Runtime.Handlers.ProviderCommands -> google/gemini-4-hydrogen-high overrides antigravity-cli
                string res3 = await Claude4Net.Runtime.Handlers.ProviderCommands.HandleModel("google/gemini-4-hydrogen-high", sp);
                Assert.Equal("gemini", AppState.ActiveProvider);
                Assert.Equal("gemini-4-hydrogen-high", AppState.ActiveModel);
                Assert.Contains("gemini-4-hydrogen-high", res3);

                // 4. Runtime.Handlers.ProviderCommands -> antigravity/gemini-4-neon-high
                string res4 = await Claude4Net.Runtime.Handlers.ProviderCommands.HandleModel("antigravity/gemini-4-neon-high", sp);
                Assert.Equal("antigravity-cli", AppState.ActiveProvider);
                Assert.Equal("gemini-4-neon-high", AppState.ActiveModel);
                Assert.Contains("gemini-4-neon-high", res4);
            }
            finally
            {
                AppState.ActiveProvider = prevProvider;
                AppState.ActiveModel = prevModel;
                AppState.IsProviderExplicitlySet = prevExplicit;
            }
        }

        [Fact]
        public async Task Gemini4CarbonSpine_DefaultsContextThinkingAndSelfHealing_MatchSpec()
        {
            string? prevEnvProv = Environment.GetEnvironmentVariable("CLAUDE4NET_ACTIVE_PROVIDER");
            string? prevEnvProv2 = Environment.GetEnvironmentVariable("CLAUDE4NET_PROVIDER");
            string? prevEnvMod = Environment.GetEnvironmentVariable("CLAUDE4NET_ACTIVE_MODEL");
            string? prevEnvMod2 = Environment.GetEnvironmentVariable("CLAUDE4NET_MODEL");
            string? prevGeminiKey = Environment.GetEnvironmentVariable("GEMINI_API_KEY");

            try
            {
                Environment.SetEnvironmentVariable("CLAUDE4NET_ACTIVE_PROVIDER", null);
                Environment.SetEnvironmentVariable("CLAUDE4NET_PROVIDER", null);
                Environment.SetEnvironmentVariable("CLAUDE4NET_ACTIVE_MODEL", null);
                Environment.SetEnvironmentVariable("CLAUDE4NET_MODEL", null);

                SettingsManager.ApplyPrecedence(new GlobalConfig(), null, null);
                Assert.Equal("gemini", AppState.ActiveProvider);
                Assert.Equal("gemini-4-carbon-high", AppState.ActiveModel);

                AppState.SystemBaseDir = Path.Combine(_tempRoot, "sys2");
                ProviderRegistry.UserProvidersDirResolver = () => Path.Combine(_tempRoot, "usr2");
                var registry = ProviderRegistry.CreateWithDefaults(Path.Combine(_tempRoot, "ws2"));

                Assert.Equal("gemini-4-carbon-high", registry.GetDefaultModel("gemini", preferLarge: true));
                Assert.Equal("gemini-4-hydrogen-high", registry.GetDefaultModel("gemini", preferLarge: false));
                Assert.Equal(2_000_000, registry.Get("gemini")!.ContextWindowSize);
                Assert.Equal(2_000_000, registry.Get("antigravity-cli")!.ContextWindowSize);
                Assert.Equal("claude-opus-5-5-high", registry.GetDefaultModel("claude", preferLarge: true));
                Assert.Equal("claude-sonnet-5-5-medium", registry.GetDefaultModel("claude", preferLarge: false));

                Assert.Equal(2_000_000, GeminiProvider.ResolveGeminiContextLimit("gemini-4-carbon-high"));
                Assert.Equal(2_000_000, GeminiProvider.ResolveGeminiContextLimit("gemini-4-carbon-low"));
                Assert.Equal(1_000_000, GeminiProvider.ResolveGeminiContextLimit("gemini-4-neon-xhigh"));
                Assert.Equal(1_000_000, GeminiProvider.ResolveGeminiContextLimit("gemini-4-hydrogen-high"));

                var prescription = SelfHealingService.Instance.RecommendRecovery(Claude4Net.Runtime.Services.RefinedErrorCategory.RateLimit, "gemini", "429");
                Assert.Equal("gemini-4-hydrogen-high", prescription.SuggestedModel);

                // Verify GeminiProvider thinkingConfig payload for LOW, MEDIUM, and HIGH
                Environment.SetEnvironmentVariable("GEMINI_API_KEY", "test-gemini4-key");
                var capturedBodies = new List<string>();
                using var httpClient = new HttpClient(new CapturingSseHandler(capturedBodies));
                var provider = new GeminiProvider(httpClient, new EmptyToolRegistry());

                await foreach (var _ in provider.StreamQueryAsync("Ping low", "gemini-4-carbon-low")) { }
                await foreach (var _ in provider.StreamQueryAsync("Ping medium", "gemini-4-neon-medium")) { }
                await foreach (var _ in provider.StreamQueryAsync("Ping high", "gemini-4-carbon-high")) { }

                Assert.Equal(3, capturedBodies.Count);
                Assert.Contains("\"thinkingLevel\":\"LOW\"", capturedBodies[0]);
                Assert.Contains("\"includeThoughts\":true", capturedBodies[0]);
                Assert.Contains("\"thinkingLevel\":\"MEDIUM\"", capturedBodies[1]);
                Assert.Contains("\"thinkingLevel\":\"HIGH\"", capturedBodies[2]);
            }
            finally
            {
                Environment.SetEnvironmentVariable("CLAUDE4NET_ACTIVE_PROVIDER", prevEnvProv);
                Environment.SetEnvironmentVariable("CLAUDE4NET_PROVIDER", prevEnvProv2);
                Environment.SetEnvironmentVariable("CLAUDE4NET_ACTIVE_MODEL", prevEnvMod);
                Environment.SetEnvironmentVariable("CLAUDE4NET_MODEL", prevEnvMod2);
                Environment.SetEnvironmentVariable("GEMINI_API_KEY", prevGeminiKey);
            }
        }

        [Fact]
        public void PricingEngine_CalculatesExactNonFallbackCostsForGemini4AndClaude55()
        {
            var engine = new PricingEngine();

            // Fallback cost for 1M prompt + 1M comp is $1.00 + $3.00 = $4.00; verify exact table hits
            Assert.Equal(6.25, engine.CalculateCost("gemini-4-carbon-high", 1_000_000, 1_000_000), 4);
            Assert.Equal(4.25, engine.CalculateCost("gemini-4-neon-high", 1_000_000, 1_000_000), 4);
            Assert.Equal(0.75, engine.CalculateCost("gemini-4-hydrogen-high", 1_000_000, 1_000_000), 4);
            Assert.Equal(30.00, engine.CalculateCost("claude-opus-5-5-high", 1_000_000, 1_000_000), 4);
            Assert.Equal(18.00, engine.CalculateCost("claude-sonnet-5-5-high", 1_000_000, 1_000_000), 4);
            Assert.Equal(0.375, engine.CalculateCost("gemini-3.5-flash-lite", 1_000_000, 1_000_000), 4);
        }

        [Fact]
        public void SubagentPresetsAndProtocolV60_EnforceBoundariesAndElevation()
        {
            var allPresets = SubagentRolePresets.GetAllPresets();
            Assert.Equal(6, allPresets.Count);

            Assert.Equal("gemini-4-carbon-high", SubagentRolePresets.TryGetPreset(SubagentRolePresets.TerukirdoPlan)!.Model);
            Assert.Equal("gemini-4-carbon-high", SubagentRolePresets.TryGetPreset(SubagentRolePresets.AgyWorker)!.Model);
            Assert.Equal("gemini-4-carbon-high", SubagentRolePresets.TryGetPreset(SubagentRolePresets.TechExpert)!.Model);
            Assert.Equal("gemini-4-hydrogen-high", SubagentRolePresets.TryGetPreset(SubagentRolePresets.FirstReviewer)!.Model);
            Assert.Equal("gemini-4-hydrogen-high", SubagentRolePresets.TryGetPreset(SubagentRolePresets.UniversalFinalController)!.Model);
            Assert.Equal("gemini-4-hydrogen-high", SubagentRolePresets.TryGetPreset(SubagentRolePresets.FinalApproachControl)!.Model);

            Assert.Single(allPresets.Where(p => !p.IsReadOnly));
            Assert.False(SubagentRolePresets.IsToolAllowedForRole(SubagentRolePresets.FirstReviewer, "apply_patch"));
            Assert.True(SubagentRolePresets.IsToolAllowedForRole(SubagentRolePresets.AgyWorker, "apply_patch"));
            Assert.Equal("alibaba", SubagentRolePresets.GetFallbackProvider("antigravity-cli"));

            var resolver = new TerukirdoProtocolResolver();
            string emptyDir = Path.Combine(_tempRoot, "proto_empty");
            Directory.CreateDirectory(emptyDir);
            var embeddedRes = resolver.ResolveProtocol(emptyDir);
            Assert.Equal("v6.0", embeddedRes.Version);
            Assert.Equal("Embedded Core", embeddedRes.Source);
            Assert.False(embeddedRes.IsElevatedFromFile);

            string v60Dir = Path.Combine(_tempRoot, "proto_v60");
            Directory.CreateDirectory(v60Dir);
            File.WriteAllText(Path.Combine(v60Dir, "Terukirdo_Protocol_v6.0.md"), "# Protocol v6.0 File");
            var v60Res = resolver.ResolveProtocol(v60Dir);
            Assert.Equal("v6.0", v60Res.Version);
            Assert.False(v60Res.IsElevatedFromFile);

            string v61Dir = Path.Combine(_tempRoot, "proto_v61");
            Directory.CreateDirectory(v61Dir);
            File.WriteAllText(Path.Combine(v61Dir, "Terukirdo_Protocol_v6.1.md"), "# Protocol v6.1 File");
            var v61Res = resolver.ResolveProtocol(v61Dir);
            Assert.Equal("v6.1", v61Res.Version);
            Assert.True(v61Res.IsElevatedFromFile);

            string emptyFileDir = Path.Combine(_tempRoot, "proto_whitespace");
            Directory.CreateDirectory(emptyFileDir);
            File.WriteAllText(Path.Combine(emptyFileDir, "Terukirdo_Protocol_v6.2.md"), "   \n  ");
            var emptyFileRes = resolver.ResolveProtocol(emptyFileDir);
            Assert.Equal("v6.0", emptyFileRes.Version);
            Assert.Equal("Embedded Core (Fallback)", emptyFileRes.Source);
            Assert.False(emptyFileRes.IsElevatedFromFile);
            Assert.Contains("테르키르도(Terukirdo)", emptyFileRes.ProtocolText);
        }

        private sealed class EmptyToolRegistry : IToolRegistry
        {
            public IReadOnlyList<ITool> GetTools() => Array.Empty<ITool>();
            public ITool? GetTool(string name) => null;
            public void RegisterTool(ITool tool) { }
        }

        private sealed class CapturingSseHandler : HttpMessageHandler
        {
            private readonly List<string> _capturedBodies;

            public CapturingSseHandler(List<string> capturedBodies)
            {
                _capturedBodies = capturedBodies;
            }

            protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                string body = request.Content != null
                    ? await request.Content.ReadAsStringAsync(cancellationToken)
                    : string.Empty;
                _capturedBodies.Add(body);

                const string sse = "data: {\"candidates\":[{\"content\":{\"parts\":[{\"text\":\"OK\"}]}}]}\n\n";
                return new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent(sse, Encoding.UTF8, "text/event-stream")
                };
            }
        }
    }
}
