# Terukirdo Memory Ledger

> Weighted 4-Tier Memory Architecture aligned with `.agents/rules/documentation.md` and `Terukirdo_Protocol_v6.0.md`. Repository-relative paths only.

---

## 1. Hot Memory (Current Status & Active Invariants)

### Current Status (`2026-12-07` — Branch: `experiment`, `0 Errors / 0 Warnings`, `1,265 / 1,265` Tests Passing)
- **v3.1 Deep Runtime Modernization (`SPEC-20261206-RUNTIME-V31` — `COMPLETED`)**:
  - **Full-Stack Reasoning Effort & Extended Thinking (`Card_1`)**: Added `EffortScope` (`AsyncLocal<string?>`), `AppState.ActiveEffort`, `--effort xhigh` CLI support, `/effort [low|medium|high|xhigh|max|auto]` command, `GeminiProvider` `thinkingLevel` + `maxOutputTokens` scaling (`8192`–`65536`), `ClaudeService` Anthropic Extended Thinking (`thinking.budget_tokens`, `max_tokens = budget_tokens + 8192`, `thinking_delta` -> `ThinkingDelta`, and `signature_delta` preservation before `tool_use`), and `:7836` OpenAI `/v1/chat/completions` `reasoning_effort` validation + concurrency-isolated `EffortScope`.
  - **Hybrid AGY `--conversation` Delta Session & Zero-Duplication Handler Facade (`Card_2`)**: Upgraded stateful `GeminiCliProvider` to capture `conversation_id` from `stream-json` output, resume Turn 2+ via `agy --conversation <id>` with compact delta prompts and automatic cold-bootstrap fallback on non-zero exit or `SetHistory()`, while keeping `:7836` API mode stateless; consolidated 6 duplicated handler classes (`ProviderCommands`, `SystemCommands`, `AgentGoalCommands`, `AgentControlCommands`, `FileCommands`, `SpecVerifyCommands`) into `Claude4Net.Runtime/Handlers/*` SSOT with 1-line thin facades in `Claude4Net.Commands/Handlers/*` (eliminating ~2,300 duplicate lines).
  - **Terukirdo v6.0 9-Role Multi-Turn Actor Engine, Slash-Lock & Tactical Radio (`Card_3` & `Card_4`)**: Expanded `SubagentRolePresets` to all 9 v6.0 roles (`Legion-Commander` `SlashOnly = true`, `Ralph-Orchestrator`, `Terukirdo-Plan`, `AGY-Worker`, `Legion-Worker`, `First-Reviewer`, `Tech-Expert`, `Universal-Final-Controller`, `Final-Approach-Control`; write access strictly limited to `AGY-Worker` and `Legion-Worker`), added `ProviderRegistry.CreateIsolatedProvider` + `RoleScopedToolRegistry` + `SubagentActor.SessionProvider` handle reuse, fixed `SubagentTool` and `WorkerAgentTask` multi-turn tool loops (`MaxTurns`, canonical `tool_result` envelopes, zero duplicate Turn-1 prompts), added `/agent-legion` & `/legion` (`LegionExecutionScope`), added lock-free `#seq` `TacticalRadio` on `SharedContextBlackboard`, and verified end-to-end in `Claude4Net.Tests/RuntimeV31ModernizationTests.cs`.
- **Gemini 4 Carbon Modernization & Terukirdo Protocol v6.0 Baseline (`SPEC-20261206-GEMINI4-CARBON-V6`, commit `4f5f54e`)**:
  - Global defaults (`AppState.ActiveModel`, `SettingsManager`, `SmartRouter`) set to `gemini-4-carbon-high` (2M context), rate-limit recovery to `gemini-4-hydrogen-high` (1M context), all 20 Antigravity CLI `v1.5.23` slugs normalized, and embedded fallback protocol elevated to `v6.0`.

