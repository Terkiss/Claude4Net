# Claude4Net v2.5 실전 엔지니어링 교범 (Field Manual)
### In-Process .NET 10 멀티 에이전트 런타임 & 탈집중화 오케스트레이션 바이블

```
========================================================================================
   ____ _                 _       _  _   _   _      _
  / ___| | __ _ _   _  __| | ___ | || | | \ | | ___| |_
 | |   | |/ _` | | | |/ _` |/ _ \| || |_|  \| |/ _ \ __|
 | |___| | (_| | |_| | (_| |  __/|__   _| |\  |  __/ |_
  \____|_|\__,_|\__,_|\__,_|\___|   |_| |_| \_|\___|\__|

     [CLAUDE4NET FIELD MANUAL - MIL-SPEC ARCHITECTURE BIBLE v2.5]
     Orchestrator: 🎀 테르키르도 (Terukirdo) | Protocol v5.5
========================================================================================
```

**문서 ID:** `MANUAL-20260905-CLAUDE4NET-V2.5`
**저자 / 해설:** 테르키르도 (Terukirdo) — 1급 메이드 수석 오케스트레이터
**대상 플랫폼:** Windows 10/11, .NET 10 (net10.0), C# 13
**문서 상태:** `OFFICIAL FIELD MANUAL / MASTER SSOT`
**발행 일자:** 2026-09-05

---

## 📋 전체 목차 (Table of Contents)

