# SPECIFICATION: Claude4Net v2.5 Architecture & System Specification
**Document ID:** `SPEC-20260905-CLAUDE4NET-SYSTEM-V2.5`
**System Name:** Claude4Net (.NET 10 In-Process AI Agent Runtime & Orchestration Engine)
**Orchestrator:** 테르키르도 (Terukirdo) — Terukirdo Protocol v5.5 1st-Class Maid Orchestrator
**Status:** `ACTIVE / SSOT`
**Target Platform:** Windows 10/11, .NET 10 (net10.0), C# 13
**Last Updated:** 2026-09-05

---

## 1. System Mission & Architectural Principles

Claude4Net은 .NET 10 기반의 초고성능 인프로세스(In-Process) AI 에이전트 런타임이자 멀티 모델 오케스트레이션 시스템입니다.
프로토콜 v5.5를 준수하는 전속 메이드 오케스트레이터 **테르키르도(Terukirdo)**가 메인 턴과 의사결정을 관제하며, 복잡한 작업을 자율 분해하여 특화된 서브에이전트에게 위임·검증합니다.

```mermaid
flowchart TB
    User(["주인님 (Master / User)"]) <-->|"Lumen TUI / CLI\nHTTP API (Port 7836)"| Terukirdo["메인 오케스트레이터\n🎀테르키르도 (AgentLoop)"]

    subgraph Hub ["반응형 통신 및 컨텍스트 허브"]
        ObserverHub["AgentRunObserverHub\n(Pub/Sub Event Router)"]
        Blackboard["SharedContextBlackboard\n(Immutable Snapshots)"]
    end

    subgraph Subagents ["서브에이전트 액터 런타임 (WorkerAgentTask on Task.Run)"]
        Plan["Terukirdo-Plan\n(Read-Only | Gemini Ultra)"]
        Worker["AGY-Worker\n(Write | Alibaba Qwen)"]
        Reviewer["First-Reviewer\n(Read-Only | Gemini Ultra)"]
        Expert["Tech-Expert\n(Read-Only | Gemini Ultra)"]
        Controller["Universal-Final-Controller\n(Read-Only | Gemini Ultra)"]
        Approach["Final-Approach-Control\n(Read-Only | Gemini Ultra)"]
    end

    subgraph Defense ["4중 심층 방어 LLM 게이트웨이"]
        Router["Dynamic Provider Router"]
        Alibaba["Alibaba Standard\n(qwen3.8-max)"]
        Gemini["Gemini Ultra\n(gemini-3.8-flash / 3.1-pro)"]
        Ollama["Local Ollama\n(qwen2.5-coder / llama3)"]
    end

    Terukirdo --> Subagents
    Subagents -->|"스트리밍 이벤트"| ObserverHub
    Subagents -->|"마일스톤 커밋"| Blackboard
    ObserverHub -->|"실시간 UI 반영"| Terukirdo
    Blackboard -->|"불변 컨텍스트 조회"| Subagents
    Subagents --> Router
    Router --> Alibaba
    Router --> Gemini
    Alibaba -.->|"429 상호 폴백"| Gemini
    Gemini -.->|"429 상호 폴백"| Alibaba
    Alibaba & Gemini -.->|"전체 소진 시"| Ollama
```

### 핵심 아키텍처 원칙 (Core Principles)
1. **Zero IPC / 100% In-Process .NET 10**: 외부 프로세스나 무거운 컨테이너 통신 없이, 단일 CLR 프로세스 내에서 스레드와 `Task.Run`으로 모든 에이전트와 도구를 구동하여 제로 IPC 지연시간(Sub-millisecond)을 실현합니다.
2. **Supervisor-Observer Decoupling (탈집중화)**: 메인 `AgentLoop`가 모든 툴 호출과 토큰 스트림을 직접 처리하는 병목을 해소하고, 독립된 `WorkerAgentTask`가 백그라운드에서 동작하며 메인 루프는 옵저버 패턴(`AgentRunObserverHub`)으로 진행 상황을 구독합니다.
3. **Strict Privilege Isolation (엄격한 권한 분립)**: 코드를 생성·수정할 수 있는 주체는 오직 `AGY-Worker`뿐이며, 기획·리뷰·검증을 담당하는 5개 역할은 쓰기 도구 호출이 원천 차단된 Read-Only 상태로 격리됩니다.
4. **Dynamic Provider Routing & Mutual Fallback**: 모델별 특성과 요금제(Alibaba Standard vs Gemini Ultra)에 따라 역할을 자동 배분하고, 429 쿼터 한도 소진 시 상호 자동 폴백하여 무중단 연속성을 보장합니다.

