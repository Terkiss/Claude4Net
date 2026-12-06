# SPECIFICATION: Claude4Net v3.1 Deep Runtime Modernization — Effort Wiring, Native AGY Session, SSOT Facade & v6.0 9-Role Actor Engine (SPEC-LOCKED)

**Spec ID:** `SPEC-20261206-RUNTIME-V31`
**Target Module:** `Claude4Net.SDK`, `Claude4Net.Api`, `Claude4Net.Runtime`, `Claude4Net.Commands`, `Claude4Net.Cli`, `Claude4Net.Tests`
**Tier & Verification Level:** `Tier 2 (Medium Risk)` / `L2–L3 (Integrated & Concurrency-Isolated)`
**Baseline Checkpoint Commit:** `4f5f54e` (`experiment` branch — `1,254 / 1,254` tests passing)
**Status:** `COMPLETED (SPEC-LOCKED — Verified 1,265/1,265 All-Pass on 2026-12-07)`

---

## 1. Problem Definition

`SPEC-20261206-GEMINI4-CARBON-V6`를 통해 모델 카탈로그와 기본값은 `Gemini 4 Carbon` 및 `Terukirdo Protocol v6.0`으로 전환되었으나, `/grill-me` 심층 코드 탐색 결과 런타임 내부 배선에 다음 5가지 구조적 결함과 미완성 지점이 확인되었다:

1. **추론 강도(`--effort`) 배선 단절 및 `xhigh` 누락 (`CliOptions`, `Program`, `GeminiCliProvider`, `GeminiProvider`, `ClaudeService`)**:
   - `CliOptions.Parse`가 Antigravity CLI `v1.5.23`의 공식 `xhigh` 단계를 거부하며, `Program.cs`는 `CLAUDE4NET_EFFORT_LEVEL` 환경변수만 설정할 뿐 어느 프로바이더도 이를 읽지 않는다.
   - 대화형 `/effort` 슬래시 명령이 없으며, `ClaudeService`는 `max_tokens = 4096` 고정에 Anthropic Extended Thinking(`thinking.budget_tokens`, `thinking_delta`, `signature_delta`)을 지원하지 않는다.
2. **`GeminiCliProvider` 매 턴 전체 히스토리 재직렬화 비효율**:
   - CLI 및 서브에이전트 모드에서 매 턴 전체 도구 스키마와 `_conversationHistory` JSON을 재전송하여 입력 토큰이 $O(N^2)$으로 증가하고 `~/.gemini/antigravity-cli/brain/`에 일회성 세션 디렉터리가 매 턴마다 누적된다.
3. **명령 핸들러 1,500줄 이중 복제 (`Claude4Net.Commands/Handlers/*` vs `Claude4Net.Runtime/Handlers/*`)**:
   - 6개 핸들러 클래스(`ProviderCommands`, `SystemCommands`, `AgentGoalCommands`, `AgentControlCommands`, `FileCommands`, `SpecVerifyCommands`)가 두 어셈블리에 중복 존재하여 기능 수정 시 드리프트 위험을 유발한다.
4. **인프로세스 서브에이전트 엔진(`SubagentTool`, `WorkerAgentTask`, `SubagentActorEngine`)의 4중 런타임 결함**:
   - `CreateProvider` 호출로 부모 세션의 DI 싱글톤 프로바이더 히스토리를 오염시킨다.
   - `AddMessage(user)` 직후 `StreamQueryAsync(prompt)`를 호출하여 첫 턴 프롬프트가 2회 중복 삽입된다.
   - 도구 호출 후 `MaxTurns` 루프를 돌지 않고 1턴 만에 즉시 종료(`ExecutedTurns = 1`)되며, 도구 결과 포맷도 표준 `{ role = "user", content = [{ type = "tool_result", ... }] }` 규격과 어긋나 있다.
   - 액터 인스턴스 재사용(Rework 핸들 재사용), `model = "inherit"`, `Terukirdo Protocol v6.0` 9대 역할(`Legion-Commander` 슬래시 전용 잠금, `Ralph-Orchestrator`, `Legion-Worker`), 및 인프로세스 `#seq` 무전망(`TacticalRadio`)이 부재하다.
