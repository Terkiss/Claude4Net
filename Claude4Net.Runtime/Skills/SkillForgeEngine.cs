using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Claude4Net.SDK;
using Claude4Net.SDK.Skills;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Claude4Net.Runtime.Skills
{
    /// <summary>
    /// Claude4Net 스킬 경로 보안 검증기
    /// - 영문자, 숫자, 언더스코어(_), 하이픈(-)만 허용하는 정규식 검증
    /// - 디렉터리 트래버설 및 위험 확장자 방어
    /// - Local: <WorkspaceRoot>/.claude4net/skills/<SkillName>/
    /// - Global: ~/.claude4net/skills/<SkillName>/
    /// </summary>
    public class Claude4NetPathValidator : IPathValidator
    {
        private static readonly Regex SkillNameRegex = new(@"^[a-zA-Z0-9_-]+$", RegexOptions.Compiled);
        private static readonly string[] ForbiddenExtensions = { ".exe", ".bat", ".cmd", ".sh", ".dll" };

        private readonly string? _workspaceRoot;

        public Claude4NetPathValidator(string? workspaceRoot = null)
        {
            _workspaceRoot = workspaceRoot;
        }

        public bool TryGetValidSkillPath(string skillName, SkillScope scope, out string absolutePath)
        {
            absolutePath = string.Empty;

            if (string.IsNullOrWhiteSpace(skillName) || !SkillNameRegex.IsMatch(skillName))
            {
                return false;
            }

            string ws = !string.IsNullOrWhiteSpace(_workspaceRoot)
                ? _workspaceRoot
                : (!string.IsNullOrEmpty(AppState.CurrentCwd) ? AppState.CurrentCwd : Directory.GetCurrentDirectory());

            string basePath = scope == SkillScope.Local
                ? Path.GetFullPath(Path.Combine(ws, ".claude4net", "skills"))
                : Path.GetFullPath(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".claude4net", "skills"));

            string combinedPath = Path.GetFullPath(Path.Combine(basePath, skillName));

            var comparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
            string basePathWithSep = basePath.EndsWith(Path.DirectorySeparatorChar) ? basePath : basePath + Path.DirectorySeparatorChar;

            if (!combinedPath.Equals(basePath, comparison) && !combinedPath.StartsWith(basePathWithSep, comparison))
            {
                return false;
            }

            absolutePath = combinedPath;
            return true;
        }

        public bool IsValidFileName(string fileName)
        {
            if (string.IsNullOrWhiteSpace(fileName) || fileName.Contains("..") || fileName.Contains('/') || fileName.Contains('\\'))
                return false;

            return !ForbiddenExtensions.Any(ext => fileName.EndsWith(ext, StringComparison.OrdinalIgnoreCase));
        }
    }

    /// <summary>
    /// Claude4Net 런타임 스킬 포지 엔진
    /// - Global: Claude4Net 사용자 전역 설정 디렉터리 (~/.claude4net/skills)
    /// - Local: 현재 작업 중인 사용자 프로젝트 디렉터리 (.claude4net/skills)
    /// </summary>
    public class SkillForgeEngine
    {
        private static readonly Lazy<SkillForgeEngine> _shared = new(() => new SkillForgeEngine());
        public static SkillForgeEngine Shared => _shared.Value;

        private readonly ConcurrentDictionary<string, SkillForgeItemDto> _skills = new(StringComparer.OrdinalIgnoreCase);
        private readonly ConcurrentDictionary<string, SkillOptProposalDto> _proposals = new(StringComparer.OrdinalIgnoreCase);
        private readonly ISkillRegistryService? _registryService;
        private readonly IPathValidator _pathValidator;

        public IPathValidator PathValidator => _pathValidator;
        public ISkillRegistryService? RegistryService => _registryService;

        public SkillForgeEngine() : this(null, null)
        {
        }

        public SkillForgeEngine(ISkillRegistryService? registryService) : this(registryService, null)
        {
        }

        public SkillForgeEngine(IPathValidator? pathValidator) : this(null, pathValidator)
        {
        }

        public SkillForgeEngine(ISkillRegistryService? registryService, IPathValidator? pathValidator)
        {
            _registryService = registryService;
            _pathValidator = pathValidator ?? registryService?.PathValidator ?? new Claude4NetPathValidator(GetWorkspaceRoot());

            ScanDiskSkills();
            SeedDefaultSkills();
            SeedDefaultProposals();
        }

        public string GetWorkspaceRoot()
        {
            if (!string.IsNullOrEmpty(AppState.CurrentCwd) && Directory.Exists(AppState.CurrentCwd))
            {
                return AppState.CurrentCwd;
            }

            var dir = new DirectoryInfo(Directory.GetCurrentDirectory());
            while (dir != null)
            {
                if (Directory.Exists(Path.Combine(dir.FullName, ".claude4net")) ||
                    File.Exists(Path.Combine(dir.FullName, "Claude4Net.slnx")) ||
                    File.Exists(Path.Combine(dir.FullName, "Claude4Net.sln")))
                {
                    return dir.FullName;
                }
                dir = dir.Parent;
            }

            return Directory.GetCurrentDirectory();
        }

        public void ScanDiskSkills()
        {
            try
            {
                string ws = GetWorkspaceRoot();

                // 1. Scan Local Workspace Skills (.claude4net/skills)
                string localSkillsDir = Path.Combine(ws, ".claude4net", "skills");
                if (Directory.Exists(localSkillsDir))
                {
                    foreach (var dir in Directory.GetDirectories(localSkillsDir))
                    {
                        string skillName = Path.GetFileName(dir);
                        if (!_pathValidator.TryGetValidSkillPath(skillName, SkillScope.Local, out _))
                        {
                            continue;
                        }

                        string skillMd = Path.Combine(dir, "SKILL.md");
                        string toolCs = Path.Combine(dir, "Tool.cs");

                        if (File.Exists(skillMd))
                        {
                            string content = File.ReadAllText(skillMd);
                            string desc = ExtractDescription(content, skillName);
                            var item = new SkillForgeItemDto
                            {
                                Id = "skill-local-" + skillName.ToLowerInvariant(),
                                Name = skillName,
                                Description = desc,
                                Scope = SkillScope.Local,
                                Kind = SkillFormatKind.Markdown,
                                FilePath = Path.GetRelativePath(ws, skillMd),
                                Content = content,
                                BenchmarkScore = 96.5,
                                IsSelfEvolved = false,
                                IsActive = true,
                                LastModified = File.GetLastWriteTimeUtc(skillMd)
                            };
                            _skills[item.Id] = item;
                        }
                        else if (File.Exists(toolCs))
                        {
                            string content = File.ReadAllText(toolCs);
                            var item = new SkillForgeItemDto
                            {
                                Id = "skill-local-" + skillName.ToLowerInvariant(),
                                Name = skillName,
                                Description = $"{skillName} Roslyn C# Dynamic Tool",
                                Scope = SkillScope.Local,
                                Kind = SkillFormatKind.RoslynCSharp,
                                FilePath = Path.GetRelativePath(ws, toolCs),
                                Content = content,
                                BenchmarkScore = 99.0,
                                IsSelfEvolved = true,
                                IsActive = true,
                                LastModified = File.GetLastWriteTimeUtc(toolCs)
                            };
                            _skills[item.Id] = item;
                        }
                    }
                }

                // 2. Scan Global Runtime Skills (~/.claude4net/skills)
                string globalSkillsDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".claude4net", "skills");
                if (Directory.Exists(globalSkillsDir))
                {
                    foreach (var dir in Directory.GetDirectories(globalSkillsDir))
                    {
                        string skillName = Path.GetFileName(dir);
                        if (!_pathValidator.TryGetValidSkillPath(skillName, SkillScope.Global, out _))
                        {
                            continue;
                        }

                        string skillMd = Path.Combine(dir, "SKILL.md");
                        string toolCs = Path.Combine(dir, "Tool.cs");

                        if (File.Exists(skillMd))
                        {
                            string content = File.ReadAllText(skillMd);
                            string desc = ExtractDescription(content, skillName);
                            var item = new SkillForgeItemDto
                            {
                                Id = "skill-global-" + skillName.ToLowerInvariant(),
                                Name = skillName,
                                Description = desc,
                                Scope = SkillScope.Global,
                                Kind = SkillFormatKind.Markdown,
                                FilePath = skillMd,
                                Content = content,
                                BenchmarkScore = 97.5,
                                IsSelfEvolved = false,
                                IsActive = true,
                                LastModified = File.GetLastWriteTimeUtc(skillMd)
                            };
                            _skills[item.Id] = item;
                        }
                        else if (File.Exists(toolCs))
                        {
                            string content = File.ReadAllText(toolCs);
                            var item = new SkillForgeItemDto
                            {
                                Id = "skill-global-" + skillName.ToLowerInvariant(),
                                Name = skillName,
                                Description = $"{skillName} Roslyn C# Dynamic Tool",
                                Scope = SkillScope.Global,
                                Kind = SkillFormatKind.RoslynCSharp,
                                FilePath = toolCs,
                                Content = content,
                                BenchmarkScore = 98.0,
                                IsSelfEvolved = false,
                                IsActive = true,
                                LastModified = File.GetLastWriteTimeUtc(toolCs)
                            };
                            _skills[item.Id] = item;
                        }
                    }
                }
            }
            catch
            {
            }
        }

        private void SeedDefaultSkills()
        {
            var defaultSkills = new List<SkillForgeItemDto>
            {
                    new()
                    {
                        Id = "skill-local-implement-feature",
                        Name = "implement-feature",
                        Description = "Autonomous feature implementation and verification",
                        Scope = SkillScope.Local,
                        Kind = SkillFormatKind.Markdown,
                        FilePath = ".claude4net/skills/implement-feature/SKILL.md",
                        Content = "# Implement Feature Skill\n\n## Overview\nImplements requested features with unit tests and verification.",
                        BenchmarkScore = 97.0,
                        IsSelfEvolved = false,
                        IsActive = true,
                        LastModified = DateTime.UtcNow
                    },
                    new()
                    {
                        Id = "skill-local-design-ui",
                        Name = "design-ui",
                        Description = "UI/UX component design and styling guideline",
                        Scope = SkillScope.Local,
                        Kind = SkillFormatKind.Markdown,
                        FilePath = ".claude4net/skills/design-ui/SKILL.md",
                        Content = "# Design UI Skill\n\n## Overview\nDesigns modern reactive UI components.",
                        BenchmarkScore = 96.0,
                        IsSelfEvolved = false,
                        IsActive = true,
                        LastModified = DateTime.UtcNow
                    },
                    new()
                    {
                        Id = "skill-local-roslyn-tool-synthesizer",
                        Name = "roslyn-tool-synthesizer",
                        Description = "Dynamic C# Roslyn tool synthesis and compilation",
                        Scope = SkillScope.Local,
                        Kind = SkillFormatKind.RoslynCSharp,
                        FilePath = ".claude4net/skills/roslyn-tool-synthesizer/Tool.cs",
                        Content = "using System;\n\npublic class DynamicToolSynthesizer\n{\n    public static string Run() => \"Synthesizer ready\";\n}",
                        BenchmarkScore = 98.5,
                        IsSelfEvolved = true,
                        IsActive = true,
                        LastModified = DateTime.UtcNow
                    },
                    new()
                    {
                        Id = "skill-local-sandbox-goal-merge",
                        Name = "sandbox-goal-merge",
                        Description = "Manage isolated subagent sandbox goals and orchestrate safe verified merge pipelines into main project src/",
                        Scope = SkillScope.Local,
                        Kind = SkillFormatKind.Markdown,
                        FilePath = ".claude4net/skills/sandbox-goal-merge/SKILL.md",
                        Content = "# Sandbox Goal & Merge Orchestration Protocol\n\n## Overview\nManages isolated sandbox goals (src/goal(n)/) and merges them into main src/ with 0-defect verification.",
                        BenchmarkScore = 99.0,
                        IsSelfEvolved = false,
                        IsActive = true,
                        LastModified = DateTime.UtcNow
                    }
                };

            foreach (var s in defaultSkills)
            {
                _skills.TryAdd(s.Id, s);
            }
        }

        private static string ExtractDescription(string content, string defaultName)
        {
            var lines = content.Split('\n');
            foreach (var line in lines)
            {
                var trimmed = line.Trim();
                if (trimmed.StartsWith("description:", StringComparison.OrdinalIgnoreCase))
                {
                    return trimmed.Substring("description:".Length).Trim(' ', '"', '\'');
                }
                if (trimmed.StartsWith("## Overview", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }
                if (trimmed.Length > 10 && !trimmed.StartsWith("#") && !trimmed.StartsWith("---"))
                {
                    return trimmed.Length > 60 ? trimmed.Substring(0, 57) + "..." : trimmed;
                }
            }
            return $"{defaultName} Agent Skill";
        }

        private void SeedDefaultProposals()
        {
            var defaultProposals = new List<SkillOptProposalDto>
            {
                new()
                {
                    ProposalId = "PROP-202608-01",
                    SuggestedName = "alibaba-qwen-token-optimizer",
                    IntentPattern = "Alibaba Cloud Qwen 3.8 / Coding Plan token stream optimization",
                    TargetSkillId = "skill-implement-feature",
                    Rationale = "Detected 38.5% redundant prompt tokens during multi-turn coding plan iterations. Suggests applying compressed delta context.",
                    ProposedContent = "# Alibaba Qwen Token Optimizer Skill\n\n## Directives\n- Stream chunks using IncrementalJsonStreamParser\n- Compress repeating diffs with line-based patch headers",
                    Kind = SkillFormatKind.Markdown,
                    TokensSavedPct = 38.5,
                    LatencyReductionPct = 24.2,
                    BenchmarkPassRate = 98.8,
                    Status = "Pending"
                },
                new()
                {
                    ProposalId = "PROP-202608-02",
                    SuggestedName = "teruterupandas-simd-resampler",
                    IntentPattern = "High-throughput 10,000 req/sec telemetry time-series bucketing",
                    TargetSkillId = "skill-roslyn-tool-synthesizer",
                    Rationale = "Replaces LINQ groupby with TeruTeruPandas DateTimeResampler for 4.2x faster calendar tile aggregation.",
                    ProposedContent = @"using System;

public class TeruTeruSimdResampler
{
    public static double CalculateAggregateRate(long[] tokens, int durationSec)
    {
        long sum = 0;
        for (int i = 0; i < tokens.Length; i++) sum += tokens[i];
        return durationSec > 0 ? (double)sum / durationSec : 0;
    }
}",
                    Kind = SkillFormatKind.RoslynCSharp,
                    TokensSavedPct = 12.0,
                    LatencyReductionPct = 42.5,
                    BenchmarkPassRate = 99.6,
                    Status = "Pending"
                }
            };

            foreach (var p in defaultProposals)
            {
                _proposals[p.ProposalId] = p;
            }
        }

        public Task<SkillForgeStateDto> GetStateAsync(CancellationToken ct = default)
        {
            ScanDiskSkills();

            if (_registryService != null)
            {
                var regSkills = _registryService.ListSkills();
                foreach (var reg in regSkills)
                {
                    if (!_skills.ContainsKey(reg.Id))
                    {
                        var kind = reg.SourcePath.EndsWith(".cs", StringComparison.OrdinalIgnoreCase)
                            ? SkillFormatKind.RoslynCSharp
                            : SkillFormatKind.Markdown;
                        var scope = (reg.SourcePath.StartsWith("~") || (!Path.IsPathRooted(reg.SourcePath) && reg.SourcePath.Contains(".claude4net")))
                            ? SkillScope.Local
                            : (reg.SourcePath.Contains(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile)) ? SkillScope.Global : SkillScope.Local);

                        string content = File.Exists(reg.SourcePath) ? File.ReadAllText(reg.SourcePath) : string.Empty;

                        _skills[reg.Id] = new SkillForgeItemDto
                        {
                            Id = reg.Id,
                            Name = reg.DisplayName,
                            Description = reg.Description,
                            Scope = scope,
                            Kind = kind,
                            FilePath = reg.SourcePath,
                            Content = content,
                            BenchmarkScore = (reg.Metrics.SuccessCount + reg.Metrics.FailureCount) > 0 ? (reg.Metrics.SuccessCount * 100.0 / (reg.Metrics.SuccessCount + reg.Metrics.FailureCount)) : 95.0,
                            IsSelfEvolved = false,
                            IsActive = true,
                            LastModified = reg.Metrics.LastUsed ?? DateTime.UtcNow
                        };
                    }
                }
            }

            var skillList = _skills.Values.OrderByDescending(s => s.LastModified).ToList();
            var proposalList = _proposals.Values.OrderByDescending(p => p.ProposedAt).ToList();

            var state = new SkillForgeStateDto
            {
                TotalActiveSkills = skillList.Count(s => s.IsActive),
                SelfEvolvedCount = skillList.Count(s => s.IsSelfEvolved),
                AvgBenchmarkScore = skillList.Any() ? skillList.Average(s => s.BenchmarkScore) : 95.0,
                PendingProposalsCount = proposalList.Count(p => p.Status == "Pending"),
                Skills = skillList,
                Proposals = proposalList
            };

            return Task.FromResult(state);
        }

        public Task<CompilationResultDto> CompileCSharpSkillAsync(string sourceCode, CancellationToken ct = default)
        {
            var sw = System.Diagnostics.Stopwatch.StartNew();
            var syntaxTree = CSharpSyntaxTree.ParseText(sourceCode);

            var assemblyName = "SkillAssembly_" + Guid.NewGuid().ToString("N")[..8];
            var references = new List<MetadataReference>
            {
                MetadataReference.CreateFromFile(typeof(object).Assembly.Location),
                MetadataReference.CreateFromFile(typeof(Console).Assembly.Location),
                MetadataReference.CreateFromFile(typeof(System.Linq.Enumerable).Assembly.Location),
                MetadataReference.CreateFromFile(typeof(Task).Assembly.Location),
                MetadataReference.CreateFromFile(Assembly.Load("System.Runtime").Location)
            };

            var compilation = CSharpCompilation.Create(
                assemblyName,
                new[] { syntaxTree },
                references,
                new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

            using var ms = new MemoryStream();
            var emitResult = compilation.Emit(ms);
            sw.Stop();

            var result = new CompilationResultDto
            {
                Success = emitResult.Success,
                AssemblyName = assemblyName,
                ElapsedMs = sw.Elapsed.TotalMilliseconds,
                Diagnostics = emitResult.Diagnostics
                    .Where(d => d.Severity == DiagnosticSeverity.Error || d.Severity == DiagnosticSeverity.Warning)
                    .Select(d => $"[{d.Severity}] {d.Id}: {d.GetMessage()}")
                    .ToList()
            };

            return Task.FromResult(result);
        }

        public async Task<bool> CreateOrUpdateSkillAsync(string skillName, SkillScope scope, string content, CancellationToken ct = default)
        {
            if (!_pathValidator.TryGetValidSkillPath(skillName, scope, out var skillPath))
            {
                throw new SecurityException($"Invalid skill name or traversal attempt detected: {skillName}");
            }

            string fileName = "SKILL.md";
            string filePath = Path.Combine(skillPath, fileName);

            Directory.CreateDirectory(skillPath);
            await File.WriteAllTextAsync(filePath, content, ct);

            string ws = GetWorkspaceRoot();
            string skillId = $"skill-{scope.ToString().ToLowerInvariant()}-{skillName.ToLowerInvariant()}";
            var item = new SkillForgeItemDto
            {
                Id = skillId,
                Name = skillName,
                Description = ExtractDescription(content, skillName),
                Scope = scope,
                Kind = SkillFormatKind.Markdown,
                FilePath = scope == SkillScope.Local ? Path.GetRelativePath(ws, filePath) : $"~/.claude4net/skills/{skillName}/{fileName}",
                Content = content,
                BenchmarkScore = 96.0,
                IsActive = true,
                LastModified = DateTime.UtcNow
            };
            _skills[item.Id] = item;

            _registryService?.RegisterSkill(new SkillRegistryRecord
            {
                Id = item.Id,
                DisplayName = item.Name,
                SourcePath = item.FilePath,
                Description = item.Description,
                Metadata = new Dictionary<string, string>
                {
                    ["Kind"] = item.Kind.ToString(),
                    ["Scope"] = item.Scope.ToString(),
                    ["IsGlobal"] = (scope == SkillScope.Global).ToString().ToLowerInvariant()
                }
            });

            return true;
        }

        public async Task<bool> SaveSkillAsync(SkillForgeItemDto skill, CancellationToken ct = default)
        {
            if (skill == null || string.IsNullOrWhiteSpace(skill.Name)) return false;

            string cleanName = skill.Name.Trim();
            if (cleanName.EndsWith(".md", StringComparison.OrdinalIgnoreCase)) cleanName = cleanName[..^3];
            else if (cleanName.EndsWith(".cs", StringComparison.OrdinalIgnoreCase)) cleanName = cleanName[..^3];
            skill.Name = cleanName;

            if (!_pathValidator.TryGetValidSkillPath(cleanName, skill.Scope, out string targetDir))
            {
                throw new SecurityException($"Invalid skill name or traversal attempt detected: {skill.Name}");
            }

            if (skill.Kind == SkillFormatKind.RoslynCSharp)
            {
                var comp = await CompileCSharpSkillAsync(skill.Content, ct);
                skill.Diagnostics = comp.Diagnostics;
                skill.BenchmarkScore = comp.Success ? 98.0 : 60.0;
            }

            skill.LastModified = DateTime.UtcNow;
            _skills[skill.Id] = skill;

            // Sync to physical disk
            try
            {
                Directory.CreateDirectory(targetDir);
                string fileName = skill.Kind == SkillFormatKind.RoslynCSharp ? "Tool.cs" : "SKILL.md";
                string fullPath = Path.Combine(targetDir, fileName);
                await File.WriteAllTextAsync(fullPath, skill.Content, ct);

                string ws = GetWorkspaceRoot();
                skill.FilePath = skill.Scope == SkillScope.Local
                    ? Path.GetRelativePath(ws, fullPath)
                    : $"~/.claude4net/skills/{cleanName}/{fileName}";

                _registryService?.RegisterSkill(new SkillRegistryRecord
                {
                    Id = skill.Id,
                    DisplayName = skill.Name,
                    SourcePath = skill.FilePath,
                    Description = skill.Description,
                    Metadata = new Dictionary<string, string>
                    {
                        ["Kind"] = skill.Kind.ToString(),
                        ["Scope"] = skill.Scope.ToString(),
                        ["IsGlobal"] = (skill.Scope == SkillScope.Global).ToString().ToLowerInvariant()
                    }
                });
            }
            catch (SecurityException)
            {
                throw;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[SkillForge] Save to disk error: {ex.Message}");
            }

            return true;
        }

        public async Task<bool> PromoteProposalAsync(string proposalId, CancellationToken ct = default)
        {
            if (!_proposals.TryGetValue(proposalId, out var proposal)) return false;

            proposal.Status = "Promoted";

            var newSkill = new SkillForgeItemDto
            {
                Id = "skill-" + Guid.NewGuid().ToString("N")[..8],
                Name = proposal.SuggestedName,
                Description = proposal.Rationale,
                Scope = SkillScope.Local,
                Kind = proposal.Kind,
                Content = proposal.ProposedContent,
                BenchmarkScore = proposal.BenchmarkPassRate,
                IsSelfEvolved = true,
                IsActive = true
            };

            await SaveSkillAsync(newSkill, ct);
            return true;
        }

        public Task<bool> RejectProposalAsync(string proposalId, CancellationToken ct = default)
        {
            if (_proposals.TryGetValue(proposalId, out var proposal))
            {
                proposal.Status = "Dismissed";
                return Task.FromResult(true);
            }
            return Task.FromResult(false);
        }
    }
}
