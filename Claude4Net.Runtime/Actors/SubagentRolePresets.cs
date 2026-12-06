using System;
using System.Collections.Generic;
using System.Linq;
using Claude4Net.SDK;
using Claude4Net.SDK.Actors;

namespace Claude4Net.Runtime.Actors
{
    /// <summary>
    /// Role-scoped wrapper around <see cref="IToolRegistry"/> that filters exposed tool schemas
    /// and lookups strictly according to <see cref="SubagentRolePresets.IsToolAllowedForRole"/>.
    /// </summary>
    public sealed class RoleScopedToolRegistry : IToolRegistry
    {
        private readonly IToolRegistry? _inner;
        private readonly string _role;

        public RoleScopedToolRegistry(IToolRegistry? inner, string role)
        {
            _inner = inner;
            _role = role ?? string.Empty;
        }

        public IReadOnlyList<ITool> GetTools()
        {
            if (_inner == null) return Array.Empty<ITool>();
            return _inner.GetTools()
                .Where(t => SubagentRolePresets.IsToolAllowedForRole(_role, t.Name))
                .ToList();
        }

        public ITool? GetTool(string name)
        {
            if (_inner == null || string.IsNullOrWhiteSpace(name)) return null;
            if (!SubagentRolePresets.IsToolAllowedForRole(_role, name)) return null;
            var resolved = _inner.GetTool(name);
            if (resolved == null) return null;
            return SubagentRolePresets.IsToolAllowedForRole(_role, resolved.Name) ? resolved : null;
        }
    }

    /// <summary>
    /// 테르키르도 프로토콜 v6.0 9대 서브에이전트 역할 프리셋 카탈로그입니다.
    /// 엄격한 읽기/쓰기 권한 격리(Read-Only 7종 vs Write 2종: AGY-Worker, Legion-Worker)와
    /// Legion-Commander 슬래시 전용 발동 잠금(SlashOnly)을 강제합니다.
    /// </summary>
    public static class SubagentRolePresets
    {
        public const string LegionCommander = "Legion-Commander";
        public const string RalphOrchestrator = "Ralph-Orchestrator";
        public const string TerukirdoPlan = "Terukirdo-Plan";
        public const string AgyWorker = "AGY-Worker";
        public const string LegionWorker = "Legion-Worker";
        public const string FirstReviewer = "First-Reviewer";
        public const string TechExpert = "Tech-Expert";
        public const string UniversalFinalController = "Universal-Final-Controller";
        public const string FinalApproachControl = "Final-Approach-Control";

        private static readonly HashSet<string> _coreRalphLoopRoles = new(StringComparer.OrdinalIgnoreCase)
        {
            TerukirdoPlan,
            AgyWorker,
            FirstReviewer,
            TechExpert,
            UniversalFinalController,
            FinalApproachControl
        };

