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
