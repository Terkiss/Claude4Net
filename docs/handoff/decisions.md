# Decisions

현재 유효하지만 아직 domain docs로 옮기지 않았거나, 다음 작업에서 바로 참고해야 하는 확정 결정만 기록한다. 이 문서는 영구 결정 로그가 아니라 rolling snapshot이다.

## Active Decisions

### Decision: Gemini 4 Carbon Default Spine & 6-Role Preset Alignment

- Status: active
- Target doc: `docs/V2_Architecture_Spec.md`
- Insert section: Provider & Subagent Routing
- Related doc: `docs/specs/gemini4_carbon_modernization.spec.md`
- Reason: Align C# runtime defaults and subagent role presets with Antigravity CLI `v1.5.23` and Terukirdo Protocol `v6.0`.

#### Content

- `확정 결정:` Set `AppState.ActiveModel`, `SettingsManager` default fallback, and `SmartRouter` fallback to `gemini-4-carbon-high`, `ProviderRegistry` Gemini/Antigravity defaults to `Large = gemini-4-carbon-high` (`2,000,000` context) and `Small = gemini-4-hydrogen-high`, Claude defaults to `claude-opus-5-5-high` / `claude-sonnet-5-5-medium`, `SelfHealingService` `RateLimit` suggestion to `gemini-4-hydrogen-high`, and `SubagentRolePresets` to Carbon (`Terukirdo-Plan`, `AGY-Worker`, `Tech-Expert`) + Hydrogen (`First-Reviewer`, `Universal-Final-Controller`, `Final-Approach-Control`) while keeping `AGY-Worker` as the sole `IsReadOnly == false` role and retaining `gemini <-> alibaba -> ollama` mutual fallback.

### Decision: Antigravity CLI v1.5.23 20-Slug Normalization & Legacy Remapping

- Status: active
- Target doc: `docs/harness/multi-engine-dispatch.md`
- Insert section: Runtime Slug Normalization
- Related doc: `docs/specs/gemini4_carbon_modernization.spec.md`
- Reason: Prevent retired `3.x` / `4.6` / `gpt-oss-120b` slugs or display strings from failing against `agy --model` while keeping backward compatibility for external OpenAI API clients.

#### Content

- `확정 결정:` Normalize all 20 active Antigravity CLI `v1.5.23` slugs, `antigravity/`·`agy/` prefixes, and display names to canonical slugs in `GeminiCliProvider.NormalizeAgyModel`, deterministically remap retired `3.1-pro*` -> `gemini-4-carbon-*`, `3.8/3.7/3.6/3.5-flash*` -> `gemini-4-hydrogen-*`, `claude-*-4-6*` -> `claude-*-5-5-high`, and `gpt-oss-120b*` -> `gemini-4-neon-*`, and update directly affected unit test baseline assertions.

### Decision: Embedded Terukirdo Protocol v6.0 Elevation & Ebook/Image Exclusion Boundary

- Status: active
- Target doc: `README.md`
- Insert section: Overview & Architecture
- Related doc: `docs/specs/gemini4_carbon_modernization.spec.md`
- Reason: Synchronize embedded runtime protocol, Blazor dashboard badges, 4-tier `MEMORY.md`, and multilingual `README*.md` to `v6.0` without altering historical Field Manual or image-generation plugin endpoints.

#### Content

- `확정 결정:` Elevate `TerukirdoProtocolResolver` embedded core to `v6.0` (`(6, 0, 0)`, keeping `EmbeddedProtocolV54` as a backward-compatible constant alias), restructure `MEMORY.md` to the Weighted 4-Tier Architecture, update `docs/handoff/*` and `README.md`/`README.ko.md`/`README.ja.md`, and strictly exclude `docs/ebook/**` and `Claude4Net.MyPlugins/ImageEngineTool.cs` (`gemini-3.1-flash-image-preview`) from modification.

## Rules

- 사용자 발화나 합의로 확정된 결정만 기록한다.
- 추정이나 질문은 이 문서에 쓰지 않는다.
- 순수 제안은 `docs/handoff/next-actions.md` 또는 `docs/handoff/open-questions.md`에 둔다.
- `active`: 다음 작업에서 바로 참고해야 하는 확정 결정.
- `pending-domain-insert`: domain docs로 옮길 후보지만 아직 이동 승인이 없는 확정 결정.
- `approved-to-move`: 사용자가 domain docs 반영을 승인한 확정 결정.
- `moved` 또는 `superseded`: 오래 남기지 않고 정리 대상이다.
- Domain docs로 옮길 후보는 `Target doc`, `Insert section`, `Content`를 포함한다.
- Domain docs로 옮긴 뒤에는 항목을 제거하거나 필요한 경우 짧은 링크만 남긴다.
- High-risk 결정은 작아 보여도 갱신 필요성을 보고하고 사용자 요청 또는 승인 후 기록한다.
