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
