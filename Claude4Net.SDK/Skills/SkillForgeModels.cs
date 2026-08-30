using System;
using System.Collections.Generic;

namespace Claude4Net.SDK.Skills
{
    /// <summary>
    /// 스킬 형식 (Markdown 지침 vs Roslyn C# 코드)
    /// </summary>
    public enum SkillFormatKind
    {
        Markdown,
        RoslynCSharp
    }

    /// <summary>
    /// 스킬 적용 범위 (로컬 프로젝트 vs 글로벌 유저)
    /// </summary>
    public enum SkillScope
    {
        Local,
        Global
    }

    /// <summary>
    /// Path validation interface for skill names, scopes, and files.
    /// </summary>
    public interface IPathValidator
    {
        /// <summary>
        /// 주어진 스킬 이름과 스코프가 유효한지 검사하고 절대 경로를 반환합니다.
        /// </summary>
        bool TryGetValidSkillPath(string skillName, SkillScope scope, out string absolutePath);

        /// <summary>
        /// 파일 이름의 유효성을 검사합니다.
        /// </summary>
        bool IsValidFileName(string fileName);
    }

    /// <summary>
    /// Dynamic Skill Forge에서 관리되는 스킬 DTO
    /// </summary>
    public class SkillForgeItemDto
    {
        public string Id { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public SkillScope Scope { get; set; } = SkillScope.Local;
        public SkillFormatKind Kind { get; set; } = SkillFormatKind.Markdown;
        public string FilePath { get; set; } = string.Empty;
        public string Content { get; set; } = string.Empty;
        public double BenchmarkScore { get; set; } = 95.0; // 0.0 ~ 100.0%
        public bool IsSelfEvolved { get; set; }
        public bool IsActive { get; set; } = true;
        public DateTime LastModified { get; set; } = DateTime.UtcNow;
        public List<string> Diagnostics { get; set; } = new();
    }

    /// <summary>
    /// SkillOpt 트랙잭토리 마이닝 제안 항목 DTO
    /// </summary>
    public class SkillOptProposalDto
    {
        public string ProposalId { get; set; } = string.Empty;
        public string SuggestedName { get; set; } = string.Empty;
        public string IntentPattern { get; set; } = string.Empty;
        public string TargetSkillId { get; set; } = string.Empty;
        public string Rationale { get; set; } = string.Empty;
        public string ProposedContent { get; set; } = string.Empty;
        public SkillFormatKind Kind { get; set; } = SkillFormatKind.Markdown;
        public double TokensSavedPct { get; set; } = 35.0;
        public double LatencyReductionPct { get; set; } = 22.0;
        public double BenchmarkPassRate { get; set; } = 98.5;
        public string Status { get; set; } = "Pending"; // "Pending", "Promoted", "Dismissed"
        public DateTime ProposedAt { get; set; } = DateTime.UtcNow;
    }

    /// <summary>
    /// Roslyn 인메모리 컴파일 결과 DTO
    /// </summary>
    public class CompilationResultDto
    {
        public bool Success { get; set; }
        public string AssemblyName { get; set; } = string.Empty;
        public List<string> Diagnostics { get; set; } = new();
        public double ElapsedMs { get; set; }
    }

    /// <summary>
    /// 전체 Skill Forge 관제 상태 DTO
    /// </summary>
    public class SkillForgeStateDto
    {
        public int TotalActiveSkills { get; set; }
        public int SelfEvolvedCount { get; set; }
        public double AvgBenchmarkScore { get; set; }
        public int PendingProposalsCount { get; set; }
        public List<SkillForgeItemDto> Skills { get; set; } = new();
        public List<SkillOptProposalDto> Proposals { get; set; } = new();
    }
}
