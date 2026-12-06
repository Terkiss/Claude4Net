# SPECIFICATION: Claude4Net Gemini 4 Carbon Modernization & Context Restructuring (DRAFT -> SPEC-LOCK CANDIDATE)

**Spec ID:** `SPEC-20261206-GEMINI4-CARBON-V6`
**Target Module:** `Claude4Net.Api`, `Claude4Net.SDK`, `Claude4Net.Runtime`, `Claude4Net.Commands`, `Claude4Net.Dashboard`, `Claude4Net.Tests`, `MEMORY.md`, `docs/handoff/*`, `README*.md`
**Tier & Verification Level:** `Tier 2 (Medium Risk)` / `L2 (Integrated)`
**Status:** `COMPLETED (SPEC-LOCKED — Verified 1,254/1,254 All-Pass on 2026-12-06)`

---

## 1. Problem Definition

`Claude4Net` 프로젝트는 `2026-08` ~ `2026-09` `Gemini 3.8 Flash` 및 `Terukirdo Protocol v5.4~v5.5` 시기에 구축된 이후 수개월간 코어 모델 카탈로그와 런타임 기본값이 멈춰 있었다. 최근 개발자 하네스(`.agents/`, `Terukirdo_Protocol_v6.0.md`, `AGENTS.md`)는 Antigravity CLI `v1.5.23` 및 20슬러그 프론티어 모델 체계로 갱신되었으나, 실제 C# 애플리케이션 코드와 문서는 다음과 같은 구조적 괴리를 겪고 있다:

1. **퇴역 모델 하드코딩 (`GeminiCliProvider`, `ProviderCommands`, `ApiModelCatalog`)**: 라이브 `agy models` 카탈로그에서 퇴역한 `Gemini 3.8 Flash (High/Medium/Low)`, `Gemini 3.1 Pro`, `Claude 4.6`, `GPT-OSS 120B` 표시명이 하드코딩되어 있으며, 현행 20종 공식 슬러그(`gemini-4-carbon-*`, `gemini-4-neon-*`, `gemini-4-hydrogen-*`, `gemini-pro-orchestrator*`, `claude-opus-5-5-*`, `claude-sonnet-5-5-*`)가 누락되어 있다.
2. **Gemini 4 추론 및 컨텍스트 한도 미반영 (`GeminiProvider`, `ProviderRegistry`, `AppState`)**: `GeminiProvider`가 `gemini-3` 접두사만 사고 모델(`thinkingConfig`)로 인식하여 `gemini-4-*` 모델 호출 시 추론 설정이 누락되며, 전역 기본 모델(`AppState.ActiveModel`, `SettingsManager`)과 `ProviderRegistry`, `SmartRouter`, `SelfHealingService` 기본값이 구세대 `gemini-3.1-flash-lite-preview`, `gemini-2.0-flash`, `gemini-1.5-pro`, `gemini-1.5-flash`에 머물러 있다.
3. **서브에이전트 프리셋 및 내장 프로토콜 세대 불일치 (`SubagentRolePresets`, `TerukirdoProtocolResolver`, Dashboard)**: 6대 랄프 루프 역할 프리셋이 `qwen3.8-max` / `gemini-3.1-pro-high` / `gemini-3.8-flash-high`에 고정되어 있고, 런타임 내장 폴백 프로토콜과 대시보드 배지가 `v5.4` 및 `Gemini-3.8-Flash`로 표기되어 있다.
4. **맥락 및 메모리 문서 노후화 (`MEMORY.md`, `docs/handoff/`, `README*.md`)**: `MEMORY.md`가 `.agents/rules/documentation.md`의 가중 4계층 구조(`Hot / Warm / Cold / Archived Decisions`)를 따르지 않는 평문 누적 로그(304줄) 형태이며, `docs/handoff/current-state.md`가 비어 있고 3개 국어 `README`가 `Gemini 3.7/3.8` 및 `v5.4`를 안내하고 있다.

---