---

## 2. 모듈 구성 및 계층 경계 (Module Architecture)

| 모듈 | 책임 및 주요 구성 요소 |
| :--- | :--- |
| **`Claude4Net.SDK`** | • 공통 데이터 모델 및 불변 인터페이스<br>• `SubagentActorDescriptor`, `SubagentTaskResult`, `WorkerAgentEvent`, `WorkerEventType`<br>• `ITool`, `ILLMProvider`, `GoalState`, `PathSafetyResult`, `SystemPromptBuilder` |
| **`Claude4Net.Runtime`** | • 메인 턴 오케스트레이션 루프 (`AgentLoop.cs`)<br>• 인프로세스 액터 엔진 (`SubagentActorEngine.cs`)<br>• 6대 랄프 루프 역할 프리셋 및 라우팅 (`SubagentRolePresets.cs`)<br>• 백그라운드 작업 루프 (`WorkerAgentTask.cs`)<br>• 옵저버 이벤트 허브 (`AgentRunObserverHub.cs`)<br>• 불변 상태 블랙보드 (`SharedContextBlackboard.cs`)<br>• 도구 보안 및 권한 집행기 (`ToolOrchestrator.cs`, `PermissionEnforcer.cs`)<br>• 임베디드 Kestrel Minimal API 서버 (`Claude4NetApiServer.cs`) |
| **`Claude4Net.Cli`** | • ANSI 단일 패스 무깜빡임 터미널 렌더러 (`LumenTerminalRenderer.cs`)<br>• 무중단 Windows 콘솔 입력 매니저 (`ConsoleInputManager.cs`)<br>• 동적 스피너 및 반응형 프레임 빌더 (`LumenFrameBuilder.cs`)<br>• TUI 이벤트 리듀서 (`LumenReducer.cs`)<br>• 히스토리 셀 렌더러 (`SubagentRunCell.cs`, `ThinkingCell.cs`, `AssistantResponseCell.cs`) |
| **`Claude4Net.Api`** | • 멀티 벤더 LLM 어댑터 파이프라인 (`QwenProvider.cs`, `GeminiProvider.cs`, `GeminiCliProvider.cs`, `ClaudeProvider.cs`, `OllamaProvider.cs`)<br>• 알리바바 DashScope 불변 프리픽스 프롬프트 캐시 최적화 |
| **`Claude4Net.Commands`** | • 슬래시 명령어 레지스트리 (`/model`, `/provider`, `/api`, `/goal`, `/yolo`, `/status` 등) |
| **`Claude4Net.MyPlugins`** | • 컴퓨터 유즈(GUI 제어) 플러그인 (`ComputerInputInjector.cs`, `ComputerScreenCapturer.cs`, `ComputerWindowManager.cs`)<br>• 비대화형/헤드리스 세션 안전 폴백 보장 |
| **`Claude4Net.Tests`** | • 1,130개 이상의 단위·통합·블랙박스 테스트 스위트 (100% All-Pass) |

---

## 3. 서브에이전트 액터 런타임 & 탈집중화 모델 (Decoupled Worker Architecture)

### 3.1 랄프 루프(Ralph Loop) 6대 표준 역할 매트릭스

테르키르도 프로토콜 v5.5에 정의된 6대 역할은 고유의 권한과 기본 모델을 부여받습니다:

