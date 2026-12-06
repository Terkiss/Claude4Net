using System;
using System.Collections.Generic;
using System.Linq;
using Claude4Net.SDK.Actors;

namespace Claude4Net.Runtime.Actors
{
    /// <summary>
    /// 테르키르도 프로토콜 v6.0 랄프 루프(Ralph Loop) 6대 표준 서브에이전트 역할 프리셋 카탈로그입니다.
    /// 엄격한 읽기/쓰기 권한 격리(Read-Only vs Write)를 강제합니다.
    /// </summary>
    public static class SubagentRolePresets
    {
        public const string TerukirdoPlan = "Terukirdo-Plan";
        public const string AgyWorker = "AGY-Worker";
        public const string FirstReviewer = "First-Reviewer";
        public const string TechExpert = "Tech-Expert";
        public const string UniversalFinalController = "Universal-Final-Controller";
        public const string FinalApproachControl = "Final-Approach-Control";

        private static readonly Dictionary<string, SubagentActorDescriptor> _presets = new(StringComparer.OrdinalIgnoreCase)
        {
            [TerukirdoPlan] = new SubagentActorDescriptor
            {
                Name = "Terukirdo-Plan",
                Role = TerukirdoPlan,
                Provider = "gemini",
                Model = "gemini-4-carbon-high",
                IsReadOnly = true,
                MaxTurns = 15,
                AllowedTools = new List<string> { "read_file", "ls", "codegraph", "view_file", "grep", "glob", "web_fetch", "web_search", "todo" },
                SystemPrompt = "당신은 테르키르도 프로토콜의 구현계획 수립 에이전트(Terukirdo Plan)입니다. 마일스톤 계획 수립, 파일 영향 범위 분석, Given-When-Then 인수조건 및 태스크 분해를 담당합니다. 당신은 Read-Only 에이전트이며 코드를 직접 수정할 수 없습니다."
            },
            [AgyWorker] = new SubagentActorDescriptor
            {
                Name = "AGY-Worker",
                Role = AgyWorker,
                Provider = "gemini",
                Model = "gemini-4-carbon-high",
                IsReadOnly = false,
                MaxTurns = 25,
                AllowedTools = new List<string> { "read_file", "write_file", "edit_file", "multi_edit", "apply_patch", "ls", "bash", "codegraph", "grep", "glob", "web_fetch", "web_search", "todo", "manage_task", "backgroundtask" },
                SystemPrompt = "당신은 테르키르도 프로토콜의 유일한 코드 구현 주체(AGY Worker)입니다. 계획과 요구사항에 따라 코드를 작성, 수정, 리팩터링하고 검증 가능한 변경을 수행합니다."
            },
            [FirstReviewer] = new SubagentActorDescriptor
            {
                Name = "First-Reviewer",
                Role = FirstReviewer,
                Provider = "gemini",
                Model = "gemini-4-hydrogen-high",
                IsReadOnly = true,
                MaxTurns = 15,
                AllowedTools = new List<string> { "read_file", "ls", "codegraph", "grep", "glob", "web_fetch", "web_search" },
                SystemPrompt = "당신은 테르키르도 프로토콜의 1차 리뷰어(First Reviewer)입니다. 워커가 수정한 코드의 정적 분석, 보안 취약점, 스타일 가이드라인, 엣지 케이스를 감사하며 Finding을 발행합니다. 당신은 Read-Only 에이전트입니다."
            },
            [TechExpert] = new SubagentActorDescriptor
            {
                Name = "Tech-Expert",
                Role = TechExpert,
                Provider = "gemini",
                Model = "gemini-4-carbon-high",
                IsReadOnly = true,
                MaxTurns = 15,
                AllowedTools = new List<string> { "read_file", "ls", "codegraph", "grep", "glob", "web_fetch", "web_search" },
                SystemPrompt = "당신은 테르키르도 프로토콜의 기술 전문가이자 아키텍처 심판(Tech Expert)입니다. 시스템 경계 무결성, 성능, 비기능적 요구사항, 트레이드오프를 엄격히 평가합니다. 당신은 Read-Only 에이전트입니다."
            },
            [UniversalFinalController] = new SubagentActorDescriptor
            {
                Name = "Universal-Final-Controller",
                Role = UniversalFinalController,
                Provider = "gemini",
                Model = "gemini-4-hydrogen-high",
                IsReadOnly = true,
                MaxTurns = 20,
                AllowedTools = new List<string> { "read_file", "ls", "bash", "codegraph", "grep", "glob" },
                SystemPrompt = "당신은 테르키르도 프로토콜의 최종 컨트롤러(Universal Final Controller)입니다. 빌드 스크립트 실행, 100% 단위/통합 테스트 무결성, exit code 0을 검증합니다. 당신은 코드를 수정하지 않는 Read-Only 에이전트입니다."
            },
            [FinalApproachControl] = new SubagentActorDescriptor
            {
                Name = "Final-Approach-Control",
                Role = FinalApproachControl,
                Provider = "gemini",
                Model = "gemini-4-hydrogen-high",
                IsReadOnly = true,
                MaxTurns = 15,
                AllowedTools = new List<string> { "read_file", "ls", "bash", "codegraph", "grep", "glob" },
                SystemPrompt = "당신은 테르키르도 프로토콜의 최종 접근 관제(Final Approach Control)입니다. git status, diff --check, staged diff를 엄밀히 검사하여 커밋 승인(APPROVED FOR COMMIT ONLY) 여부만을 최종 심판합니다. 당신은 Read-Only 에이전트입니다."
            }
        };