5. **`:7836` OpenAI 호환 API 서버의 `reasoning_effort` 무시 및 멀티스레드 경합 위험**:
   - `ChatCompletionRequest`에 `reasoning_effort` 바인딩과 유효성 검사가 없으며, 동시 다중 HTTP 요청 환경에서 전역 `AppState`를 변경하지 않고 추론 강도를 전달할 스레드 격리 컨텍스트(`AsyncLocal`)가 없다.

---

## 2. Research & Global Benchmark

로컬 `agy --help` (`v1.5.23`), `docs/harness/multi-engine-dispatch.md`, 그리고 공식 프로바이더 스트리밍 명세를 기준으로 설계 계약을 확립하였다:

- **Antigravity CLI `v1.5.23` 세션 및 추론 프리미티브**:
  - `--effort low|medium|high|xhigh|max` 플래그 지원 및 `stream-json` 출력 내 `conversation_id` 기반 `--conversation <id>` 세션 재개(미존재 ID 시 즉시 비-0 종료 Fail-Fast 동작).
- **Google Gemini REST API & Anthropic Messages API Extended Thinking 규격**:
  - Gemini `thinkingConfig`: `thinkingLevel` (`LOW`, `MEDIUM`, `HIGH`) 및 `includeThoughts = true`와 출력 토큰 예산 스케일링 연동.
  - Anthropic Extended Thinking: `thinking: { type: "enabled", budget_tokens: N }` 사용 시 반드시 `max_tokens > budget_tokens` 불변식을 충족해야 하며, 멀티턴 도구 루프 시 어시스턴트 히스토리 블록에 `{ type: "thinking", thinking: "...", signature: "..." }` (`thinking_delta` + `signature_delta`)가 보존되어야 후속 턴 `400` 오류가 발생하지 않는다.
- **OpenAI Chat Completions `reasoning_effort` & .NET `AsyncLocal<T>` 격리 패턴**:
  - 동시 요청을 처리하는 인프로세스 Kestrel 서버에서는 인터페이스 시그니처 파괴 없이 `AsyncLocal<string?>` 실행 컨텍스트로 요청별 오버라이드를 전파하는 것이 표준 무경합 패턴이다.
- **레퍼런스**:
  - `docs/harness/multi-engine-dispatch.md`
  - https://ai.google.dev/gemini-api/docs/thinking
  - https://docs.anthropic.com/en/docs/build-with-claude/extended-thinking
  - https://platform.openai.com/docs/api-reference/chat/create
  - https://learn.microsoft.com/en-us/dotnet/api/system.threading.asynclocal-1

---

## 3. Architecture & Conference Decisions

주인님과의 `/grill-me` 1:1 심층 인터뷰를 통해 확정된 6대 설계 결정은 다음과 같다:

1. **확정 결정 1 — 풀스택 추론 강도(`EffortLevel`) 제어 및 3대 프로바이더 연동**:
   - 허용 단계: `low`, `medium`, `high`, `xhigh`, `max` (5단계 정규화; `auto`/`clear`는 명시 오버라이드 해제 `null`).
   - `AppState.ActiveEffort`(`string?`, 기본값 `null`) 및 `/effort [low|medium|high|xhigh|max|auto]` 슬래시 명령을 신설하고 `CliOptions`와 `Program.cs`에서 직접 바인딩한다.
   - 유효 추론 강도 해석 우선순위: `EffortScope.Current` (요청별 `AsyncLocal`) `??` `AppState.ActiveEffort` `??` 모델 슬러그 접미사 추론값.
   - 프로바이더별 매핑:
     - `GeminiCliProvider` / `AntigravityCliProvider`: 명시적 유효 Effort(`EffortScope.Current ?? AppState.ActiveEffort`)가 존재하면 `agy --effort <level>` 인자를 전달한다.
     - `GeminiProvider`: 유효 Effort를 `thinkingConfig.thinkingLevel`(`low` -> `LOW`, `medium` -> `MEDIUM`, `high`/`xhigh`/`max` -> `HIGH`) 및 `maxOutputTokens`(`low`: `8192`, `medium`: `16384`, `high`: `32768`, `xhigh`/`max`: `65536`)에 반영한다.
     - `ClaudeService`: `claude-opus-5-5*`, `claude-sonnet-5-5*`, `claude-3-7*` 등 사고 지원 모델에서 명시적 Effort(또는 `-low/-medium/-high` 모델 접미사)가 활성일 때 `thinking = new { type = "enabled", budget_tokens = N }` (`low`: `2048`, `medium`: `8192`, `high`: `16000`, `xhigh`: `24000`, `max`: `32000`) 및 `max_tokens = budget_tokens + 8192`를 설정하고, SSE `thinking_delta`를 `LLMStreamEventType.ThinkingDelta`로 방출하며 `signature_delta`를 누적하여 멀티턴 히스토리에 보존한다.