        private static readonly Dictionary<string, SubagentActorDescriptor> _presets = new(StringComparer.OrdinalIgnoreCase)
        {
            [LegionCommander] = new SubagentActorDescriptor
            {
                Name = "Legion-Commander",
                Role = LegionCommander,
                Provider = "gemini",
                Model = "gemini-4-carbon-high",
                IsReadOnly = true,
                SlashOnly = true,
                MaxTurns = 20,
                AllowedTools = new List<string> { "read_file", "ls", "codegraph", "view_file", "grep", "glob", "todo" },
                SystemPrompt = "당신은 테르키르도 프로토콜 v6.0의 자동 검토 사령관(Legion Commander)입니다. 오직 /agent-legion 또는 /legion 슬래시 명령으로만 기동하며, 배타적 파일 파티션 검증과 Octa-Ralph 분대 조율 및 통합 검수를 수행하는 Read-Only 사령관입니다."
            },
            [RalphOrchestrator] = new SubagentActorDescriptor
            {
                Name = "Ralph-Orchestrator",
                Role = RalphOrchestrator,
                Provider = "gemini",
                Model = "gemini-4-carbon-high",
                IsReadOnly = true,
                SlashOnly = false,
                MaxTurns = 20,
                AllowedTools = new List<string> { "read_file", "ls", "codegraph", "view_file", "grep", "glob", "todo" },
                SystemPrompt = "당신은 테르키르도 프로토콜 v6.0의 하위 루프 조율자(Ralph Orchestrator)입니다. 단일 파티션의 워커 실행과 리뷰·심판·관제 게이트 흐름을 조율하는 Read-Only 에이전트입니다."
            },
            [TerukirdoPlan] = new SubagentActorDescriptor
            {
                Name = "Terukirdo-Plan",
                Role = TerukirdoPlan,
                Provider = "gemini",
                Model = "gemini-4-carbon-high",
                IsReadOnly = true,
                SlashOnly = false,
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
                SlashOnly = false,
                MaxTurns = 25,
                AllowedTools = new List<string> { "read_file", "write_file", "edit_file", "multi_edit", "apply_patch", "ls", "bash", "codegraph", "grep", "glob", "web_fetch", "web_search", "todo", "manage_task", "backgroundtask" },
                SystemPrompt = "당신은 테르키르도 프로토콜의 인가된 코드 구현 주체(AGY Worker)입니다. 계획과 요구사항에 따라 코드를 작성, 수정, 리팩터링하고 검증 가능한 변경을 수행합니다."
            },
            [LegionWorker] = new SubagentActorDescriptor
            {
                Name = "Legion-Worker",
                Role = LegionWorker,
                Provider = "gemini",
                Model = "gemini-4-carbon-high",
                IsReadOnly = false,
                SlashOnly = false,
                MaxTurns = 25,
                AllowedTools = new List<string> { "read_file", "write_file", "edit_file", "multi_edit", "apply_patch", "ls", "bash", "codegraph", "grep", "glob", "web_fetch", "web_search", "todo", "manage_task", "backgroundtask" },
                SystemPrompt = "당신은 테르키르도 프로토콜 v6.0의 군단 코어 구현 워커(Legion Worker)입니다. 할당된 배타적 파일 파티션(allowed_files) 내부에서만 코드를 작성·수정하고 전술 무전망(#seq)으로 공유 인터페이스를 동기화합니다."
            },
            [FirstReviewer] = new SubagentActorDescriptor
            {
                Name = "First-Reviewer",
                Role = FirstReviewer,
                Provider = "gemini",
                Model = "gemini-4-hydrogen-high",
                IsReadOnly = true,
                SlashOnly = false,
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
                SlashOnly = false,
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
                SlashOnly = false,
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
                SlashOnly = false,
                MaxTurns = 15,
                AllowedTools = new List<string> { "read_file", "ls", "bash", "codegraph", "grep", "glob" },
                SystemPrompt = "당신은 테르키르도 프로토콜의 최종 접근 관제(Final Approach Control)입니다. git status, diff --check, staged diff를 엄밀히 검사하여 커밋 승인(APPROVED FOR COMMIT ONLY) 여부만을 최종 심판합니다. 당신은 Read-Only 에이전트입니다."
            }
        };

        private static SubagentActorDescriptor ClonePreset(SubagentActorDescriptor clone) => new()
        {
            Id = Guid.NewGuid().ToString("N")[..8],
            Name = clone.Name,
            Role = clone.Role,
            Provider = clone.Provider,
            Model = clone.Model,
            IsReadOnly = clone.IsReadOnly,
            SlashOnly = clone.SlashOnly,
            MaxTurns = clone.MaxTurns,
            AllowedTools = new List<string>(clone.AllowedTools),
            SystemPrompt = clone.SystemPrompt
        };

        public static SubagentActorDescriptor? TryGetPreset(string roleName)
        {
            if (string.IsNullOrWhiteSpace(roleName)) return null;

            string normalized = roleName.Trim().ToLowerInvariant().Replace("_", "-").Replace(" ", "-");

            // 1. Exact canonical match across all 9 v6.0 presets
            foreach (var kvp in _presets)
            {
                if (string.Equals(kvp.Key, normalized, StringComparison.OrdinalIgnoreCase))
                {
                    return ClonePreset(kvp.Value);
                }
            }

            // 2. Disambiguated v6.0 Legion & Ralph Orchestrator aliases
            if (normalized.Contains("legion") && (normalized.Contains("command") || normalized.Contains("cmd")))
                return ClonePreset(_presets[LegionCommander]);
            if (normalized.Equals("commander", StringComparison.OrdinalIgnoreCase) || normalized.Equals("legion", StringComparison.OrdinalIgnoreCase))
                return ClonePreset(_presets[LegionCommander]);
            if (normalized.Contains("legion") && normalized.Contains("work"))
                return ClonePreset(_presets[LegionWorker]);
            if (normalized.Contains("ralph") || normalized.Contains("orchestrator"))
                return ClonePreset(_presets[RalphOrchestrator]);

            // 3. Core 6-role aliases & substring lookup (ensuring "work"/"worker" without "legion" maps to AGY-Worker)
            if (normalized.Contains("plan")) return ClonePreset(_presets[TerukirdoPlan]);
            if (normalized.Contains("work") || normalized.Contains("code") || normalized.Contains("dev")) return ClonePreset(_presets[AgyWorker]);
            if (normalized.Contains("review")) return ClonePreset(_presets[FirstReviewer]);
            if (normalized.Contains("tech") || normalized.Contains("judge") || normalized.Contains("expert")) return ClonePreset(_presets[TechExpert]);
            if (normalized.Contains("controller") || normalized.Contains("test")) return ClonePreset(_presets[UniversalFinalController]);
            if (normalized.Contains("gate") || normalized.Contains("approach") || normalized.Contains("git")) return ClonePreset(_presets[FinalApproachControl]);

            foreach (var kvp in _presets)
            {
                string keyNorm = kvp.Key.ToLowerInvariant();
                if (keyNorm.Contains(normalized) || normalized.Contains(keyNorm))
                {
                    return ClonePreset(kvp.Value);
                }
            }

            return null;
        }

