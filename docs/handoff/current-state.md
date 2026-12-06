# Current State

다음 세션이 바로 이어가기 위해 필요한 최신 상태만 기록한다. 이 문서는 append-only log가 아니라 rolling snapshot이다.

## Snapshot

- Date: `2026-12-06`
- Focus: Gemini 4 Carbon Modernization, Antigravity CLI `v1.5.23` 20-Slug Alignment & Terukirdo Protocol `v6.0` Context Synchronization (`SPEC-20261206-GEMINI4-CARBON-V6`)
- Last changed: `Claude4Net.Api/*`, `Claude4Net.SDK/*`, `Claude4Net.Runtime/*`, `Claude4Net.Commands/*`, `Claude4Net.Dashboard*`, `Claude4Net.Tests/*`, `MEMORY.md`, `docs/handoff/*`, `README*.md`
- Last verified: `dotnet build Claude4Net.slnx -c Release` (`0 Errors, 0 Warnings`), `1,254 / 1,254` tests passing (`0 Failed, 0 Skipped`), `validate_spec_lock.py` (`exit_code == 0`), `validate_harness.py` (`exit_code == 0`)

## In Progress

- None — `SPEC-20261206-GEMINI4-CARBON-V6` Ralph Loop verification completed.

## Recently Changed

- **Card_1 (Providers, Catalog, CLI `/model` & Telemetry)**: `GeminiCliProvider.NormalizeAgyModel` now normalizes all 20 Antigravity CLI `v1.5.23` slugs (`gemini-4-carbon-*`, `gemini-4-neon-*`, `gemini-4-hydrogen-*`, `gemini-pro-orchestrator*`, `claude-opus-5-5-*`, `claude-sonnet-5-5-*`) and remaps legacy `3.x`/`4.6`/`gpt-oss-120b` identifiers; `GeminiProvider` supports `gemini-4` `thinkingConfig` (`LOW`/`MEDIUM`/`HIGH`) and `2M` Carbon context limits; `ProviderRegistry`, `ApiModelCatalog`, both `ProviderCommands`, `PricingEngine`, and telemetry engines are synchronized.
- **Card_2 (Defaults, 6-Role Presets, Embedded Protocol `v6.0` & Dashboard)**: `AppState.ActiveModel`, `SettingsManager`, and `SmartRouter` default to `gemini-4-carbon-high`; `SelfHealingService` rate-limit recovery points to `gemini-4-hydrogen-high`; `SubagentRolePresets` aligns all 6 Ralph Loop roles to Gemini 4 Carbon/Hydrogen with strict `IsReadOnly` isolation; `TerukirdoProtocolResolver` embeds `v6.0` `(6, 0, 0)`; `AgentLoop` guards null mock conversation histories; Blazor dashboard badges show `v6.0` and `Gemini-4-Carbon`.
- **Card_3 (Unit & Integration Verification)**: Updated authorized baseline assertions (`SubagentRolePresetTests`, `TerukirdoCoreTests`, `TeruTeruPandasTelemetryTests`, `TerukirdoProtocolResolverTests`, `K031ProviderDescriptorTests`, `K072ProviderPrecedenceTests`, `K093SelfHealingV2Tests`, `OpenAiApiServerTests`, `CliParityV3Tests`) and added `Claude4Net.Tests/Gemini4CarbonModernizationTests.cs`.
- **Card_4 (4-Tier Memory, Handoff & Multilingual READMEs)**: Restructured `MEMORY.md` into Hot/Warm/Cold/Archived tiers and synchronized `docs/handoff/*` plus `README.md`, `README.ko.md`, and `README.ja.md`.

## Next Continuation Point

- Awaiting Master approval for `git commit` on branch `experiment`.

## Known Risks

- `OfficialOpenAiSdkBlackBoxIntegrationTests` requires a host Python environment with the `openai` pip package (`CLAUDE4NET_TEST_PYTHON`); on hosts where `PyManager\python.exe` lacks `openai` and `WindowsApps\python.exe` exits `9009`, it is classified `BLOCKED_ENVIRONMENT`.
- `docs/ebook/**` and `Claude4Net.MyPlugins/ImageEngineTool.cs` (`gemini-3.1-flash-image-preview`) are intentionally preserved untouched per Master's scope boundary.
