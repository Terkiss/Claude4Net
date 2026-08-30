using System;
using System.IO;
using Xunit;
using Claude4Net.SDK;
using Claude4Net.SDK.Terukirdo;

namespace Claude4Net.Tests
{
    public class TerukirdoProtocolResolverTests : IDisposable
    {
        private readonly string _testRoot;

        public TerukirdoProtocolResolverTests()
        {
            _testRoot = Path.Combine(Path.GetTempPath(), "c4n_protocol_tests_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_testRoot);
        }

        public void Dispose()
        {
            try
            {
                if (Directory.Exists(_testRoot))
                {
                    Directory.Delete(_testRoot, true);
                }
            }
            catch { }
        }

        [Fact]
        public void ResolveProtocol_EmptyDirectory_FallsBackToEmbeddedV54()
        {
            var resolver = new TerukirdoProtocolResolver();
            var result = resolver.ResolveProtocol(_testRoot);

            Assert.Equal("v5.4", result.Version);
            Assert.Equal("Embedded Core", result.Source);
            Assert.False(result.IsElevatedFromFile);
            Assert.Contains("테르키르도(Terukirdo)", result.ProtocolText);
            Assert.Contains("주인님", result.ProtocolText);
            Assert.Contains("TERUKIRDO PROTOCOL", result.CombinedPromptSection);
        }

        [Fact]
        public void ResolveProtocol_HigherVersionInRoot_ElevatesToNewerVersion()
        {
            string protocolV55 = Path.Combine(_testRoot, "Terukirdo_Protocol_v5.5.md");
            File.WriteAllText(protocolV55, "# Terukirdo Protocol v5.5\n\n[Advanced Neural Maid Orchestrator v5.5 activated for Master]");

            var resolver = new TerukirdoProtocolResolver();
            var result = resolver.ResolveProtocol(_testRoot);

            Assert.Equal("v5.5", result.Version);
            Assert.True(result.IsElevatedFromFile);
            Assert.Equal("File (Terukirdo_Protocol_v5.5.md)", result.Source);
            Assert.Contains("Advanced Neural Maid Orchestrator v5.5", result.ProtocolText);
            Assert.Contains("v5.5", result.CombinedPromptSection);
        }

        [Fact]
        public void ResolveProtocol_HigherVersionInDocs_ElevatesToNewerVersion()
        {
            string docsDir = Path.Combine(_testRoot, "docs");
            Directory.CreateDirectory(docsDir);
            string protocolV60 = Path.Combine(docsDir, "Terukirdo_Protocol_v6.0.md");
            File.WriteAllText(protocolV60, "# Terukirdo Protocol v6.0 Autonomous Supreme");

            var resolver = new TerukirdoProtocolResolver();
            var result = resolver.ResolveProtocol(_testRoot);

            Assert.Equal("v6.0", result.Version);
            Assert.True(result.IsElevatedFromFile);
            Assert.Contains("v6.0", result.Source);
            Assert.Contains("Terukirdo Protocol v6.0", result.ProtocolText);
        }

        [Fact]
        public void ResolveProtocol_IncludesAgentsMd_WhenPresent()
        {
            string agentsFile = Path.Combine(_testRoot, "AGENTS.md");
            File.WriteAllText(agentsFile, "# Custom Project Policy\n- Must verify tests before commits.");

            var resolver = new TerukirdoProtocolResolver();
            var result = resolver.ResolveProtocol(_testRoot);

            Assert.NotNull(result.AgentsPolicyText);
            Assert.Contains("Custom Project Policy", result.AgentsPolicyText);
            Assert.Contains("## 📜 Project Harness Policy (AGENTS.md)", result.CombinedPromptSection);
            Assert.Contains("Must verify tests before commits", result.CombinedPromptSection);
        }

        [Fact]
        public void SystemPromptBuilder_Build_ContainsTerukirdoIdentityAndProtocol()
        {
            AppState.CurrentCwd = _testRoot;
            var builder = new SystemPromptBuilder();
            string prompt = builder.Build("gemini");

            Assert.Contains("테르키르도", prompt);
            Assert.Contains("주인님", prompt);
            Assert.Contains("TERUKIRDO PROTOCOL", prompt);
            Assert.Contains("User Workspace", prompt);
        }
    }
}