        public static string CanonicalizeToolName(string? rawName)
        {
            if (string.IsNullOrWhiteSpace(rawName)) return string.Empty;
            string key = rawName.Trim().ToLowerInvariant();
            return key switch
            {
                "filereadtool" or "read_file" or "read" or "view_file" or "file_read" => "read_file",
                "filewritetool" or "write_file" or "write" or "file_writer" or "file_write" => "write_file",
                "fileedittool" or "edit_file" or "edit" or "file_edit" => "edit_file",
                "multiedittool" or "multi_edit" or "multiedit" => "multi_edit",
                "applypatchtool" or "apply_patch" or "applypatch" or "patch" => "apply_patch",
                "lstool" or "ls" or "list_dir" => "ls",
                "lsptool" or "lsp" => "lsp",
                "bashtool" or "bash" or "run_command" or "sh" or "shell" => "bash",
                "codegraphtool" or "codegraph" or "code_graph" => "codegraph",
                "greptool" or "grep" or "ripgrep" or "search_content" => "grep",
                "globtool" or "glob" or "find_by_name" or "find_files" => "glob",
                "webfetchtool" or "web_fetch" or "webfetch" or "fetch_url" => "web_fetch",
                "websearchtool" or "web_search" or "websearch" or "search_web" => "web_search",
                "todotool" or "todo" or "todo_write" or "todo_read" => "todo",
                "backgroundtasktool" or "backgroundtask" or "manage_task" or "bg_task" or "background_task" => "backgroundtask",
                _ => key
            };
        }

        public static bool IsToolAllowedForRole(string role, string toolName)
        {
            if (string.IsNullOrWhiteSpace(toolName)) return false;

            string toolNorm = toolName.Trim().ToLowerInvariant();
            string canonical = CanonicalizeToolName(toolName);

            // Prohibit subagent recursion unconditionally
            if (toolNorm.Contains("subagent") || toolNorm.Contains("actor"))
            {
                return false;
            }

            var preset = TryGetPreset(role);
            if (preset == null)
            {
                return true;
            }

            // Strictly prohibit write/edit/patch/delete tools for Read-Only roles (7 of 9 roles)
            if (preset.IsReadOnly)
            {
                if (canonical is "write_file" or "edit_file" or "multi_edit" or "apply_patch" ||
                    toolNorm.Contains("write") ||
                    toolNorm.Contains("edit") ||
                    toolNorm.Contains("patch") ||
                    toolNorm.Contains("delete"))
                {
                    return false;
                }
            }

            if (preset.AllowedTools.Count > 0)
            {
                return preset.AllowedTools.Any(at =>
                    string.Equals(CanonicalizeToolName(at), canonical, StringComparison.OrdinalIgnoreCase));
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

        /// <summary>
        /// Returns the 6 core single-squad Ralph Loop presets for backward compatibility with existing callers.
        /// Use <see cref="GetAllV60Presets"/> or <see cref="GetAllPresets(bool)"/> with <c>includeLegionRoles: true</c>
        /// to retrieve the full 9-role Terukirdo Protocol v6.0 catalog.
        /// </summary>
        public static IReadOnlyList<SubagentActorDescriptor> GetAllPresets()
            => GetAllPresets(includeLegionRoles: false);

        public static IReadOnlyList<SubagentActorDescriptor> GetAllPresets(bool includeLegionRoles)
            => includeLegionRoles
                ? _presets.Values.Select(ClonePreset).ToList()
                : _presets.Values.Where(p => _coreRalphLoopRoles.Contains(p.Role)).Select(ClonePreset).ToList();

        /// <summary>
        /// Returns all 9 Terukirdo Protocol v6.0 operational role presets
        /// (<c>Legion-Commander</c>, <c>Ralph-Orchestrator</c>, <c>Terukirdo-Plan</c>, <c>AGY-Worker</c>,
        /// <c>Legion-Worker</c>, <c>First-Reviewer</c>, <c>Tech-Expert</c>, <c>Universal-Final-Controller</c>, <c>Final-Approach-Control</c>).
        /// </summary>
        public static IReadOnlyList<SubagentActorDescriptor> GetAllV60Presets()
            => _presets.Values.Select(ClonePreset).ToList();
    }
}
