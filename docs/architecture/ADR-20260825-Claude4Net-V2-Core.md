# 🏛️ [Conference Minutes & ADR] Claude4Net V2 Core Upgrades Architecture
**Document ID:** `ADR-20260825-002`  
**일시:** 2026-08-25T04:31:00Z  
**주재관:** 테르키르도 (Terukirdo Orchestrator)  
**참석 페르소나 (5인 전문가 원탁회의):**
1. 👑 **주재관 (Moderator):** 테르키르도 (Terukirdo Orchestrator)
2. 🏛️ **수석 아키텍트 (Chief Architect):** Claude Opus 4.6
3. 🛠️ **실행/구현 엔지니어 (Surgical Implementer):** Claude Sonnet 4.6
4. 🛡️ **적대적 심판관 (Adversarial Red Team):** Gemini 3.1 Pro High
5. ⚡ **데이터/성능 전문가 (Data & Engine Specialist):** Gemini 3.7 Thinking
6. ⚖️ **최종 관제 게이트키퍼 (Universal Controller):** Gemini 3.7 Flash

---

## 1. 안건 및 핵심 쟁점 (Agenda & Core Dilemma)
Claude4Net V2 4대 핵심 컴포넌트(`FileTransactionManager`, `RoslynCodeGraphEngine`, `ThinkingStreamSplitter`, `SubagentActorEngine`)의 상세 설계 및 기술 트레이드오프 검증.

---

## 2. 페르소나별 핵심 입장 및 논거 (Proposals by Persona)

### 🏛️ [Opus 4.6 수석 아키텍트]
- **주장:** Aider처럼 순수 Git에 전적으로 의존(`git reset --hard HEAD^`)하면 구현이 매우 단순해집니다.
- **아키텍처 제안:** 모든 AI 수정 단위마다 Git 커밋을 자동 발행하고, `!undo` 시 Git 포인터를 1단계 뒤로 되돌리는 Git-Native 아키텍처를 제안합니다.

### 🛠️ [Sonnet 4.6 구현 엔지니어]
- **주장:** Roslyn CodeGraph는 전체 솔루션 컴파일(`SemanticModel`)을 수행하면 수백 MB 메모리와 수 초의 콜드 스타트가 발생합니다.
- **구현 제안:** `CSharpSyntaxTree.ParseText` 기반의 AST 토큰 추출기만 우선 빌드하여, 0-Latency로 메서드/클래스 정의 및 호출 위치를 캐싱하는 경량 인덱서를 구현해야 합니다.

### 🛡️ [Gemini 3.1 Pro High 적대적 레드팀 (결함 공격)]
- **치명적 취약점 지적 (P1-DATA-001):** 
  - Opus 아키텍트의 순수 `git reset --hard` 제안은 **사용자 데이터 영구 유실(Data Loss Disaster)**을 유발할 수 있습니다! 
  - 만약 사용자가 Git에 커밋하지 않은 로컬 변경사항(Dirty State)이 있는 상태에서 AI가 작업을 수행하고 `!undo`를 실행하면, 사용자가 몇 시간 동안 작성한 코드가 영구 삭제됩니다.
  - **필수 보안 조건:** Git에 의존하기 전에 반드시 `.claude4net/transactions/{tx_id}/` 섀도우 디렉토리에 대상 파일의 원본 바이트를 SHA-256 해시와 함께 물리 복사(Pre-Edit Snapshot)해 두어야 합니다!

### ⚡ [Gemini 3.7 Thinking 데이터/성능 전문가]
- **성능 맹점 지적:**
  - `ThinkingStreamSplitter`에서 Anthropic의 `thinking_delta`와 OpenAI의 `reasoning_content`를 정규화할 때 메모리 재할당을 피해야 합니다.
  - `System.IO.Pipelines`와 `ReadOnlySequence<byte>`를 사용하여 제로 카피(Zero-Copy) 버퍼링으로 Lumen TUI에 초당 1,000 토큰 이상의 속도로 밀어넣어야 프레임 드랍이 발생하지 않습니다.

### ⚖️ [Gemini 3.7 Flash 최종 관제 게이트키퍼]
- **검증 규칙:**
  - 모든 4대 엔진은 `Claude4Net.Tests`에 단위 테스트를 최소 5개 이상 수반해야 하며, 1,048개 기존 테스트에 대해 단 1개의 회귀(Regression)도 허용하지 않는 `0-Failures` 불변식을 충족해야 승인됩니다.

---

## 3. 적대적 레드팀 지적사항 반영 및 보완책 (Adversarial Remediation)

1. **[보안 보완] 이중 안전망 롤백 아키텍처 (Dual-Safety Rollback):**
   - 레드팀의 지적을 전면 수용하여, 순수 `git reset` 대신 **1차 섀도우 파일 스냅샷 복원 + 2차 Git 인덱스 동기화** 방식을 채택한다.
   - AI가 파일에 손을 대기 직전, 원본 파일을 `.claude4net/transactions/`에 완벽 백업하므로 Git이 초기화되지 않은 폴더에서도 100% 안전하게 `!undo`가 작동한다.
2. **[성능 보완] 2단계 Roslyn 인덱싱 (Tiered Roslyn Indexer):**
   - 1단계: 초고속 `SyntaxTree` 파싱 (파일당 < 2ms)으로 기본 심볼 트리 구축.
   - 2단계: 백그라운드 워커에서 유휴 시 `Compilation`을 생성하여 정밀 타입 바인딩 수행.

---

## 4. 최종 합의 아키텍처 결정서 (Consensus ADR)

- **Status:** **APPROVED (원탁회의 5인 전원 합의)**
- **결정 사항 (Decisions):**
  1. `FileTransactionManager`는 `.claude4net/transactions/{id}`에 파일 레벨 전/후 스냅샷과 메타데이터 JSON을 원자적으로 기록한다.
  2. `RoslynCodeGraphEngine`은 경량 AST 파서와 SQLite 기반 `symbols.db` 캐시를 결합하여 PageRank 알고리즘으로 중심성 랭킹을 매긴다.
  3. `ThinkingStreamSplitter`는 제로 카피 SSE 파이프라인으로 설계되어 TUI Thought Cell과 본문 텍스트를 실시간 분기한다.
  4. `SubagentActorEngine`은 .NET `System.Threading.Channels` 기반 액터 메시징을 채택한다.

---

## 5. 다음 실행 위임 (Handoff to Implementation)
- 기획서(`docs/specs/claude4net_v2_core.spec.md`)의 Section 3에 본 ADR 합의 내용을 공식 반영한다.
