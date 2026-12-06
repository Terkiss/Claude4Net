# Current State

다음 세션이 바로 이어가기 위해 필요한 최신 상태만 기록한다. 이 문서는 append-only log가 아니라 rolling snapshot이다.

## Snapshot

- Date: `2026-12-07`
- Focus: Claude4Net v3.1 Deep Runtime Modernization (`SPEC-20261206-RUNTIME-V31` — `COMPLETED`) & Terukirdo Protocol v6.0 Binary-Embedded Manifest Resource (`SPEC-20261207-PROTOCOL-EMBED-V6` — `COMPLETED`)
- Last changed: `Claude4Net.SDK/Claude4Net.SDK.csproj`, `Claude4Net.SDK/Terukirdo/TerukirdoProtocolResolver.cs`, `Claude4Net.Tests/ProtocolEmbeddedBundleTests.cs`, `docs/specs/protocol_v6_embedded_resource.spec.md`, `README.md`, `README.ko.md`, `README.ja.md`, `MEMORY.md`, `docs/handoff/*`, `docs/Terukirdo_Trajectory.txt`
- Last verified: `dotnet build Claude4Net.slnx -c Release` (`0 Errors, 0 Warnings`), `1,268 / 1,268` tests passing (`0 Failed`), `validate_spec_lock.py` (`exit_code == 0`), `git diff --check` (`exit_code == 0`)

## In Progress

- None — `SPEC-20261206-RUNTIME-V31` and `SPEC-20261207-PROTOCOL-EMBED-V6` implementation and verification completed; awaiting Master commit instruction on branch `experiment`.

## Recently Changed

- **Protocol v6.0 Binary-Embedded Resource (`SPEC-20261207-PROTOCOL-EMBED-V6`)**: Embedded the full 1,912-line `Terukirdo_Protocol_v6.0.md` into `Claude4Net.SDK.dll` via `<EmbeddedResource>` (`Claude4Net.SDK.Terukirdo_Protocol_v6.0.md`), added `GetEmbeddedProtocolText()` (`Lazy<string>`), `baseDirectoryOverride` constructor, and `AppContext.BaseDirectory` (`/protocols` and `AGENTS.md`) discovery in `TerukirdoProtocolResolver`, and verified with 3 new tests in `Claude4Net.Tests/ProtocolEmbeddedBundleTests.cs` (`1,268 / 1,268` total tests passing).

- **Card_1 (Full-Stack `EffortLevel`, `EffortScope`, Extended Thinking & `:7836` `reasoning_effort`)**: Added `EffortScope` (`AsyncLocal<string?>`), `AppState.ActiveEffort`, `--effort xhigh` in `CliOptions`, `GeminiProvider` `thinkingLevel` + `maxOutputTokens` scaling (`8192`–`65536`) + `ThinkingDelta`, `ClaudeService` Extended Thinking (`thinking.budget_tokens`, `max_tokens = budget_tokens + 8192`, `thinking_delta`, `signature_delta` preservation before `tool_use`), and `:7836` `ChatCompletionRequest.ReasoningEffort` validation + `EffortScope.Begin(...)` isolation.
- **Card_2 (`GeminiCliProvider` Hybrid `--conversation` Delta Session & Handler SSOT Facade)**: Added `conversation_id` capture, `--conversation <id>` Turn 2+ delta prompts, `--effort` CLI forwarding, and transparent cold-bootstrap fallback on `GeminiCliProvider`; added `/effort` command; unified all 6 duplicated command handlers into `Claude4Net.Runtime.Handlers` with 1-line facades in `Claude4Net.Commands.Handlers`.
- **Card_3 (Terukirdo `v6.0` 9-Role Multi-Turn Actor Engine, Slash-Lock & `TacticalRadio`)**: Expanded `SubagentRolePresets` to 9 roles (`Legion-Commander` `SlashOnly = true`, write access confined strictly to `AGY-Worker` and `Legion-Worker`), added `ProviderRegistry.CreateIsolatedProvider` + `RoleScopedToolRegistry` + `SubagentActor.SessionProvider` handle reuse, upgraded `SubagentTool` and `WorkerAgentTask` to multi-turn `MaxTurns` loops with canonical `tool_result` envelopes, registered `/agent-legion` & `/legion` (`LegionExecutionScope`), and implemented lock-free `#seq` `TacticalRadio` on `SharedContextBlackboard`.
- **Card_4 (`RuntimeV31ModernizationTests` & 4-Tier Memory Sync)**: Added `Claude4Net.Tests/RuntimeV31ModernizationTests.cs` covering `AC-1` through `AC-5` end-to-end and synchronized `MEMORY.md`, `docs/handoff/*`, and `docs/Terukirdo_Trajectory.txt`.

## Next Continuation Point

- Awaiting Master approval for `git commit` on branch `experiment` following Final Approach Control inspection.

## Known Risks

- `OfficialOpenAiSdkBlackBoxIntegrationTests` requires a host Python environment with the `openai` pip package (`CLAUDE4NET_TEST_PYTHON`); on hosts where `PyManager\python.exe` lacks `openai` and `WindowsApps\python.exe` exits `9009`, it is classified `BLOCKED_ENVIRONMENT`.
- `docs/ebook/**`, `Claude4Net.MyPlugins/ImageEngineTool.cs`, and `.agents/**` are preserved untouched per Master's scope boundary.
