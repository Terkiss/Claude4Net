using System;
using System.IO;
using System.Linq;
using System.Security;
using System.Threading.Tasks;
using Claude4Net.Runtime;
using Claude4Net.Runtime.Skills;
using Claude4Net.SDK;
using Claude4Net.SDK.Skills;
using Xunit;

namespace Claude4Net.Tests
{
    [Collection("AppState")]
    public class SkillForgeEngineTests : IDisposable
    {
        private readonly string _testWorkspace;

        public SkillForgeEngineTests()
        {
            _testWorkspace = Path.Combine(Path.GetTempPath(), "Claude4Net_SkillForgeTest_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_testWorkspace);
            AppState.CurrentCwd = _testWorkspace;
        }

        public void Dispose()
        {
            if (Directory.Exists(_testWorkspace))
            {
                try { Directory.Delete(_testWorkspace, true); } catch { }
            }
            AppState.CurrentCwd = null;
        }

        [Fact]
        public async Task SkillForgeEngine_GetState_ReturnsSeededSkillsAndProposals()
        {
            var engine = new SkillForgeEngine();
            var state = await engine.GetStateAsync();

            Assert.NotNull(state);
            Assert.True(state.TotalActiveSkills >= 3);
            Assert.True(state.PendingProposalsCount >= 1);
            Assert.True(state.AvgBenchmarkScore > 90.0);
        }

        [Fact]
        public async Task SkillForgeEngine_Compiles_ValidCSharpCode_WithRoslyn()
        {
            var engine = new SkillForgeEngine();

            string code = @"using System;

public class TestCalculatorTool
{
    public static int Add(int a, int b) => a + b;
}";

            var result = await engine.CompileCSharpSkillAsync(code);
            Assert.NotNull(result);
            Assert.True(result.Success);
            Assert.Empty(result.Diagnostics);
            Assert.False(string.IsNullOrEmpty(result.AssemblyName));
        }

        [Fact]
        public async Task SkillForgeEngine_Detects_CompilationErrors_InInvalidCode()
        {
            var engine = new SkillForgeEngine();

            string invalidCode = @"using System;

public class BrokenTool
{
    public static int BrokenMethod()
    {
        return ""This is a string, not int""; // Type mismatch error
    }
}";

            var result = await engine.CompileCSharpSkillAsync(invalidCode);
            Assert.NotNull(result);
            Assert.False(result.Success);
            Assert.NotEmpty(result.Diagnostics);
        }

        [Fact]
        public async Task SkillForgeEngine_Promotes_Proposal_To_ActiveSkill()
        {
            var engine = new SkillForgeEngine();
            var stateBefore = await engine.GetStateAsync();
            var firstPending = stateBefore.Proposals.First(p => p.Status == "Pending");

            bool promoted = await engine.PromoteProposalAsync(firstPending.ProposalId);
            Assert.True(promoted);

            var stateAfter = await engine.GetStateAsync();
            var updatedProp = stateAfter.Proposals.First(p => p.ProposalId == firstPending.ProposalId);
            Assert.Equal("Promoted", updatedProp.Status);

            var createdSkill = stateAfter.Skills.FirstOrDefault(s => s.Name == firstPending.SuggestedName);
            Assert.NotNull(createdSkill);
            Assert.True(createdSkill.IsSelfEvolved);
            Assert.True(createdSkill.IsActive);
        }

        [Fact]
        public async Task SkillForgeEngine_Rejects_Proposal()
        {
            var engine = new SkillForgeEngine();
            var state = await engine.GetStateAsync();
            var firstPending = state.Proposals.First(p => p.Status == "Pending");

            bool rejected = await engine.RejectProposalAsync(firstPending.ProposalId);
            Assert.True(rejected);

            var stateAfter = await engine.GetStateAsync();
            var updatedProp = stateAfter.Proposals.First(p => p.ProposalId == firstPending.ProposalId);
            Assert.Equal("Dismissed", updatedProp.Status);
        }

        [Theory]
        [InlineData("valid-skill-name")]
        [InlineData("skill_123")]
        [InlineData("AgentTool")]
        [InlineData("my-custom-skill_v2")]
        public void PathValidator_Allows_ValidSkillNames(string skillName)
        {
            var validator = new Claude4NetPathValidator(_testWorkspace);
            bool isValid = validator.TryGetValidSkillPath(skillName, SkillScope.Local, out string path);

            Assert.True(isValid);
            Assert.False(string.IsNullOrEmpty(path));
            Assert.Contains(Path.Combine(".claude4net", "skills", skillName), path);
        }

        [Theory]
        [InlineData("../evil")]
        [InlineData("..\\evil")]
        [InlineData("../../etc/passwd")]
        [InlineData("C:\\Windows\\System32")]
        [InlineData("nested/skill")]
        [InlineData("nested\\skill")]
        [InlineData("skill with spaces")]
        [InlineData("skill$name")]
        [InlineData("skill.name")]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData(null)]
        public void PathValidator_Rejects_DirectoryTraversal_And_InvalidNames(string? dangerousName)
        {
            var validator = new Claude4NetPathValidator(_testWorkspace);
            bool isValid = validator.TryGetValidSkillPath(dangerousName!, SkillScope.Local, out string path);

            Assert.False(isValid);
            Assert.Equal(string.Empty, path);
        }