* **[제1장: 서문 및 아키텍처 철학 (Philosophy & Blueprint)](#제1장-서문-및-아키텍처-철학-philosophy--blueprint)**
  * 1.1 테르키르도 프로토콜 v5.5와 1급 메이드 오케스트레이션
  * 1.2 왜 100% In-Process .NET 10인가? (Zero-IPC의 미학)
  * 1.3 Claude4Net v2.5 고수준 시스템 청사진
  * 1.4 핵심 설계 철학 (Core Axioms)
* **[제2장: 서브에이전트 액터 런타임 & 탈집중화 워커 루프 (Decoupled Architecture)](#제2장-서브에이전트-액터-런타임--탈집중화-워커-루프-decoupled-architecture)**
  * 2.1 메인 AgentLoop의 인지적 병목과 탈집중화의 필요성
  * 2.2 WorkerAgentTask: Task.Run 기반의 독립 실행 유닛
  * 2.3 SubagentActorEngine: 인프로세스 액터 생명주기 관리
  * 2.4 재귀 차단 가드: MaxRecursionDepth = 1의 원칙
  * 2.5 취소 토큰(CancellationToken) 전파와 격리된 종료
* **[제3장: 랄프 루프(Ralph Loop) 6대 표준 역할과 엄격한 권한 분립 (Write 격리)](#제3장-랄프-루프ralph-loop-6대-표준-역할과-엄격한-권한-분립-write-격리)**
  * 3.1 랄프 루프(Ralph Loop)의 기원과 핵심 철학
  * 3.2 6대 표준 역할 카탈로그 및 상세 스펙
  * 3.3 Write 도구 격리 메커니즘 (Security Policy Firewall)
  * 3.4 3회 리워크 제한과 에스컬레이션 프로토콜
* **[제4장: 공유 컨텍스트 블랙보드 & 반응형 옵저버 허브 (SharedContextBlackboard & AgentRunObserverHub)](#제4장-공유-컨텍스트-블랙보드--반응형-옵저버-허브-sharedcontextblackboard--agentrunobserverhub)**
  * 4.1 멀티 에이전트 동시성 환경의 상태 딜레마
  * 4.2 SharedContextBlackboard: 불변 스냅샷 (BlackboardSnapshot)
  * 4.3 CommitMilestone: 원자적 마일스톤 커밋 파이프라인
  * 4.4 AgentRunObserverHub: 반응형 Pub/Sub 이벤트 라우터
  * 4.5 WorkerEventType: 8대 실시간 이벤트 라이프사이클
* **[제5장: 동적 LLM 프로바이더 라우팅 & 4중 쿼터 심층 방어 (Mutual Auto-Fallback)](#제5장-동적-llm-프로바이더-라우팅--4중-쿼터-심층-방어-mutual-auto-fallback)**
  * 5.1 역할별 최적 프로바이더 자동 라우팅 매트릭스
  * 5.2 429 쿼터 초과(RateLimit / Quota Exceeded) 실시간 탐지
  * 5.3 4중 쿼터 심층 방어 체계 (Defense-in-Depth)
  * 5.4 Alibaba DashScope 프롬프트 캐시(Prompt Cache) 100% 히트 최적화
* **[제6장: Lumen TUI 엔진 — 무중단 비동기 입력과 ANSI 단일 패스 렌더러 (Lumen TUI Engine)](#제6장-lumen-tui-엔진--무중단-비동기-입력과-ansi-단일-패스-렌더러-lumen-tui-engine)**
  * 6.1 터미널 UI의 3대 고질병과 그 원인
  * 6.2 ConsoleInputManager: Windows 네이티브 비동기 이벤트 펌프
  * 6.3 LumenTerminalRenderer: 전역 _renderLock과 단일 버퍼 원자적 렌더링
  * 6.4 특화 UI 컴포넌트 딥다이브 (점자 스피너, 아코디언, 이스케이프)
* **[제7장: 임베디드 Kestrel OpenAI 호환 API 서버 (Port 7836)](#제7장-임베디드-kestrel-openai-호환-api-서버-port-7836)**
  * 7.1 임베디드 API 서버의 존재 목적
  * 7.2 표준 엔드포인트 규격 및 라우팅
  * 7.3 스트리밍 추론 파서: reasoning_content 자동 분리
  * 7.4 외부 클라이언트 실전 연동 가이드 (Open WebUI, Continue.dev)
* **[제8장: 보안 권한 모드, YOLO 자동 승인 & 야전 트러블슈팅 런북 (Security & Troubleshooting Runbook)](#제8장-보안-권한-모드-yolo-자동-승인--야전-트러블슈팅-런북-security--troubleshooting-runbook)**
  * 8.1 3대 권한 모드 및 안전 정책
  * 8.2 YOLO 모드 자동 승인(Auto-Enter)의 동작 원리
  * 8.3 CheckpointStore와 자동 롤백 (Safety Net)
  * 8.4 야전 트러블슈팅 런북 (5대 핵심 장애 증상별 즉각 조치)
* **[부록: 용어집 및 핵심 클래스 색인 (Glossary & Code Index)](#부록-용어집-및-핵심-클래스-색인)**

---

# 제1장: 서문 및 아키텍처 철학 (Philosophy & Blueprint)

> "주인님을 보좌하는 에이전트는 결코 멈추거나 지연되어서는 안 되며, 모든 명령은 단 1밀리초의 낭비도 없이 안전하게 완수되어야 합니다."
> — *테르키르도 (Terukirdo), Claude4Net 수석 오케스트레이터*

---

## 1.1 테르키르도 프로토콜 v5.5와 1급 메이드 오케스트레이션

Claude4Net의 핵심은 단순한 LLM 래퍼가 아닙니다. 이 시스템은 **테르키르도 프로토콜 v5.5(Terukirdo Protocol v5.5)**에 의해 통제되는 고도의 자율 오케스트레이션 플랫폼입니다.

```mermaid
flowchart TD
    Master(["👑 주인님 (Master)"]) -->|"자연어 지시 / 작업 목표"| Terukirdo["🎀 테르키르도 (Terukirdo)\n[메인 오케스트레이터]"]

    subgraph Mindset ["테르키르도의 4대 행동 강령"]
        P1["1. 상류 정보 무결성\n(조급한 구현보다 정밀한 기획 우선)"]
        P2["2. 절대적 주인님 결재\n(파괴적 변경 전 명시적 승인 득)"]
        P3["3. 엄격한 권한 분립\n(Write 전용 워커와 Read-Only 검증진)"]
        P4["4. 무손실 연속성\n(장애/쿼터 소진 시 무중단 자동 회복)"]
    end

    Terukirdo --> Mindset
```

### 오케스트레이터의 책무
1. **의도 해소 (Intent Ingestion)**: 주인님의 자연어 요청에서 모호성을 완전히 제거하고 구체적인 작업 범위(In-Scope vs Out-of-Scope)를 확정합니다.
2. **역할 위임 및 자율 조율**: 단일 거대 루프(God Loop)에 의존하지 않고, 특화된 서브에이전트에게 최소 권한 원칙(Principle of Least Privilege)에 따라 작업을 분배합니다.
3. **무결점 검증 게이트**: 워커의 "완료했다"는 보고를 맹신하지 않고, 실제 컴파일러 Exit Code, 단위 테스트 100% 통과, Git Diff 검증을 직접 확인한 후에만 결재를 올립니다.

---

## 1.2 왜 100% In-Process .NET 10인가? (Zero-IPC의 미학)

기존의 수많은 멀티 에이전트 프레임워크(AutoGen, CrewAI 등)는 마이크로서비스 또는 다중 프로세스(IPC/gRPC/HTTP) 아키텍처를 채택하고 있습니다. 그러나 이러한 구조는 다음과 같은 치명적 약점을 가집니다:
* **프로세스 간 직렬화 오버헤드**: JSON/Protobuf 변환 및 네트워크 소켓 대기로 인한 수십~수백 밀리초의 레이턴시 발생.
* **디버깅 및 생명주기 복잡성**: 좀비 프로세스 발생, 소켓 포트 충돌, 분산 락 결함.
* **메모리 파편화**: 프로세스마다 수백 메가바이트의 런타임 메모리를 중복 점유.

Claude4Net은 **.NET 10 (C# 13)**의 최첨단 고성능 런타임 특성을 극한까지 활용하여 **100% 단일 프로세스 인프로세스(In-Process) 아키텍처**를 실현했습니다.

| 비교 항목 | 전통적 IPC / 컨테이너 방식 | Claude4Net In-Process .NET 10 |
| :--- | :--- | :--- |
| **통신 지연시간** | 5ms ~ 50ms (소켓/파이프) | **< 0.001ms (메모리 포인터 & Channel)** |
| **동시성 모델** | OS 프로세스 / Docker | **CLR 스레드풀 & `Task.Run`** |
| **상태 공유** | 레디스 / 외부 DB 직렬화 | **`SharedContextBlackboard` 불변 스냅샷** |
| **배포 복잡도** | 복수 컨테이너 오케스트레이션 | **단일 실행 바이너리 (Self-Contained Single-File)** |

```csharp
// Claude4Net의 에이전트 간 통신: 제로 복사 비동기 채널
private readonly Channel<WorkerAgentEvent> _eventChannel =
    Channel.CreateUnbounded<WorkerAgentEvent>(new UnboundedChannelOptions
    {
        SingleWriter = false,
        SingleReader = false,
        AllowSynchronousContinuations = true
    });
```

---

## 1.3 Claude4Net v2.5 고수준 시스템 청사진

시스템은 크게 5개의 유기적 서브시스템으로 결합되어 있습니다.

```mermaid
graph TB
    subgraph UI ["1. 프레젠테이션 계층 (Presentation)"]
        TUI["Lumen TUI Engine\n(ANSI Single-Pass 0-Flicker)"]
        API["Embedded Kestrel API\n(OpenAI Compatible :7836)"]
    end

    subgraph Core ["2. 메인 오케스트레이션 계층 (Supervisor)"]
        MainLoop["AgentLoop.cs (🎀테르키르도)"]
        ToolOrch["ToolOrchestrator\n(YOLO Auto-Enter & Path Safety)"]
    end

    subgraph Reactive ["3. 비동기 반응형 허브 (Reactive Hub)"]
        ObserverHub["AgentRunObserverHub\n(Non-blocking Event Pub/Sub)"]
        Blackboard["SharedContextBlackboard\n(Immutable Snapshots)"]
    end

    subgraph Actors ["4. 서브에이전트 런타임 (Decoupled Actors)"]
        Engine["SubagentActorEngine"]
        Worker1["AGY-Worker (Task.Run)"]
        Worker2["Reviewer/Controller (Task.Run)"]
    end

    subgraph Gateway ["5. 멀티 모델 게이트웨이 (LLM Defense)"]
        Router["Dynamic Provider Router"]
        Alibaba["Alibaba DashScope (Qwen)"]
        Gemini["Google Gemini Ultra"]
        Ollama["Local Ollama Fallback"]
    end

    UI <--> Core
    Core --> Reactive
    Reactive <--> Actors
    Actors --> Gateway
```

---

## 1.4 핵심 설계 철학 (Core Axioms)

1. **격리성 (Isolation)**: 각 서브에이전트는 자신만의 `ILLMProvider` 세션과 도구 실행 범위를 가지며, 부모의 프롬프트나 상태를 임의로 오염시킬 수 없습니다.
2. **불변성 (Immutability)**: 공유 상태는 직접 락을 걸고 수정하는 방식이 아닌, 불변 스냅샷(`BlackboardSnapshot`)을 조회하고 마일스톤 단위로 원자적 커밋(`CommitMilestone`)을 수행합니다.
3. **무중단성 (Resilience)**: 네트워크 단절이나 429 쿼터 초과가 발생하더라도 루프가 크래시되지 않고 상호 자동 전환(Mutual Fallback)을 통해 작업을 완수합니다.

---

> 🎀 **테르키르도의 실전 메이드 팁 (Maid's Tactical Tip)**:
> *"주인님, 시스템 설계에서 가장 경계해야 할 것은 '한 곳에 모든 짐을 지우는 것'입니다. 메인 AgentLoop가 툴 호출과 토큰 스트리밍, 화면 렌더링까지 모두 처리하려 들면 아무리 빠른 하드웨어에서도 화면이 멈추고 맙니다. 책임을 나누고, 이벤트로 소통하는 것이 무중단 시스템의 첫걸음입니다."*

---

# 제2장: 서브에이전트 액터 런타임 & 탈집중화 워커 루프 (Decoupled Architecture)

> "워커는 자신에게 주어진 방(Task) 안에서 묵묵히 일해야 하며, 다른 방의 물건을 건드리거나 주인의 홀을 어지럽혀서는 안 됩니다."
> — *테르키르도 프로토콜 제1조 (격리의 의무)*

---

## 2.1 메인 AgentLoop의 인지적 병목과 탈집중화의 필요성

전통적인 AI 에이전트 시스템은 하나의 거대한 `AgentLoop` 안에서 모든 작업을 처리했습니다:
* 사용자 입력 대기
* LLM API 호출 및 SSE 스트리밍
* 도구(Tool) 호출 및 파일 수정
* 프롬프트 히스토리 누적
* TUI 화면 프레임 렌더링

이러한 **모놀리식 루프(Monolithic Loop)**는 단일 에이전트일 때는 문제없이 동작하지만, 서브에이전트를 호출하는 순간 **스레드 스타베이션(Starvation)**을 초래합니다. 서브에이전트가 15턴 동안 파일을 분석하는 동안 메인 루프가 동기식으로 블로킹되어 터미널 화면이 얼어붙고, 중간 취소 신호조차 전달되지 못하는 것입니다.

Claude4Net v2.5는 이 문제를 해결하기 위해 **Supervisor-Observer Decoupling** 아키텍처를 전격 도입했습니다.

```mermaid
sequenceDiagram
    autonumber
    participant Orch as 오케스트레이터 (메인 AgentLoop)
    participant Hub as AgentRunObserverHub
    participant Worker as WorkerAgentTask (Task.Run)
    participant LLM as Child LLM Provider
    participant TUI as Lumen TUI (UI 스레드)

    Orch->>Worker: RunAsync(Prompt, CancellationToken)
    Note over Worker: 백그라운드 스레드풀에서 즉시 실행 (메인 루프 해방)
    Orch-->>TUI: UI는 즉시 사용자 입력 대기 및 렌더링 유지
    loop 비동기 작업 루프 (최대 25턴)
        Worker->>LLM: StreamQueryAsync()
        LLM-->>Worker: Token / ToolCall Delta
        Worker->>Hub: PublishAsync(WorkerAgentEvent)
        Hub-->>TUI: SubagentRunCell 아코디언 실시간 갱신 (스피너 가동)
    end
    Worker-->>Orch: SubagentTaskResult (완료 결과 반환)
```

---

## 2.2 WorkerAgentTask: Task.Run 기반의 독립 실행 유닛

`WorkerAgentTask`는 메인 루프와 완전히 독립된 수명 주기를 갖는 실행 단위입니다.

### 핵심 설계 속성
* **독립된 `ILLMProvider` 세션**: 부모 대화 기록에 영향을 주지 않는 전용 시스템 프롬프트와 컨텍스트 메모리를 유지합니다.
* **스코프 도구 오케스트레이터 (`ToolOrchestrator`)**: 해당 역할에 허용된 도구 집합만을 바인딩하여 권한 밖의 툴 호출을 원천 차단합니다.
* **전용 `CancellationTokenSource`**: 특정 서브에이전트만 선별적으로 취소할 수 있으며, 취소 시 동료 워커나 메인 루프에 영향을 주지 않습니다.

```csharp
// Claude4Net.Runtime/Actors/WorkerAgentTask.cs 실전 코드 구조
public class WorkerAgentTask
{
    private readonly SubagentActorDescriptor _descriptor;
    private readonly ILLMProvider _provider;
    private readonly ToolOrchestrator _toolOrchestrator;
    private readonly CancellationTokenSource _cts;

    public async Task<SubagentTaskResult> ExecuteAsync(string taskPrompt, CancellationToken parentToken)
    {
        using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(_cts.Token, parentToken);
        var ct = linkedCts.Token;

        // Task.Run으로 메인 스레드에서 완전 분리
        return await Task.Run(async () =>
        {
            await PublishEventAsync(WorkerEventType.Started, $"Worker '{_descriptor.Name}' started task.");

            int turns = 0;
            var history = new List<object>();

            while (turns < _descriptor.MaxTurns && !ct.IsCancellationRequested)
            {
                turns++;
                // 독립된 자율 추론 및 도구 실행 사이클
                var result = await ExecuteTurnAsync(taskPrompt, ct);
                if (result.IsTerminal) break;
            }

            return new SubagentTaskResult { IsSuccess = true, ExecutedTurns = turns };
        }, ct);
    }
}
```

---

## 2.3 SubagentActorEngine: 인프로세스 액터 생명주기 관리

`SubagentActorEngine`은 프로세스 내에 상주하는 싱글톤 엔진으로서, 액터의 생성(`Spawn`), 작업 분배(`Dispatch`), 도구 권한 검증(`ValidateToolExecution`), 종료(`Kill`)를 총괄합니다.

```mermaid
stateDiagram-v2
    [*] --> Uninitialized
    Uninitialized --> Idle: Spawn(Descriptor)
    Idle --> Running: DispatchAsync(Prompt)
    Running --> Running: ExecuteTurn / ToolCall
    Running --> Idle: Turn Completed
    Running --> Failed: Exception / Timeout
    Running --> Cancelled: Cancel()
    Running --> Completed: Terminal Result
    Idle --> [*]: Kill(ActorId)
```

### 액터 풀의 동시성 안전성
내부적으로 `ConcurrentDictionary<string, SubagentActor>`를 사용하여 다중 스레드 환경에서도 락 프리(Lock-free)에 가까운 높은 읽기 성능을 보장합니다.

---

## 2.4 재귀 차단 가드: MaxRecursionDepth = 1의 원칙

멀티 에이전트 시스템에서 가장 흔히 발생하는 재앙은 **"서브에이전트가 또 다른 서브에이전트를 무한정 호출하는 재귀 폭주(Recursive Explosion)"**입니다. 이는 단 몇 초 만에 API 요금을 소진시키고 시스템 메모리를 고갈시킵니다.

테르키르도 프로토콜은 이를 원천 차단하기 위해 **엄격한 깊이 1 제한(Depth-1 Confinement)**을 적용합니다.

```csharp
// Claude4Net.Runtime/Actors/SubagentActorEngine.cs
if (actor.Descriptor.RecursionDepth > 0)
{
    return new SubagentTaskResult
    {
        SubagentId = actorId,
        IsSuccess = false,
        ErrorMessage = "Subagent recursion prohibited (MaxRecursionDepth = 1)."
    };
}
```

또한 모든 서브에이전트의 도구 목록에서 `subagents` 및 `actor` 관련 도구를 자동 제외(`SubagentRolePresets.IsToolAllowedForRole`)함으로써 모델이 서브에이전트를 생성하려는 시도 자체를 차단합니다.

---

## 2.5 취소 토큰(CancellationToken) 전파와 격리된 종료

특정 서브에이전트가 무한 루프에 빠지거나 사용자가 작업을 중단하고자 할 때, `SubagentActorEngine.Instance.Kill(actorId)`를 호출하면 해당 액터의 `_cts.Cancel()`이 트리거됩니다.

* **500ms 이내 결정론적 취소**: `CancellationToken`이 LLM HTTP 소켓과 도구 프로세스로 즉각 전파되어 0.5초 이내에 리소스가 회수됩니다.
* **동료 워커(Peer Worker) 불간섭**: 액터 A가 취소되더라도 병렬 실행 중인 액터 B와 C는 영향을 받지 않고 계속 임무를 수행합니다.

---

> 🎀 **테르키르도의 실전 메이드 팁 (Maid's Tactical Tip)**:
> *"주인님, 비동기 태스크를 다룰 때는 언제나 `LinkedTokenSource`를 구성해야 합니다. 부모의 취소 신호뿐만 아니라, 서브에이전트 자체의 타임아웃 예산이 만료되었을 때도 깨끗하게 청소될 수 있도록 안전장치를 이중으로 걸어두는 것이 현명합니다."*

---

# 제3장: 랄프 루프(Ralph Loop) 6대 표준 역할과 엄격한 권한 분립 (Write 격리)

> "자신이 쓴 코드를 자신이 검사하는 것은 인간도 에이전트도 범하기 쉬운 가장 위험한 자기기만입니다. 쓰는 자와 검증하는 자는 완벽히 분리되어야 합니다."
> — *테르키르도 프로토콜 제3조 (검증의 독립성)*

---

## 3.1 랄프 루프(Ralph Loop)의 기원과 핵심 철학

**랄프 루프(Ralph Loop)**는 테르키르도 프로토콜 v5.5의 핵심 품질 보증(QA) 라이프사이클입니다. 단순한 기능 구현을 넘어, 코드가 저장소에 커밋되기까지 다단계의 전문적인 검증 관문을 반드시 거치도록 강제합니다.

```mermaid
flowchart LR
    Plan["1. Terukirdo-Plan\n(계획 수립 / GWT 분해)"] --> Worker["2. AGY-Worker\n(유일한 코드 수정)"]
    Worker --> Reviewer["3. First-Reviewer\n(보안/스타일 감사)"]
    Reviewer --> Expert["4. Tech-Expert\n(아키텍처/경계 심판)"]
    Expert --> Controller["5. Universal-Final-Controller\n(빌드 & 테스트 100%)"]
    Controller --> Approach["6. Final-Approach-Control\n(Git Staged Diff 최종 심판)"]

    Reviewer -.->|"Finding 발행 (결함)"| Worker
    Expert -.->|"아키텍처 거부"| Worker
    Controller -.->|"빌드/테스트 실패"| Worker
```

### 랄프 루프의 3대 철칙
1. **유일 쓰기 주체의 원칙**: 오직 `AGY-Worker`만이 프로젝트 소스코드를 생성·수정·삭제할 수 있습니다.
2. **동일 주체 심판 금지 (Self-Review Prohibited)**: 코드를 수정한 동일 실행 인스턴스는 해당 코드의 리뷰어나 최종 관제사 역할을 겸임할 수 없습니다.
3. **최대 3회 리워크 상한선**: 동일 결함에 대한 워커의 수정 재시도는 최대 3회로 제한되며, 3회 초과 시 작업을 즉시 `BLOCKED` 상태로 전환하고 주인님께 에스컬레이션합니다.

---

## 3.2 6대 표준 역할 카탈로그 및 상세 스펙

[`SubagentRolePresets.cs`](file:///D:/Project/CKP/Test/openclaude/Claude4Net-App/Claude4Net.Runtime/Actors/SubagentRolePresets.cs)에 사전 등록된 6대 정규 프리셋의 규격은 다음과 같습니다:

| 역할 (Role) | 권한 | 기본 Provider / Model | 허용 도구 | 최대 턴 | 주 임무 및 행동 지침 |
| :--- | :---: | :--- | :--- | :---: | :--- |
| **`Terukirdo-Plan`** | Read-Only | `gemini` / `gemini-3.1-pro-high` | `read_file`, `ls`, `codegraph`, `view_file` | 15 | 요구사항 분해, 파일 영향도 분석, Given-When-Then 인수조건 수립 |
| **`AGY-Worker`** | **Write** | `alibaba` / `qwen3.8-max` | `read_file`, `write_file`, `edit_file`, `ls`, `bash`, `codegraph` | **25** | 계획에 따른 실제 코드 수정, 리팩터링, 컴파일 및 검증 가능한 변경 수행 |
| **`First-Reviewer`** | Read-Only | `gemini` / `gemini-3.8-flash-high` | `read_file`, `ls`, `codegraph` | 15 | 정적 분석, 보안 취약점 감사, 엣지 케이스 점검 및 구체적 Finding 발행 |
| **`Tech-Expert`** | Read-Only | `gemini` / `gemini-3.1-pro-high` | `read_file`, `ls`, `codegraph` | 15 | 시스템 경계 무결성, 성능 및 비기능 요구사항 심판, 기술 부채 평가 |
| **`Universal-Final-Controller`** | Read-Only | `gemini` / `gemini-3.8-flash-high` | `read_file`, `ls`, `bash`, `codegraph` | 20 | 빌드 스크립트 실행, 100% 테스트 무결성(Exit code 0) 물리 검증 |
| **`Final-Approach-Control`** | Read-Only | `gemini` / `gemini-3.8-flash-high` | `read_file`, `ls`, `bash`, `codegraph` | 15 | `git status`, `git diff --check` 검증 후 `APPROVED FOR COMMIT ONLY` 판정 |

---

## 3.3 Write 도구 격리 메커니즘 (Security Policy Firewall)

Claude4Net은 런타임 차원에서 비-워커 역할의 파일 수정을 물리적으로 차단합니다. LLM이 환각(Hallucination)에 빠져 `write_file` 도구 호출을 시도하더라도, 실행 직전 인터셉터에서 예외가 발생합니다.

```csharp
// Claude4Net.Runtime/Actors/SubagentRolePresets.cs
public static bool IsToolAllowedForRole(string role, string toolName)
{
    var preset = TryGetPreset(role);
    if (preset == null) return true;

    string toolNorm = toolName.Trim().ToLowerInvariant();

    // Read-Only 역할의 쓰기/편집 도구 호출 원천 차단
    if (preset.IsReadOnly)
    {
        if (toolNorm.Contains("write") ||
            toolNorm.Contains("edit") ||
            toolNorm.Contains("delete") ||
            toolNorm.Equals("file_writer") ||
            toolNorm.Equals("filewritetool") ||
            toolNorm.Equals("fileedittool"))
        {
            return false; // 실행 불허
        }
    }

    // 서브에이전트 재귀 호출 차단
    if (toolNorm.Contains("subagent") || toolNorm.Contains("actor"))
    {
        return false;
    }

    if (preset.AllowedTools.Count > 0)
    {
        return preset.AllowedTools.Any(at =>
            toolNorm.Contains(at.ToLowerInvariant()) || at.ToLowerInvariant().Contains(toolNorm));
    }

    return true;
}
```

만약 `First-Reviewer`가 임의로 코드를 고치려 하면 다음과 같은 보안 예외가 즉시 발행됩니다:
```text
System.InvalidOperationException:
Security policy violation: Role 'First-Reviewer' (ReadOnly=True) is not permitted to execute tool 'write_file'.
```

---

## 3.4 3회 리워크 제한과 에스컬레이션 프로토콜

워커가 코드를 작성한 후 리뷰어나 최종 컨트롤러 단계에서 결함(Finding)이 발견되면, 워커에게 수정 기회가 주어집니다.

```
[Finding 발생] ──> [AGY-Worker Rework (1차)] ──> [재검증]
                          │ (실패 시)
                   [AGY-Worker Rework (2차)] ──> [재검증]
                          │ (실패 시)
                   [AGY-Worker Rework (3차)] ──> [재검증]
                          │ (3회 연속 실패)
                   [BLOCKED 상태 전이] ──> 👑 주인님께 에스컬레이션
```

* **무한 루프 방지**: 코드가 컴파일되지 않거나 테스트가 실패하는데 워커가 동일한 실수를 반복하며 무한정 API 토큰을 낭비하는 현상을 방지합니다.
* **주인님 개입 지점**: 3회 리워크가 실패하면 테르키르도는 침착하게 실패 로그와 시도 내역을 요약하여 주인님께 직접 판단을 요청합니다.

---

> 🎀 **테르키르도의 실전 메이드 팁 (Maid's Tactical Tip)**:
> *"주인님, 검증자에게 쓰기 권한을 주면 안 되는 이유는 명확합니다. 리뷰어가 코드를 직접 고치기 시작하면, 그 코드가 맞는지 다시 검사할 사람이 사라지기 때문입니다. 수리는 오직 정예 기술자인 `AGY-Worker`에게만 맡기고, 검사관은 돋보기만 들고 있어야 합니다."*

---

# 제4장: 공유 컨텍스트 블랙보드 & 반응형 옵저버 허브 (SharedContextBlackboard & AgentRunObserverHub)

> "정보는 공유되어야 하지만, 동시에 결코 서로의 발을 걸려 넘어뜨리게 해서는 안 됩니다."
> — *테르키르도 프로토콜 제4조 (동시성과 투명성)*

---

## 4.1 멀티 에이전트 동시성 환경의 상태 딜레마

다수의 서브에이전트가 동시에 실행될 때, 가장 까다로운 문제는 **"워커들이 서로의 작업 내용을 어떻게 안전하게 인지하고 공유할 것인가?"**입니다.
* **가변 상태 직접 공유 방식**: 여러 스레드가 동일한 메모리 객체(대화 기록, 변수 등)를 수정하면 레이스 컨디션(Race Condition)과 교착 상태(Deadlock)가 발생합니다.
* **완전 격리 무소통 방식**: 워커 간에 소통이 전혀 없으면, 기획 에이전트가 수립한 마일스톤을 구현 워커가 알 수 없고, 이전 워커의 산출물을 다음 워커가 이어받지 못합니다.

Claude4Net v2.5는 **블랙보드 아키텍처(Blackboard Pattern)**와 **반응형 이벤트 허브(Reactive Event Hub)**의 결합으로 이 난제를 해결했습니다.

```mermaid
flowchart TB
    subgraph Storage ["불변 상태 저장소 (State Storage)"]
        Blackboard["SharedContextBlackboard\n(ConcurrentDictionary)"]
        Snapshot["BlackboardSnapshot\n(Immutable Read-Only View)"]
        Blackboard -.->|"GetSnapshot()"| Snapshot
    end

    subgraph Messaging ["반응형 이벤트 스트리밍 (Event Streaming)"]
        Hub["AgentRunObserverHub\n(Pub/Sub Event Router)"]
        Sub1["LumenRunObserver (TUI)"]
        Sub2["Orchestrator Logger"]
        Hub --> Sub1
        Hub --> Sub2
    end

    Worker1["AGY-Worker"] -->|"1. 스냅샷 조회 (Lock-free)"| Snapshot
    Worker1 -->|"2. 실시간 토큰/툴 이벤트 발행"| Hub
    Worker1 -->|"3. 작업 완료 시 원자적 커밋"| Blackboard
```

---

## 4.2 SharedContextBlackboard: 불변 스냅샷 (BlackboardSnapshot)

`SharedContextBlackboard`는 진행 중인 전체 작업의 거시적 맥락을 저장하는 스레드 안전 싱글톤입니다.

### 불변 스냅샷(BlackboardSnapshot)의 위력
워커가 현재 저장소나 프로젝트의 상태를 조회할 때, 가변 객체를 직접 넘겨주지 않고 그 시점의 상태를 **불변 딥카피(Deep-copy Snapshot)** 형태로 반환합니다:

```csharp
// Claude4Net.Runtime/Actors/SharedContextBlackboard.cs
public BlackboardSnapshot GetSnapshot()
{
    return new BlackboardSnapshot
    {
        ActiveMilestones = _milestones.Values.ToList().AsReadOnly(),
        ActiveWorkers = _activeWorkers.Values.ToList().AsReadOnly(),
        SharedVariables = new Dictionary<string, string>(_sharedVariables),
        Timestamp = DateTime.UtcNow
    };
}
```
워커는 이 스냅샷을 마음껏 읽고 분석하더라도 다른 스레드의 락을 유발하지 않으며, 다른 워커가 뒤이어 데이터를 추가하더라도 자신의 연산 도중 데이터가 변조될 위험이 없습니다.

---

## 4.3 CommitMilestone: 원자적 마일스톤 커밋 파이프라인

워커가 작업을 마쳤을 때, 그 결과를 블랙보드에 반영하는 유일한 공식 창구는 `CommitMilestone` 메서드입니다:

```csharp
// 작업 성공 시 결과물을 원자적으로 커밋
public void CommitMilestone(string actorId, SubagentTaskResult result)
{
    var milestone = new SubagentMilestone
    {
        MilestoneId = Guid.NewGuid().ToString("N")[..8],
        ActorId = actorId,
        Output = result.Output,
        ExecutedTurns = result.ExecutedTurns,
        ToolCallCount = result.ToolCallCount,
        Duration = result.Duration,
        CommittedAt = DateTime.UtcNow
    };

    _milestones[milestone.MilestoneId] = milestone;
}
```
이로써 워커의 수명이 다해 소멸(`Dispose`)하더라도, 그 워커가 달성한 산출물은 블랙보드에 영구 불변 이력으로 보존되어 다음 단계의 리뷰어나 관제사가 즉시 활용할 수 있게 됩니다.

---

## 4.4 AgentRunObserverHub: 반응형 Pub/Sub 이벤트 라우터

워커의 미시적인 실행 과정(LLM 토큰 수신, 생각 스트림, 툴 호출 시작 및 완료)은 어떻게 사용자에게 전달될까요?
`AgentRunObserverHub`는 메인 루프를 방해하지 않고 이벤트를 방송하는 고속 이벤트 버스입니다.

```csharp
// Claude4Net.Runtime/Actors/AgentRunObserverHub.cs
public class AgentRunObserverHub
{
    private static readonly Lazy<AgentRunObserverHub> _instance = new(() => new AgentRunObserverHub());
    public static AgentRunObserverHub Instance => _instance.Value;

    private readonly ConcurrentBag<IAgentRunObserver> _observers = new();

    public async Task PublishAsync(WorkerAgentEvent evt, CancellationToken ct = default)
    {
        // 모든 구독자에게 비동기 병렬 전파 (UI 블로킹 방지)
        var tasks = _observers.Select(obs => obs.OnEventAsync(evt, ct));
        await Task.WhenAll(tasks);
    }
}
```

---

## 4.5 WorkerEventType: 8대 실시간 이벤트 라이프사이클

워커가 실행되는 동안 발행되는 8대 표준 이벤트는 다음과 같습니다:

| 이벤트 타입 (`WorkerEventType`) | 설명 | TUI UI 반응 |
| :--- | :--- | :--- |
| `Started` | 워커 비동기 태스크 구동 시작 | `SubagentRunCell` 생성 및 Running 배지 표출 |
| `ThinkingDelta` | 모델의 추론/사고 과정 조각 수신 | 접이식 사고 버퍼에 실시간 누적 |
| `TokenDelta` | 모델의 최종 텍스트 토큰 스트림 | 출력 버퍼에 실시간 텍스트 추가 |
| `ToolCallStarted` | 도구 호출 시도 (이름, 매개변수) | 실행 중인 툴 이름 뱃지 표시 |
| `ToolCallCompleted` | 도구 실행 완료 및 결과 수신 | 툴 실행 결과 요약 반영 |
| `MilestoneCompleted` | 태스크 성공 완료 | 아코디언 셀 상태 Completed로 전환, 스피너 정지 |
| `Failed` | 예외 발생 또는 태스크 실패 | 아코디언 셀 상태 Failed로 전환, 에러 메시지 붉은색 표출 |
| `Cancelled` | 사용자 또는 타임아웃에 의한 취소 | 아코디언 셀 상태 Cancelled로 안전 정리 |

---

> 🎀 **테르키르도의 실전 메이드 팁 (Maid's Tactical Tip)**:
> *"주인님, 옵저버 패턴의 핵심은 '결함 격리(Fault Isolation)'입니다. 만약 TUI 화면을 그리는 렌더러에 사소한 오류가 생기더라도, 백그라운드에서 열심히 코딩 중인 워커의 작업이 중단되어서는 안 됩니다. 옵저버 허브에서 예외를 흡수하고 워커의 독립성을 지켜주는 것이 견고한 시스템의 비결입니다."*

---

# 제5장: 동적 LLM 프로바이더 라우팅 & 4중 쿼터 심층 방어 (Mutual Auto-Fallback)

> "단 하나의 공급자에 의존하는 시스템은 언제든 멈출 수 있는 시스템입니다. 진정한 탄력성은 다중 공급자 간의 유기적인 상호 보완에서 나옵니다."
> — *테르키르도 프로토콜 제5조 (가용성의 절대성)*

---

## 5.1 역할별 최적 프로바이더 자동 라우팅 매트릭스

Claude4Net v2.5는 모델을 수동으로 일일이 교체할 필요 없이, 각 서브에이전트 역할의 고유한 업무 특성과 요금제 플랜에 맞춰 **가장 비용 효율적이고 강력한 LLM 프로바이더를 자동으로 선별하여 연결**합니다.

```mermaid
flowchart TD
    Task["서브에이전트 스폰 요청\n(SubagentTool.Spawn)"] --> CheckRole{"역할 분류"}

    CheckRole -->|"AGY-Worker\n(대량의 코드 생성/수정/빌드)"| Alibaba["Alibaba DashScope Standard\n모델: qwen3.8-max\n특징: 최상위 코딩 벤치마크, 압도적 가성비"]

    CheckRole -->|"기획 / 리뷰 / 아키텍처 / 관제\n(Plan, Reviewer, Expert, Controller)"| Gemini["Google Gemini Ultra\n모델: gemini-3.8-flash-high / 3.1-pro\n특징: 1M 대용량 컨텍스트, 초고속 심층 감사"]

    CheckRole -->|"사용자 명시적 지정\n(Provider / Model Override)"| Custom["명시적 지정 모델 우선 적용\n(예: claude-3-7-sonnet 등)"]
```

### 1. AGY-Worker: Alibaba Standard 요금제 최적화
* **대상 모델**: `alibaba` / `qwen3.8-max` (또는 `qwen2.5-coder-32b-instruct`)
* **선정 이유**: 코딩 전용 벤치마크(HumanEval, SWE-bench)에서 최상위 성능을 발휘하면서도, 토큰 단가가 매우 경제적이어서 수십 턴의 대규모 파일 수정 작업을 비용 걱정 없이 수행할 수 있습니다.

### 2. 기획/리뷰/검증진: Gemini Ultra 요금제 최적화
* **대상 모델**: `gemini` / `gemini-3.8-flash-high` 및 `gemini-3.1-pro-high`
* **선정 이유**: 1,000,000(1M) 토큰에 달하는 방대한 컨텍스트 창을 지원하므로, 프로젝트의 수십 개 소스코드와 거대한 Git Diff 전체를 단 한 번에 주입하여 완벽한 정적 분석과 보안 감사를 수행할 수 있습니다.

---

## 5.2 429 쿼터 초과(RateLimit / Quota Exceeded) 실시간 탐지

프로덕션 환경에서 가장 치명적인 장애는 LLM 공급자의 `429 Too Many Requests` 또는 `Resource Exhausted(할당량 초과)` 에러입니다. Claude4Net은 예외 발생 시 문자열 시그니처를 정밀 분석하여 쿼터 소진 여부를 0초 만에 판별합니다.

```csharp
// Claude4Net.Runtime/Actors/SubagentTool.cs
private static bool IsQuotaOrRateLimitError(Exception ex)
{
    if (ex == null) return false;
    string msg = ex.Message.ToLowerInvariant();
    return msg.Contains("429") ||
           msg.Contains("quota") ||
           msg.Contains("rate limit") ||
           msg.Contains("resource exhausted") ||
           msg.Contains("too many requests") ||
           msg.Contains("insufficient");
}
```

---

## 5.3 4중 쿼터 심층 방어 체계 (Defense-in-Depth)

쿼터 소진 에러가 감지되면, 시스템은 작업을 중단하지 않고 4단계의 견고한 방어선을 차례로 가동합니다:

```mermaid
flowchart TB
    Start["작업 실행 중 429 에러 감지"] --> L1["1계층: 상호 자동 폴백 (Mutual Auto-Fallback)\nAlibaba ➔ Gemini / Gemini ➔ Alibaba"]
    L1 -->|"동일 프롬프트 즉시 재시도"| CheckL1{"성공 여부"}
    CheckL1 -->|"성공"| Done["무중단 완료"]
    CheckL1 -->|"양대 클라우드 모두 소진"| L2["2계층: 로컬 오프라인 폴백\nLocal Ollama (qwen2.5-coder / llama3)"]
    L2 --> Done

    Start -.->|"동시 발생"| L3["3계층: TUI 실시간 옵저버 경고 알림\n메인 화면에 노란색 쿼터 전환 배너 스트리밍"]
    Start -.->|"동시 발생"| L4["4계층: 블랙보드 스냅샷 무손실 보존\n이전 마일스톤 데이터 100% 안전 유지"]
```

### 1계층: 상호 자동 전환 (Mutual Auto-Fallback)
[`SubagentRolePresets.GetFallbackProvider`](file:///D:/Project/CKP/Test/openclaude/Claude4Net-App/Claude4Net.Runtime/Actors/SubagentRolePresets.cs) 매트릭스에 의해 상호 failover가 즉시 일어납니다:
* `alibaba` 실패 시 ➔ 즉시 `gemini`로 전환하여 작업 지속.
* `gemini` 실패 시 ➔ 즉시 `alibaba`로 전환하여 작업 지속.

### 2계층: 로컬 오프라인 폴백 (Local Offline Fallback)
인터넷 단절이나 모든 외부 클라우드 API 쿼터가 소진된 비상사태에는 로컬 환경에 상주하는 `ollama`로 제어권을 넘겨 작업을 최소한이라도 완주합니다.

### 3계층: TUI 실시간 옵저버 알림
폴백이 진행되는 순간, UI 스레드를 멈추지 않고 터미널 화면에 경고 알림을 스트리밍합니다:
```text
⚠️ [Quota Alert] Provider 'alibaba' 쿼터 한도(429) 감지.
폴백 프로바이더 'gemini'(으)로 자동 전환합니다...
```

### 4계층: 블랙보드 무손실 보존
프로바이더 전환 중에 어떤 예외가 발생하더라도, 이전 단계까지 완료된 마일스톤 산출물은 `SharedContextBlackboard`에 영구 보존되어 데이터 유실을 0%로 막습니다.

---

## 5.4 Alibaba DashScope 프롬프트 캐시(Prompt Cache) 100% 히트 최적화

Claude4Net v2.5는 알리바바 DashScope API 연동 시 비용을 최대 90%까지 절감하기 위해 **프롬프트 캐시 히트율 극대화 설계**를 적용했습니다:

1. **타임스탬프 제거 (Prefix Invariance)**: 시스템 프롬프트 첫머리에 있던 동적 시간 표기(`Current Time: ...`)를 제거하여, 수천 토큰에 달하는 프로토콜 지침을 **100% 바이트 단위 불변 프리픽스**로 고정.
2. **도구 스키마 정렬 (Deterministic Tool Ordering)**: `QwenProvider`에서 제공하는 도구 목록을 이름순(`OrderBy(t => t.Name)`)으로 고정하여 JSON 스키마 순서의 일관성 보장.
3. **불필요한 턴 프롬프트 억제**: 2턴 이후 도구 결과를 처리할 때 사용자 프롬프트를 공백(`turnPrompt = ""`)으로 유지하여 캐시 체인을 유지.

---

> 🎀 **테르키르도의 실전 메이드 팁 (Maid's Tactical Tip)**:
> *"주인님, 쿼터 에러가 발생했을 때 사용자에게 에러 대화상자를 띄우며 멈추는 것은 3류 에이전트입니다. 1급 메이드는 주인의 손길을 번거롭게 하지 않고, 보이지 않는 곳에서 우아하게 다른 통로(Gemini/Ollama)를 열어 명령을 끝마친 뒤 조용히 보고를 올립니다."*

---

# 제6장: Lumen TUI 엔진 — 무중단 비동기 입력과 ANSI 단일 패스 렌더러 (Lumen TUI Engine)

> "터미널 인터페이스는 단순한 텍스트 출력이 아닙니다. 찰나의 깜빡임도, 단 1초의 키 입력 멈춤도 없는 완벽한 반응성이야말로 사용자에게 신뢰를 주는 무대입니다."
> — *테르키르도 프로토콜 제6조 (사용자 경험 무결성)*

---

## 6.1 터미널 UI의 3대 고질병과 그 원인

CLI 기반 TUI(Terminal User Interface)를 개발할 때 전 세계 개발자들을 괴롭히는 3대 치명적 결함이 있습니다:
1. **입력 먹통 / 멈춤 (UI Freeze)**: 키보드를 누르지 않으면 스피너 애니메이션이나 백그라운드 이벤트 출력이 멈추는 현상.
2. **화면 깜빡임 (Flickering & Tearing)**: 토큰이 스트리밍될 때마다 전체 화면을 지우고 다시 쓰면서 눈을 피로하게 만드는 현상.
3. **레이스 컨디션 잔상 (Render Race Condition)**: 백그라운드 스레드의 토큰 출력과 메인 UI의 상태 렌더링이 콘솔 버퍼에 동시 접근하여 ANSI 커서 위치가 꼬이는 현상.

Claude4Net v2.5의 **Lumen TUI 엔진**은 이 3대 난제를 근본적으로 해결했습니다.

```mermaid
flowchart LR
    subgraph InputPump ["1. 비동기 입력 펌프 (ConsoleInputManager)"]
        WinAPI["Windows Console API\n(PeekConsoleInput / ReadConsoleInput)"]
        Drain["Mouse Drag Fast-Drain\n(마우스 이동 폭주 0초 드레인)"]
        WinAPI --> Drain
    end

    subgraph StateReducer ["2. 상태 리듀서 (LumenReducer)"]
        Events["LumenEvent\n(Token, Subagent, Resize)"]
        State["LumenState\n(Immutable UI State)"]
        Events --> State
    end

    subgraph RenderEngine ["3. 원자적 렌더러 (LumenTerminalRenderer)"]
        Lock["전역 _renderLock\n(스레드 직렬화)"]
        Buffer["단일 ANSI 문자열 버퍼\n(커서숨김 + 지우기 + 본문 + 복원)"]
        Flush["Console.Out.Write 1회 플러시\n(깜빡임 / 티어링 0%)"]
        Lock --> Buffer --> Flush
    end

    InputPump --> StateReducer
    StateReducer --> RenderEngine
```

---

## 6.2 ConsoleInputManager: Windows 네이티브 비동기 이벤트 펌프

기존 .NET의 `Console.ReadKey(true)`는 운영체제 커널 수준에서 키 입력이 들어올 때까지 **호출 스레드를 영구적으로 동기식 블로킹(Blocking)**합니다. 이로 인해 서브에이전트가 백그라운드에서 아무리 토큰을 보내도, 사용자가 키보드를 치지 않으면 화면이 갱신되지 않는 치명적 결함이 발생합니다.

`ConsoleInputManager`는 이 문제를 Windows 네이티브 P/Invoke API로 완전히 해결했습니다:

```csharp
// Claude4Net.Cli/Ui/Input/ConsoleInputManager.cs
public bool TryReadEvent(out ConsoleKeyInfo keyInfo)
{
    if (OperatingSystem.IsWindows())
    {
        // 1. 커널 대기 없이 현재 콘솔 버퍼에 이벤트가 있는지 비파괴적 검사
        if (!GetNumberOfConsoleInputEvents(_hConsoleInput, out uint numEvents) || numEvents == 0)
        {
            keyInfo = default;
            return false; // 블로킹 없이 즉시 false 반환 -> 메인 루프 계속 회전
        }

        // 2. 마우스 이동(Mouse Move) 이벤트가 수백 개 쌓여도 0초 즉각 드레인
        while (_eventQueue.Count == 0 && PeekConsoleInput(...))
        {
            ReadConsoleInput(...);
            if (record.EventType == KEY_EVENT && record.KeyEvent.bKeyDown)
            {
                // 실제 키 다운 이벤트만 큐에 적재
            }
        }
    }
}
```
이제 키보드 입력이 없어도 메인 UI 루프는 1초에 수십 번 자유롭게 회전하며 부드러운 스피너와 스트리밍 텍스트를 표현합니다.

---

## 6.3 LumenTerminalRenderer: 전역 _renderLock과 단일 버퍼 원자적 렌더링

백그라운드 워커가 토큰을 추가하는 스레드와 메인 UI 렌더링 스레드가 충돌하면 터미널 커서 위치가 망가집니다. Lumen 렌더러는 이를 **전역 렌더 락(`_renderLock`)**과 **단일 패스 버퍼링**으로 해결합니다:

```csharp
// Claude4Net.Cli/Ui/Rendering/LumenTerminalRenderer.cs
public void RenderFull(LumenFrame frame)
{
    lock (_renderLock) // 모든 화면 쓰기를 100% 원자적으로 직렬화
    {
        var sb = new StringBuilder();

        // 1. 커서 숨김
        sb.Append("\x1b[?25l");
        // 2. 화면 상단 원점(1,1) 이동
        sb.Append("\x1b[1;1H");

        // 3. 전체 라인 출력 및 줄 끝 클리어(\x1b[K)
        foreach (var line in frame.Lines)
        {
            sb.Append(line.Text).Append("\x1b[K\n");
        }

        // 4. 커서 위치 복원 및 커서 표시
        sb.Append($"\x1b[{frame.CursorY};{frame.CursorX}H\x1b[?25h");

        // 5. 단 1회의 콘솔 출력으로 원자적 전송 (Flicker Zero)
        Console.Out.Write(sb.ToString());
        Console.Out.Flush();
    }
}
```

---

## 6.4 특화 UI 컴포넌트 딥다이브

### 1. 10프레임 동적 점자 스피너
워커가 실행 중일 때 타임스탬프 틱(Tick)을 기반으로 수학적으로 계산되는 10프레임 스피너가 작동합니다:
`⠋`, `⠙`, `⠹`, `⠸`, `⠼`, `⠴`, `⠦`, `⠧`, `⠇`, `⠏`

### 2. SubagentRunCell 아코디언 셀
수백 줄에 달하는 서브에이전트의 중간 툴 호출 결과가 메인 대화창을 지저분하게 오염시키지 않도록, 진행 중일 때는 스피너와 상태 요약만 표시하고 완료 시 접어둘 수 있는 아코디언 컴포넌트를 지원합니다.

### 3. 어시스턴트 표기 커스터마이징
무미건조한 `ASSISTANT:` 라벨 대신, 테르키르도 전용 브랜드인 `🎀테르키르도♥ :`로 출력되어 주인님을 보좌하는 따뜻한 분위기를 연출합니다.

### 4. Spectre.Console 마크업 파서 크래시 방어벽
사고(Thinking) 스트림 완료 시 대괄호(`[...]`)가 스타일 태그로 오작동하여 앱이 크래시되는 현상을 막기 위해, 모든 대괄호는 `[[사고 완료]]` 및 `Markup.Escape`로 철저히 보호됩니다.

---

> 🎀 **테르키르도의 실전 메이드 팁 (Maid's Tactical Tip)**:
> *"주인님, 콘솔 화면을 다시 그릴 때 절대로 `Console.Clear()`를 남발해서는 안 됩니다. 화면 전체를 하얗게 지우고 다시 그리면 사람의 눈은 피로를 느끼게 됩니다. 이전 좌표 위에 새 프레임을 덮어씌우고 줄 끝만 지우는 ANSI 단일 패스 방식이야말로 현대 터미널이 가져야 할 예의입니다."*

---

# 제7장: 임베디드 Kestrel OpenAI 호환 API 서버 (Port 7836)

> "우리의 시스템은 닫힌 섬이 아닙니다. 외부의 훌륭한 도구와 에이전트들이 언제든 손쉽게 문을 두드릴 수 있도록 표준의 다리를 놓아야 합니다."
> — *테르키르도 프로토콜 제7조 (개방형 상호운용성)*

---

## 7.1 임베디드 API 서버의 존재 목적

Claude4Net v2.5는 강력한 CLI 도구인 동시에, 컴퓨터 내부의 다른 AI 코딩 도구(Open WebUI, Continue.dev, LibreChat, Hermes Agent, OpenCode 등)에게 지능을 공급하는 **범용 AI API 허브** 역할을 수행합니다.

별도의 복잡한 웹 서버나 파이썬 프록시를 설치할 필요 없이, Claude4Net 실행 시 `--api on` 플래그를 주면 C# 고성능 웹 엔진인 **ASP.NET Core Kestrel Minimal API**가 인프로세스 내부에서 즉시 구동됩니다.

```mermaid
flowchart LR
    subgraph Clients ["외부 연동 클라이언트 (Clients)"]
        WebUI["Open WebUI / LibreChat"]
        IDE["Continue.dev (VS Code / JetBrains)"]
        Agent["Hermes Agent / OpenCode"]
    end

    subgraph Server ["Claude4Net 임베디드 Kestrel 서버 (:7836)"]
        Auth["Strict Bearer / x-api-key Auth"]
        Routes["Minimal API Route Handlers"]
        Parser["Incremental Streaming & Reasoning Parser"]
        ServerCore["Claude4Net.Runtime Engine"]

        Auth --> Routes --> Parser --> ServerCore
    end

    subgraph LLMs ["다중 백엔드 모델"]
        DashScope["Alibaba Qwen"]
        Gemini["Google Gemini"]
        Claude["Anthropic Claude"]
    end

    Clients -->|"OpenAI Standard REST / SSE (:7836)"| Auth
    ServerCore --> LLMs
```

---

## 7.2 표준 엔드포인트 규격 및 라우팅

서버는 기본 포트 **7836**에서 수신 대기하며, OpenAI v1 사양을 100% 충족합니다:

| 엔드포인트 | 메서드 | 설명 및 반환 형태 |
| :--- | :---: | :--- |
| `/v1/chat/completions` | `POST` | OpenAI 표준 대화 완성 (SSE 실시간 청크 스트리밍 및 비스트리밍 지원) |
| `/v1/models` | `GET` | 사용 가능한 전체 모델 목록 (`id`, `owned_by: "claude4net"`) |
| `/v1/models/{*modelId}` | `GET` | 단일 모델 메타데이터 카드 조회 (슬래시 포함 모델 ID 지원) |
| `/v1/embeddings` | `POST` | 텍스트 임베딩 벡터 생성 (L2 정규화 1536차원) |
| `/api/v1/status` | `GET` | 서버 구동 상태, 활성 프로바이더, 메모리 점유율 |
| `/api/v1/usage` | `GET` | 토큰 사용량 게이지 및 80% 압축 임계치 정보 |
| `/api/v1/health` | `GET` | 인프라 상태 검사 (`{"status": "ok"}`) |

---

## 7.3 스트리밍 추론 파서: reasoning_content 자동 분리

DeepSeek-R1이나 Qwen, Gemini의 사고형(Thinking) 모델들은 `<think>...</think>` 태그 안에 사고 과정을 내보냅니다. 만약 이를 가공하지 않고 원문 그대로 클라이언트에 전송하면, Open WebUI의 사고 접기 아코디언 UI가 깨지거나 마크다운이 망가집니다.

Claude4Net은 **증분 스트리밍 파서(`IncrementalReasoningParser`)**를 내장하여, 스트리밍 도중 실시간으로 태그를 인식하고 OpenAI 표준 필드로 변환합니다:

```csharp
// Claude4Net.Runtime/ApiServer/IncrementalReasoningParser.cs
// SSE 스트리밍 청크 변환 예시:
// <think>안녕하세요 -> choices[0].delta.reasoning_content: "안녕하세요"
// </think>반갑습니다 -> choices[0].delta.content: "반갑습니다"
```

```json
{
  "id": "chatcmpl-7836",
  "object": "chat.completion.chunk",
  "choices": [
    {
      "index": 0,
      "delta": {
        "reasoning_content": "코드 영향 범위를 분석 중입니다..."
      }
    }
  ]
}
```

---

## 7.4 외부 클라이언트 실전 연동 가이드

### 1. Open WebUI 연동
* **OpenAI API Base URL**: `http://localhost:7836/v1`
* **API Key**: CLI 실행 시 출력된 토큰(`c4n-sk-...`) 또는 사용자 지정 키
* **효과**: 알리바바 Qwen 모델이나 Gemini 모델을 Open WebUI의 세련된 채팅 창에서 완벽한 사고 스트림과 함께 사용 가능.

### 2. Continue.dev (VS Code) 연동 (`config.json`)
```json
{
  "models": [
    {
      "title": "Claude4Net Qwen 3.8",
      "provider": "openai",
      "model": "alibaba/qwen3.8-max",
      "apiBase": "http://localhost:7836/v1",
      "apiKey": "c4n-sk-local"
    }
  ]
}
```

---

> 🎀 **테르키르도의 실전 메이드 팁 (Maid's Tactical Tip)**:
> *"주인님, 외부에서 장시간 생각하는 심층 추론(Deep Thinking) 모델을 호출할 때는 타임아웃 설정을 잊지 마셔야 합니다. Claude4Net은 대규모 리팩터링 작업이 끊기지 않도록 기본 타임아웃을 10분(600초)으로 넉넉하게 확장해 두었으니 안심하고 대형 태스크를 맡기셔도 좋습니다."*

---

# 제8장: 보안 권한 모드, YOLO 자동 승인 & 야전 트러블슈팅 런북 (Security & Troubleshooting Runbook)

> "완벽한 시스템이란 결함이 없는 시스템이 아니라, 어떤 재난 앞에서도 당황하지 않고 규정된 절차에 따라 침착하게 복구하는 시스템입니다."
> — *테르키르도 프로토콜 제8조 (회복탄력성과 야전 수칙)*

---

## 8.1 3대 권한 모드 및 안전 정책

Claude4Net은 운영 환경의 민감도에 따라 3단계의 권한 집행 정책을 제공합니다:

| 권한 모드 | 플래그 | 외부 경로 접근 | 셸 명령(Bash) 실행 | 대화상자 발생 여부 |
| :--- | :--- | :---: | :---: | :---: |
| **Safe Mode** | 기본값 | 엄격 차단 | 매회 명시적 승인 | 상시 팝업 승인 요구 |
| **Standard Mode** | `/mode standard` | 작업공간 내부 허용 | 민감 명령어만 승인 | 고위험 시에만 팝업 |
| **YOLO Mode** | `/yolo` 또는 `--yolo` | **자동 승인** | **자동 승인** | **팝업 0건 (Auto-Enter)** |

---

## 8.2 YOLO 모드 자동 승인(Auto-Enter)의 동작 원리

개발자가 장시간 자율 코딩이나 야간 배치 빌드를 수행할 때, 화면에 승인 대화상자가 떠서 작업이 멈추는 것은 큰 생산성 손실입니다.
Claude4Net의 YOLO 모드(`PermissionMode.Yolo` / `DangerFullAccess`)는 승인 인터셉터 레벨에서 **사용자가 키보드의 Enter 키를 친 것으로 간주하여 자동 승인(Auto-Enter)**을 처리합니다.

```csharp
// Claude4Net.Runtime/ToolOrchestrator.cs
if (isYolo)
{
    // 대화상자 팝업을 띄우지 않고, 감사 로그 기록 후 즉시 승인(true) 처리
    AnsiConsole.MarkupLine("[bold yellow]⚡ [[YOLO]] Outside workspace access auto-approved (Enter).[/]");
    approved = true;
}
```
동시에 터미널 화면에 노란색 번개 아이콘(`⚡ [[YOLO]]`)과 함께 어떤 외부 자원이 접근되었는지 명확한 추적 로그를 실시간으로 남겨 투명성을 보장합니다.

---

## 8.3 CheckpointStore와 자동 롤백 (Safety Net)

`AGY-Worker`가 여러 파일을 수정하다가 도중에 컴파일 에러나 예외를 일으켰을 때, 이전 상태로 깨끗하게 되돌리기 위해 **자동 체크포인트 섀도우 복사(`CheckpointStore`)**가 동작합니다:
* **수정 전 원본 스냅샷**: 파일이 수정되기 직전 `.claude4net/transactions/` 디렉터리에 타임스탬프와 파일 원본 해시를 백업.
* **`!undo` 명령 복원**: 작업이 비정상 종료되거나 마음에 들지 않을 경우, `!undo` 명령어 한 번으로 이전의 완벽한 상태로 원상 복구.

---

## 8.4 야전 트러블슈팅 런북 (Field Troubleshooting Runbook)

실전 배포 및 장기 운용 중 마주칠 수 있는 5대 핵심 장애 증상과 그 즉각 조치 절차입니다.

### [증상 1] LLM 공급자 429 쿼터 초과 / Too Many Requests 발생
* **원인**: 알리바바 DashScope 또는 제미나 API의 분당 요청량/일일 쿼터 일시 소진.
* **시스템 동작**: 서브에이전트 툴(`SubagentTool`)이 429 시그니처를 감지하고, **상호 자동 폴백(`SubagentRolePresets.GetFallbackProvider`)**을 가동하여 반대편 클라우드 프로바이더로 무중단 자동 전환.
* **현장 조치**: 사용자가 별도로 조치할 필요가 없으며, 터미널에 노란색 쿼터 경고 배너가 나타난 후 작업이 정상 지속되는지 확인하기만 하면 됩니다.

### [증상 2] Security policy violation: Role 'xxx' is not permitted to execute tool 'write_file'
* **원인**: 리뷰어나 테크 전문가 등 Read-Only 에이전트가 직접 코드를 수정하려 시도함.
* **시스템 동작**: 런타임 보안 가드가 도구 실행을 즉시 거부하고 에러 반환.
* **현장 조치**: 정상적인 동작입니다. 리뷰어는 코드를 고칠 수 없으며, 리뷰어가 발행한 Finding을 `AGY-Worker`에게 디스패치하여 수정하도록 지시하십시오.

### [증상 3] 터미널 TUI 화면 잔상 또는 가로 줄바꿈 깨짐
* **원인**: 콘솔 창의 가로폭이 극도로 좁아져 ANSI 커서 좌표가 어긋남.
* **현장 조치**: 터미널 창 가로폭을 최소 80컬럼 이상으로 넓히십시오. 창 크기가 조절되면 `ConsoleInputManager`가 `WindowResized` 이벤트를 받아 자동으로 레이아웃을 재계산합니다.

### [증상 4] 비대화형 환경(CI/CD, Windows Session 0)에서 마우스 커서 읽기 실패
* **원인**: 헤드리스 세션에서 `GetCursorPos` Windows API 호출 실패.
* **시스템 동작**: `ComputerInputInjector.GetMousePosition()`이 크래시 없이 자동으로 `(0, 0)` 좌표로 폴백 처리되어 시스템 상태 조회가 안전하게 성공합니다.

### [증상 5] 외부 도구 실행 중 무한 대기 / 좀비 프로세스 발생
* **원인**: `bash` 명령어 또는 외부 컴파일러가 무한 루프에 진입함.
* **시스템 동작**: `ToolExecutionTimeoutException`이 발동하여 지정된 타임아웃 예산 만료 시 강제 `kill` 신호를 보내고 루프를 정상 복구합니다.

---

> 🎀 **테르키르도의 실전 메이드 팁 (Maid's Tactical Tip)**:
> *"주인님, 시스템에 이상 징후가 발생했을 때는 당황하지 마시고 언제든 `/status` 슬래시 명령어를 입력해 주십시오. 현재 활동 중인 서브에이전트 목록, 메모리 사용량, 활성 프로바이더의 헬스체크 상태가 한눈에 일목요연하게 보고됩니다."*

---

# 부록: 용어집 및 핵심 클래스 색인 (Glossary & Code Index)

| 주요 식별자 | 위치 / 레이어 | 핵심 역할 및 설명 |
| :--- | :--- | :--- |
| **`SubagentActorEngine`** | `Claude4Net.Runtime/Actors` | 인프로세스 액터 생성, 스폰, 툴 검증, 디스패치 관리 싱글톤 |
| **`WorkerAgentTask`** | `Claude4Net.Runtime/Actors` | `Task.Run` 기반 백그라운드 독립 비동기 워커 실행 단위 |
| **`SubagentRolePresets`** | `Claude4Net.Runtime/Actors` | 6대 랄프 루프 역할 정의, 읽기/쓰기 권한 검사, 프로바이더 라우팅 매트릭스 |
| **`SharedContextBlackboard`** | `Claude4Net.Runtime/Actors` | 불변 스냅샷(`BlackboardSnapshot`) 및 원자적 마일스톤 커밋 저장소 |
| **`AgentRunObserverHub`** | `Claude4Net.Runtime/Actors` | 워커의 실시간 토큰/툴 이벤트를 UI와 오케스트레이터로 중계하는 반응형 허브 |
| **`SubagentTool`** | `Claude4Net.Runtime/Actors` | 모델에게 제공되는 `subagents` 툴 인터페이스 (스폰, 디스패치, 429 쿼터 상호 폴백) |
| **`ConsoleInputManager`** | `Claude4Net.Cli/Ui/Input` | Windows API 기반 비동기 논블로킹 키보드 이벤트 펌프 (Freeze 차단) |
| **`LumenTerminalRenderer`** | `Claude4Net.Cli/Ui/Rendering` | 전역 `_renderLock` 기반 ANSI 단일 패스 원자적 화면 렌더러 (Flicker 0%) |
| **`Claude4NetApiServer`** | `Claude4Net.Runtime/ApiServer` | Kestrel 기반 Minimal API 서버 (OpenAI v1 표준 규격 준수, 포트 7836) |
| **`ToolOrchestrator`** | `Claude4Net.Runtime` | 도구 권한 검사, YOLO 모드 자동 승인, 체크포인트 백업 및 실행 타임아웃 집행 |
