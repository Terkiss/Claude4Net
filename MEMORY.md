# Terukirdo Memory Ledger

> Weighted 4-Tier Memory Architecture aligned with `.agents/rules/documentation.md` and `Terukirdo_Protocol_v6.0.md`. Repository-relative paths only.

---

## 1. Hot Memory (Current Status & Active Invariants)

### Current Status (`2026-12-06` — Branch: `experiment`, `0 Errors / 0 Warnings`)
- **Gemini 4 Carbon Modernization & Terukirdo Protocol v6.0 Alignment (`SPEC-20261206-GEMINI4-CARBON-V6`)**:
  - Upgraded global defaults (`AppState.ActiveModel`, `SettingsManager`, `SmartRouter` fallback) to `gemini-4-carbon-high` (2M context) and rate-limit recovery (`SelfHealingService`) to `gemini-4-hydrogen-high` (1M context).
  - Normalized all 20 active Antigravity CLI `v1.5.23` slugs (`gemini-4-carbon-*`, `gemini-4-neon-*`, `gemini-4-hydrogen-*`, `gemini-pro-orchestrator*`, `claude-opus-5-5-*`, `claude-sonnet-5-5-*`) with deterministic remapping for retired `3.x` / `4.6` / `gpt-oss-120b` identifiers across `GeminiCliProvider`, `GeminiProvider`, `ProviderRegistry`, `ApiModelCatalog`, both `ProviderCommands` handlers, `PricingEngine`, and telemetry engines.
  - Elevated `TerukirdoProtocolResolver` embedded core to `v6.0` (`(6, 0, 0)`) and aligned the 6 Ralph Loop `SubagentRolePresets` to `Gemini 4 Carbon` (`Terukirdo-Plan`, `AGY-Worker`, `Tech-Expert`) + `Gemini 4 Hydrogen` (`First-Reviewer`, `Universal-Final-Controller`, `Final-Approach-Control`) with strict `IsReadOnly` isolation.
  - Hardened `AgentLoop` conversation history restore/save against null mock histories; verified `1,254 / 1,254` tests passing (`0 Failed, 0 Skipped`) and `0 Warnings` Release build.
- **v3.0 CLI Parity & v2.5 Decentralized Actor Foundation**:
  - Headless/print CLI flags (`-p`, `--output-format`, `--continue`, `--resume`, `--effort`, `--add-dir`), 8 built-in parity tools (`GrepTool`, `GlobTool`, `MultiEditTool`, `ApplyPatchTool`, `WebFetchTool`, `WebSearchTool`, `TodoTool`, `BackgroundTaskTool`), real `McpStdioTransport`, `@file` mention expansion, and `/mcp`·`/compact`·`/diff`·`/review`·`/init`·`/sessions`·`/todo` slash commands active.