| 역할 (Role) | 권한 | 기본 Provider / Model | 허용 도구 (Allowed Tools) | 주 임무 |
| :--- | :---: | :--- | :--- | :--- |
| **`Terukirdo-Plan`** | Read-Only | `gemini` / `gemini-3.1-pro-high` | `read_file`, `ls`, `codegraph`, `view_file` | 마일스톤 수립, 요구사항 분석, 태스크 분해 |
| **`AGY-Worker`** | **Write** | `alibaba` / `qwen3.8-max` | `read_file`, `write_file`, `edit_file`, `ls`, `bash`, `codegraph` | **유일한 코드 구현 주체**, 리팩터링, 빌드 |
| **`First-Reviewer`** | Read-Only | `gemini` / `gemini-3.8-flash-high` | `read_file`, `ls`, `codegraph` | 코드 정적 분석, 보안 취약점 감사, Finding 발행 |
| **`Tech-Expert`** | Read-Only | `gemini` / `gemini-3.1-pro-high` | `read_file`, `ls`, `codegraph` | 시스템 경계 무결성, 성능, 아키텍처 심판 |
| **`Universal-Final-Controller`** | Read-Only | `gemini` / `gemini-3.8-flash-high` | `read_file`, `ls`, `bash`, `codegraph` | 빌드 스크립트 실행, 100% 테스트 무결성 검증 |
| **`Final-Approach-Control`** | Read-Only | `gemini` / `gemini-3.8-flash-high` | `read_file`, `ls`, `bash`, `codegraph` | Git staged diff 및 무결점 커밋 게이트 심판 |

> [!IMPORTANT]
> **권한 격리 규칙**:
> 1. `AGY-Worker`를 제외한 모든 역할은 파일 생성(`write_file`), 편집(`edit_file`), 삭제 도구 호출이 원천 차단되며 시도 시 `Security policy violation` 예외가 발생합니다.
> 2. 모든 서브에이전트는 `subagents` 도구 재귀 호출이 차단되어 `MaxRecursionDepth = 1`을 강제합니다.

### 3.2 백그라운드 WorkerAgentTask 실행 흐름
1. `SubagentTool` 또는 오케스트레이터가 `dispatch`를 요청하면 `WorkerAgentTask`가 `Task.Run`을 통해 백그라운드 스레드풀에서 즉시 비동기 구동됩니다.
2. 각 워커는 독립된 `ILLMProvider` 세션, 격리된 턴 예산(`MaxTurns`), 전용 `CancellationTokenSource`를 가집니다.
3. 워커의 토큰 및 사고 과정은 메인 스레드를 블로킹하지 않고 `AgentRunObserverHub`로 비동기 발행됩니다.

### 3.3 공유 컨텍스트 블랙보드 (SharedContextBlackboard)
* **불변 스냅샷 (`BlackboardSnapshot`)**: 동시 실행 중인 워커들은 동기화 락 경합 없이 최신 상태의 읽기 전용 스냅샷을 안전하게 참조합니다.
* **원자적 마일스톤 커밋 (`CommitMilestone`)**: 작업이 성공 완료되면 결과 산출물과 메타데이터가 직렬화되어 블랙보드에 누적 기록되며, 실패 시 롤백 트랜잭션을 보존합니다.

---

## 4. 동적 프로바이더 라우팅 & 4중 쿼터 심층 방어 체계