## 2. Research & Global Benchmark

로컬 실기 `agy models` (`v1.5.23`) 출력 및 `docs/harness/multi-engine-dispatch.md` 정합성 기준을 대조 확인하였다:

- **Antigravity CLI `v1.5.23` 공식 20슬러그 카탈로그**:
  - **Gemini 4 Carbon (3종)**: `gemini-4-carbon-high`, `gemini-4-carbon-medium`, `gemini-4-carbon-low` (플래그십 장문 추론 및 핵심 코어 합성, 2M 컨텍스트 급).
  - **Gemini 4 Neon (4종)**: `gemini-4-neon-xhigh`, `gemini-4-neon-high`, `gemini-4-neon-medium`, `gemini-4-neon-low` (`Carbon` 직계 파생 엔터프라이즈 코딩 밸런스 엔진, 1M 컨텍스트).
  - **Gemini 4 Hydrogen (4종)**: `gemini-4-hydrogen-xhigh`, `gemini-4-hydrogen-high`, `gemini-4-hydrogen-medium`, `gemini-4-hydrogen-low` (1M 컨텍스트 고속 에이전틱 실행 및 물리 검증 관제).
  - **Orchestrator (3종)**: `gemini-pro-orchestrator` (`Orchestrator (Carbon)`), `gemini-pro-orchestrator-neon` (`Orchestrator (Neon)`), `gemini-pro-orchestrator-argon` (`Orchestrator (Argon)`).
  - **External Claude 5.5 (6종)**: `claude-opus-5-5-high`, `claude-opus-5-5-medium`, `claude-opus-5-5-low`, `claude-sonnet-5-5-high`, `claude-sonnet-5-5-medium`, `claude-sonnet-5-5-low`.
- **레퍼런스 및 표준 문서**:
  - `docs/harness/multi-engine-dispatch.md` (Antigravity CLI `v1.5.23` 20슬러그 및 하위 호환 상수 체계)
  - `.agents/rules/documentation.md` (Weighted 4-Tier Memory Architecture)
  - https://ai.google.dev/gemini-api/docs/thinking
  - https://ai.google.dev/gemini-api/docs/models
  - https://docs.anthropic.com/en/docs/about-claude/models

---

## 3. Architecture & Conference Decisions

주인님과의 Socratic Decision Binding 인터뷰를 통해 확정된 4대 결정 사항은 다음과 같다:

1. **확정 결정 1 — Gemini 4 Carbon 플래그십 전면 전환 (`AppState`, `ProviderRegistry`, `SubagentRolePresets`)**:
   - 애플리케이션 기본 모델(`AppState.ActiveModel`, `SettingsManager` 기본값, `SmartRouter` 최후 폴백)을 `gemini-4-carbon-high`로 설정한다.
   - `ProviderRegistry` 기본 모델:
     - `gemini`: `Small = "gemini-4-hydrogen-high"`, `Large = "gemini-4-carbon-high"`, `ContextWindowSize = 2_000_000`
     - `antigravity-cli`: `Small = "gemini-4-hydrogen-high"`, `Large = "gemini-4-carbon-high"`, `ContextWindowSize = 2_000_000`
     - `gemini-cli`: `Small = "gemini-4-hydrogen-high"`, `Large = "gemini-4-carbon-high"`
     - `claude`: `Small = "claude-sonnet-5-5-medium"`, `Large = "claude-opus-5-5-high"`
   - `SelfHealingService.RecommendRecovery(RateLimit)` 대체 제안 모델을 `gemini-4-hydrogen-high`로 갱신한다.
   - `SubagentRolePresets` 6대 표준 역할을 Gemini 4 Carbon 주축 + Hydrogen 고속 관제 구조로 정렬한다:
     - `Terukirdo-Plan` (Read-Only): `Provider = "gemini"`, `Model = "gemini-4-carbon-high"`
     - `AGY-Worker` (Write): `Provider = "gemini"`, `Model = "gemini-4-carbon-high"`
     - `Tech-Expert` (Read-Only): `Provider = "gemini"`, `Model = "gemini-4-carbon-high"`
     - `First-Reviewer` (Read-Only): `Provider = "gemini"`, `Model = "gemini-4-hydrogen-high"`
     - `Universal-Final-Controller` (Read-Only): `Provider = "gemini"`, `Model = "gemini-4-hydrogen-high"`
     - `Final-Approach-Control` (Read-Only): `Provider = "gemini"`, `Model = "gemini-4-hydrogen-high"`
     - 기존 `GetFallbackProvider`의 `gemini <-> alibaba -> ollama` 상호 쿼터 폴백 체인은 무손실 유지한다.