2. **확정 결정 2 — `GeminiCliProvider` 하이브리드 네이티브 `--conversation` 세션 재사용**:
   - `:7836` API 서버 모드(`isApiMode == true`)는 현행과 동일하게 100% 무상태(Stateless)로 동작한다.
   - CLI 및 서브에이전트 상태 유지 모드(`!isApiMode`)에서는 1턴째 부트스트랩 호출 시 `agy` `stream-json` 출력에서 `conversation_id`를 추출해 인스턴스 필드에 보관하고, 2턴째부터는 `--conversation <id>`와 함께 신규 증분 메시지(신규 사용자 입력 또는 직전 턴 도구 실행 결과 요약)만 전송한다.
   - `SetHistory` 호출 시 보관된 `_agyConversationId`를 즉시 초기화하며, `--conversation <id>` 실행이 비-0 종료 코드 또는 세션 미존재 오류로 실패할 경우 `_agyConversationId`를 폐기하고 즉시 전체 히스토리 부트스트랩 프롬프트로 1회 투명 폴백한다.
3. **확정 결정 3 — 무중단 1줄 위임 파사드(Zero-Duplication Facade) 핸들러 단일화**:
   - `Claude4Net.Commands -> Claude4Net.Runtime` 단방향 프로젝트 참조를 준수하여 `Claude4Net.Runtime.Handlers`의 6개 핸들러를 단일 정본(SSOT) 구현으로 통합하고, `Claude4Net.Commands.Handlers`의 동명 6개 클래스는 정본 메서드를 1줄로 위임 호출하는 경량 파사드로 축소한다(약 1,500줄 중복 제거 및 기존 테스트 100% 호환 보장).
4. **확정 결정 4 — `Terukirdo Protocol v6.0` 9대 역할 액터 엔진, 멀티턴 루프 및 핸들 재사용**:
   - `SubagentTool` 및 `WorkerAgentTask`는 DI 싱글톤 대신 `ProviderRegistry.CreateRequestProviderLease`(또는 액터 전용 격리 프로바이더 인스턴스)를 사용하여 부모 세션 오염을 원천 차단한다.
   - 첫 턴 `StreamQueryAsync` 호출 전 중복 `AddMessage(user)`를 제거하고, `turn < actor.Descriptor.MaxTurns` 범위 내에서 도구 호출이 없을 때까지 멀티턴 루프를 완주하며, 도구 결과는 표준 `{ role = "user", content = new[] { new { type = "tool_result", tool_use_id = ..., content = ..., is_error = ... } } }` 포맷으로 기록한다.
   - `SubagentActor`가 전용 `ILLMProvider` 세션을 보유하여 동일 `actorId`에 대한 후속 `dispatch` 및 Rework 호출 시 이전 대화 문맥을 그대로 이어받는다(`Kill` 시 세션 해제).
   - `SubagentRolePresets`를 9대 역할(`Legion-Commander`, `Ralph-Orchestrator`, `Terukirdo-Plan`, `AGY-Worker`, `Legion-Worker`, `First-Reviewer`, `Tech-Expert`, `Universal-Final-Controller`, `Final-Approach-Control`)로 확장하고(쓰기 권한 `IsReadOnly == false`는 오직 `AGY-Worker`와 `Legion-Worker` 2종뿐), `Provider = "inherit"` 또는 `Model = "inherit"` 지정 시 스폰 시점의 `AppState.ActiveProvider` / `AppState.ActiveModel`로 동적 해석한다.
