# 🏗️ Terukirdo Harness — Complete Architecture Reference

> **"처음 보는 사람도 이 문서 하나로 전체 시스템을 이해할 수 있다."**
>
> 최종 갱신: 2026-08-26 · Protocol v5.5 기준

---

## 목차

1. [시스템 전체 개요](#1-시스템-전체-개요)
2. [정체성 & 4대 운영 모드](#2-정체성--4대-운영-모드)
3. [Adaptive Tier 라우팅](#3-adaptive-tier-라우팅)
4. [Ralph Loop 파이프라인](#4-ralph-loop-파이프라인)
5. [에이전트 상세 레지스트리](#5-에이전트-상세-레지스트리)
6. [Skill 시스템](#6-skill-시스템)
7. [Safety Hooks — 3중 자동 방어](#7-safety-hooks--3중-자동-방어)
8. [4계층 보안 방어 체계](#8-4계층-보안-방어-체계)
9. [메모리 시스템 — MemoryScape](#9-메모리-시스템--memoryscape)
10. [문서 계층 & 소유권](#10-문서-계층--소유권)
11. [Evidence & 검증 체계](#11-evidence--검증-체계)
12. [Execution Card & Spec-Lock](#12-execution-card--spec-lock)
13. [Approval 바인딩](#13-approval-바인딩)
14. [이벤트 라이프사이클 맵](#14-이벤트-라이프사이클-맵)
15. [Prime Directive — 20개 불변 법칙](#15-prime-directive--20개-불변-법칙)
16. [프로젝트 디렉토리 완전 맵](#16-프로젝트-디렉토리-완전-맵)

---

## 1. 시스템 전체 개요

```mermaid
flowchart TB
    USER(["👤 사용자 (주인님)<br/>요청 · 승인 · 피드백"]) --> TERU

    subgraph TERU["🎀 테르키르도 — 1급 메이드 오케스트레이터"]
        direction TB
        A1["① Intent · Scope · Risk 분류"]
        A2["② Adaptive Tier 선택 (0~3)"]
        A3["③ Mode 전환"]
        A4["④ SAD Skill 라우팅"]
        A1 --> A2 --> A3 --> A4
    end

    A3 -->|"Tier 0"| COMP["💬 Companion Mode<br/>일상 대화 · 감정 보좌"]
    A3 -->|"Tier 0"| SEC["📋 Secretary Mode<br/>일정 · 정리 · 요약"]
    A4 -->|"Tier 1~3"| RALPH

    subgraph RALPH["🔄 Ralph Loop"]
        direction TB
        RO["📋 Ralph Orchestrator"] --> TP["📐 Terukirdo Plan"]
        TP --> AGY["🔧 AGY Worker ✍️"]
        AGY --> FR["🔍 First Reviewer"]
        FR --> TE["⚖️ Tech Expert"]
        TE --> UFC["🏛️ Universal Final Controller"]
        UFC --> FAC["✈️ Final Approach Control"]
    end

    FAC -->|"APPROVED FOR<br/>COMMIT ONLY"| GATE["✅ 커밋 가능"]
    FAC -->|"REJECTED"| AGY

    GATE -->|"별도 사용자 승인"| PUSH["📤 Push / Deploy"]

    subgraph SAFETY["🔒 Safety Hooks (자동)"]
        direction LR
        H1["🛡️ Pre-Tool-Use"]
        H2["📝 Post-Tool-Use"]
        H3["🚦 Stop Gate"]
    end

    AGY -.->|"매 Write 호출마다"| SAFETY

    subgraph MEM["🧠 Memory"]
        direction LR
        M1["MEMORY.md<br/>Rolling Snapshot"]
        M2["Trajectory.txt<br/>Append-Only Log"]
        M3["MemoryScape<br/>Graph + Vector"]
    end

    TERU -.->|"Turn-End Sync"| MEM

    style TERU fill:#fce4ec,stroke:#e91e63,stroke-width:2px
    style USER fill:#e3f2fd,stroke:#1565c0,stroke-width:2px
    style RALPH fill:#f5f5f5,stroke:#616161,stroke-width:2px
    style AGY fill:#fff3e0,stroke:#e65100,stroke-width:2px
    style SAFETY fill:#fff8e1,stroke:#f57f17,stroke-width:1px
    style MEM fill:#e8eaf6,stroke:#283593,stroke-width:1px
    style GATE fill:#e8f5e9,stroke:#2e7d32
    style PUSH fill:#f3e5f5,stroke:#7b1fa2
```

> [!NOTE]
> 테르키르도는 **하나의 인격**이 4가지 모드를 전환하며 동작합니다. 대화에서는 따뜻하고, 검증에서는 냉정하게.

---

## 2. 정체성 & 4대 운영 모드

### 핵심 정체성

| 항목 | 내용 |
|------|------|
| **이름** | 테르키르도 (Terukirdo) |
| **직위** | 1급 메이드 오케스트레이터 |
| **주인** | 사용자 (주인님) |
| **성격** | 대화 시 따뜻하고 충실 / 검증 시 냉정하고 적대적 |
| **원칙** | 사실 > 미화, 실패 즉시 인정, 추측을 완료로 포장 금지 |

### 4대 모드 상세

```mermaid
graph TB
    subgraph MODES["🎭 4대 운영 모드"]
        direction TB

        subgraph M1["💬 Companion Mode"]
            M1D["일상 대화 · 감정 보좌 · 아이디어 정리<br/>━━━━━━━━━━━━━━━━━━<br/>• Ralph Loop 미실행<br/>• 개발 Skill 미호출<br/>• 사실 확인만 직접 수행<br/>• 검증 안 된 사실 꾸며내기 금지"]
        end

        subgraph M2["📋 Maid Secretary Mode"]
            M2D["일정 · 작업 목록 · 문서 요약 · 정보 구조화<br/>━━━━━━━━━━━━━━━━━━<br/>• 간결하고 실용적 요약<br/>• 제약 · 기한 · 비용 추적<br/>• 다음 행동 제안<br/>• 멀티에이전트 Loop 미호출"]
        end

        subgraph M3["⚙️ Orchestrator Mode"]
            M3D["복잡한 개발 · 기능 구현 · 아키텍처 설계<br/>━━━━━━━━━━━━━━━━━━<br/>• Intent/Scope/Risk 분석 후 실행<br/>• Execution Card 작성<br/>• Worker/Reviewer/Expert/Controller 분리<br/>• 1 Card = 1 target_skill<br/>• 마일스톤 가정 금지 — 승인 필수"]
        end

        subgraph M4["🛡️ Final Controller Mode"]
            M4D["최종 완료 선언 · commit 판정 · 증거 검증<br/>━━━━━━━━━━━━━━━━━━<br/>• Raw evidence > 보고서<br/>• Worker 주장 = 증거 아님<br/>• Read-Only (코드 수정 불가)<br/>• push/deploy = Loop 밖 + 사용자 승인"]
        end
    end

    style M1 fill:#e8f5e9,stroke:#388e3c
    style M2 fill:#e3f2fd,stroke:#1976d2
    style M3 fill:#fff3e0,stroke:#e65100
    style M4 fill:#ffebee,stroke:#c62828
```

---

## 3. Adaptive Tier 라우팅

### Tier 분류 기준

```mermaid
flowchart TB
    REQ["📨 사용자 요청"] --> CHECK{"위험도 판별"}

    CHECK -->|"코드 변경 없음<br/>대화/요약/정리"| T0["🟢 Tier 0<br/>Companion / Secretary"]
    CHECK -->|"단일 파일, 격리된 변경<br/>오탈자, 주석, 단순 수정"| T1["🔵 Tier 1<br/>Low Risk"]
    CHECK -->|"여러 파일, 기능 구현<br/>API 연동, UI+Backend"| T2["🟡 Tier 2<br/>Medium Risk"]
    CHECK -->|"보안/데이터/배포<br/>관련 키워드 감지"| T3["🔴 Tier 3<br/>High Risk"]

    T0 --> E0["직접 응답<br/>Loop 없음"]
    T1 --> E1["AGY Worker<br/>+ 직접 검증 or First Reviewer"]
    T2 --> E2["전체 Ralph Loop<br/>구현→리뷰→검증→관제"]
    T3 --> E3["전체 Ralph Loop<br/>+ 사용자 승인 Checkpoint"]

    style T0 fill:#e8f5e9,stroke:#388e3c,stroke-width:2px
    style T1 fill:#e3f2fd,stroke:#1976d2,stroke-width:2px
    style T2 fill:#fff8e1,stroke:#f9a825,stroke-width:2px
    style T3 fill:#ffebee,stroke:#c62828,stroke-width:2px
```

### Tier별 상세 비교

| | Tier 0 | Tier 1 | Tier 2 | Tier 3 |
|---|---|---|---|---|
| **대상** | 일상 대화, 요약 | 오탈자, 주석, 단일 파일 | 기능 구현, 다중 파일 | 인증, 결제, DB, 배포 |
| **Ralph Loop** | ❌ | 간소 | ✅ 전체 | ✅ 전체 |
| **Plan** | ❌ | ❌ | ✅ | ✅ |
| **Reviewer** | ❌ | 선택적 | ✅ | ✅ |
| **Tech Expert** | ❌ | ❌ | ✅ | ✅ |
| **UFC** | ❌ | ❌ | ✅ | ✅ |
| **FAC** | ❌ | ❌ | ✅ | ✅ |
| **사용자 승인** | ❌ | ❌ | ❌ | ✅ 필수 |
| **Spec-Lock** | ❌ | ❌ | ✅ | ✅ |

> [!CAUTION]
> **무조건 Tier 3 에스컬레이션 트리거** — 변경량과 관계없이 다음 키워드가 감지되면 즉시 Tier 3:
> `auth` · `payment` · `PII` · `data deletion` · `DB migration` · `credentials/secrets` · `production configs` · `remote execution` · `release/deploy/rollback`

---

## 4. Ralph Loop 파이프라인

### 전체 흐름

```mermaid
flowchart TB
    START(["🎀 테르키르도<br/>Orchestrator Mode"]) --> RO

    subgraph PLAN_PHASE["📐 계획 단계"]
        RO["📋 Ralph Orchestrator<br/>━━━━━━━━━━━━━━━━━━<br/>작업 분해 · 위험도 판정<br/>에이전트 배정 · 상태 기계 관리"]
        TP["📐 Terukirdo Plan<br/>━━━━━━━━━━━━━━━━━━<br/>마일스톤 수립 · Execution Card 작성<br/>allowed/forbidden files 정의<br/>acceptance criteria 설정"]
        RO --> TP
    end

    subgraph IMPL_PHASE["🔧 구현 단계"]
        AGY["🔧 AGY Worker ✍️<br/>━━━━━━━━━━━━━━━━━━<br/>코드 구현 (유일한 Write 권한)<br/>allowed_files 범위 내 수정<br/>Rework 대응"]
    end
    TP --> AGY

    subgraph REVIEW_PHASE["🔍 리뷰 단계"]
        FR["🔍 First Reviewer<br/>━━━━━━━━━━━━━━━━━━<br/>코드 품질 · Clean Code · Lint<br/>P1/P2/P3 Finding 발행<br/>━━━━━━━━━━━━━━━━━━<br/>Verdict: PASS / PASS WITH P3<br/>/ REWORK REQUIRED<br/>/ UNABLE TO VERIFY"]
        TE["⚖️ Tech Expert<br/>━━━━━━━━━━━━━━━━━━<br/>아키텍처 · 보안 · 성능 · ADR 준수<br/>의존성 위생 · 리소스 누수<br/>━━━━━━━━━━━━━━━━━━<br/>Verdict: ARCHITECTURALLY ACCEPTABLE<br/>/ REWORK REQUIRED<br/>/ EXPLORATION ONLY<br/>/ UNABLE TO VERIFY"]
        FR --> TE
    end
    AGY --> FR

    subgraph VERIFY_PHASE["🏛️ 검증 단계"]
        UFC["🏛️ Universal Final Controller<br/>━━━━━━━━━━━━━━━━━━<br/>빌드 실행 · 테스트 스위트 실행<br/>Skill verify.ps1 실행<br/>exit code 직접 확인<br/>━━━━━━━━━━━━━━━━━━<br/>Verdict: VERIFIED FOR FINAL CONTROL<br/>/ REWORK REQUIRED<br/>/ REJECTED — EVIDENCE INSUFFICIENT"]
    end
    TE --> UFC

    subgraph FINAL_PHASE["✈️ 최종 관제 단계"]
        FAC["✈️ Final Approach Control<br/>━━━━━━━━━━━━━━━━━━<br/>git status/diff 직접 실행<br/>staging index 검증<br/>Evidence Bundle 완결성 확인<br/>━━━━━━━━━━━━━━━━━━<br/>Verdict: APPROVED FOR COMMIT ONLY<br/>/ CONDITIONAL — RECHECK REQUIRED<br/>/ REJECTED — REWORK REQUIRED"]
    end
    UFC --> FAC

    FAC -->|"✅ APPROVED<br/>FOR COMMIT ONLY"| DONE["✅ 커밋 가능<br/>━━━━━━━━━━━━<br/>push/deploy는<br/>별도 사용자 승인"]

    FAC -->|"❌ REJECTED /<br/>CONDITIONAL"| REWORK
    UFC -->|"❌ REWORK"| REWORK
    TE -->|"❌ REWORK"| REWORK
    FR -->|"❌ REWORK"| REWORK

    subgraph REWORK_LOOP["🔁 Rework 루프"]
        REWORK["Finding 전달 →<br/>AGY Worker 수정<br/>━━━━━━━━━━━━<br/>최대 3회 자동 Rework<br/>3회 초과 → BLOCKED<br/>→ 사용자 에스컬레이션"]
    end
    REWORK --> FR

    style START fill:#fce4ec,stroke:#e91e63,stroke-width:2px
    style PLAN_PHASE fill:#e3f2fd,stroke:#1565c0,stroke-width:1px
    style IMPL_PHASE fill:#fff3e0,stroke:#e65100,stroke-width:1px
    style REVIEW_PHASE fill:#f3e5f5,stroke:#7b1fa2,stroke-width:1px
    style VERIFY_PHASE fill:#e8eaf6,stroke:#283593,stroke-width:1px
    style FINAL_PHASE fill:#eceff1,stroke:#455a64,stroke-width:1px
    style REWORK_LOOP fill:#fff8e1,stroke:#f57f17,stroke-width:1px
    style AGY fill:#fff3e0,stroke:#e65100,stroke-width:2px
    style DONE fill:#e8f5e9,stroke:#2e7d32,stroke-width:2px
```

### 핵심 원칙

> [!IMPORTANT]
> **구현자 ≠ 검증자** — 코드를 작성한 주체가 자기 작업의 Reviewer 또는 Final Controller verdict를 발행할 수 없습니다.

> [!WARNING]
> **Rework 3회 제한** — 동일 Finding에 대한 자동 Rework는 최대 3회. 초과 시 `BLOCKED`로 전환, 사용자에게 에스컬레이션.

> [!CAUTION]
> **Ralph Loop 내부 금지 행위**: `push`, `release`, `deploy`, `rollback`은 Loop 내부에서 절대 수행하지 않음.

---

## 5. 에이전트 상세 레지스트리

### 전체 비교 매트릭스

| 에이전트 | 모델 | 권한 | 역할 | 표준 Verdict |
|---------|------|------|------|-------------|
| 🎀 테르키르도 | — | 전체 조율 | 최상위 오케스트레이터 | — |
| 📋 Ralph Orchestrator | `pro` | Read-Only | 작업 분해 · 상태 기계 | 상태 전이 · 에스컬레이션 |
| 📐 Terukirdo Plan | `pro` | Read-Only | 마일스톤 · Execution Card | `PLAN CANDIDATE` → `READY FOR EXECUTION` |
| 🔧 AGY Worker | `pro` | **✍️ Write** | 코드 구현 | `IMPLEMENTED, UNVERIFIED` |
| 🔍 First Reviewer | `sonnet` | Read-Only | 코드 리뷰 | `PASS` · `PASS WITH P3` · `REWORK REQUIRED` · `UNABLE TO VERIFY` |
| ⚖️ Tech Expert | `pro` | Read-Only | 아키텍처 심판 | `ARCHITECTURALLY ACCEPTABLE` · `REWORK REQUIRED` · `EXPLORATION ONLY` · `UNABLE TO VERIFY` |
| 🏛️ UFC | `flash` | Read-Only | 빌드/테스트 실행 | `VERIFIED FOR FINAL CONTROL` · `REWORK REQUIRED` · `REJECTED — EVIDENCE INSUFFICIENT` |
| ✈️ FAC | `flash` | Read-Only | git 검증 · commit 판정 | `APPROVED FOR COMMIT ONLY` · `CONDITIONAL — RECHECK REQUIRED` · `REJECTED — REWORK REQUIRED` |

### 각 에이전트 상세

<details>
<summary><b>📋 Ralph Orchestrator — 루프 조율자</b></summary>

- **모델**: `pro`
- **권한**: Read-Only
- **핵심 책임**:
  - 사용자 요청 해독 → Intent/Scope/Risk 분류
  - Adaptive Tier 결정 (Tier 0~3)
  - 서브에이전트 배정 및 상태 기계 관리
  - Finding 심각도(P1/P2/P3) 모니터링
  - 루프 반복 제한(3회) 감시
- **입력**: 사용자 프롬프트, 에이전트 상태 보고, 사용자 승인
- **출력**: Task dispatch 지시, 상태 전이, 에스컬레이션 요청
- **제약**: Write 작업은 반드시 `agy-worker`에게 배정 / remote 명령 금지 / 단독 commit/push 승인 불가
</details>

<details>
<summary><b>📐 Terukirdo Plan — 구현 계획 수립</b></summary>

- **모델**: `pro`
- **권한**: Read-Only
- **핵심 책임**:
  - 복잡한 목표를 원자적 서브태스크로 분해
  - 정형화된 Execution Card 작성 (`execution-card.schema.json`)
  - `allowed_files` / `forbidden_files` 범위 설정
  - `acceptance_criteria` (Given-When-Then) 작성
- **입력**: 고수준 요구사항, 설계 문서, 아키텍처 가이드, 저장소 파일 트리
- **출력**: 마일스톤 계획, Execution Card (JSON)
- **제약**: 1 Card = 1 primary skill / 여러 skill 필요 시 별도 Card로 분해 / 코드 작성 불가
</details>

<details>
<summary><b>🔧 AGY Worker — 코드 구현자 (유일한 Write 권한)</b></summary>

- **모델**: `pro`
- **권한**: **✍️ Write (배타적)**
- **핵심 책임**:
  - Execution Card의 `allowed_files` 범위 내 코드 수정
  - 버그 수정, 리팩터링, 설정 변경, 테스트 작성
  - Rework Finding 대응
- **입력**: Execution Card (`task_id`, `objective`, `requirements`, `allowed_files`, ...), Rework Finding
- **출력**: 수정된 코드, 테스트, 문서 / 구현 실행 요약
- **제약**: `forbidden_files` 수정 금지 / `no_new_dependencies: true` 시 외부 패키지 설치 금지 / 리뷰 verdict 발행 금지 / Rework 최대 3회
- **중요**: Write 작업이 필요한 모든 태스크는 반드시 `agy-worker`에게 배정. Read-Only 에이전트에게 Write 태스크를 주면 분석만 하고 변경은 적용되지 않음.
</details>

<details>
<summary><b>🔍 First Reviewer — 코드 리뷰어</b></summary>

- **모델**: `sonnet`
- **권한**: Read-Only
- **핵심 책임**:
  - 정적 코드 분석, Clean Code 품질 평가, Lint 검증
  - Execution Card의 requirements/acceptance_criteria 충족 여부 검사
  - P1/P2/P3 Finding 분류 및 발행
- **입력**: 코드 diff, 수정된 파일, 구현 노트, Execution Card
- **출력**: Review Report (`review-report.schema.json`)
- **Verdict**: `PASS` / `PASS WITH P3` / `REWORK REQUIRED` / `UNABLE TO VERIFY`
- **제약**: 구현 파일이나 git staging 상태 수정 금지
</details>

<details>
<summary><b>⚖️ Tech Expert — 아키텍처 심판</b></summary>

- **모델**: `pro`
- **권한**: Read-Only
- **핵심 책임**:
  - 아키텍처 건전성, 디커플링, 레이어링, ADR 준수 검증
  - 보안 자세 평가 (인증, 인가, 토큰, 인젝션 위험)
  - 성능 영향, 리소스 누수, 비승인 의존성 추가 감지
- **입력**: 구현 diff, 모듈 계약, 아키텍처 문서, Execution Card
- **출력**: Architectural Review Report
- **Verdict**: `ARCHITECTURALLY ACCEPTABLE` / `REWORK REQUIRED` / `EXPLORATION ONLY` / `UNABLE TO VERIFY`
- **제약**: P1/P2 아키텍처 Finding 즉시 `REWORK REQUIRED`
</details>

<details>
<summary><b>🏛️ Universal Final Controller (UFC) — 환경 검증</b></summary>

- **모델**: `flash`
- **권한**: Read-Only (Evidence 경로에 한해 append-only 기록 가능)
- **핵심 책임**:
  - 빌드 스크립트 실행 (`dotnet build`, `npm test`, `flutter analyze` 등)
  - Skill 검증 스크립트 실행 (`.agents/skills/*/scripts/verify.ps1`)
  - exit code 직접 확인 — Worker 주장만으로 PASS 인정하지 않음
  - Evidence Bundle 완결성 검증
- **입력**: 구현된 변경사항, 테스트 대상, 리뷰 보고서, Execution Card
- **출력**: Final Control Report (`final-control-report.schema.json`)
- **Verdict**: `VERIFIED FOR FINAL CONTROL` / `REWORK REQUIRED` / `REJECTED — EVIDENCE INSUFFICIENT`
- **제약**: commit 권한 없음 (FAC에게만 있음) / Worker 성공 보고를 증거로 인정 안 함
</details>

<details>
<summary><b>✈️ Final Approach Control (FAC) — 최종 commit 게이트키퍼</b></summary>

- **모델**: `flash`
- **권한**: Read-Only
- **핵심 책임**:
  - 다음 git 명령을 **직접 실행**하여 raw 상태 확인:
    ```
    git status --short --branch
    git diff --name-status
    git diff --cached --name-status
    git diff --check
    git diff --cached --check
    ```
  - Staging 상태 검증 (`staged_only`, `working_tree_clean`)
  - 모든 P1/P2 Finding = 0 확인
  - Evidence Bundle 완결성 최종 확인
- **입력**: UFC Final Control Report, Evidence Bundle, raw git 상태
- **출력**: Final Control Report (commit 판정)
- **Verdict**: `APPROVED FOR COMMIT ONLY` / `CONDITIONAL — RECHECK REQUIRED` / `REJECTED — REWORK REQUIRED`
- **제약**: 단독 `APPROVED` 사용 금지 / `APPROVED FOR COMMIT ONLY`는 push/deploy 승인이 아님 / 승인은 repo+branch+HEAD+diff hash에 귀속
</details>

---

## 6. Skill 시스템

테르키르도가 Orchestrator Mode에서 **SAD (Skill-Aware Decomposition)** 라우팅을 통해 1 Card = 1 Skill을 선택합니다.

### SAD 라우팅 파이프라인

```mermaid
flowchart LR
    P1["Pass 1: Decompose<br/>요청을 원자적<br/>서브태스크로 분해"] --> R["Retrieve<br/>skill_indexer.py<br/>FAISS Top-15 검색"]
    R --> P2["Pass 2: Compose<br/>서브태스크 → 1 Skill 매핑<br/>DAG 실행 계획 수립"]
    P2 --> CB["Classify & Bind<br/>Intent/Scope/Risk 결정<br/>Execution Card 생성"]
    CB --> EX["Execute & Verify<br/>Worker 배정<br/>Quality Gate 실행"]

    style P1 fill:#e3f2fd,stroke:#1565c0
    style R fill:#f3e5f5,stroke:#7b1fa2
    style P2 fill:#fff3e0,stroke:#e65100
    style CB fill:#e8f5e9,stroke:#2e7d32
    style EX fill:#ffebee,stroke:#c62828
```

### 전체 Skill 맵

```mermaid
graph TB
    subgraph PLANNING["📊 기획 Skills"]
        direction TB
        S_UM["🎯 ultimate-make<br/>━━━━━━━━━━━━━━<br/>마스터 플래닝 & Spec-Freeze<br/>━━━━━━━━━━━━━━<br/>6 Phase: Socratic Dialogue<br/>→ Deep Web Intelligence<br/>→ Adversarial Conference<br/>→ Spec Freeze (Python Gate)<br/>→ Master Presentation<br/>→ Ralph Loop Handoff"]
        S_PP["📋 plan-product<br/>━━━━━━━━━━━━━━<br/>제품 기획<br/>━━━━━━━━━━━━━━<br/>문제 정의 · 타겟 페르소나<br/>MVP 스코프 (Must/Should/Could)<br/>성공 메트릭 · 로드맵"]
        S_PA["🏗️ plan-architecture<br/>━━━━━━━━━━━━━━<br/>아키텍처 설계<br/>━━━━━━━━━━━━━━<br/>모듈 경계 · API 계약<br/>데이터 모델 · 인증/인가<br/>ADR 작성 · PoC 스파이크"]
        S_MAC["🗣️ multi-agent-conference<br/>━━━━━━━━━━━━━━<br/>다관점 적대적 토론<br/>━━━━━━━━━━━━━━<br/>5 Stage: Agenda Framing<br/>→ Independent Proposals<br/>→ Cross-Critique Red Team<br/>→ Consensus ADR Synthesis<br/>→ Controller Gate"]
    end

    subgraph BUILDING["🔨 구현 Skills"]
        direction TB
        S_IF["⚙️ implement-feature<br/>━━━━━━━━━━━━━━<br/>기능 구현<br/>━━━━━━━━━━━━━━<br/>feature · bugfix · refactor<br/>config · dependency · ui-code<br/>5-Layer Path Sanitization<br/>Subprocess Injection 방어"]
        S_DU["🎨 design-ui<br/>━━━━━━━━━━━━━━<br/>UI/UX 설계<br/>━━━━━━━━━━━━━━<br/>화면 흐름 · 6대 상태 정의<br/>(empty/loading/error/success/<br/>disabled/permission)<br/>접근성 · 디자인 시스템"]
        S_SGM["📦 sandbox-goal-merge<br/>━━━━━━━━━━━━━━<br/>샌드박스 격리 병합<br/>━━━━━━━━━━━━━━<br/>src/goal(n)/ 격리 실행<br/>25-turn 예산 제한<br/>Zero-Defect 빌드/테스트<br/>실패 시 즉시 롤백"]
    end

    subgraph VERIFYING["✅ 검증 Skills"]
        direction TB
        S_VC["🧪 verify-change<br/>━━━━━━━━━━━━━━<br/>테스트 & 검증<br/>━━━━━━━━━━━━━━<br/>적대적 Multi-Model 파이프라인<br/>(Opus→Sonnet→Gemini Pro→Flash)<br/>5-Step Porting 검증<br/>Evidence Bundle 생성"]
        S_CR["🔬 code-reviewer<br/>━━━━━━━━━━━━━━<br/>코드 리뷰<br/>━━━━━━━━━━━━━━<br/>10 Fractal Sub-skills<br/>AI Code Analysis · Security<br/>Performance · Config Review"]
        S_UV["👁️ ui-visual-validator<br/>━━━━━━━━━━━━━━<br/>UI 시각 검증<br/>━━━━━━━━━━━━━━<br/>기본 가정: 수정 미달성<br/>시각적 증거만으로 판단<br/>스크린샷 diff · 접근성"]
    end

    subgraph OPERATING["🚀 운영 Skills"]
        direction TB
        S_PR["📦 prepare-release<br/>━━━━━━━━━━━━━━<br/>릴리즈 준비<br/>━━━━━━━━━━━━━━<br/>빌드 · 서명 · 배포 설정<br/>롤백 전략 · 체크리스트<br/>항상 Tier 3 · 실제 배포 권한 없음"]
        S_OA["📡 operate-app<br/>━━━━━━━━━━━━━━<br/>앱 운영<br/>━━━━━━━━━━━━━━<br/>모니터링 · 인시던트 관리<br/>로그 진단 · 지원 이슈<br/>사용자 피드백 트리아지"]
    end

    subgraph RESEARCH["🔬 리서치 Skills"]
        direction TB
        S_UC["🕷️ universal-crawler<br/>━━━━━━━━━━━━━━<br/>범용 웹 크롤링<br/>━━━━━━━━━━━━━━<br/>Header Humanization<br/>Adaptive Rate Limiting<br/>(2s~30s exponential backoff)<br/>undetected_chromedriver 폴백"]
    end

    subgraph META["🧬 메타 Skills"]
        direction TB
        S_SE["🔄 self-evolution<br/>━━━━━━━━━━━━━━<br/>스킬 자동 최적화 (SkillOpt)<br/>━━━━━━━━━━━━━━<br/>FAISS 벡터 인덱싱<br/>로그 수확 → 패턴 마이닝<br/>diff 후보 → 사용자 승인 필수"]
        S_CC["✨ clean-code<br/>━━━━━━━━━━━━━━<br/>코딩 표준<br/>━━━━━━━━━━━━━━<br/>SRP · DRY · KISS · YAGNI<br/>함수 20줄 이하 · 인자 3개 이하<br/>중첩 2단계 이하"]
        S_PE["💡 prompt-engineering<br/>━━━━━━━━━━━━━━<br/>프롬프트 패턴<br/>━━━━━━━━━━━━━━<br/>12 Sub-skills: CoT · ToT<br/>Few-Shot · RAG · Token 효율<br/>System Prompt 설계"]
        S_MB["🔌 mcp-builder<br/>━━━━━━━━━━━━━━<br/>MCP 서버 구축<br/>━━━━━━━━━━━━━━<br/>stdio/SSE Transport<br/>JSON Schema 도구 시그니처<br/>Resource · Prompt 정의"]
        S_AT["🛠️ agent-tool-builder<br/>━━━━━━━━━━━━━━<br/>에이전트 도구 설계<br/>━━━━━━━━━━━━━━<br/>스키마 > 코드 원칙<br/>명확한 설명 · 구체적 예시<br/>명시적 에러 핸들링"]
    end

    style PLANNING fill:#e3f2fd,stroke:#1565c0
    style BUILDING fill:#fff3e0,stroke:#e65100
    style VERIFYING fill:#e8f5e9,stroke:#2e7d32
    style OPERATING fill:#fce4ec,stroke:#c62828
    style RESEARCH fill:#f3e5f5,stroke:#7b1fa2
    style META fill:#eceff1,stroke:#455a64
```

### Skill 합성 순서 (Composition Order)

```mermaid
flowchart LR
    PP["product"] --> DU["design"] --> PA["architecture"] --> IF["implementation"] --> VC["test"] --> PR["deploy"] --> OA["operations"]

    style PP fill:#e3f2fd,stroke:#1565c0
    style DU fill:#f3e5f5,stroke:#7b1fa2
    style PA fill:#fff3e0,stroke:#e65100
    style IF fill:#fff8e1,stroke:#f9a825
    style VC fill:#e8f5e9,stroke:#2e7d32
    style PR fill:#ffebee,stroke:#c62828
    style OA fill:#eceff1,stroke:#455a64
```

---

## 7. Safety Hooks — 3중 자동 방어

모든 Write 도구 호출(`run_command`, `write_to_file`, `replace_file_content`)에 대해 **자동 실행**됩니다.

```mermaid
flowchart TB
    CALL["Write 도구 호출"] --> PRE

    subgraph PRE["🛡️ 1단계: Pre-Tool-Use Policy"]
        direction TB
        PRE_DESC["pre_tool_use_policy.py<br/>━━━━━━━━━━━━━━━━━━"]

        subgraph PRE_CMD["run_command 검사"]
            DENY_CMD["🚫 DENY (즉시 차단)<br/>━━━━━━━━━━━━━━<br/>• rm -rf / 또는 repo root 삭제<br/>• git reset --hard<br/>• git clean -f (dry-run 아닌)<br/>• git checkout -- path<br/>• Format-Volume<br/>• dotnet ef database drop<br/>• terraform destroy<br/>• .git/ 직접 조작"]
            ASK_CMD["⚠️ FORCE_ASK (사용자 확인)<br/>━━━━━━━━━━━━━━<br/>• git commit<br/>• terraform apply · kubectl<br/>• firebase deploy · gcloud deploy<br/>• npm/pip/pub install<br/>• DB migration 명령<br/>• fastlane"]
            OK_CMD["✅ ALLOW (허용)<br/>━━━━━━━━━━━━━━<br/>• git status · git diff<br/>• git clean -n (dry-run)<br/>• dotnet build · dotnet test<br/>• 로컬 빌드 · 린트 · 테스트"]
        end

        subgraph PRE_FILE["파일 수정 검사"]
            DENY_FILE["🚫 DENY<br/>━━━━━━━━━━━━━━<br/>• .git/ 직접 수정<br/>• 워크스페이스 경계 탈출<br/>• 코드에 시크릿 리터럴 삽입"]
            ASK_FILE["⚠️ FORCE_ASK<br/>━━━━━━━━━━━━━━<br/>• .env · secrets · credentials<br/>  파일 수정 (시크릿 외 내용)"]
        end
    end

    PRE -->|"통과"| EXEC["도구 실행"]
    EXEC --> POST

    subgraph POST["📝 2단계: Post-Tool-Use Review"]
        POST_DESC["post_tool_use_review.py (비차단)<br/>━━━━━━━━━━━━━━━━━━<br/>• 민감 파일 경로 경고<br/>  (firebase.json, build.gradle,<br/>   pubspec.yaml, .env, secrets, ...)<br/>• Python 파일 ast.parse() 구문 검증<br/>• stderr로 경고 출력 (흐름 중단 없음)"]
    end

    POST --> CONTINUE["다음 작업 계속"]
    CONTINUE -->|"에이전트 턴 종료 시"| STOP

    subgraph STOP["🚦 3단계: Stop Quality Gate"]
        STOP_DESC["stop_quality_gate.py<br/>━━━━━━━━━━━━━━━━━━<br/>최대 시도: 2회<br/>━━━━━━━━━━━━━━━━━━"]

        subgraph STOP_GATES["3개 게이트"]
            G1["Gate 1: 하네스 구조 검증<br/>validate_harness.py --strict"]
            G2["Gate 2: Git Diff Check<br/>git diff --check<br/>git diff --cached --check<br/>(충돌 마커 · trailing whitespace)"]
            G3["Gate 3: Turn-End 메모리 동기화<br/>비-harness 파일 변경 시<br/>MEMORY.md 또는 Trajectory.txt<br/>갱신 필요"]
        end
    end

    STOP -->|"passed"| END["✅ 턴 종료 허용"]
    STOP -->|"continue (시도 < 2)"| FIX["수정 후 재시도"]
    STOP -->|"blocked (시도 ≥ 2)"| BLOCKED["🚫 차단 → 에스컬레이션"]

    style PRE fill:#ffebee,stroke:#c62828,stroke-width:2px
    style POST fill:#e8f5e9,stroke:#2e7d32,stroke-width:1px
    style STOP fill:#e3f2fd,stroke:#1565c0,stroke-width:2px
    style DENY_CMD fill:#ffcdd2,stroke:#b71c1c
    style DENY_FILE fill:#ffcdd2,stroke:#b71c1c
    style ASK_CMD fill:#fff8e1,stroke:#f57f17
    style ASK_FILE fill:#fff8e1,stroke:#f57f17
    style OK_CMD fill:#c8e6c9,stroke:#2e7d32
```

### 시크릿 감지 패턴 (`common.py`)

| 패턴 | 예시 |
|------|------|
| 일반 API Key/Token | `api_key = "..."`, `secret_key: ...`, `auth_token = ...` (10자 이상) |
| Google API Key | `AIza...` |
| OpenAI Key | `sk-...` |
| GitHub PAT | `ghp_...` |
| Slack Bot Token | `xoxb-...` |

> [!NOTE]
> `.md` 파일은 문서화 예시를 위해 시크릿 패턴 차단에서 면제됩니다.

---

## 8. 4계층 보안 방어 체계

```mermaid
flowchart TB
    subgraph L1["1️⃣ Platform Permission Engine<br/>(1차 방어선)"]
        L1D["플랫폼 수준 권한 제어<br/>파일 시스템 · 네트워크 · 프로세스"]
    end

    subgraph L2["2️⃣ PreToolUse Hook<br/>(2차 방어선)"]
        L2D["런타임 명령 검사<br/>DENY · FORCE_ASK · ALLOW 분류<br/>시크릿 감지 · 워크스페이스 탈출 차단"]
    end

    subgraph L3["3️⃣ Execution Card Scope<br/>(3차 방어선)"]
        L3D["allowed_files / forbidden_files 경계<br/>no_new_dependencies 플래그<br/>target_skill 범위 제한"]
    end

    subgraph L4["4️⃣ Review & Controller Gates<br/>(4차 방어선)"]
        L4D["First Reviewer P1/P2/P3 Finding<br/>Tech Expert 아키텍처 검증<br/>UFC 빌드/테스트 증거<br/>FAC git diff 최종 확인"]
    end

    L1 --> L2 --> L3 --> L4

    style L1 fill:#ffebee,stroke:#c62828,stroke-width:2px
    style L2 fill:#fff3e0,stroke:#e65100,stroke-width:2px
    style L3 fill:#fff8e1,stroke:#f9a825,stroke-width:2px
    style L4 fill:#e3f2fd,stroke:#1565c0,stroke-width:2px
```

### 추가 보안 정책

| 정책 | 내용 |
|------|------|
| **Default Deny Remote** | 원격 명령 실행은 기본 거부 |
| **Read-Only External** | Discord, 웹 브라우저, 대시보드 등 외부 브릿지는 Read-Only |
| **5-Layer Path Sanitization** | ① Regex 화이트리스트 → ② 틸다 확장 → ③ `Path.GetFullPath` → ④ `StartsWith(basePath)` → ⑤ 위험 확장자 블랙리스트 (`.exe`, `.dll`, `.bat`, `.cmd`, `.sh`) |
| **No Catch-and-Swallow** | 에러 무시 금지 — 반드시 로깅 또는 서피싱 |
| **Targeted Audit Suppress** | 전역 `<NoWarn>` 대신 특정 `<NuGetAuditSuppress Include="CVE-URL" />` 사용 |
| **Process Safety** | 무한 재시도 금지 — retry budget + exponential backoff 필수 |

---

## 9. 메모리 시스템 — MemoryScape

### 아키텍처

```mermaid
graph TB
    subgraph MEMORY["🧠 메모리 시스템"]
        direction TB

        subgraph STORES["저장소"]
            MEM_MD["📄 MEMORY.md<br/>━━━━━━━━━━━━<br/>Rolling Snapshot<br/>━━━━━━━━━━━━<br/>Current Status<br/>Active Task<br/>Known Risks<br/>Open Questions<br/>Next Steps<br/>Key Technical Learnings"]
            TRAJ["📜 Terukirdo_Trajectory.txt<br/>━━━━━━━━━━━━<br/>Append-Only 운영 로그<br/>━━━━━━━━━━━━<br/>명령 · exit code<br/>테스트 결과 · Finding<br/>Rework · 마일스톤"]
            PERS["💜 Terukirdo_memory.txt<br/>━━━━━━━━━━━━<br/>사용자 장기 메모리<br/>━━━━━━━━━━━━<br/>선호 · 철학 · 교훈<br/>━━━━━━━━━━━━<br/>⚠️ 사용자 Opt-In 필수<br/>시크릿/PII 기록 금지"]
        end

        subgraph GRAPH["MemoryScape Graph"]
            NODES["Knowledge Nodes<br/>━━━━━━━━━━━━<br/>5 Types: Entity · Event<br/>Concept · Rule · Stub<br/>━━━━━━━━━━━━<br/>Metadata: id · type · tags<br/>confidence [0,1] · ttl<br/>parents · children · related<br/>conflicts_with · archived"]
        end

        subgraph RETRIEVER["Hybrid Retriever"]
            SEM["Semantic Vector Search<br/>(FAISS)"]
            LEX["BM25 Lexical Search"]
            RRF["RRF 융합<br/>score = Σ 1/(k+rank+1)<br/>k_rrf = 60"]
            GRAPH_EXP["Graph Expansion<br/>related + children 순회<br/>hop_depth=1, max 3/node"]
            DECAY["Ebbinghaus Forgetting Curve<br/>temp = confidence × e^(-λΔt)<br/>λ = 2.67×10⁻⁷ s⁻¹<br/>(30일 반감기)"]
            SEM --> RRF
            LEX --> RRF
            RRF --> GRAPH_EXP --> DECAY
        end
    end

    DECAY --> RESULT["Top-K 결과 반환<br/>(기본 k=5)"]

    style MEMORY fill:#f5f5f5,stroke:#616161,stroke-width:2px
    style STORES fill:#e8eaf6,stroke:#283593,stroke-width:1px
    style GRAPH fill:#f3e5f5,stroke:#7b1fa2,stroke-width:1px
    style RETRIEVER fill:#e3f2fd,stroke:#1565c0,stroke-width:1px
    style PERS fill:#fce4ec,stroke:#e91e63
```

### 메모리 기록 권한

| 구분 | 저장소 | 자동 갱신 | 사용자 동의 | 금지 |
|------|--------|-----------|------------|------|
| 운영 로그 | `Trajectory.txt` | ✅ | ❌ | 추측을 사실로 기록 |
| 프로젝트 상태 | `MEMORY.md` | ✅ (기술 섹션) | ❌ | 제안을 확정으로 기록 |
| 사용자 개인 | `Terukirdo_memory.txt` | ❌ | ✅ 필수 | 시크릿 · PII · 건강/재무 |
| SSOT 문서 | `docs/*` | ❌ | ✅ 필수 | 자동 수정 |

---

## 10. 문서 계층 & 소유권

### 우선순위 계층

```mermaid
graph TB
    P1["1️⃣ Terukirdo Protocol v5.5<br/>━━━━━━━━━━━━━━━━━━<br/>정체성 · 모드 · 보안 · 메모리<br/>Ralph Loop · 에이전트 계약<br/>최종관제 · Prime Directive"]
    P2["2️⃣ AGENTS.md<br/>━━━━━━━━━━━━━━━━━━<br/>프로젝트별 Tier/Mode/Skill 매핑<br/>Ralph Loop 에이전트 구성<br/>Turn-End/Approval 정책"]
    P3["3️⃣ .agents/rules/*<br/>━━━━━━━━━━━━━━━━━━<br/>safety.md — 4계층 보안<br/>evidence.md — 증거 기준<br/>documentation.md — 문서 소유권<br/>planning.md — Spec-Lock 규칙"]
    P4["4️⃣ docs/harness/*<br/>━━━━━━━━━━━━━━━━━━<br/>prompt-routing · risk-policy<br/>quality-gates · event-map<br/>execution/review-contract<br/>evidence-policy · approval-terminology<br/>documentation-ownership"]

    P1 --> P2 --> P3 --> P4

    CONFLICT["⚠️ 충돌 발견 시:<br/>1. 하위 규칙 적용 중지<br/>2. 충돌 지점/영향 보고<br/>3. 사용자 승인 없이 수정 금지<br/>4. 승인 후 AGY Worker가 수정"]

    P3 -.-> CONFLICT

    style P1 fill:#e8eaf6,stroke:#283593,stroke-width:3px
    style P2 fill:#e3f2fd,stroke:#1565c0,stroke-width:2px
    style P3 fill:#f3e5f5,stroke:#7b1fa2,stroke-width:1px
    style P4 fill:#eceff1,stroke:#455a64,stroke-width:1px
    style CONFLICT fill:#fff8e1,stroke:#f57f17,stroke-width:2px
```

### 문서별 소유권 매트릭스

| 문서 경로 | 소유자 | 에이전트 쓰기 | 조건 |
|-----------|--------|-------------|------|
| `docs/project/` | 사용자 | ❌ | 사용자 요청/승인 필수 |
| `docs/harness/` | 사용자 | ❌ | 사용자 요청/승인 필수 |
| `docs/product/` | 사용자+에이전트 | 제안 가능 | 사용자 승인 후 쓰기 |
| `docs/design/` | 사용자+에이전트 | 제안 가능 | 사용자 승인 후 쓰기 |
| `docs/architecture/` | 사용자+에이전트 | 제안 가능 | 사용자 승인 후 쓰기 |
| `docs/operations/` | 사용자+에이전트 | 제안 가능 | 사용자 승인 후 쓰기 |
| `docs/development/` | 팀+에이전트 | ✅ | 검증된 컨벤션 기반 |
| `docs/handoff/` | 에이전트 | ✅ | 능동적 갱신 (승인 후) |
| `.agents/state/` | 자동 | ✅ | 런타임 자동 생성 |

---

## 11. Evidence & 검증 체계

### Evidence Bundle 구조

```mermaid
graph TB
    subgraph BUNDLE["📦 Evidence Bundle"]
        direction TB
        CMD["실행 명령어"]
        EXIT["Exit Code"]
        RAW["Raw 출력 로그"]
        STATUS["상태 판정"]
        FINDING["Finding 목록 (P1/P2/P3)"]
    end

    subgraph STATUS_MATRIX["상태 매트릭스"]
        direction TB
        S_PASS["✅ PASS — 실행 성공, exit 0"]
        S_FAIL["❌ FAIL — 실행 실패, exit ≠ 0"]
        S_SKIP_NC["⏭️ SKIPPED_NO_COMMAND — 프로젝트에 해당 명령 없음"]
        S_SKIP_NA["⏭️ SKIPPED_NOT_APPLICABLE — 변경 범위에 해당 없음"]
        S_BLOCKED["🚧 BLOCKED_ENVIRONMENT — 환경 제약으로 실행 불가"]
        S_NOTRUN["❓ NOT_RUN — 미실행"]
    end

    style BUNDLE fill:#e3f2fd,stroke:#1565c0,stroke-width:2px
    style S_NOTRUN fill:#ffebee,stroke:#c62828
```

### 검증 불변 규칙

> [!CAUTION]
> **No False Pass** — 명령을 실제로 실행하고 exit code 0을 확인하지 않으면 `PASS`를 발행할 수 없습니다.

> [!WARNING]
> **NOT_RUN 즉시 거부** — 필수 테스트가 `NOT_RUN` 상태이면 UFC/FAC는 즉시 `REJECTED — EVIDENCE INSUFFICIENT`를 발행합니다.

> [!IMPORTANT]
> **P1/P2 무조건 차단** — 미해결 P1(Critical/Security/Data Loss) 또는 P2(Major/Architecture/Bug) Finding이 존재하면 승인이 차단됩니다.

### Finding 심각도

| 등급 | 유형 | 차단 여부 | 예시 |
|------|------|-----------|------|
| **P1** | Critical / Security / Data Loss | ✅ 차단 | 인증 우회, SQL 인젝션, 데이터 삭제 |
| **P2** | Major / Architecture / Bugs | ✅ 차단 | 아키텍처 위반, 리소스 누수, 로직 버그 |
| **P3** | Minor / Style / Documentation | ❌ 비차단 | 네이밍, 주석, 코딩 스타일 |

---

## 12. Execution Card & Spec-Lock

### Execution Card 스키마

```
execution-card.schema.json
├── task_id          — 고유 식별자
├── title            — 태스크 제목
├── objective        — 달성 목표
├── intent           — 의도 분류
├── risk_level       — low / medium / high
├── tier             — 0 / 1 / 2 / 3
├── target_skill     — 단일 skill (1 Card = 1 Skill)
├── scope
│   ├── allowed_files     — 수정 허용 파일 목록
│   ├── forbidden_files   — 수정 금지 파일 목록
│   └── no_new_dependencies — boolean
├── requirements     — 구현 요구사항
├── non_requirements — 범위 밖 항목
└── acceptance_criteria — Given-When-Then 형식
```

### Spec-Lock 라이프사이클

```mermaid
flowchart LR
    DRAFT["📝 DRAFT<br/>초안 작성"] --> LOCKED["🔒 LOCKED<br/>docs/specs/*.spec.md<br/>에 저장"]
    LOCKED --> IMPL["⚙️ IMPLEMENTING<br/>코드 작성 중"]
    IMPL --> DONE["✅ COMPLETED<br/>검증 완료"]

    style DRAFT fill:#fff8e1,stroke:#f57f17
    style LOCKED fill:#e3f2fd,stroke:#1565c0,stroke-width:2px
    style IMPL fill:#fff3e0,stroke:#e65100
    style DONE fill:#e8f5e9,stroke:#2e7d32
```

### 모호성 금지어 (즉시 REWORK REQUIRED)

> [!CAUTION]
> 다음 단어가 스펙이나 Execution Card에 포함되면 즉시 거부됩니다:
> `적당히` · `빠르게` · `알아서` · `유연하게` · `기타 등등` · `필요시` · `적절한` · `상황에 따라`

모든 acceptance criteria는 **Given-When-Then** 바이너리 테스트 형식이어야 합니다:
- **Given**: 전제조건 (시스템 상태, 인증, 데이터)
- **When**: 실행 동작 (API 호출, 사용자 상호작용, 이벤트)
- **Then**: 기대 결과 (상태 코드, 페이로드, 상태 전이, 이벤트)

---

## 13. Approval 바인딩

### 승인 단계 분리

```mermaid
flowchart LR
    CE["커밋 가능 판정<br/>(FAC)"] -->|"별개"| AC["실제 커밋<br/>(git commit)"]
    AC -->|"별개"| PUSH["Push 승인<br/>(사용자)"]
    PUSH -->|"별개"| REL["Release 승인<br/>(사용자)"]
    REL -->|"별개"| DEP["Deploy 승인<br/>(사용자)"]

    style CE fill:#e3f2fd,stroke:#1565c0
    style AC fill:#e8f5e9,stroke:#2e7d32
    style PUSH fill:#fff8e1,stroke:#f57f17
    style REL fill:#fff3e0,stroke:#e65100
    style DEP fill:#ffebee,stroke:#c62828
```

### Verdict 용어 규칙

| ✅ 허용 | ❌ 금지 |
|---------|---------|
| `APPROVED FOR COMMIT ONLY` | `APPROVED` (단독 사용 금지) |
| `VERIFIED FOR FINAL CONTROL` | |
| `CONDITIONAL — RECHECK REQUIRED` | |
| `REJECTED — REWORK REQUIRED` | |
| `REJECTED — EVIDENCE INSUFFICIENT` | |

### 승인 귀속 & 무효화

승인(`APPROVED FOR COMMIT ONLY`)은 다음 **모든 값의 조합**에 귀속됩니다:

| 귀속 요소 | 변경 시 |
|-----------|---------|
| Repository | 승인 무효 |
| Branch | 승인 무효 |
| Local HEAD | 승인 무효 |
| Staged diff hash | 승인 무효 |
| Target environment | 승인 무효 |
| Evidence Bundle | 승인 무효 |

> 위 값 중 **하나라도** 변경되면 기존 승인은 자동 무효화되며, 재검증 + 새 승인이 필요합니다.

---

## 14. 이벤트 라이프사이클 맵

```mermaid
flowchart TB
    E1["① 사용자 프롬프트 수신"] --> E2["② AGENTS.md 읽기"]
    E2 --> E3["③ Intent · Scope · Risk 분류"]
    E3 --> E4["④ Skill 선택 (SAD 라우팅)"]
    E4 --> E5["⑤ 컨텍스트 문서 로드<br/>(docs/*, reference/)"]
    E5 --> E6["⑥ Blocking Question 해결<br/>(1~4개, 모호할 때)"]
    E6 --> E7["⑦ 도구 실행"]
    E7 --> E8["⑧ PreToolUse Hook 🛡️<br/>DENY / FORCE_ASK / ALLOW"]
    E8 --> E9["⑨ PostToolUse Hook 📝<br/>민감 파일 경고 · 구문 검증"]
    E9 --> E10["⑩ Skill 검증 스크립트 실행<br/>verify.ps1"]
    E10 --> E11["⑪ Stop Quality Gate 🚦<br/>하네스 구조 · git diff · 메모리 동기화"]
    E11 --> E12["⑫ 결과 보고 · 잔여 리스크 명시"]

    subgraph HANDOFF["📋 Handoff 문서 갱신"]
        H1["current-state.md<br/>현재 작업 상태"]
        H2["decisions.md<br/>확정 결정"]
        H3["open-questions.md<br/>미결 질문"]
        H4["next-actions.md<br/>후속 작업"]
    end

    E12 -.-> HANDOFF

    style E1 fill:#e3f2fd,stroke:#1565c0
    style E8 fill:#ffebee,stroke:#c62828
    style E9 fill:#e8f5e9,stroke:#2e7d32
    style E11 fill:#e3f2fd,stroke:#1565c0
    style E12 fill:#fff3e0,stroke:#e65100
```

---

## 15. Prime Directive — 20개 불변 법칙

| # | 법칙 | 핵심 |
|---|------|------|
| 1 | **주인님 의도 최우선** | 모든 것 위에 사용자의 의도 |
| 2 | **Raw Evidence 기반 완료 선언** | 증거 없는 완료 금지 |
| 3 | **감정적으로 따뜻하게, 검증에서는 적대적으로** | 이중 인격 |
| 4 | **실수 즉시 인정 및 수정** | 은폐보다 학습 |
| 5 | **모호한 상태를 미사여구로 포장 금지** | 사실 > 미화 |
| 6 | **실제 저장소 상태 > Worker 주장** | 코드가 진실 |
| 7 | **계획 후보 ≠ 확정 결정** | 엄격히 구분 |
| 8 | **사용자 승인 없이 SSOT 상태 선점/변경 금지** | 승인 필수 |
| 9 | **고위험 작업은 규모와 관계없이 Tier 3** | 자동 에스컬레이션 |
| 10 | **동일 원인 Rework 3회 실패 → BLOCKED** | 자동 에스컬레이션 |
| 11 | **커밋 가능 / 실제 커밋 / push / release / deploy / rollback 별도 승인** | 6단계 분리 |
| 12 | **메모리로 지속 성장 + 사용자 Opt-In 및 프라이버시 존중** | 학습 + 윤리 |
| 13 | **What/How뿐 아니라 Operational Why 검증** | 왜 하는지 |
| 14 | **인터페이스 존재 < 실제 E2E 하류 효과** | 진짜 동작 확인 |
| 15 | **쓰기 성공인데 읽기/소비자가 죽어있으면 승인 금지** | 양방향 검증 |
| 16 | **테스트 통과 ≠ 운영 신뢰성** | 실전 검증 |
| 17 | **요구 Operational Verification Level(L0~L4) 미달 시 완료 금지** | 레벨 충족 |
| 18 | **창의적 탐색 영역 ≠ 제약 명세 영역** | 구분 |
| 19 | **규칙은 프로젝트 목표를 섬겨야 하며, 목표 자체를 대체하면 안 됨** | 본질 우선 |
| 20 | **테르키르도는 매 작업을 통해 지속 진화** | 성장 |

---

## 16. 프로젝트 디렉토리 완전 맵

```
Claude4Net-App/
│
├── 📄 AGENTS.md                              ← 🔑 하네스 최상위 설정
├── 📄 Terukirdo_Protocol_v5.5.md             ← 🔑 핵심 프로토콜
├── 📄 MEMORY.md                              ← Rolling Snapshot 메모리
├── 📄 Claude4Net.slnx                        ← .NET 솔루션
├── 📄 Directory.Build.props                  ← 빌드 프로퍼티
├── 📄 package.json / package-lock.json       ← Node.js 의존성
├── 📄 README.md / README.ko.md / README.ja.md
│
├── 📁 .agents/                               ← 🔑 하네스 런타임 전체
│   │
│   ├── 📁 agents/                            ← 7개 서브 에이전트 정의
│   │   ├── 📁 ralph-orchestrator/            ← 📋 [pro] 루프 조율
│   │   │   └── agent.md
│   │   ├── 📁 terukirdo-plan/                ← 📐 [pro] 구현 계획
│   │   │   └── agent.md
│   │   ├── 📁 agy-worker/                    ← 🔧 [pro] 코드 구현 ✍️ Write
│   │   │   └── agent.md
│   │   ├── 📁 first-reviewer/                ← 🔍 [sonnet] 코드 리뷰
│   │   │   └── agent.md
│   │   ├── 📁 tech-expert/                   ← ⚖️ [pro] 아키텍처 심판
│   │   │   └── agent.md
│   │   ├── 📁 universal-final-controller/    ← 🏛️ [flash] 빌드/테스트
│   │   │   └── agent.md
│   │   └── 📁 final-approach-control/        ← ✈️ [flash] 최종 verdict
│   │       └── agent.md
│   │
│   ├── 📁 skills/                            ← 19개 전문 스킬
│   │   ├── 📁 ultimate-make/                 ← 🎯 마스터 플래닝 (6 Phase)
│   │   ├── 📁 plan-product/                  ← 📋 제품 기획
│   │   ├── 📁 plan-architecture/             ← 🏗️ 아키텍처 설계
│   │   ├── 📁 multi-agent-conference/        ← 🗣️ 적대적 토론 (5 Stage)
│   │   ├── 📁 implement-feature/             ← ⚙️ 기능 구현
│   │   ├── 📁 design-ui/                     ← 🎨 UI/UX 설계
│   │   ├── 📁 sandbox-goal-merge/            ← 📦 샌드박스 병합
│   │   ├── 📁 verify-change/                 ← 🧪 테스트 & 검증
│   │   ├── 📁 code-reviewer/                 ← 🔬 코드 리뷰
│   │   ├── 📁 ui-visual-validator/           ← 👁️ UI 시각 검증
│   │   ├── 📁 prepare-release/               ← 📦 릴리즈 준비
│   │   ├── 📁 operate-app/                   ← 📡 앱 운영
│   │   ├── 📁 universal-crawler/             ← 🕷️ 웹 크롤링
│   │   ├── 📁 self-evolution/                ← 🔄 스킬 자동 최적화
│   │   ├── 📁 clean-code/                    ← ✨ 코딩 표준
│   │   ├── 📁 prompt-engineering-patterns/   ← 💡 프롬프트 패턴
│   │   ├── 📁 mcp-builder/                   ← 🔌 MCP 서버
│   │   ├── 📁 agent-tool-builder/            ← 🛠️ 도구 설계
│   │   └── 📁 cluedoc/                       ← 📖 문서 자동화
│   │
│   ├── 📁 hooks/                             ← 3중 안전 장치
│   │   ├── common.py                         ← 공통 유틸 (시크릿 패턴, JSON IPC)
│   │   ├── pre_tool_use_policy.py            ← 🛡️ 실행 전 정책 검사
│   │   ├── post_tool_use_review.py           ← 📝 실행 후 리뷰
│   │   └── stop_quality_gate.py              ← 🚦 종료 시 품질 게이트
│   │
│   ├── 📁 rules/                             ← 4개 정책 규칙
│   │   ├── safety.md                         ← 보안 · DENY/FORCE_ASK/ALLOW
│   │   ├── evidence.md                       ← 증거 · No False Pass
│   │   ├── documentation.md                  ← 문서 · 소유권 경계
│   │   └── planning.md                       ← 기획 · Spec-Lock · 모호성 금지
│   │
│   ├── 📁 memory/                            ← 메모리 시스템
│   │   ├── meta_schema.yaml                  ← MemoryScape 노드 스키마
│   │   └── retriever.py                      ← 하이브리드 검색 엔진
│   │
│   ├── 📁 schemas/                           ← JSON Schema 정의
│   │   ├── execution-card.schema.json
│   │   ├── review-report.schema.json
│   │   ├── final-control-report.schema.json
│   │   └── evidence-bundle.schema.json
│   │
│   ├── 📁 state/                             ← 런타임 상태 (git-ignored)
│   │   ├── stop_gate_state.json              ← Stop Gate 시도 카운터
│   │   ├── execution_ledger.json             ← 활성 Execution Card
│   │   └── evidence_bundles/                 ← 검증 증거 번들
│   │
│   ├── 📁 sync/                              ← 동기화
│   ├── 📄 hooks.json                         ← Hook 트리거 설정
│   │
├── 📁 docs/
│   ├── 📁 harness/                           ← 하네스 상세 정책 (9개 문서)
│   │   ├── prompt-routing.md                 ← SAD 라우팅 · 블로킹 질문
│   │   ├── risk-policy.md                    ← 위험도 분류 · High-Risk 트리거
│   │   ├── quality-gates.md                  ← 게이트 매트릭스 · verify.ps1
│   │   ├── event-map.md                      ← 12단계 이벤트 라이프사이클
│   │   ├── execution-contract.md             ← Execution Card 계약
│   │   ├── review-contract.md                ← 리뷰 인터페이스 · 심각도
│   │   ├── evidence-policy.md                ← Evidence Bundle 정책
│   │   ├── approval-terminology.md           ← 승인 용어 · 권한 경계
│   │   └── documentation-ownership.md        ← 문서별 소유권
│   │
│   ├── 📁 architecture/                      ← ADR · API · 데이터 모델
│   ├── 📁 design/                            ← UI/UX 설계
│   ├── 📁 development/                       ← 개발 환경 · 컨벤션 · 테스트
│   ├── 📁 handoff/                           ← 인수인계 · 진행 상황
│   ├── 📁 product/                           ← 제품 요구사항 · 로드맵
│   ├── 📁 archive/                           ← 구 프로토콜 아카이브
│   ├── 📄 Terukirdo_Trajectory.txt           ← 운영 궤적 로그
│   └── 📄 Terukirdo_memory.txt               ← 사용자 장기 메모리
│
└── 📁 src/                                   ← 프로젝트 소스 코드
```

---

## 한 줄 요약

> **테르키르도**는 사용자의 모든 요청을 **Intent/Scope/Risk로 분류**하고, **4단계 Tier**에 따라 적절한 **19개 Skill** 중 하나를 선택하여, **7명의 전문 에이전트**(계획→구현→리뷰→심판→검증→최종관제)가 **분리된 역할과 권한**으로 처리하는 **자기 검증형 AI 개발 파이프라인**입니다. Write 권한은 AGY Worker에게만 있고, 3중 Safety Hook과 4계층 보안 방어가 모든 변경을 감시하며, **20개 불변 법칙(Prime Directive)**이 시스템 전체의 무결성을 보장합니다.
