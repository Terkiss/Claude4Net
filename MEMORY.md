# Terukirdo Memory Ledger

## Current Status
- **👑 [/api 마크업 크래시 해결 및 Google Gemini 3.8 Flash 전면 반영] (2026-09-04) — 0 Errors, 0 Warnings**:
  1. `/api` 마크업 예외 수정: `SystemCommands.HandleApi`의 `[port]`, `[apiKey]`, `[redacted]`를 `[[...]]`로 이스케이프하고 `MarkupCell`에 `try-catch` 폴백 방어 로직을 추가하여 CLI 프로세스 크래시 원천 방지.
  2. 2026-09-02 출시된 Google `Gemini 3.8 Flash` 및 `Gemini 3.8 Flash Cyber` 라인업을 플랫폼 전반에 탑재:
     - `GeminiCliProvider`: Antigravity CLI 모델 정규화 (`gemini-3.8-flash-high/medium/low/flash`) 및 `NormalizeAgyModel` 공개.
     - `ApiModelCatalog`: `:7836` OpenAI 호환 엔드포인트에 `antigravity/gemini-3.8-flash-high`, `google/gemini-3.8-flash`, `google/gemini-3.8-flash-cyber` 및 별칭 등록.
     - `PricingEngine`: 1M당 $0.10/$0.40 단가 등록.
     - `ProviderRegistry`: Antigravity 추천 Small 모델을 `gemini-3.8-flash-high`로 갱신.
     - `ProviderCommands` (`/model`): 대화형 모델 선택 메뉴에 Gemini 3.8 Flash 옵션 추가.
     - 문서: `README.md`, `README.ko.md`, `README.ja.md` 3개 국어 문서 동기화.
  - Release 솔루션 빌드: **0 Errors, 0 Warnings**. 관련 단위/통합 테스트 전수 통과.
- **👑 [20260816-인사이트 벤치마크 반영 완료] Core Run Contract & Command SSOT 단일화 (2026-08-25) — 1,074개 테스트 100% 무결점**:
  1. `AgentRun` Contract & Lifecycle (`Claude4Net.SDK/Run/`) : 8단계 결정론적 상태 전이 머신 (`Created -> Planning -> AwaitingApproval -> Executing -> Verifying -> Completed/Rejected/Failed/Cancelled`), 불변 가드, 이벤트 단조 증가 시퀀스 번호 강제.
  2. `CommandRegistry` & Handlers SSOT (`Claude4Net.Commands/Handlers/`) : 분산되어 있던 명령 핸들러(`AgentControlCommands` 등)를 `Claude4Net.Commands` 단일 원천으로 통합 및 `ExecuteCommandAsync` 전역 안전 실행 파이프라인 구축.
  - 전체 단위/통합 테스트: **1,074 / 1,074개 전수 통과 (100% All-Pass, 0 Errors, 0 Warnings)**.
- **👑 Claude4Net V2 Core 4대 엔진 전면 완성 (2026-08-25) — 1,062개 테스트 100% 무결점**:
  1. `FileTransactionManager` & `/undo` : AI 수정 전 파일 스냅샷(SHA-256) 백업 및 원자적 무손실 롤백
  2. `ThinkingStreamSplitter` : Thinking 추론 토큰 분리 스트리밍 및 Lumen TUI 접힘 아코디언 셀 연동
  3. `RoslynCodeGraphEngine` & `codegraph` : C# Roslyn AST 심볼 인덱서 및 PageRank 중심성 Repo Map
  4. `SubagentActorEngine` & `subagents` : In-Process 멀티 서브에이전트 액터 런타임 및 채널 메시징
  - 전체 단위/통합 테스트: **1,062 / 1,062개 전수 통과 (100% All-Pass, 0 Errors, 0 Warnings)**.
