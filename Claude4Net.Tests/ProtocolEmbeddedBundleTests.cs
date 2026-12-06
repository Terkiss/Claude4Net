using System;
using System.IO;
using System.Text;
using Claude4Net.SDK;
using Claude4Net.SDK.Terukirdo;
using Xunit;

namespace Claude4Net.Tests
{
    [Collection("AppState")]
    public class ProtocolEmbeddedBundleTests : IDisposable
    {
        private readonly string _sandboxRoot;
        private readonly string? _origCwd;

        public ProtocolEmbeddedBundleTests()
        {
            _origCwd = AppState.CurrentCwd;
            _sandboxRoot = Path.Combine(Path.GetTempPath(), "c4n_proto_embed_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_sandboxRoot);
        }

        public void Dispose()
        {
            AppState.CurrentCwd = _origCwd;
            try
            {
                if (Directory.Exists(_sandboxRoot))
                {
                    Directory.Delete(_sandboxRoot, recursive: true);
                }
            }
            catch
            {
            }
        }

        [Fact]
        public void EmbeddedResource_ManifestStreamExists_ContainsFullV60Specification()
        {
            var sdkAssembly = typeof(TerukirdoProtocolResolver).Assembly;
            using Stream? stream = sdkAssembly.GetManifestResourceStream(TerukirdoProtocolResolver.EmbeddedManifestResourceName);
            Assert.NotNull(stream);

            using var reader = new StreamReader(stream!, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
            string manifestText = reader.ReadToEnd();

            Assert.True(manifestText.Length > 50_000, $"Expected full Terukirdo_Protocol_v6.0.md (>50,000 chars), got {manifestText.Length} chars.");
            Assert.Contains("# SYSTEM_PROMPT: Terukirdo Protocol v6.0", manifestText);
            Assert.Contains("# 1. 핵심 정체성", manifestText);
            Assert.Contains("# 14. Approval Binding", manifestText);
            Assert.Contains("# 16. Solo-Operator 원칙", manifestText);

            string cachedEmbedded = TerukirdoProtocolResolver.GetEmbeddedProtocolText();
            Assert.Equal(manifestText, cachedEmbedded);
        }

        [Fact]
        public void ResolveProtocol_EmptyDeploymentDirs_LoadsFullEmbeddedManifestIntoSystemPrompt()
        {
            string workspaceDir = Path.Combine(_sandboxRoot, "empty_workspace");
            string baseDir = Path.Combine(_sandboxRoot, "empty_basedir");
            Directory.CreateDirectory(workspaceDir);
            Directory.CreateDirectory(baseDir);

            AppState.CurrentCwd = workspaceDir;
            var resolver = new TerukirdoProtocolResolver(baseDir);
            var resolved = resolver.ResolveProtocol(workspaceDir);

            Assert.Equal("v6.0", resolved.Version);
            Assert.Equal("Embedded Core", resolved.Source);
            Assert.False(resolved.IsElevatedFromFile);
            Assert.True(resolved.ProtocolText.Length > 50_000);
            Assert.Contains("# SYSTEM_PROMPT: Terukirdo Protocol v6.0", resolved.ProtocolText);
            Assert.Contains("# 14. Approval Binding", resolved.ProtocolText);
            Assert.Contains("# 16. Solo-Operator 원칙", resolved.ProtocolText);

            var promptBuilder = new SystemPromptBuilder(resolver);
            string systemPrompt = promptBuilder.Build("gemini");
            Assert.Contains("# SYSTEM_PROMPT: Terukirdo Protocol v6.0", systemPrompt);
            Assert.Contains("# 14. Approval Binding", systemPrompt);
            Assert.Contains("Active Protocol: v6.0 (Embedded Core)", systemPrompt);

            // Whitespace-only external file also falls back to the full embedded manifest
            File.WriteAllText(Path.Combine(workspaceDir, "Terukirdo_Protocol_v6.2.md"), "   \r\n\t  ");
            var fallbackResolved = resolver.ResolveProtocol(workspaceDir);
            Assert.Equal("v6.0", fallbackResolved.Version);
            Assert.Equal("Embedded Core (Fallback)", fallbackResolved.Source);
            Assert.False(fallbackResolved.IsElevatedFromFile);
            Assert.Contains("# 14. Approval Binding", fallbackResolved.ProtocolText);
        }

        [Fact]
        public void ResolveProtocol_AppBaseDirectoryDiscovery_RespectsPrecedenceAndElevates()
        {
            string workspaceDir = Path.Combine(_sandboxRoot, "app_workspace");
            string baseDir = Path.Combine(_sandboxRoot, "app_basedir");
            string baseProtocolsDir = Path.Combine(baseDir, "protocols");
            Directory.CreateDirectory(workspaceDir);
            Directory.CreateDirectory(baseDir);
            Directory.CreateDirectory(baseProtocolsDir);

            // 1) Empty workspace + baseDir/Terukirdo_Protocol_v6.0.md + baseDir/AGENTS.md
            File.WriteAllText(Path.Combine(baseDir, "Terukirdo_Protocol_v6.0.md"), "# Protocol v6.0 [BASEDIR_V60_SOURCE]");
            File.WriteAllText(Path.Combine(baseDir, "AGENTS.md"), "# Deployment Policy [BASEDIR_AGENTS_SOURCE]");

            var resolver = new TerukirdoProtocolResolver(baseDir);
            var fromBaseV60 = resolver.ResolveProtocol(workspaceDir);

            Assert.Equal("v6.0", fromBaseV60.Version);
            Assert.Equal("File (Terukirdo_Protocol_v6.0.md)", fromBaseV60.Source);
            Assert.False(fromBaseV60.IsElevatedFromFile);
            Assert.Contains("[BASEDIR_V60_SOURCE]", fromBaseV60.ProtocolText);
            Assert.NotNull(fromBaseV60.AgentsPolicyText);
            Assert.Contains("[BASEDIR_AGENTS_SOURCE]", fromBaseV60.AgentsPolicyText);
            Assert.Contains("## 📜 Project Harness Policy (AGENTS.md)", fromBaseV60.CombinedPromptSection);

            // 2) Equal version v6.0 in workspace root wins over baseDir/Terukirdo_Protocol_v6.0.md, and workspace AGENTS.md wins over baseDir/AGENTS.md
            File.WriteAllText(Path.Combine(workspaceDir, "Terukirdo_Protocol_v6.0.md"), "# Protocol v6.0 [WORKSPACE_V60_WINS]");
            File.WriteAllText(Path.Combine(workspaceDir, "AGENTS.md"), "# Workspace Policy [WORKSPACE_AGENTS_WINS]");

            var workspaceTieBreak = resolver.ResolveProtocol(workspaceDir);
            Assert.Equal("v6.0", workspaceTieBreak.Version);
            Assert.Equal("File (Terukirdo_Protocol_v6.0.md)", workspaceTieBreak.Source);
            Assert.False(workspaceTieBreak.IsElevatedFromFile);
            Assert.Contains("[WORKSPACE_V60_WINS]", workspaceTieBreak.ProtocolText);
            Assert.DoesNotContain("[BASEDIR_V60_SOURCE]", workspaceTieBreak.ProtocolText);
            Assert.NotNull(workspaceTieBreak.AgentsPolicyText);
            Assert.Contains("[WORKSPACE_AGENTS_WINS]", workspaceTieBreak.AgentsPolicyText);
            Assert.DoesNotContain("[BASEDIR_AGENTS_SOURCE]", workspaceTieBreak.AgentsPolicyText);

            // Deduplication check when workspace root equals baseDirectoryOverride (with trailing separator difference)
            var sameDirResolver = new TerukirdoProtocolResolver(workspaceDir + Path.DirectorySeparatorChar);
            var sameDirResult = sameDirResolver.ResolveProtocol(workspaceDir);
            Assert.Equal("v6.0", sameDirResult.Version);
            Assert.Contains("[WORKSPACE_V60_WINS]", sameDirResult.ProtocolText);

            // 3) Higher version v6.1 in baseDir/protocols elevates above workspace v6.0
            File.WriteAllText(Path.Combine(baseProtocolsDir, "Terukirdo_Protocol_v6.1.md"), "# Protocol v6.1 [BASEDIR_PROTOCOLS_V61_ELEVATED]");

            var elevatedResult = resolver.ResolveProtocol(workspaceDir);
            Assert.Equal("v6.1", elevatedResult.Version);
            Assert.Equal("File (Terukirdo_Protocol_v6.1.md)", elevatedResult.Source);
            Assert.True(elevatedResult.IsElevatedFromFile);
            Assert.Contains("[BASEDIR_PROTOCOLS_V61_ELEVATED]", elevatedResult.ProtocolText);
        }
    }
}