```mermaid
sequenceDiagram
    autonumber
    participant Orch as 오케스트레이터 (테르키르도)
    participant Engine as SubagentActorEngine
    participant Tool as SubagentTool
    participant Alibaba as Alibaba DashScope
    participant Gemini as Gemini Ultra
    participant Ollama as Local Ollama
    participant TUI as Lumen TUI (Observer)

    Orch->>Engine: Spawn("AGY-Worker")
    Engine-->>Tool: Descriptor (Provider: alibaba, Model: qwen3.8-max)
    Orch->>Tool: Dispatch("코드를 구현하라")
    Tool->>Alibaba: StreamQueryAsync()
    alt 429 Quota Exceeded 발생
        Alibaba-->>Tool: 429 Rate Limit / Quota Error
        Tool->>TUI: PublishAsync(Quota Alert Banner)
        Tool->>Gemini: Mutual Fallback -> StreamQueryAsync()
        Gemini-->>Tool: 성공 스트리밍 완료
    else 양대 클라우드 모두 소진
        Gemini-->>Tool: 429 / Network Error
        Tool->>Ollama: Offline Fallback (qwen2.5-coder)
        Ollama-->>Tool: 로컬 모델 완료
    end
    Tool-->>Orch: SubagentTaskResult (Success)
```

### 4.1 역할별 최적 프로바이더 자동 라우팅
* **Alibaba Standard 최적화**: 코드 생성 및 수정 작업량이 많은 `AGY-Worker`에게는 알리바바 스탠다드 요금제에 최적화된 `alibaba` / `qwen3.8-max`를 기본 라우팅하여 높은 벤치마크 품질과 비용 효율을 달성합니다.
* **Gemini Ultra 최적화**: 넓은 컨텍스트 창(1M 토큰)과 심층 분석이 요구되는 기획·리뷰·검증 역할(`Plan`, `Reviewer`, `TechExpert`, `Controller`)에게는 제미나 울트라 요금제의 `gemini` / `gemini-3.8-flash-high` 및 `gemini-3.1-pro-high`를 기본 배정합니다.
* **사용자 명시적 오버라이드 지원**: 서브에이전트 요청 시 명시적으로 `provider`나 `model`을 전달한 경우 프리셋 기본값보다 우선 적용됩니다.

### 4.2 4중 쿼터 심층 방어 (Mutual Auto-Fallback)
1. **1계층 (상호 자동 전환 - Mutual Fallback)**:
   * `alibaba` 429/한도 초과 시 ➔ 무중단으로 `gemini`로 자동 전환.
   * `gemini` 429/한도 초과 시 ➔ 무중단으로 `alibaba`로 자동 전환.
2. **2계층 (오프라인 로컬 폴백)**: 외부 클라우드 프로바이더 전체 장애/쿼터 소진 시 로컬 `ollama` (`llama3`, `qwen2.5-coder`)로 안전 인계.
3. **3계층 (Lumen TUI 실시간 옵저버 알림)**: 프로바이더 자동 전환 발생 시 `AgentRunObserverHub`를 통해 터미널에 실시간 쿼터 전환 알림 배너 표출.
4. **4계층 (블랙보드 무손실 보존)**: 쿼터 전환 중단이 발생하더라도 기존 마일스톤 데이터와 작업 맥락을 100% 보존.

---

## 5. 터미널 UI & 사용자 경험 (Lumen TUI Engine)

### 5.1 콘솔 입력 무중단화 (ConsoleInputManager)
* **동기식 블로킹 제거**: 과거 `Console.ReadKey(true)` 호출로 인한 메인 UI 스레드 멈춤(Freeze) 현상을 완전히 제거하고, Windows API `PeekConsoleInput` / `ReadConsoleInput` 기반의 네이티브 논블로킹 이벤트 펌프 구축.
* **마우스 드래그 고속 드레인**: 마우스 이동 이벤트가 수백 건 누적되더라도 0초 즉각 드레인하여 입력 지연 해소.

### 5.2 ANSI 단일 패스 무깜빡임 렌더러 (LumenTerminalRenderer)
* **원자적 쓰기 직렬화**: 전역 `_renderLock`을 통해 백그라운드 토큰 스트림(`RenderAppend`)과 화면 리프레시(`RenderFull`) 간의 레이스 컨디션 차단.
* **단일 버퍼 플러시**: 커서 이동, 화면 지우기, 레이아웃 출력을 단일 바이트 버퍼로 합쳐 1회에 `Console.Out`으로 전송하여 깜빡임과 티어링 0% 구현.
* **동적 10프레임 스피너**: 실행 상태에 따라 부드러운 점자 스피너(`⠋`, `⠙`, `⠹`, `⠸`, `⠼`, `⠴`, `⠦`, `⠧`, `⠇`, `⠏`) 렌더링.