2. **확정 결정 2 — 프론티어 20슬러그 승격 + 하위 호환 자동 정규화 및 단위 테스트 기준값 갱신**:
   - `GeminiCliProvider.NormalizeAgyModel`은 라이브 20종 모델의 슬러그, `antigravity/`·`agy/` 접두사, 표시명(예: `Gemini 4 Carbon (High)`)을 모두 공식 CLI 슬러그(`gemini-4-carbon-high` 등)로 정규화한다.
   - 외부 클라이언트나 기존 설정 파일에서 유입되는 레거시 슬러그/표시명은 현행 프론티어 슬러그로 결정론적 폴백 매핑한다:
     - `gemini-3.1-pro*`, `gemini-3.7-pro*` -> `gemini-4-carbon-high` (`low` 접미사는 `gemini-4-carbon-low`)
     - `gemini-3.8-flash*`, `gemini-3.7-flash*`, `gemini-3.6-flash*`, `gemini-3.5-flash*` -> `gemini-4-hydrogen-high` (`medium`/`med`는 `gemini-4-hydrogen-medium`, `low`는 `gemini-4-hydrogen-low`)
     - `claude-sonnet-4-6*`, `claude-sonnet-4.6*` -> `claude-sonnet-5-5-high`
     - `claude-opus-4-6*`, `claude-opus-4.6*` -> `claude-opus-5-5-high`
     - `gpt-oss-120b*` -> `gemini-4-neon-high` (`medium`/`med`는 `gemini-4-neon-medium`)
   - `GeminiProvider`: `gemini-4*` 모델에 대해 `thinkingConfig`를 활성화(`-low` -> `LOW`, `-medium` -> `MEDIUM`, 기본/`-high`/`-xhigh` -> `HIGH`)하고, `ResolveGeminiContextLimit`에서 `carbon` 및 `pro`(`1.0` 제외)는 `2_000_000`, `neon`·`hydrogen`·`flash`는 `1_000_000`을 반환한다.
   - `ApiModelCatalog`, `ProviderCommands` (`Claude4Net.Commands` 및 `Claude4Net.Runtime` 양측 동기화), `PricingEngine`, 텔레메트리 시드/휴리스틱에 Gemini 4 Carbon / Neon / Hydrogen / Orchestrator 및 Claude 5.5를 정식 등록하고, 기존 가격표·API 라우트의 하위 호환 별칭은 보존한다.
   - 주인님의 명시적 승인에 따라 기본 모델·프리셋·프로토콜 버전 변경에 직접 영향을 받는 기존 단위 테스트(`Claude4Net.Tests/*`)의 기대값을 현행 스펙과 일치하도록 갱신하고 신규 검증 테스트를 추가한다.