5. **확정 결정 5 — 인프로세스 `/agent-legion` 슬래시 잠금 및 무락 `#seq` `TacticalRadio`**:
   - `CommandRegistry`에 `/agent-legion` 및 `/legion` 명령을 등록하고, `LegionExecutionScope`(`AsyncLocal<bool>`) 인가 없이 `Legion-Commander` 역할 스폰을 시도하면 `SubagentActorEngine.Spawn`이 `InvalidOperationException`(`Security policy violation: Legion-Commander requires explicit /agent-legion or /legion slash command`)을 발생시켜 차단한다.
   - `SharedContextBlackboard`에 `Interlocked.Increment` 기반 단조 증가 `#seq` 무전 게시판(`PostRadio`, `ReadRadioSince`, `ResetRadio`)을 추가하고 `SubagentTool`에 `radio_post`, `radio_read` 액션을 연결한다.
6. **확정 결정 6 — `:7836` OpenAI API `reasoning_effort` 수용 및 `AsyncLocal` 요청 격리**:
   - `ChatCompletionRequest`에 `[JsonPropertyName("reasoning_effort")] public string? ReasoningEffort { get; set; }`를 추가하고 `OpenAiRequestValidator`에서 비어 있지 않은 값이 `low|medium|high|xhigh|max` 외일 경우 표준 `400 invalid_request_error`(`param: "reasoning_effort"`)를 반환한다.
   - `Claude4NetApiServer`는 `/v1/chat/completions` 스트리밍 및 비스트리밍 실행 구간을 `using var effortLease = EffortScope.Begin(request.ReasoningEffort);`로 감싸 동시 요청 간 경합 없이 프로바이더에 전달한다.

---

## 4. Boundaries (Scope)

- **In-Scope:**
  - `EffortScope` (`AsyncLocal<string?>`), `AppState.ActiveEffort`, `CliOptions` (`xhigh`), `/effort` 명령, 3대 프로바이더(`GeminiCliProvider`, `GeminiProvider`, `ClaudeService`) 추론 강도 및 Extended Thinking 연동.
  - `GeminiCliProvider` 상태 유지 모드의 `conversation_id` 캡처, `--conversation <id>` 증분 전송, `SetHistory`/오류 시 부트스트랩 자동 폴백.
  - `Claude4Net.Commands/Handlers/*` 6개 중복 클래스의 1줄 파사드 축소 및 `Claude4Net.Runtime/Handlers/*` 정본 일원화.
  - `SubagentRolePresets` 9대 역할 확장(`AGY-Worker`, `Legion-Worker` 외 7개 역할 `IsReadOnly = true`), `inherit` 동적 해석, `Legion-Commander` 슬래시 잠금, `SharedContextBlackboard` `#seq` `TacticalRadio`, `SubagentActor` 세션 핸들 재사용, `SubagentTool` & `WorkerAgentTask` 멀티턴 도구 루프 및 격리 프로바이더 수정.
  - `:7836` `ChatCompletionRequest.ReasoningEffort` 검증 및 `EffortScope` 연동.
  - 신규 `Claude4Net.Tests/RuntimeV31ModernizationTests.cs` 작성 및 메모리·핸드오프·궤적 원장 갱신.
- **Out-of-Scope (Forbidden):**
  - `.agents/**`, `AGENTS.md`, `Terukirdo_Protocol_v6.0.md` 하네스 SSOT 파일 수정 금지.
  - `docs/ebook/**` 및 `Claude4Net.MyPlugins/ImageEngineTool.cs` 수정 금지.
  - 외부 SQLite 패키지나 서드파티 NuGet 패키지 신규 설치 금지.
  - `ILLMProvider.StreamQueryAsync` 기존 메서드 시그니처 파괴 금지.

---

## 5. Data & Deterministic State Machine

### 5.1 Deterministic Session, Effort & Actor Lifecycle State Table