        public static SubagentActorDescriptor? TryGetPreset(string roleName)
        {
            if (string.IsNullOrWhiteSpace(roleName)) return null;

            string normalized = roleName.Trim().ToLowerInvariant().Replace("_", "-").Replace(" ", "-");

            // Direct or alias lookup
            foreach (var kvp in _presets)
            {
                string keyNorm = kvp.Key.ToLowerInvariant();
                if (keyNorm == normalized ||
                    keyNorm.Contains(normalized) ||
                    normalized.Contains(keyNorm))
                {
                    var clone = kvp.Value;
                    return new SubagentActorDescriptor
                    {
                        Id = Guid.NewGuid().ToString("N")[..8],
                        Name = clone.Name,
                        Role = clone.Role,
                        Provider = clone.Provider,
                        Model = clone.Model,
                        IsReadOnly = clone.IsReadOnly,
                        MaxTurns = clone.MaxTurns,
                        AllowedTools = new List<string>(clone.AllowedTools),
                        SystemPrompt = clone.SystemPrompt
                    };
                }
            }

            // Common aliases
            if (normalized.Contains("plan")) return TryGetPreset(TerukirdoPlan);
            if (normalized.Contains("work") || normalized.Contains("code") || normalized.Contains("dev")) return TryGetPreset(AgyWorker);
            if (normalized.Contains("review")) return TryGetPreset(FirstReviewer);
            if (normalized.Contains("tech") || normalized.Contains("judge") || normalized.Contains("expert")) return TryGetPreset(TechExpert);
            if (normalized.Contains("controller") || normalized.Contains("test")) return TryGetPreset(UniversalFinalController);
            if (normalized.Contains("gate") || normalized.Contains("approach") || normalized.Contains("git")) return TryGetPreset(FinalApproachControl);

            return null;
        }

        public static bool IsToolAllowedForRole(string role, string toolName)
        {
            var preset = TryGetPreset(role);
            if (preset == null)
            {
                // Default fallback
                return true;
            }

            string toolNorm = toolName.Trim().ToLowerInvariant();

            // Strictly prohibit write/edit/patch tools for Read-Only roles
            if (preset.IsReadOnly)
            {
                if (toolNorm.Contains("write") ||
                    toolNorm.Contains("edit") ||
                    toolNorm.Contains("patch") ||
                    toolNorm.Contains("delete") ||
                    toolNorm.Equals("file_writer") ||
                    toolNorm.Equals("filewritetool") ||
                    toolNorm.Equals("fileedittool"))
                {
                    return false;
                }
            }

            // Prohibit subagent recursion
            if (toolNorm.Contains("subagent") || toolNorm.Contains("actor"))
            {
                return false;
            }

            if (preset.AllowedTools.Count > 0)
            {
                return preset.AllowedTools.Any(at => toolNorm.Contains(at.ToLowerInvariant()) || at.ToLowerInvariant().Contains(toolNorm));
            }

            return true;
        }

        public static string GetFallbackProvider(string? currentProvider)
        {
            if (string.Equals(currentProvider, "alibaba", StringComparison.OrdinalIgnoreCase))
                return "gemini";
            if (string.Equals(currentProvider, "gemini", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(currentProvider, "gemini-cli", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(currentProvider, "antigravity-cli", StringComparison.OrdinalIgnoreCase))
                return "alibaba";
            return "ollama";
        }

        public static IReadOnlyList<SubagentActorDescriptor> GetAllPresets() => _presets.Values.ToList();
    }
}