3. **확정 결정 3 — 내장 프로토콜 `v6.0` 승격 및 표준 전체 맥락 정비 (`docs/ebook/` 제외)**:
   - `TerukirdoProtocolResolver`의 내장 폴백 버전을 `v6.0` `(6, 0, 0)`으로 승격(`EmbeddedProtocolV60` 신설 및 기존 `EmbeddedProtocolV54` 상수는 하위 호환 별칭으로 유지)하고, `ITerukirdoInterfaces`, `TerukirdoModels`, 대시보드 컴포넌트(`MainLayout.razor`, `ActivityDock.razor`, `TerukirdoProtocolRibbon.razor`) 기본 표시를 `v6.0` 및 `Gemini-4-Carbon`으로 갱신한다.
   - `MEMORY.md`를 `Hot Memory`, `Warm Memory`, `Cold Memory`, `Archived Decisions` 4계층 구조 및 메타데이터 태그 형식으로 재편성하고, `docs/handoff/`(`current-state.md`, `decisions.md`, `next-actions.md`)와 `README.md`, `README.ko.md`, `README.ja.md`를 Gemini 4 Carbon 및 Terukirdo Protocol `v6.0` 기준으로 동기화한다 (`docs/ebook/**`은 범위에서 제외).
4. **확정 결정 4 — Tier 2 Spec-Lock 직행**:
   - 기존 워킹트리 변경분(v6.0 하네스 및 v3.0 CLI Parity)을 훼손하지 않고 보존한 상태에서 본 스펙 문서를 `validate_spec_lock.py`로 검증 후 주인님 결재를 거쳐 Ralph Loop(`agy-worker` -> `first-reviewer` -> `tech-expert` -> `universal-final-controller` -> `final-approach-control`)로 구현·검증한다.

---

## 4. Boundaries (Scope)

- **In-Scope:**
  - `GeminiCliProvider.NormalizeAgyModel`, `GeminiProvider` (`thinkingConfig`, `ResolveGeminiContextLimit`), `ProviderRegistry`, `ApiModelCatalog`, 양측 `ProviderCommands`, `PricingEngine`, 텔레메트리 시드/수집 모델명 현대화.
  - `AppState.ActiveModel`, `SettingsManager`, `SmartRouter`, `SelfHealingService`, `SubagentRolePresets`의 `gemini-4-carbon-high` / `gemini-4-hydrogen-high` 전환.
  - `TerukirdoProtocolResolver` 내장 `v6.0` 승격 및 대시보드 UI(`MainLayout.razor`, `ActivityDock.razor`, `TerukirdoProtocolRibbon.razor`) 표기 동기화.
  - 승인된 기존 단위 테스트 단언문 현행화 및 `Gemini4CarbonModernizationTests.cs` 신규 작성.
  - `MEMORY.md` 4계층 재구조화, `docs/handoff/` 현행화, `README.md` / `README.ko.md` / `README.ja.md` 업데이트.
- **Out-of-Scope (Forbidden):**
  - `docs/ebook/**` (전자책 원고 및 HTML 웹 리더 파일 수정 금지).
  - `Claude4Net.MyPlugins/ImageEngineTool.cs`의 이미지 전용 엔드포인트(`gemini-3.1-flash-image-preview`) 변경 금지.
  - `.agents/**`, `Terukirdo_Protocol_v6.0.md`, `AGENTS.md` 등 프로젝트 하네스 SSOT 파일 임의 수정 금지.
  - `git commit`, `git push`, 배포/릴리스 실행 금지 (검증 완료 및 `APPROVED FOR COMMIT ONLY` 판정까지만 수행).

---

## 5. Data & Deterministic State Machine

### 5.1 Deterministic Model Resolution & Fallback State Table

