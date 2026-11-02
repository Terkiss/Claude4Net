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
