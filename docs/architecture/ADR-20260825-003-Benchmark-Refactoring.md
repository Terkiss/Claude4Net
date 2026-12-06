# 🏛️ [Conference Minutes & ADR] Claude4Net Run Contract & Command SSOT Architecture
**Document ID:** `ADR-20260825-003`  
**일시:** 2026-08-25T06:06:30Z  
**주재관:** 테르키르도 (Terukirdo Orchestrator)  
**참석 페르소나:**
1. 👑 주재관: 테르키르도
2. 🏛️ 수석 아키텍트: Claude Opus 4.6
3. 🛠️ 구현 엔지니어: Claude Sonnet 4.6
4. 🛡️ 적대적 레드팀: Gemini 3.1 Pro High
5. ⚡ 데이터/성능 전문가: Gemini 3.7 Thinking
6. ⚖️ 최종 관제 게이트키퍼: Gemini 3.7 Flash

---

## 1. 안건 및 핵심 쟁점 (Agenda & Core Dilemma)
`20260816-인사이트.md`에 제시된 3대 우선순위를 구현하기 위한 아키텍처 합의:
- 쟁점 1: `AgentRun` 수명주기 모델을 SDK에 단일 계약으로 표준화할 것인가?
- 쟁점 2: `Claude4Net.Commands/Handlers`와 `Claude4Net.Runtime/Handlers`의 중복 핸들러를 어떻게 안전하게 단일 원천(SSOT)으로 통합할 것인가?

---

## 2. 페르소나별 핵심 입장 및 논거 (Proposals by Persona)

### 🏛️ [Opus 4.6 수석 아키텍트]
- `AgentRun` 엔티티를 `Claude4Net.SDK`에 선언하여, `AgentLoop`, `Dashboard`, `Discord`가 모두 동일한 상태 전이(State Transition) 인터페이스를 공유해야 합니다.
- Run 상태는 `Created -> Planning -> AwaitingApproval -> Executing -> Verifying -> Completed/Rejected/Failed/Cancelled`의 8개 상태로 불변 엄격화합니다.

### 🛠️ [Sonnet 4.6 구현 엔지니어]
- 중복 핸들러 정리는 한꺼번에 대규모로 삭제하면 빌드 및 기존 테스트가 깨집니다.
- `Claude4Net.Commands/Handlers`를 공식 SSOT로 지정하고, `CommandRegistry`가 이를 직접 참조하도록 단일화한 후, 런타임 내의 레거시 복사본을 점진적으로 안전하게 제거해야 합니다.

### 🛡️ [Gemini 3.1 Pro High 적대적 레드팀 (결함 공격)]
- **치명적 위험 지적 (P1-REG-002):**
  - 기존 `AgentGoalCommands`, `SpecVerifyCommands` 등에는 DI 주입 방식과 정적 메서드 호출 방식이 혼재되어 있습니다.
  - 핸들러를 단일화할 때 `CliServiceRegistration.cs`와 `CommandRegistry.cs` 간의 의존성 누락이 발생하면 CLI 런타임에서 특정 슬래시 커맨드가 무응답(`NullReferenceException`)을 일으킬 수 있습니다!
  - **보안/안정성 조건:** 모든 명령어 등록 후 `CommandRegistry.FindCommand` 및 각 핸들러 실행 가능 여부를 전수 검증하는 단위 테스트를 반드시 수반해야 합니다.

### ⚡ [Gemini 3.7 Thinking 데이터/성능 전문가]
- `AgentRun` 상태 전이는 락 경합 없이 `System.Threading.Channels` 및 `Interlocked` 연산으로 비동기 브로드캐스팅되어야 하며, UI/텔레메트리 렌더링 지연이 1ms 미만이어야 합니다.

### ⚖️ [Gemini 3.7 Flash 최종 관제 게이트키퍼]
- 기존 1,062개 테스트 스위트 전수 통과(0 Errors, 0 Regressions)와 신규 `RunContractTests`를 모두 통과해야만 최종 통과로 판정합니다.

---

## 3. 최종 합의 아키텍처 결정서 (Consensus ADR)

- **Status:** **APPROVED (전원 합의)**
- **결정 사항:**
  1. `Claude4Net.SDK`에 `RunStatus`, `AgentRunDescriptor`, `RunOutcome` 순수 계약 모델을 확정한다.
  2. `Claude4Net.Commands`를 명령 선언과 핸들러의 단일 원천(SSOT)으로 확정하고, 중복 참조를 정리한다.
  3. `docs/specs/benchmark_insights_v2.spec.md`에 본 ADR을 결속한다.