### Active Invariants & Finalized Master Decisions (`확정 결정:`)
- [decision][refs:4][last_verified:2026-12-06] 확정 결정: 전역 기본 모델(`AppState.ActiveModel`, `SettingsManager`, `SmartRouter`)을 `gemini-4-carbon-high`로 고정하고, `ProviderRegistry`의 `gemini`/`antigravity-cli`/`gemini-cli` 기본값을 `Large = gemini-4-carbon-high` (`2,000,000` context) 및 `Small = gemini-4-hydrogen-high`로, `claude` 기본값을 `claude-opus-5-5-high` / `claude-sonnet-5-5-medium`으로 운영한다 (Evidence: `Claude4Net.SDK/AppState.cs`, `Claude4Net.Runtime/ProviderRegistry.cs`).
- [decision][refs:3][last_verified:2026-12-06] 확정 결정: Antigravity CLI `v1.5.23` 공식 20슬러그를 정식 승격하고 레거시 `gemini-3.8-flash*`·`gemini-3.1-pro*`·`claude-*-4-6*`·`gpt-oss-120b*` 요청은 예외 없이 현행 Gemini 4 / Claude 5.5 슬러그로 결정론적 자동 매핑한다 (Evidence: `Claude4Net.Api/GeminiCliProvider.cs`, `Claude4Net.Runtime/ApiServer/ApiModelCatalog.cs`).
- [decision][refs:3][last_verified:2026-12-06] 확정 결정: 런타임 내장 폴백 프로토콜을 `Terukirdo Protocol v6.0` (`(6, 0, 0)`)으로 승격하고 상위 버전(`v6.1+`) 외부 파일 발견 시 바이너리 재컴파일 없이 자동 승격(Auto-Elevation)하며, `docs/ebook/**` 및 `Claude4Net.MyPlugins/ImageEngineTool.cs`(`gemini-3.1-flash-image-preview`)는 변경 범위에서 제외한다 (Evidence: `Claude4Net.SDK/Terukirdo/TerukirdoProtocolResolver.cs`, `docs/specs/gemini4_carbon_modernization.spec.md`).
- [decision][refs:5][last_verified:2026-12-06] 확정 결정: `AgentRun` 8단계 결정론적 상태 전이(`Created -> Planning -> AwaitingApproval -> Executing -> Verifying -> Completed/Rejected/Failed/Cancelled`)로 실행 수명주기를 통일하고 명령 핸들러 SSOT를 `Claude4Net.Commands`로 수렴한다 (Evidence: `Claude4Net.SDK/Run/AgentRunStateTransitionEngine.cs`, `Claude4Net.Commands/CommandRegistry.cs`).
- [decision][refs:3][last_verified:2026-12-06] 확정 결정: 자율 Goal 서브에이전트 위임 작업은 격리 샌드박스(`src/goal(n)/`)에서 수행한 뒤 오케스트레이터가 검증 후 병합(`sandbox-goal-merge`)하며, 코어 런타임은 외부 Python 의존성 0%의 순수 .NET 10 / C# 13 네이티브로 유지한다 (Evidence: `.agents/skills/sandbox-goal-merge/SKILL.md`, `Claude4Net.slnx`).
- [decision][refs:3][last_verified:2026-12-06] 확정 결정: 무차별 `<NoWarn>`을 금지하고 `Directory.Build.props`의 `<NuGetAuditSuppress>`로 특정 CVE만 정밀 억제하여 `0 Warnings` 빌드를 유지하며, 프로바이더 인증은 `api_key.json`(`!login` / `/login`) 및 독립 `ILLMProvider` 구현 클래스를 표준으로 삼는다 (Evidence: `Directory.Build.props`, `Claude4Net.SDK/AuthManager.cs`).
- [constraint][refs:4][last_verified:2026-12-06] 개발자 메타 하네스(`.agents/`, `~/.gemini/`)와 애플리케이션 런타임(`.claude4net/`) 도메인 경계를 절대 혼합하지 않으며, 서브에이전트 쓰기 권한은 오직 `AGY-Worker`(`IsReadOnly == false`)에만 허용한다 (Evidence: `Claude4Net.Runtime/Actors/SubagentRolePresets.cs`, `AGENTS.md`).

### Active Task
- None — `SPEC-20261206-GEMINI4-CARBON-V6` verified (`1,254/1,254` All-Pass); awaiting Master commit instruction.