| From State | Event | Guard | To State | Action |
| :--- | :--- | :--- | :--- | :--- |
| `Uninitialized` | `SettingsManager.ApplyPrecedence` | `config == null && env == null && cli == null` | `DefaultCarbonActive` | `AppState.ActiveProvider = "gemini"`, `AppState.ActiveModel = "gemini-4-carbon-high"` |
| `ModelInputReceived` | `GeminiCliProvider.NormalizeAgyModel` | Input matches active 20-slug or display label | `CanonicalAgySlug` | Strip `antigravity/` or `agy/` prefix and return exact v1.5.23 slug (e.g., `gemini-4-carbon-high`) |
| `ModelInputReceived` | `GeminiCliProvider.NormalizeAgyModel` | Input matches retired `gemini-3.1-pro*` or `gemini-3.8-flash*` | `LegacyRemappedSlug` | Deterministically map Pro -> `gemini-4-carbon-*`, Flash -> `gemini-4-hydrogen-*`, Claude 4.6 -> `claude-*-5-5-high` |
| `SubagentSpawn` | `SubagentRolePresets.TryGetPreset` | Role in `{Plan, AGY-Worker, Tech-Expert}` | `CarbonPresetBound` | Bind `Provider = "gemini"`, `Model = "gemini-4-carbon-high"` with Read-Only/Write guard |
| `SubagentSpawn` | `SubagentRolePresets.TryGetPreset` | Role in `{First-Reviewer, UFC, FAC}` | `HydrogenPresetBound` | Bind `Provider = "gemini"`, `Model = "gemini-4-hydrogen-high"` with strict `IsReadOnly = true` |
| `ProtocolResolve` | `TerukirdoProtocolResolver.ResolveProtocol` | No external `Terukirdo_Protocol_v*.md` >= `6.0.0` found | `EmbeddedV60Active` | Return `Version = "v6.0"`, `Source = "Embedded Core"`, `IsElevatedFromFile = false` |
| `ProtocolResolve` | `TerukirdoProtocolResolver.ResolveProtocol` | File version `== 6.0.0` or `> 6.0.0` exists | `FileProtocolLoaded` | Load file text; set `IsElevatedFromFile = (fileVersion > (6, 0, 0))` |

---

## 6. Machine-Verifiable Acceptance Criteria

### AC-1: Antigravity CLI v1.5.23 20-Slug Normalization & Legacy Fallback
Given `GeminiCliProvider.NormalizeAgyModel` and `ApiModelCatalog.Build` with built-in `ProviderRegistry` defaults,
When called with any of the 20 active Antigravity CLI v1.5.23 model identifiers (slug, `antigravity/<slug>`, or display name) or legacy retired identifiers (`gemini-3.8-flash-high`, `gemini-3.1-pro-high`, `claude-sonnet-4-6-thinking`),
Then active identifiers resolve to their exact v1.5.23 CLI slugs (`gemini-4-carbon-high`, `gemini-4-neon-high`, `gemini-4-hydrogen-high`, `gemini-pro-orchestrator`, `claude-opus-5-5-high`, `claude-sonnet-5-5-high`), legacy identifiers deterministically map to their Gemini 4 / Claude 5.5 equivalents without throwing exceptions, and `/v1/models` exposes all `antigravity/gemini-4-*` and `google/gemini-4-*` routes.

### AC-2: Gemini 4 Carbon Default Spine, Context Window & Thinking Configuration
Given default initialization via `AppState`, `SettingsManager.ApplyPrecedence(new GlobalConfig(), null, null)`, `ProviderRegistry.CreateWithDefaults()`, and `GeminiProvider`,
When resolving default models, context limits, and rate-limit self-healing prescriptions,
Then `AppState.ActiveModel` equals `gemini-4-carbon-high`, `ProviderRegistry.GetDefaultModel("gemini", preferLarge: true)` and `preferLarge: false` return `gemini-4-carbon-high` and `gemini-4-hydrogen-high`, `GeminiProvider.ResolveGeminiContextLimit` returns `2_000_000` for `gemini-4-carbon-*` and `1_000_000` for `gemini-4-neon-*` and `gemini-4-hydrogen-*`, and `SelfHealingService.RecommendRecovery(RefinedErrorCategory.RateLimit, ...)` returns `SuggestedModel == "gemini-4-hydrogen-high"`.