        [Theory]
        [InlineData("SKILL.md", true)]
        [InlineData("Tool.cs", true)]
        [InlineData("config.json", true)]
        [InlineData("malware.exe", false)]
        [InlineData("script.bat", false)]
        [InlineData("run.cmd", false)]
        [InlineData("payload.sh", false)]
        [InlineData("evil.dll", false)]
        [InlineData("../escape.txt", false)]
        [InlineData("nested/file.cs", false)]
        public void PathValidator_Validates_FileNames_And_Extensions(string fileName, bool expected)
        {
            var validator = new Claude4NetPathValidator(_testWorkspace);
            bool result = validator.IsValidFileName(fileName);
            Assert.Equal(expected, result);
        }

        [Fact]
        public async Task SkillForgeEngine_SaveSkillAsync_ThrowsSecurityException_OnTraversal()
        {
            var engine = new SkillForgeEngine();
            var evilSkill = new SkillForgeItemDto
            {
                Id = "evil-skill",
                Name = "../../evil-payload",
                Content = "# Evil Payload",
                Scope = SkillScope.Local,
                Kind = SkillFormatKind.Markdown
            };

            await Assert.ThrowsAsync<SecurityException>(() => engine.SaveSkillAsync(evilSkill));
        }

        [Fact]
        public async Task SkillForgeEngine_CreateOrUpdateSkillAsync_SavesToClaude4NetSkillsDirectory()
        {
            var engine = new SkillForgeEngine();
            string skillName = "test-unified-skill";
            string content = "# Test Unified Skill\n\n## Overview\nTesting domain boundary isolation.";

            bool success = await engine.CreateOrUpdateSkillAsync(skillName, SkillScope.Local, content);
            Assert.True(success);

            string expectedPath = Path.Combine(_testWorkspace, ".claude4net", "skills", skillName, "SKILL.md");
            Assert.True(File.Exists(expectedPath));
            Assert.Equal(content, await File.ReadAllTextAsync(expectedPath));
        }

        [Fact]
        public async Task SkillForgeEngine_Syncs_With_SkillRegistryService_SSOT()
        {
            var registry = new SkillRegistryService(_testWorkspace);
            await registry.LoadAsync();

            var engine = new SkillForgeEngine(registry);
            string skillName = "ssot-synced-skill";
            string content = "# SSOT Synced Skill\n\n## Overview\nChecking Single Source of Truth.";

            bool success = await engine.CreateOrUpdateSkillAsync(skillName, SkillScope.Local, content);
            Assert.True(success);

            string skillId = $"skill-local-{skillName}";
            var registered = registry.ResolveSkill(skillId);
            Assert.NotNull(registered);
            Assert.Equal(skillName, registered.DisplayName);
            Assert.Contains(Path.Combine(".claude4net", "skills", skillName, "SKILL.md"), registered.SourcePath);
        }

        [Fact]
        public void SkillForgeEngine_DomainBoundary_Isolates_Legacy_Agents_And_Gemini()
        {
            var validator = new Claude4NetPathValidator(_testWorkspace);

            // Local scope must resolve strictly under .claude4net/skills
            Assert.True(validator.TryGetValidSkillPath("isolated-skill", SkillScope.Local, out string localPath));
            Assert.Contains(Path.Combine(_testWorkspace, ".claude4net", "skills", "isolated-skill"), localPath);
            Assert.DoesNotContain(".agents", localPath);
            Assert.DoesNotContain(".gemini", localPath);

            // Global scope must resolve strictly under ~/.claude4net/skills
            Assert.True(validator.TryGetValidSkillPath("global-isolated-skill", SkillScope.Global, out string globalPath));
            string userProfile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            Assert.Contains(Path.Combine(userProfile, ".claude4net", "skills", "global-isolated-skill"), globalPath);
            Assert.DoesNotContain(".agents", globalPath);
            Assert.DoesNotContain(".gemini", globalPath);
        }
    }
}