| From State | Event | Guard | To State | Action |
| :--- | :--- | :--- | :--- | :--- |
| `EffortUnset` | `EffortScope.Begin(level)` or `/effort <level>` | `level` in `{low, medium, high, xhigh, max}` | `EffortBound` | Bind normalized effort in `AsyncLocal` scope or `AppState.ActiveEffort` |
| `AgySessionCold` | `GeminiCliProvider.StreamQueryAsync` (Turn 1) | `!isApiMode && _agyConversationId == null` | `AgySessionBound` | Send bootstrap prompt; capture `conversation_id` from `stream-json` event |
| `AgySessionBound` | `GeminiCliProvider.StreamQueryAsync` (Turn 2+) | `!isApiMode && _agyConversationId != null` | `AgyDeltaStreaming` | Invoke `agy --conversation <id>` with latest turn delta payload only |
| `AgyDeltaStreaming` | `agy` exits non-zero or `SetHistory` called | Resume error or history replaced | `AgySessionCold` | Clear `_agyConversationId` and retry/rebuild with full history bootstrap |
| `ActorSpawnRequested` | `SubagentActorEngine.Spawn` | `Role == Legion-Commander && !LegionExecutionScope.IsAuthorized` | `SpawnRejected` | Throw `InvalidOperationException` enforcing slash-only trigger invariant |
| `ActorIdle` | `SubagentActorEngine.DispatchAsync` | `RecursionDepth == 0` and actor exists | `ActorMultiTurnRunning` | Reuse or create isolated actor `ILLMProvider`; loop turns `< MaxTurns` while tool calls occur |
| `ActorMultiTurnRunning` | Turn emits `ToolCallStart` | `actor.CanExecuteTool(toolName) == true` | `ActorMultiTurnRunning` | Execute tool via `ToolOrchestrator`, append `tool_result` envelope, advance turn |
| `ActorMultiTurnRunning` | Turn emits final text with `0` tool calls | `turn < MaxTurns` | `ActorIdle` | Preserve actor provider history for future Rework `dispatch`; commit milestone & return result |

---

## 6. Machine-Verifiable Acceptance Criteria

### AC-1: Full-Stack Effort Level (`xhigh` Included) & Anthropic/Gemini/AGY Thinking Wiring
Given `CliOptions`, `AppState.ActiveEffort`, `/effort`, `GeminiCliProvider`, `GeminiProvider`, and `ClaudeService`,
When `--effort xhigh` or `/effort high` is configured and queries are streamed across Gemini REST, Claude REST (`claude-opus-5-5-high`), and Antigravity CLI,
Then `CliOptions.Parse(["--effort", "xhigh"])` succeeds without validation errors, `GeminiCliProvider` includes `--effort xhigh` in `ProcessStartInfo.ArgumentList`, `GeminiProvider` sets `thinkingConfig.thinkingLevel` and scales `maxOutputTokens` (`65536` for `xhigh`), and `ClaudeService` sends `thinking: { type: "enabled", budget_tokens: ... }` with `max_tokens > budget_tokens` while streaming `thinking_delta` as `LLMStreamEventType.ThinkingDelta` and preserving `signature_delta` across tool-call turns.

### AC-2: `GeminiCliProvider` Hybrid `--conversation` Delta Continuity & Stateless API Mode
Given a stateful CLI `GeminiCliProvider` instance (`!isApiMode`) versus an API-mode `GeminiCliProvider` instance (`EmptyToolRegistry`),
When Turn 1 emits a `stream-json` event containing `"conversation_id": "conv-123"` and Turn 2 sends a follow-up prompt,
Then Turn 2 in CLI mode passes `--conversation` `"conv-123"` with only the Turn 2 delta payload (omitting `[AVAILABLE TOOLS]` re-dump), calling `SetHistory` clears `"conv-123"` back to bootstrap mode, and API mode never passes `--conversation`.

### AC-3: Zero-Duplication Command Handler Facade Parity
Given all 6 handler classes in `Claude4Net.Commands.Handlers` (`ProviderCommands`, `SystemCommands`, `AgentGoalCommands`, `AgentControlCommands`, `FileCommands`, `SpecVerifyCommands`) and `CommandRegistry`,
When invoking commands through `CommandRegistry` or directly via `Claude4Net.Commands.Handlers.*` and `Claude4Net.Runtime.Handlers.*`,
Then `Claude4Net.Commands.Handlers` contains thin delegating wrappers to `Claude4Net.Runtime.Handlers` with zero duplicated business logic bodies, `/effort`, `/agent-legion`, and `/legion` are registered in `CommandRegistry`, and all existing command tests pass unchanged.