### AC-3: Subagent 6-Role Presets & Terukirdo Protocol v6.0 Runtime Elevation
Given `SubagentRolePresets` and `TerukirdoProtocolResolver`,
When querying the 6 canonical Ralph Loop presets and resolving protocol files in an empty directory versus directories containing `Terukirdo_Protocol_v6.0.md` or `Terukirdo_Protocol_v6.1.md`,
Then `Terukirdo-Plan`, `AGY-Worker`, and `Tech-Expert` resolve to `gemini` / `gemini-4-carbon-high`, `First-Reviewer`, `Universal-Final-Controller`, and `Final-Approach-Control` resolve to `gemini` / `gemini-4-hydrogen-high` with `AGY-Worker` remaining the sole `IsReadOnly == false` role, empty-directory protocol resolution returns `Version == "v6.0"` (`Embedded Core`), `v6.0` file resolution loads file content with `IsElevatedFromFile == false`, and `v6.1` file resolution sets `IsElevatedFromFile == true`.

### AC-4: Weighted 4-Tier Memory, Handoff Ledger & Multilingual README Synchronization
Given `MEMORY.md`, `docs/handoff/current-state.md`, `README.md`, `README.ko.md`, and `README.ja.md`,
When inspected after context restructuring,
Then `MEMORY.md` contains all four canonical sections (`Hot Memory`, `Warm Memory`, `Cold Memory`, `Archived Decisions`) using repository-relative paths with zero `file:///` URIs, `docs/handoff/current-state.md` records the `2026-12-06` snapshot, and all three `README` files reflect `Gemini 4 Carbon / Neon / Hydrogen`, `Claude 5.5`, and `Terukirdo Protocol v6.0` while `docs/ebook/` remains untouched.

### AC-5: Zero-Warning Solution Build & Full Test Suite Pass
Given the complete `Claude4Net.slnx` solution on .NET 10,
When executing `dotnet build Claude4Net.slnx -c Release` and `dotnet test Claude4Net.Tests/Claude4Net.Tests.csproj -c Release --no-build --filter "FullyQualifiedName!~OfficialOpenAiSdkBlackBoxIntegrationTests"` alongside scoped `git diff --check`,
Then compilation finishes with `0 Errors` and `0 Warnings`, all C# and Node unit and integration tests pass (`0 Failed`, `exit_code == 0`) while the external host Python `openai` package black-box probe (`OfficialOpenAiSdkBlackBoxIntegrationTests`) is classified `BLOCKED_ENVIRONMENT` when the host Python lacks the `openai` pip package, and scoped `git diff --check` reports zero whitespace or merge-marker defects.

---

## 7. Execution Cards