### Known Risks
- Host environment lacks the Python `openai` pip package in `PyManager\python.exe` and exposes a Windows Store `WindowsApps\python.exe` stub (`exit code 9009`), so `OfficialOpenAiSdkBlackBoxIntegrationTests` is `BLOCKED_ENVIRONMENT` unless `CLAUDE4NET_TEST_PYTHON` points to an environment with `openai` installed.
- Pre-existing uncommitted trailing whitespace exists in `.agents/skills/ultimate-make/scripts/validate_spec_lock.py` (outside application C# scope; `.agents/**` is SSOT-protected).

### Open Questions
- None (all 4 architecture decisions bound and approved by Master on `2026-12-06`).

### Next Steps
- Complete Final Approach Control raw Git inspection and await Master commit instruction on branch `experiment`.

---

## 2. Warm Memory (Key Technical Learnings & Domain Insights)

- **Actionable Insight [Subagent Isolation, Read-Only Role Guard & Recursion Block]**: Spawn child actors with isolated `ILLMProvider` history instances, enforce `MaxRecursionDepth = 1` by stripping `subagents`/`actor` tools, and block `write`/`edit`/`patch`/`delete` tools on all Read-Only roles (`Terukirdo-Plan`, `First-Reviewer`, `Tech-Expert`, `Universal-Final-Controller`, `Final-Approach-Control`) (Evidence: `Claude4Net.Runtime/Actors/SubagentActorEngine.cs`, `Claude4Net.Runtime/Actors/SubagentRolePresets.cs`).
- **Actionable Insight [Gemini 4 Thinking Config & Dynamic Context Window]**: `GeminiProvider` must enable `thinkingConfig` (`LOW` for `-low`, `MEDIUM` for `-medium`/`-med`, `HIGH` for `-high`/`-xhigh`, `includeThoughts = true`) on both `gemini-4*` and `gemini-3*` models, and resolve `2,000,000` tokens for `carbon`/`pro` vs `1,000,000` tokens for `neon`/`hydrogen`/`flash` (Evidence: `Claude4Net.Api/GeminiProvider.cs`).
- **Actionable Insight [Null-Safe Provider History in `AgentLoop`]**: `ILLMProvider.GetHistory()` may return `null` on unconfigured test doubles (`Mock<ILLMProvider>`). Always guard `(provider.GetHistory()?.Count ?? 0) == 0` before restoring and `provider.GetHistory() ?? Array.Empty<object>()` before persisting conversation history (Evidence: `Claude4Net.Runtime/AgentLoop.cs`).
- **Actionable Insight [2-Tier Protocol Auto-Elevation]**: `TerukirdoProtocolResolver` falls back to `EmbeddedProtocolV60` (`v6.0`) in empty directories, loads matching `v6.0` files with `IsElevatedFromFile = false`, and dynamically elevates `v6.1+` files (`IsElevatedFromFile = true`) without recompilation (Evidence: `Claude4Net.SDK/Terukirdo/TerukirdoProtocolResolver.cs`).
- **Actionable Insight [Prompt Cache Prefix Determinism]**: Omit volatile timestamps (`DateTime.Now`) from `SystemPromptBuilder` prefixes and sort tool schemas deterministically (`OrderBy(t => t.Name)`) in `QwenProvider` so multi-thousand-token prefixes hit provider KV caches consistently (Evidence: `Claude4Net.SDK/SystemPromptBuilder.cs`, `Claude4Net.Api/QwenProvider.cs`).
- **Actionable Insight [Lumen Atomic Frame Renderer & Non-Blocking Windows Input]**: Serialize all terminal writes behind `_renderLock` into a single ANSI buffer clamped to `frame.Width - 1`, escape literal brackets (`Markup.Escape`) in Spectre.Console cells (`ThinkingCell`), and never fall back from `TryReadWindowsEvent` to blocking `Console.ReadKey(true)` in `ConsoleInputManager` (Evidence: `Claude4Net.Cli/Ui/Rendering/LumenTerminalRenderer.cs`, `Claude4Net.Cli/Ui/Input/ConsoleInputManager.cs`).
- **Actionable Insight [5-Layer Path Confinement & SSRF Defense]**: Enforce `^[a-zA-Z0-9_-]+$` identifier whitelisting, explicit `~` expansion, `Path.GetFullPath` canonicalization, base-directory `StartsWith` containment, executable extension blocking, and loopback/private-IP SSRF rejection in `WebFetchTool` and `ProviderEndpointPolicy` (Evidence: `Claude4Net.Tools/WebFetchTool.cs`, `Claude4Net.SDK/ProviderEndpointPolicy.cs`).
- **Actionable Insight [AGY Subprocess Reliability & Imagen Pipeline]**: Invoke `agy` with `--print-timeout 15m`, 1x zero-token timeout retry, history rollback on `[Error from agy]:`, and `--output-format json` for `AgyImageGenerationService` artifact harvesting with `OperatingSystem.IsWindowsVersionAtLeast(6, 1)` guards (Evidence: `Claude4Net.Api/GeminiCliProvider.cs`, `Claude4Net.Runtime/Services/AgyImageGenerationService.cs`).
- **Actionable Insight [Spec-Lock Python Gate & Hermes Disassembly Sanitizer]**: Validate Tier 2+ specs via `.agents/skills/ultimate-make/scripts/validate_spec_lock.py` (`exit_code == 0`) prior to coding, and route any binary disassembly exclusively through `scripts/hermes_disasm.py` (`--ignore-rules --reasoning none -t "" --max-turns 1`) so raw x86/x64 mnemonics never enter orchestrator context (Evidence: `scripts/hermes_disasm.py`, `AGENTS.md`).

---

## 3. Cold Memory

- **`2026-11-02` — Claude4Net v3.0 CLI Parity (4 Pillars) & v2.5 Checkpoint (`928ede9`)**: Shipped headless/print flags, 8 parity tools (`Grep`, `Glob`, `MultiEdit`, `ApplyPatch`, `WebFetch`, `WebSearch`, `Todo`, `BackgroundTask`), real `McpStdioTransport`, session auto-persistence, `@file` mention expansion, and `/mcp`·`/compact`·`/diff`·`/review`·`/init`·`/sessions`·`/todo` commands (`CliParityV3Tests` 15/15 pass).
- **`2026-09-05` — AGY Imagen Integration, Mutual Provider Fallback & v2.5 Field Manual**: Connected `/v1/images/generations` and `/v1/images/edits` to native AGY image generation (`ImageGenerationApiTests` 8/8), added `gemini <-> alibaba -> ollama` quota fallback, and authored the 8-chapter Field Manual (`docs/ebook/Claude4Net_Field_Manual.md` and standalone offline HTML reader `docs/ebook/html/index.html`).
- **`2026-09-04` — Decoupled Actor Runtime, Lumen TUI Hardening, `/goal` 150-Turn Loop & `:7836` API Hub**: Implemented `WorkerAgentTask`, `AgentRunObserverHub`, `SharedContextBlackboard`, `SubagentRolePresets` (6 Ralph Loop roles), `SubagentRunCell`, YOLO auto-enter approval, `🎀테르키르도♥ :` assistant label, Alibaba/Qwen `/model` catalog + DashScope cache optimization, mouse-wheel scrolling + 12.5 FPS spinner timer, 150-turn `/goal` loop, and Kestrel `0.0.0.0:7836` OpenAI-compatible hub.
- **`2026-08-24` ~ `2026-08-25` — V2 Core 4-Engine Suite & Run Contract CQRS SSOT**: Delivered `FileTransactionManager` (`/undo` SHA-256 snapshots), `ThinkingStreamSplitter`, `RoslynCodeGraphEngine` (AST + PageRank `codegraph`), `SubagentActorEngine`, `AgentRun` 8-state machine, `CommandRegistry` SSOT, and `Directory.Build.props` zero-warning baseline (`1,074 / 1,074` tests passing).

---

## 4. Archived Decisions (Superseded & Anti-Regression Ledger)

- [superseded][refs:1][last_verified:2026-12-06] Standalone `gemini-3.8-flash-*`, `gemini-3.7-flash-*`, `gemini-3.1-pro-*`, `claude-*-4-6-thinking`, and `gpt-oss-120b-*` CLI slugs and human display-name `--model` arguments (`"Gemini 3.8 Flash (High)"`) are retired in Antigravity CLI `v1.5.23`. Do not emit display names from `GeminiCliProvider.NormalizeAgyModel`; always emit canonical `v1.5.23` slugs (`gemini-4-carbon-*`, `gemini-4-neon-*`, `gemini-4-hydrogen-*`, `gemini-pro-orchestrator*`, `claude-*-5-5-*`) (Evidence: `Claude4Net.Api/GeminiCliProvider.cs`, `docs/harness/multi-engine-dispatch.md`).
- [superseded][refs:1][last_verified:2026-12-06] Custom subagent definitions under `.agents/agents/*` and `define_subagent` are permanently retired (`#1890`) to preserve `86.8%` Turn-1 KV prefix cache sharing (`6.4x` lower uncached input tokens) and anti-abuse immunity. Always dispatch subagents via built-in `TypeName="self"` with `[TERUKIRDO_ROLE: <role>]` and `.agents/skills/terukirdo-roles/` (Evidence: `AGENTS.md`, `docs/archive/legacy-custom-agents-v58/`).
- [superseded][refs:1][last_verified:2026-12-06] Defaulting `AppState.ActiveModel` to `"gemini-3.1-flash-lite-preview"`, `ProviderRegistry` Gemini defaults to `gemini-2.0-flash`/`gemini-1.5-pro`, and `SelfHealingService` rate-limit fallback to `gemini-1.5-flash` is superseded by `gemini-4-carbon-high` (2M flagship default) and `gemini-4-hydrogen-high` (1M high-velocity default/recovery) (Evidence: `Claude4Net.SDK/AppState.cs`, `Claude4Net.Runtime/ProviderRegistry.cs`, `Claude4Net.Runtime/Services/SelfHealingService.cs`).
- [superseded][refs:1][last_verified:2026-12-06] Pinning `SubagentRolePresets.AgyWorker` default provider/model to `alibaba`/`qwen3.8-max` and review roles to `gemini-3.1-pro-high`/`gemini-3.8-flash-high` is superseded by the unified Gemini 4 Carbon + Hydrogen 6-role spine (`alibaba` remains active as mutual fallback via `GetFallbackProvider`) (Evidence: `Claude4Net.Runtime/Actors/SubagentRolePresets.cs`).
- [superseded][refs:1][last_verified:2026-12-06] Embedded fallback protocol versions `v5.4` and `v5.5` are superseded by `EmbeddedProtocolV60` (`v6.0`, `(6, 0, 0)`). `EmbeddedProtocolV54` is retained strictly as a backward-compatible compile-time alias pointing to `EmbeddedProtocolV60` (Evidence: `Claude4Net.SDK/Terukirdo/TerukirdoProtocolResolver.cs`).