### AC-4: Terukirdo v6.0 9-Role Multi-Turn Actor Loop, Handle Reuse, Slash-Lock & Tactical Radio
Given `SubagentRolePresets`, `SubagentActorEngine`, `SubagentTool`, `WorkerAgentTask`, and `SharedContextBlackboard`,
When spawning and dispatching subagents across multi-turn tool-calling tasks and Rework cycles,
Then all 9 v6.0 roles resolve with strict write confinement (`IsReadOnly == false` only for `AGY-Worker` and `Legion-Worker`), `model = "inherit"` resolves dynamically to `AppState.ActiveModel`, `Legion-Commander` spawn throws `InvalidOperationException` outside `LegionExecutionScope` and succeeds inside `/agent-legion`, multi-turn tool calls execute up to `MaxTurns` on an isolated provider without mutating the parent singleton provider history, a second `dispatch` on the same `actorId` retains prior turn history, and `SharedContextBlackboard` assigns strictly monotonic `#seq` numbers to `TacticalRadio` messages.

### AC-5: `:7836` OpenAI `reasoning_effort` Validation, `AsyncLocal` Concurrency Isolation & Full Test Pass
Given the `:7836` `Claude4NetApiServer` handling concurrent `/v1/chat/completions` requests and the full `Claude4Net.slnx` test suite,
When concurrent requests specify distinct valid `reasoning_effort` values (`"low"` vs `"xhigh"`) or an invalid value (`"ultra"`),
Then `"ultra"` fails fast with HTTP `400` (`invalid_request_error`, `param: "reasoning_effort"`), concurrent valid requests observe their own `EffortScope.Current` without mutating `AppState.ActiveEffort`, `dotnet build Claude4Net.slnx -c Release` finishes with `0 Errors` and `0 Warnings`, and all unit and integration tests pass (`exit_code == 0`).

---

## 7. Execution Cards