### 5.3 아코디언 히스토리 셀
* **`SubagentRunCell`**: 서브에이전트 구동 시 접이식 아코디언 형태로 진행률, 상태 배지, 최종 출력을 깔끔하게 압축 표시.
* **`AssistantResponseCell`**: 어시스턴트 출력 라벨을 `🎀테르키르도♥ :`로 커스텀 렌더링.
* **`ThinkingCell`**: 사고 스트림을 `[[사고 완료]]` 이스케이프 처리하여 Spectre.Console 마크업 파서 크래시 원천 차단.

---

## 6. 보안, 권한 및 도구 집행 정책 (Security & Safety)

### 6.1 권한 모드 (Permission Modes)
1. **Safe Mode**: 모든 고위험 툴 및 외부 접근에 대해 사용자 승인을 요구.
2. **YOLO Mode (`PermissionMode.Yolo` / `DangerFullAccess`)**:
   * 외부 작업공간 접근 및 도구 실행 시 대화상자 팝업 없이 **자동 승인(Auto-Enter)** 처리.
   * 터미널에 `⚡ [[YOLO]] Outside workspace access auto-approved.` 알림을 실시간 출력하며 사용자 개입 없이 자동화 워크플로우 완주.

### 6.2 도구 예산 및 타임아웃 방어
* **`ToolExecutionTimeoutException`**: 도구 실행에 시간 예산(`Timeout`)을 부여하여 좀비 프로세스나 무한 대기 도구가 루프를 장악하지 못하도록 안전 취소.
* **자동 체크포인트 및 롤백**: 파일 수정 도구 실행 전 `CheckpointStore`를 통해 자동 섀도우 백업 생성.

---

## 7. 인프로세스 OpenAI 표준 호환 API 서버 (Port 7836)

Claude4Net은 CLI 환경뿐만 아니라 외부 클라이언트(Open WebUI, LibreChat, Continue.dev, Hermes, OpenCode)와 직접 연동할 수 있는 Kestrel Minimal API 서버를 내장하고 있습니다.

* **엔드포인트**:
  * `POST /v1/chat/completions`: SSE 스트리밍, 비스트리밍, Function Calling/도구 호출, `<think>` 태그 기반 `reasoning_content` 추출.
  * `GET /v1/models`, `GET /v1/models/{model}`: 모델 목록 및 단일 모델 카드 조회.
  * `POST /v1/embeddings`: 표준 벡터 임베딩 생성.
  * `GET /api/v1/status`, `GET /api/v1/health`, `GET /api/v1/usage`: 런타임 진단 및 토큰 사용량 게이지.
* **보안 및 인증**: Bearer 토큰 및 `x-api-key` 지원 (`c4n-sk-...`).

---

## 8. 품질 지표 및 검증 기준 (Quality Gate Standards)

| 검증 항목 | 기준 | 현재 달성 상태 |
| :--- | :--- | :---: |
| **솔루션 빌드** | Release 모드 경고 0개, 오류 0개 (Zero-Defect) | **PASS (0 Errors, 0 Warnings)** |
| **단위/통합 테스트** | 서브에이전트, 액터, 라우팅, 터미널, API 전체 테스트 100% 통과 | **PASS (1,130+ Passed, 0 Failed)** |
| **Git 형상 무결성** | `git diff --check`, `git diff --cached --check` 공백/개행 결함 0건 | **PASS (Exit Code 0)** |
| **권한 격리 준수** | 비-워커의 쓰기 도구 호출 시 100% 차단 | **PASS (Verified)** |
| **429 쿼터 내결함성** | 429 감지 시 무중단 상호 폴백 및 TUI 경고 통지 | **PASS (Verified)** |