### Active Invariants & Finalized Master Decisions (`확정 결정:`)
- [decision][refs:2][last_verified:2026-12-06] 확정 결정: 추론 강도(`EffortLevel`)는 `low|medium|high|xhigh|max` 5단계로 표준화하고 `EffortScope.Current` (`AsyncLocal`) `??` `AppState.ActiveEffort` `??` 모델 접미사 우선순위로 해석하며, `:7836` API 요청 핸들러는 전역 `AppState.ActiveEffort`를 절대 변이시키지 않고 `EffortScope.Begin(request.ReasoningEffort)`로만 격리 전파한다 (Evidence: `Claude4Net.SDK/EffortScope.cs`, `Claude4Net.Runtime/ApiServer/Claude4NetApiServer.cs`).
- [decision][refs:2][last_verified:2026-12-06] 확정 결정: `GeminiCliProvider`는 `:7836` API 모드(`EmptyToolRegistry`)에서 100% 무상태를 유지하고, CLI/서브에이전트 모드에서는 `stream-json`의 `conversation_id`를 캡처해 2턴부터 `--conversation <id>` 증분 프롬프트만 전송하되 실패 또는 `SetHistory` 호출 시 전체 부트스트랩 프롬프트로 투명 폴백한다 (Evidence: `Claude4Net.Api/GeminiCliProvider.cs`).
- [decision][refs:2][last_verified:2026-12-06] 확정 결정: 6개 명령 핸들러 정본(SSOT)은 `Claude4Net.Runtime.Handlers`에 단일화하고 `Claude4Net.Commands.Handlers`는 1줄 위임 파사드만 유지한다(`SystemCommands.HandleHelp` 제외) (Evidence: `Claude4Net.Commands/Handlers/ProviderCommands.cs`, `Claude4Net.Runtime/Handlers/ProviderCommands.cs`).
- [decision][refs:2][last_verified:2026-12-06] 확정 결정: 인프로세스 서브에이전트 엔진은 9대 `Terukirdo v6.0` 역할을 지원하되 쓰기 권한(`IsReadOnly == false`)은 오직 `AGY-Worker`와 `Legion-Worker` 2종에만 부여하고, `Legion-Commander`는 `LegionExecutionScope`(`/agent-legion` 또는 `/legion` 슬래시 전용) 외부 스폰을 물리 차단하며, 자식 액터는 `CreateIsolatedProvider`로 격리된 전용 `SessionProvider`를 멀티턴 및 Rework 동안 재사용한다 (Evidence: `Claude4Net.Runtime/Actors/SubagentRolePresets.cs`, `Claude4Net.Runtime/Actors/SubagentActorEngine.cs`, `Claude4Net.Runtime/Actors/SubagentTool.cs`).
- [decision][refs:4][last_verified:2026-12-06] 확정 결정: 전역 기본 모델(`AppState.ActiveModel`, `SettingsManager`, `SmartRouter`)을 `gemini-4-carbon-high`로 고정하고, Antigravity CLI `v1.5.23` 공식 20슬러그 정규화 및 레거시 `3.x`/`4.6`/`gpt-oss-120b` 자동 매핑을 유지한다 (Evidence: `Claude4Net.SDK/AppState.cs`, `Claude4Net.Api/GeminiCliProvider.cs`).
- [decision][refs:3][last_verified:2026-12-06] 확정 결정: 무차별 `<NoWarn>`을 금지하고 `0 Warnings` 빌드를 유지하며, `docs/ebook/**`, `Claude4Net.MyPlugins/ImageEngineTool.cs`, `.agents/**`, `AGENTS.md`, `Terukirdo_Protocol_v6.0.md`는 변경 범위에서 제외한다 (Evidence: `Directory.Build.props`, `docs/specs/claude4net_v3_1_runtime_modernization.spec.md`).

### Active Task
- None — `SPEC-20261206-RUNTIME-V31` (`Cards 1–4`) verified (`1,265 / 1,265` All-Pass, `0 Errors, 0 Warnings`, `First Reviewer: PASS`, `Tech Expert: ARCHITECTURALLY ACCEPTABLE`); awaiting Final Approach Control and Master commit instruction on branch `experiment`.