- **👑 Claude4Net V2 Core 3단계 과제 완료 (`RoslynCodeGraphEngine` & PageRank Repo Map)**:
  - `RoslynCodeGraphEngine` (.NET 10 / C# 13) 구현: `Microsoft.CodeAnalysis.CSharp` 기반 고속 AST 심볼 인덱싱(클래스/인터페이스/메서드/구조체/레코드/열거형) 및 Personalized PageRank 중심성 랭킹 엔진 구축.
  - `CodeGraphTool` (`codegraph`) 도구 및 DI 등록 완료: `search` (심볼 핀포인트), `references` (참조 위치 역추적), `repomap` (토큰 절약형 압축 레포 맵).
  - `CodeGraphTests` 포함 단위/통합 테스트 **1,061 / 1,061개 전수 통과 (100% All-Pass, 0 Errors, 0 Warnings)**.
- **👑 Claude4Net V2 Core 2단계 과제 완료 (`ThinkingStreamSplitter` & 추론 스트림 정규화)**:
  - `ThinkingStreamSplitter` 구현: Anthropic `thinking_delta`, OpenAI `reasoning_content`, Gemini `<thought>` 태그를 실시간 상태 머신으로 파싱하여 추론 토큰과 최종 본문 텍스트를 전용 스트림 채널로 분리.
  - 추론 블록 요약(`ThinkingBlockSummary`), 토큰수/소요시간 추정 및 Lumen TUI 아코디언 셀(`ThinkingCell`) 연동.
  - `ThinkingStreamTests` 포함 단위/통합 테스트 **1,060 / 1,060개 전수 통과 (100% All-Pass, 0 Errors, 0 Warnings)**.
- **👑 Claude4Net V2 Core 1단계 과제 완료 (`FileTransactionManager` & `!undo` 원자적 롤백)**:
  - `FileTransactionManager` (.NET 10 싱글톤/인스턴스) 구현: AI 수정 직전 대상 파일의 원본 바이트 및 SHA-256 해시를 `.claude4net/transactions/{id}/snapshots/`에 사전 백업.
  - `UndoCommandHandler` (`/undo`, `/rollback`, `/undo list`): 실패 시 단일 명령어로 원본 파일 100% 무손실 복구 및 미커밋 신규 파일 자동 제거.
  - `FileTransactionTests` 포함 전체 단위/통합 테스트 **1,057 / 1,057개 전수 통과 (100% All-Pass, 0 Errors, 0 Warnings)**.
- **👑 테르키르도 프로토콜 v5.5 업데이트 반영 (2026-08-25)**:
  - `Terukirdo_Protocol_v5.5.md` 복사 완료 (v5.4 → v5.5 현행화).
  - `AGENTS.md` 전면 v5.5 참조 업데이트 완료.
  - 신규 skill: `ultimate-make` (UltimateMake 3-Pillar 마스터 기획 하네스 + validate_spec_lock.py).
  - 신규 skill: `universal-crawler` (초심층 웹 크롤링 파이프라인).
  - 신규 rule: `.agents/rules/planning.md` (모호성 금지, Given-When-Then AC, Spec Lock 라이프사이클).
  - 신규 인프라: `.agents/memory/` (meta_schema.yaml, retriever.py — Ebbinghaus 망각 곡선 기반 메모리 검색).
  - 신규 인프라: `.agents/sync/` (sync_engine.py, pre-commit hook, post-merge hook — Predictive Sync 시스템).
  - `.terkirdo_pre_cache.md` (sync 상태 캐시 파일) 생성 완료.
- **자율 Goal 무인 실행 루프 & 샌드박스 병합 스킬(`sandbox-goal-merge`) 완료**:
  - `/goal <목표>` 실행 즉시 1회차 킥오프 프롬프트 주입 및 턴 종료 후 자동 지속/완료 마커(`[GOAL_COMPLETED]`, `[GOAL_BLOCKED]`) 검증 연결.
  - 기본 25턴 황금 예산 및 `_broker.PendingCount` 기반 사용자 입력 우선권 보장.
  - `src/goal(n)/` 격리 샌드박스 ➔ 테르키르도 5단계 무결점 병합 프로토콜(`sandbox-goal-merge`)을 하네스 및 런타임에 이중 등록 완료.
- **테르키르도 프로토콜 2계층 자동 승격(Auto-Elevation) & 내장 코어 완료**:
  - `TerukirdoProtocolResolver` 도입으로 신규 빈 폴더(`D:\newdir`)에서도 런타임 내장(Embedded Core v5.4)으로 즉시 상주.
  - 워크스페이스 또는 `~/.claude4net/`에 `v5.5`, `v6.0` 파일 존재 시 바이너리 재컴파일 없이 동적으로 최우선 승격 로드.
- **0-Warnings 무결점 릴리스 빌드 완성 (0 Errors, 0 Warnings, 100% Clean Build)**:
  - `multi-agent-conference` 원탁회의를 통해 ADR-20260824-001 도출 및 합의.
  - `Directory.Build.props` 도입으로 `NU1903` (14건) 특정 CVE 타깃 억제 적용.
  - `Claude4Net.Runtime.csproj` 중복 DI 패키지 제거로 `NU1510` (2건) 해소.
  - `AgentLoop.cs` Null-coalescing 연산자로 `CS8601`, `CS8604` (2건) 컴파일러 경고 완전 제거.
- **스킬 시스템 도메인 경계 격리 & 적대적 3자 검증 완료 (Opus 4.6 / Sonnet 4.6 / Gemini 3.1 Pro High)**:
  - Antigravity CLI 개발 하네스(`.agents/`)와 Claude4Net 런타임(`.claude4net/`)을 엄격히 분리.
  - 전체 단위/통합 테스트: 1,067 / 1,067 전수 통과 (100% All-Pass, 0 실패, 0 스킵).
- **Git 상태**: `origin/experiment` 브랜치 작업 중.

## Active Task
- 사용자 후속 요청 대기

## Known Risks
- 없음

## Open Questions
- 없음

## Next Steps
- 사용자 피드백 반영 및 추가 기능 요청 지원

## Key Technical Learnings
- **Actionable Insight [자율 Goal 격리 샌드박스 및 오케스트레이터 병합 패턴]**: 서브에이전트에게 25턴의 자율 코딩을 위임할 때는 메인 소스 트리를 직접 수정하게 하지 않고 독립된 `src/goal(n)/` 샌드박스에 감금 실행해야 한다. 작업 완료 후 오케스트레이터(테르키르도)가 품질 감사, 네임스페이스 정렬, 0-Defect 빌드/테스트를 직접 통제하며 메인 `src/`로 안전 병합(`sandbox-goal-merge`)해야 메인 코드베이스의 오염을 100% 방지할 수 있다.
- **Actionable Insight [2계층 프로토콜 자동 승격 & 내장 폴백(Auto-Elevation & Fallback)]**: 에이전트/시스템 프로토콜은 파일 부재 시 런타임 내장(Embedded Core) 기본값(v5.4)으로 즉시 동작해야 하며, 워크스페이스나 전역 설정에서 상위 버전(`v5.5`, `v6.0`) 파일이 발견되면 바이너리 재컴파일 없이 동적으로 상위 버전을 최우선 승격(Auto-Elevation) 및 주입해야 한다.
- **Actionable Insight [서브프로세스 프롬프트 주입 & 타깃형 보안 감사 억제]**: 외부 CLI(예: `antigravity-cli`)를 서브프로세스로 브릿지할 때는 서브 도구의 기본 페르소나에 묻히지 않도록 반드시 해결된 상위 시스템 프로토콜을 입력 스트림 최상단에 주입해야 하며, 0-Warnings 클린 빌드 달성 시 무차별 `NoWarn` 대신 `Directory.Build.props`에서 `<NuGetAuditSuppress Include="..." />`로 특정 CVE만 정밀 억제해야 한다.
- **Actionable Insight [도메인 경계 분리 원칙 - 하네스 vs 런타임 격리]**: AI 에이전트(개발자)가 거주하는 메타 하네스 환경(`.agents/`, `~/.gemini/`)과 실제 개발 대상 애플리케이션(Claude4Net)의 런타임 데이터 영역(`.claude4net/`)을 절대 혼동해서는 안 된다. 개발 중인 소프트웨어는 오직 자체 네임스페이스(`<Workspace>/.claude4net/skills/` 및 `~/.claude4net/skills/`)만을 인식하고 관리해야 한다.
- **Actionable Insight [다계층 경로 보안(Defense-in-Depth) 표준]**: 사용자 정의 스킬/파일 경로 처리는 단순 `Contains`나 문자열 치환에 의존하지 않고, ① 화이트리스트 정규식(`^[a-zA-Z0-9_-]+$`), ② OS별 홈 경로(`~` -> `UserProfile`) 명시적 확장, ③ `Path.GetFullPath` 정규화, ④ `StartsWith(basePath)` 이중 검증, ⑤ 위험 확장자(`.exe`, `.dll`, `.bat` 등) 차단의 5단계 방어 체계를 강제해야 한다.
- **Actionable Insight [적대적 다자간 에이전트 검증(Adversarial Tripartite Synergy)]**: 단일 모델의 구현은 맹점(예: Windows에서 `Path.GetFullPath`가 `~`를 확장하지 못하는 문제)을 가질 수 있으므로, [Opus 4.6 설계] ➔ [Sonnet 4.6 정밀 구현] ➔ [Gemini 3.1 Pro High 적대적 레드팀 감사] ➔ [Gemini 3.7 Flash 최종 종합 관제]의 4단계 다자간 협업 구조가 결함 제로의 무결성 달성에 극히 유효하다.
- **Actionable Insight [결정론적 상태 머신 기반 Run Contract와 CQRS SSOT 단일화]**: 에이전트 제품의 신뢰성은 기능의 양이 아니라 실행 수명주기(Run Contract: `Created->Planning->AwaitingApproval->Executing->Verifying->Completed`)의 결정론적 전이 규칙과 명령어 핸들러의 단일 원천(SSOT) 유지에 있다. 검증(Verifying)을 통과하지 않은 실행은 절대 `Completed`로 표기되어서는 안 되며, 분산된 명령 핸들러는 CQRS 원칙에 따라 `Claude4Net.Commands` 단일 원천으로 일원화되어야 한다.
- **Actionable Insight [상류 정보 무결성의 원칙 - v5.5 UltimateMake]**: 초기 정보의 품질이 하류 구현의 품질을 100% 지배한다. UltimateMake 6-Phase(소크라테스 대화 → 1시간 초심층 웹 리서치 → 5인 전문가 적대적 회의 → validate_spec_lock.py 물리 검증 → 주인님 결재 → Ralph Loop 이관)를 완전 적용해야 Vanilla 단독 에이전트 대비 구현 실패율 0%에 수렴한다.
- **Actionable Insight [프롬프트의 물리적 강제 - Python Gate]**: LLM의 확률적 환각과 꼼수를 막기 위해, 마크다운 지침뿐만 아니라 `validate_spec_lock.py`와 같은 결정론적 파이썬 코드로 리서치 증거, 금지어, Given-When-Then 형식을 물리적으로 검증하여 `Exit Code 0`을 강제해야 한다.
- **Actionable Insight [Windows Git Hook 비동기 실행]**: Windows Git 환경(MSYS/MINGW)에서 Git Hook(pre-commit 등)을 작성할 때, 비동기 백그라운드 프로세스를 실행하려면 `nohup` 대신 `start /b`를 사용해야 터미널 점유나 무한 대기(Deadlock)를 방지할 수 있다.

## 사용자 확정 결정
- **확정 결정 [Core Run Contract & Command SSOT 단일화 (2026-08-25)]**: `Claude4Net.SDK/Run/`의 `AgentRun` 8단계 결정론적 상태 전이로 모든 런타임 수명주기 일원화 및 모든 명령 핸들러를 `Claude4Net.Commands` 단일 원천으로 수렴
- **확정 결정 [자율 Goal 격리 샌드박스 & 오케스트레이터 병합 (sandbox-goal-merge)]**: 서브에이전트 Goal은 `src/goal(n)/`에서 25턴 기본 예산으로 격리 수행 후 테르키르도가 검증 후 메인 `src/`에 병합
- **확정 결정 [2계층 프로토콜 자동 승격]**: 파일 부재 시 내장 v5.4 코어 사용, 상위 버전(`v5.5`, `v6.0`) 파일 발견 시 재컴파일 없이 최우선 승격
- **확정 결정 [0-Warnings 정밀 보안 억제 표준]**: 무차별 `NoWarn` 금지. `Directory.Build.props`에서 `<NuGetAuditSuppress Include="..." />`로 특정 CVE만 억제
- **확정 결정 [클래스 1개 = 전용 프로바이더 1개 매칭]**: `ILLMProvider`를 직접 구현하는 독립 클래스 선호 (상속 껍데기 방식 지양)
- **확정 결정 [API 키 관리 방식]**: 환경변수 의존을 지양하고 `api_key.json` (!login) 방식으로 통일
- **확정 결정 [Claude4Net V2 아키텍처 - 순수 C# .NET 10 네이티브]**: V2 코어 고도화(FileTransactionManager, RoslynCodeGraph, ThinkingStream, Subagents)는 외부 파이썬 런타임 의존성 0%를 유지하며 `System.IO.Pipelines` 및 Roslyn 기반 순수 C# 13 네이티브로 구현