```yaml
Card_1:
  title: "Modernize Providers, Model Normalization, Registry, CLI Selector, API Catalog, and Pricing to Gemini 4 Carbon"
  target_skill: "implement-feature"
  verification_level: "L2"
  why: "External CLI/API calls and interactive /model selection fail or route to retired slugs unless Claude4Net natively speaks the 20-slug Gemini 4 / Claude 5.5 catalog with backward-compatible remapping."
  operational_definition: "Every active Gemini 4 Carbon/Neon/Hydrogen/Orchestrator and Claude 5.5 model routes end-to-end across GeminiCliProvider, GeminiProvider, ProviderCommands, ApiModelCatalog, and PricingEngine while legacy 3.x callers transparently remap."
  primary_failure_cost: "Broken subprocess --model arguments on agy v1.5.23, missing thinkingConfig on Gemini 4 direct API calls, or 400 model_not_found errors for API clients."
  unacceptable_failures:
    - "Passing retired display strings like 'Gemini 3.8 Flash (High)' to agy --model"
    - "Breaking existing PricingEngine historical cost calculations or OpenAI API route resolution"
  runtime_scenarios:
    - "Interactive /model selection and direct /model gemini-4-carbon-high command switching"
    - "OpenAI-compatible /v1/models and /v1/chat/completions requests using antigravity/gemini-4-carbon-high and legacy gemini-3.8-flash-high"
  recovery_expectations: "Unrecognized custom model names pass through unchanged without throwing exceptions."
  observability_requirements: "PricingEngine and TeruTeruPandasTelemetryEngine accurately compute and label Gemini 4 Carbon/Neon/Hydrogen token costs."
  allowed_files:
    - "Claude4Net.Api/GeminiCliProvider.cs"
    - "Claude4Net.Api/GeminiProvider.cs"
    - "Claude4Net.Runtime/ProviderRegistry.cs"
    - "Claude4Net.Runtime/ApiServer/ApiModelCatalog.cs"
    - "Claude4Net.Commands/Handlers/ProviderCommands.cs"
    - "Claude4Net.Runtime/Handlers/ProviderCommands.cs"
    - "Claude4Net.Runtime/Telemetry/PricingEngine.cs"
    - "Claude4Net.Runtime/Telemetry/TeruTeruPandasTelemetryEngine.cs"
    - "Claude4Net.Runtime/Telemetry/GeminiTranscriptIngestionEngine.cs"
  forbidden_files:
    - "Claude4Net.MyPlugins/ImageEngineTool.cs"
    - "docs/ebook/**"
    - ".agents/**"
  acceptance_criteria: "AC-1, AC-2"

Card_2:
  title: "Upgrade Global Defaults, Subagent 6-Role Presets, Self-Healing, and Embedded Terukirdo Protocol to v6.0"
  target_skill: "implement-feature"
  verification_level: "L2"
  why: "AppState, SubagentRolePresets, and TerukirdoProtocolResolver govern the runtime brain of Claude4Net; leaving them on gemini-3.1-flash-lite-preview and v5.4 prevents Gemini 4 Carbon and Protocol v6.0 from taking effect by default."
  operational_definition: "Fresh sessions, subagent spawns, rate-limit prescriptions, protocol fallback, and dashboard badges operate on gemini-4-carbon-high / gemini-4-hydrogen-high and Terukirdo Protocol v6.0 while preserving strict Read-Only boundaries."
  primary_failure_cost: "Subagents spawning on retired 3.x models, weakened Read-Only role isolation, or stale v5.4 system prompt injection."
  unacceptable_failures:
    - "Granting file write permissions to any subagent role other than AGY-Worker"
    - "Breaking file-based protocol auto-elevation for versions >= v6.0"
  runtime_scenarios:
    - "Cold start with empty GlobalConfig resolving ActiveModel to gemini-4-carbon-high"
    - "Spawning all 6 Ralph Loop subagent roles and verifying provider, model, and IsReadOnly enforcement"
    - "Resolving protocol in an isolated empty folder vs workspace root containing Terukirdo_Protocol_v6.0.md"
  recovery_expectations: "Mutual provider fallback (gemini <-> alibaba -> ollama) and embedded v6.0 core fallback remain deterministic on file or quota failure."
  observability_requirements: "Dashboard ribbon and dock display Protocol v6.0 and Gemini-4-Carbon."
  allowed_files:
    - "Claude4Net.SDK/AppState.cs"
    - "Claude4Net.Runtime/AgentLoop.cs"
    - "Claude4Net.Runtime/SettingsManager.cs"
    - "Claude4Net.Runtime/SmartRouter.cs"
    - "Claude4Net.Runtime/Services/SelfHealingService.cs"
    - "Claude4Net.Runtime/Actors/SubagentRolePresets.cs"
    - "Claude4Net.Runtime/Telemetry/ThinkingStreamSplitter.cs"
    - "Claude4Net.SDK/SystemPromptBuilder.cs"
    - "Claude4Net.SDK/Terukirdo/ITerukirdoInterfaces.cs"
    - "Claude4Net.SDK/Terukirdo/TerukirdoModels.cs"
    - "Claude4Net.SDK/Terukirdo/TerukirdoProtocolResolver.cs"
    - "Claude4Net.Dashboard/Components/Layout/MainLayout.razor"
    - "Claude4Net.Dashboard.Client/Components/ActivityDock.razor"
    - "Claude4Net.Dashboard.Client/Components/TerukirdoProtocolRibbon.razor"
  forbidden_files:
    - "docs/ebook/**"
    - ".agents/**"
  acceptance_criteria: "AC-2, AC-3"

Card_3:
  title: "Update Authorized Baseline Unit Tests and Add Gemini 4 Carbon Modernization Test Suite"
  target_skill: "verify-change"
  verification_level: "L2"
  why: "Existing unit tests assert previous default strings (v5.4, gemini-3.1-flash-lite-preview, gemini-3.8-flash-high); Master explicitly authorized updating these assertions and adding comprehensive Gemini 4 Carbon regression coverage."
  operational_definition: "All existing and new xUnit tests pass with 0 warnings and 0 errors under Release configuration, proving AC-1 through AC-5."
  primary_failure_cost: "False test failures from outdated hardcoded model literals or unverified regressions in new Gemini 4 routing paths."
  unacceptable_failures:
    - "Deleting or commenting out security, permission, or state-machine assertions"
    - "Any compiler warning or failing test in Claude4Net.slnx"
  runtime_scenarios:
    - "Full dotnet test execution across all test collections including AppState-mutating tests"
  recovery_expectations: "All tests restore mutated static AppState properties inside try/finally blocks."
  observability_requirements: "Raw dotnet build and dotnet test exit_code == 0 output recorded."
  allowed_files:
    - "Claude4Net.Tests/SubagentRolePresetTests.cs"
    - "Claude4Net.Tests/TerukirdoCoreTests.cs"
    - "Claude4Net.Tests/TeruTeruPandasTelemetryTests.cs"
    - "Claude4Net.Tests/TerukirdoProtocolResolverTests.cs"
    - "Claude4Net.Tests/K031ProviderDescriptorTests.cs"
    - "Claude4Net.Tests/K072ProviderPrecedenceTests.cs"
    - "Claude4Net.Tests/K093SelfHealingV2Tests.cs"
    - "Claude4Net.Tests/OpenAiApiServerTests.cs"
    - "Claude4Net.Tests/CliParityV3Tests.cs"
    - "Claude4Net.Tests/Gemini4CarbonModernizationTests.cs"
  forbidden_files:
    - "tests/harness/**"
    - ".agents/**"
  acceptance_criteria: "AC-1, AC-2, AC-3, AC-5"

Card_4:
  title: "Restructure MEMORY.md to Weighted 4-Tier Architecture and Sync Handoff & Multilingual READMEs"
  target_skill: "implement-feature"
  verification_level: "L1"
  why: "Months of accumulated flat logs in MEMORY.md, blank handoff state, and v5.4/Gemini 3.7 READMEs cause context pollution and mislead both developers and AI agents."
  operational_definition: "MEMORY.md strictly follows the 4-tier schema (Hot, Warm, Cold, Archived Decisions) with repo-relative evidence paths; handoff docs and all 3 READMEs accurately reflect Gemini 4 Carbon and Protocol v6.0."
  primary_failure_cost: "Future sessions regressing to retired Gemini 3.8 Flash slugs or obsolete v5.4/v5.5 patterns."
  unacceptable_failures:
    - "Writing absolute file:/// URLs or secrets into MEMORY.md or handoff docs"
    - "Modifying docs/ebook/** out-of-scope files"
  runtime_scenarios:
    - "New agent session cold-reading Hot Memory and docs/handoff/current-state.md to resume work immediately"
  recovery_expectations: "Historical milestones and user decisions remain preserved under Cold Memory and Archived Decisions without information loss."
  observability_requirements: "Zero file:/// matches and presence of all 4 memory tiers verified deterministically."
  allowed_files:
    - "MEMORY.md"
    - "docs/Terukirdo_Trajectory.txt"
    - "docs/handoff/current-state.md"
    - "docs/handoff/decisions.md"
    - "docs/handoff/next-actions.md"
    - "README.md"
    - "README.ko.md"
    - "README.ja.md"
  forbidden_files:
    - "docs/ebook/**"
    - "AGENTS.md"
    - "Terukirdo_Protocol_v6.0.md"
  acceptance_criteria: "AC-4"
```