```yaml
Card_1:
  title: "Wire Full-Stack EffortLevel (xhigh), EffortScope AsyncLocal, /effort Command, Claude Extended Thinking & API reasoning_effort"
  target_skill: "implement-feature"
  verification_level: "L3"
  why: "CLI --effort and OpenAI API reasoning_effort are currently disconnected from actual provider requests, and ClaudeService lacks Extended Thinking streaming and signature preservation."
  operational_definition: "CLI flags, /effort REPL commands, and concurrent :7836 HTTP requests deterministically control thinking budgets across AGY, Gemini REST, and Claude REST without thread races."
  primary_failure_cost: "Silent ignoring of user-specified reasoning effort, HTTP 400 errors on Anthropic multi-turn thinking tool calls, or cross-request effort leakage under concurrent API load."
  unacceptable_failures:
    - "Mutating static AppState.ActiveEffort from HTTP API request handlers"
    - "Sending Anthropic max_tokens <= budget_tokens"
    - "Breaking existing ILLMProvider.StreamQueryAsync binary interface signature"
  runtime_scenarios:
    - "CLI startup with --effort xhigh and interactive switching via /effort low and /effort auto"
    - "10 concurrent POST /v1/chat/completions calls with distinct reasoning_effort values"
    - "Multi-turn ClaudeService tool call with thinking_delta and signature_delta blocks"
  recovery_expectations: "Clearing /effort auto resets AppState.ActiveEffort to null so model-tier defaults resume immediately."
  observability_requirements: "/effort without arguments displays current ActiveEffort and model-resolved effective effort."
  allowed_files:
    - "Claude4Net.SDK/EffortScope.cs"
    - "Claude4Net.SDK/AppState.cs"
    - "Claude4Net.Cli/Bootstrap/CliOptions.cs"
    - "Claude4Net.Cli/Program.cs"
    - "Claude4Net.Api/GeminiProvider.cs"
    - "Claude4Net.Api/ClaudeService.cs"
    - "Claude4Net.Runtime/ApiServer/Models/OpenAiModels.cs"
    - "Claude4Net.Runtime/ApiServer/OpenAiRequestValidator.cs"
    - "Claude4Net.Runtime/ApiServer/Claude4NetApiServer.cs"
  forbidden_files:
    - ".agents/**"
    - "docs/ebook/**"
    - "Claude4Net.MyPlugins/ImageEngineTool.cs"
  acceptance_criteria: "AC-1, AC-5"

Card_2:
  title: "Implement GeminiCliProvider Hybrid --conversation Delta Session and Zero-Duplication Command Handler Facade"
  target_skill: "implement-feature"
  verification_level: "L2"
  why: "Re-dumping full JSON conversation history on every AGY turn wastes O(N^2) tokens and spawns orphan brain directories, while 1,500 lines of duplicated handlers across Commands and Runtime invite silent drift."
  operational_definition: "Stateful CLI AGY turns reuse captured conversation_id via --conversation with automatic fallback on failure, and Claude4Net.Commands.Handlers delegates cleanly in 1 line per method to Claude4Net.Runtime.Handlers."
  primary_failure_cost: "Lost conversation state on AGY turn 2+, broken stateless :7836 API passthrough, or behavioral regression in slash commands."
  unacceptable_failures:
    - "Passing --conversation in stateless API mode (EmptyToolRegistry)"
    - "Leaving duplicated multi-line handler implementations across Commands.Handlers and Runtime.Handlers"
  runtime_scenarios:
    - "Turn 1 captures conversation_id from stream-json; Turn 2 passes --conversation <id> and --effort <level>"
    - "agy --conversation failure or SetHistory() call resets conversation_id and falls back to full bootstrap"
    - "Executing /model, /effort, /usage, /api, /goal, /spec, /verify via both CommandRegistry and Runtime.Handlers"
  recovery_expectations: "Any non-zero exit on --conversation transparently retries once using full bootstrap history without losing user messages."
  observability_requirements: "Exposed CurrentAgyConversationId property (internal/public read-only) for deterministic unit verification."
  allowed_files:
    - "Claude4Net.Api/GeminiCliProvider.cs"
    - "Claude4Net.Runtime/Handlers/ProviderCommands.cs"
    - "Claude4Net.Runtime/Handlers/SystemCommands.cs"
    - "Claude4Net.Runtime/Handlers/AgentGoalCommands.cs"
    - "Claude4Net.Runtime/Handlers/AgentControlCommands.cs"
    - "Claude4Net.Runtime/Handlers/FileCommands.cs"
    - "Claude4Net.Runtime/Handlers/SpecVerifyCommands.cs"
    - "Claude4Net.Commands/Handlers/ProviderCommands.cs"
    - "Claude4Net.Commands/Handlers/SystemCommands.cs"
    - "Claude4Net.Commands/Handlers/AgentGoalCommands.cs"
    - "Claude4Net.Commands/Handlers/AgentControlCommands.cs"
    - "Claude4Net.Commands/Handlers/FileCommands.cs"
    - "Claude4Net.Commands/Handlers/SpecVerifyCommands.cs"
    - "Claude4Net.Commands/CommandRegistry.cs"
  forbidden_files:
    - ".agents/**"
    - "docs/ebook/**"
  acceptance_criteria: "AC-1, AC-2, AC-3"

Card_3:
  title: "Overhaul In-Process Subagent Engine to Terukirdo v6.0 9-Role Multi-Turn Loop, Handle Reuse, Slash-Lock & Tactical Radio"
  target_skill: "implement-feature"
  verification_level: "L3"
  why: "SubagentTool and WorkerAgentTask currently contaminate singleton provider history, duplicate prompts, and terminate after 1 turn before reading tool results, preventing real multi-step subagent work."
  operational_definition: "All 9 Terukirdo v6.0 roles run isolated multi-turn tool loops up to MaxTurns with stateful handle reuse across dispatches, strict slash-only locking on Legion-Commander, and lock-free #seq Tactical Radio coordination."
  primary_failure_cost: "Corrupted parent conversation history, premature 1-turn subagent termination after tool calls, or unauthorized natural-language Legion-Commander activation."
  unacceptable_failures:
    - "Sharing the parent singleton ILLMProvider instance with child subagents"
    - "Allowing any Read-Only role (7 of 9 roles) to execute write, edit, multi_edit, or apply_patch tools"
    - "Allowing Legion-Commander spawn when LegionExecutionScope.IsAuthorized is false"
  runtime_scenarios:
    - "Subagent executes 3 sequential tool calls across 4 turns and returns synthesized output while parent provider history stays empty"
    - "Rework dispatch to an existing actorId preserves Turn 1 context without re-spawning"
    - "Concurrent Legion-Worker tasks post and read monotonic #seq messages via SharedContextBlackboard TacticalRadio"
  recovery_expectations: "429 quota exhaustion preserves Mutual Auto-Fallback (gemini <-> alibaba -> ollama) on isolated request providers; Kill(actorId) cancels active loops and releases actor provider state."
  observability_requirements: "WorkerAgentEvent publishes turn/tool progress to AgentRunObserverHub and SubagentTaskResult reports accurate ExecutedTurns and ToolCallCount."
  allowed_files:
    - "Claude4Net.SDK/Actors/SubagentModels.cs"
    - "Claude4Net.Runtime/Actors/SubagentRolePresets.cs"
    - "Claude4Net.Runtime/Actors/SharedContextBlackboard.cs"
    - "Claude4Net.Runtime/Actors/SubagentActor.cs"
    - "Claude4Net.Runtime/Actors/SubagentActorEngine.cs"
    - "Claude4Net.Runtime/Actors/SubagentTool.cs"
    - "Claude4Net.Runtime/Actors/WorkerAgentTask.cs"
    - "Claude4Net.Runtime/Handlers/LegionCommands.cs"
    - "Claude4Net.Runtime/ProviderRegistry.cs"
    - "Claude4Net.Runtime/ProviderFactory.cs"
  forbidden_files:
    - ".agents/**"
    - "docs/ebook/**"
  acceptance_criteria: "AC-3, AC-4"

Card_4:
  title: "Add Comprehensive Runtime v3.1 Modernization Test Suite and Synchronize 4-Tier Memory & Handoff Ledger"
  target_skill: "verify-change"
  verification_level: "L3"
  why: "Every new runtime wire (--effort, --conversation delta, handler facade, 9-role multi-turn actor loop, slash-lock, TacticalRadio, and concurrent API reasoning_effort) requires deterministic automated regression proof."
  operational_definition: "RuntimeV31ModernizationTests and the entire existing 1,254-test suite pass with 0 warnings and 0 errors, and 4-tier memory/handoff ledgers accurately record the v3.1 architecture."
  primary_failure_cost: "Unverified edge cases in multi-turn tool loops, Anthropic signature blocks, or concurrent AsyncLocal scopes."
  unacceptable_failures:
    - "Weakening or deleting any existing baseline test assertion in Claude4Net.Tests/*"
    - "Any compiler warning, failing test, or file:/// URI in memory/handoff docs"
  runtime_scenarios:
    - "Full Release build and unfiltered dotnet test run across all 1,254+ tests"
  recovery_expectations: "All AppState-mutating tests run under [Collection(\"AppState\")] and restore static state in finally/Dispose."
  observability_requirements: "Raw exit_code == 0 evidence recorded in docs/Terukirdo_Trajectory.txt and docs/handoff/current-state.md."
  allowed_files:
    - "Claude4Net.Tests/RuntimeV31ModernizationTests.cs"
    - "MEMORY.md"
    - "docs/handoff/current-state.md"
    - "docs/handoff/decisions.md"
    - "docs/handoff/next-actions.md"
    - "docs/Terukirdo_Trajectory.txt"
    - "docs/specs/claude4net_v3_1_runtime_modernization.spec.md"
  forbidden_files:
    - "tests/harness/**"
    - ".agents/**"
    - "docs/ebook/**"
  acceptance_criteria: "AC-1, AC-2, AC-3, AC-4, AC-5"
```