### Known Risks
- Host environment lacks the Python `openai` pip package in `PyManager\python.exe` and exposes a Windows Store `WindowsApps\python.exe` stub (`exit code 9009`), so `OfficialOpenAiSdkBlackBoxIntegrationTests` remains `BLOCKED_ENVIRONMENT` unless `CLAUDE4NET_TEST_PYTHON` points to an interpreter with `openai` installed.
- Pre-existing uncommitted trailing whitespace exists in `.agents/skills/ultimate-make/scripts/validate_spec_lock.py` (outside application C# scope; `.agents/**` is SSOT-protected).

### Open Questions
- None (all 6 architecture decisions for `SPEC-20261206-RUNTIME-V31` bound and approved by Master on `2026-12-06`).

### Next Steps
- Complete Final Approach Control raw Git inspection (`APPROVED FOR COMMIT ONLY`) and await Master commit instruction on branch `experiment`.

---

## 2. Warm Memory (Key Technical Learnings & Domain Insights)

- **Actionable Insight [Anthropic Extended Thinking Multi-Turn Invariants]**: When `thinking: { type: "enabled", budget_tokens: N }` is enabled on `ClaudeService`, gate activation with `!isLegacyNonThinkingModel && (!string.IsNullOrEmpty(explicitEffort) || modelSupportsThinking)` so Claude 3 / 3.5 models never receive `thinking` even when `--effort`/`EffortScope` is set, enforce `max_tokens > budget_tokens` (`budget_tokens + 8192`), map `tool_use` `input_json_delta` chunks by SSE content-block `index`, and prepend `{ type = "thinking", thinking = ..., signature = ... }` BEFORE `text` and `tool_use` in `_messageHistory` (Evidence: `Claude4Net.Api/ClaudeService.cs`).
- **Actionable Insight [Isolated Subagent Providers, Canonical Tool Names & Ephemeral 429 Fallback]**: Never fall back to DI singleton `CreateProvider` inside `SubagentTool`; allocate via `ProviderRegistry.CreateIsolatedProvider(..., new RoleScopedToolRegistry(...))` where `SubagentRolePresets.CanonicalizeToolName` deterministically maps PascalCase DI `ITool.Name` values (`FileReadTool`, `FileWriteTool`, `LsTool` vs `LspTool`) to canonical snake_case tokens without substring false positives. On 429 fallback, use an ephemeral isolated provider with `providerRegistry.GetDefaultModel(fallbackProviderId, preferLarge: true)` and `[PRIOR ACTOR CONTEXT]` without overwriting `actor.SessionProvider` (Evidence: `Claude4Net.Runtime/Actors/SubagentRolePresets.cs`, `Claude4Net.Runtime/Actors/SubagentTool.cs`).
- **Actionable Insight [Gemini 4 Thinking Config & Dynamic Context Window]**: `GeminiProvider` enables `thinkingConfig` (`LOW` / `MEDIUM` / `HIGH`, `includeThoughts = true`) with `EffortScope`-scaled `maxOutputTokens` (`8192`–`65536`), emits `thought: true` parts as `ThinkingDelta`, and resolves `2,000,000` tokens for `carbon`/`pro` vs `1,000,000` tokens for `neon`/`hydrogen`/`flash` (Evidence: `Claude4Net.Api/GeminiProvider.cs`).
- **Actionable Insight [Null-Safe Provider History in `AgentLoop`]**: `ILLMProvider.GetHistory()` may return `null` on unconfigured test doubles (`Mock<ILLMProvider>`). Always guard `(provider.GetHistory()?.Count ?? 0) == 0` before restoring and `provider.GetHistory() ?? Array.Empty<object>()` before persisting conversation history (Evidence: `Claude4Net.Runtime/AgentLoop.cs`).
- **Actionable Insight [Lumen Atomic Frame Renderer & Non-Blocking Windows Input]**: Serialize all terminal writes behind `_renderLock` into a single ANSI buffer clamped to `frame.Width - 1`, escape literal brackets (`Markup.Escape`) in Spectre.Console cells and `/status` tables, and never fall back from `TryReadWindowsEvent` to blocking `Console.ReadKey(true)` in `ConsoleInputManager` (Evidence: `Claude4Net.Cli/Ui/Rendering/LumenTerminalRenderer.cs`, `Claude4Net.Runtime/Handlers/SystemCommands.cs`).
- **Actionable Insight [Spec-Lock Python Gate & Hermes Disassembly Sanitizer]**: Validate Tier 2+ specs via `.agents/skills/ultimate-make/scripts/validate_spec_lock.py` (`exit_code == 0`) prior to coding, and route any binary disassembly exclusively through `scripts/hermes_disasm.py` (`--ignore-rules --reasoning none -t "" --max-turns 1`) so raw x86/x64 mnemonics never enter orchestrator context (Evidence: `scripts/hermes_disasm.py`, `AGENTS.md`).

---

## 3. Cold Memory

- **`2026-12-06` — Gemini 4 Carbon Modernization & Protocol v6.0 (`4f5f54e`)**: Normalized all 20 Antigravity CLI `v1.5.23` slugs, upgraded defaults to `gemini-4-carbon-high` (2M context), elevated `TerukirdoProtocolResolver` to `v6.0`, and verified `1,254 / 1,254` tests passing.
- **`2026-11-02` — Claude4Net v3.0 CLI Parity (4 Pillars) & v2.5 Checkpoint (`928ede9`)**: Shipped headless/print flags, 8 parity tools (`Grep`, `Glob`, `MultiEdit`, `ApplyPatch`, `WebFetch`, `WebSearch`, `Todo`, `BackgroundTask`), real `McpStdioTransport`, session auto-persistence, `@file` mention expansion, and `/mcp`·`/compact`·`/diff`·`/review`·`/init`·`/sessions`·`/todo` commands.
- **`2026-09-04` ~ `2026-09-05` — Decoupled Actor Runtime, AGY Imagen & v2.5 Field Manual**: Delivered `WorkerAgentTask`, `AgentRunObserverHub`, `SharedContextBlackboard`, 6-role `SubagentRolePresets`, 150-turn `/goal` loop, `:7836` OpenAI API hub, native AGY image endpoints, and 8-chapter Field Manual.
- **`2026-08-24` ~ `2026-08-25` — V2 Core 4-Engine Suite & Run Contract CQRS SSOT**: Delivered `FileTransactionManager` (`/undo`), `ThinkingStreamSplitter`, `RoslynCodeGraphEngine`, `SubagentActorEngine`, `AgentRun` 8-state machine, and `Directory.Build.props` zero-warning baseline.

---

## 4. Archived Decisions (Superseded & Anti-Regression Ledger)

- [superseded][refs:1][last_verified:2026-12-06] Duplicating full ~1,500-line command handler bodies across `Claude4Net.Commands/Handlers/*` and `Claude4Net.Runtime/Handlers/*` is superseded by single-source `Claude4Net.Runtime/Handlers/*` implementations and 1-line forwarding facades in `Claude4Net.Commands/Handlers/*` (Evidence: `Claude4Net.Commands/Handlers/ProviderCommands.cs`, `Claude4Net.Runtime/Handlers/ProviderCommands.cs`).
- [superseded][refs:1][last_verified:2026-12-06] Re-serializing full `_conversationHistory` and `[AVAILABLE TOOLS]` on every stateful `GeminiCliProvider` turn and terminating `SubagentTool`/`WorkerAgentTask` after 1 turn on shared DI singleton providers are superseded by hybrid `--conversation <id>` delta sessions and `CreateIsolatedProvider`-backed multi-turn (`MaxTurns`) actor loops (Evidence: `Claude4Net.Api/GeminiCliProvider.cs`, `Claude4Net.Runtime/Actors/SubagentTool.cs`).
- [superseded][refs:1][last_verified:2026-12-06] Standalone `gemini-3.8-flash-*`, `gemini-3.7-flash-*`, `gemini-3.1-pro-*`, `claude-*-4-6-thinking`, and `gpt-oss-120b-*` CLI slugs and human display-name `--model` arguments are retired in Antigravity CLI `v1.5.23`; always emit canonical `v1.5.23` slugs (Evidence: `Claude4Net.Api/GeminiCliProvider.cs`, `docs/harness/multi-engine-dispatch.md`).
- [superseded][refs:1][last_verified:2026-12-06] Custom subagent definitions under `.agents/agents/*` and `define_subagent` are permanently retired (`#1890`) in favor of built-in `TypeName="self"` with `[TERUKIRDO_ROLE: <role>]` (Evidence: `AGENTS.md`).
