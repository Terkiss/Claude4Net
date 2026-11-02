# SPECIFICATION: Claude4Net Field Manual & Static Web Reader (SPEC-LOCKED)
**Spec ID:** `SPEC-20260905-EBOOK-FIELD-MANUAL-V1`
**Target Module:** `docs/ebook`, `docs/specs`
**Status:** `SPEC-LOCKED`
**Related Research:** `docs/research/ebook_field_manual_intelligence.md`

---

## 1. Problem Definition
현재 Claude4Net v2.5 시스템은 고도의 분산 액터 런타임, 탈집중화 워커 루프, 4중 쿼터 심층 방어, 무중단 ANSI 콘솔 렌더러, 임베디드 API 서버 등 최첨단 엔지니어링 설계를 포함하고 있습니다.
그러나 다음과 같은 문제점이 존재합니다:
1. **지식 파편화 (Knowledge Fragmentation)**: 핵심 아키텍처와 구현 원리가 소스코드 전역(`Claude4Net.Runtime`, `Claude4Net.Cli`, `Claude4Net.Api` 등)에 분산되어 있어, 시스템의 전체 동작 메커니즘을 일목요연하게 파악하기 어렵습니다.
2. **신속한 온보딩 및 야전 가이드 부재**: 장애 상황 발생 시 복구 절차, 429 쿼터 자동 전환 원리, 도구 권한 격리 규칙을 즉시 찾아볼 수 있는 체계적인 현장 기술 교범(Field Manual)이 요구됩니다.
3. **접근성 높은 뷰어 포맷 부재**: 순수 텍스트 파일이나 마크다운만으로는 복잡한 다이어그램, 소스코드 구문 강조, 챕터 간 유기적 탐색을 시각적으로 편리하게 열람하기 어렵습니다.

---

## 2. Research & Global Benchmark
`docs/research/ebook_field_manual_intelligence.md`의 글로벌 벤치마크 결과:
- **Rust Book (`mdBook`)**: 챕터별 독립 마크다운 분할 관리와 단일 통합 렌더링 파이프라인.
- **Google SRE Book**: 이론 설계 ➔ 내부 메커니즘 ➔ 장애 대응 런북의 3단계 서술 체계.
- **Client-Side Self-Contained Web Reader**: 빌드 도구 없이 브라우저에서 직접 구동되는 단일 HTML 뷰어.
- **Citations**:
  - https://rust-lang.github.io/mdBook/
  - https://sre.google/sre-book/table-of-contents/
  - https://mermaid.js.org/
  - https://github.com/markedjs/marked
  - https://prismjs.com/

---

## 3. Architecture & Conference Decisions
5인 가상 전문가 회의(수석 아키텍트, 테르키르도 메이드장, UX 엔지니어, 보안관, QA 리드)를 통해 확정된 결정:
1. **듀얼 포맷 패키징 (Dual-Format Packaging)**:
   - 원천 마크다운 SSOT: `docs/ebook/chapters/ch01_...md` ~ `ch08_...md` 및 단일 통합본 `docs/ebook/Claude4Net_Field_Manual.md`.
   - 자가완결형 인터랙티브 웹 뷰어: `docs/ebook/html/index.html` (오프라인 브라우저 열람 지원, 모던 사이버네틱 다크 테마, 목차 탐색, 다이어그램 실시간 렌더링).
2. **8대 정규 챕터 커리큘럼 편성**:
   - Ch 1: 서문 & In-Process .NET 10 철학 (테르키르도 프로토콜 v5.5)
   - Ch 2: 서브에이전트 액터 런타임 & 탈집중화 워커 루프 (WorkerAgentTask)
   - Ch 3: 랄프 루프 6대 표준 역할과 엄격한 권한 분립 (Write 격리 가드)
   - Ch 4: 공유 컨텍스트 블랙보드 & 반응형 옵저버 허브 (SharedContextBlackboard)
   - Ch 5: 동적 프로바이더 라우팅 & 4중 쿼터 심층 방어 (Mutual Auto-Fallback)
   - Ch 6: Lumen TUI 엔진 — 무중단 비동기 입력과 ANSI 단일 패스 렌더러
   - Ch 7: 임베디드 Kestrel OpenAI 호환 API 서버 (Port 7836)
   - Ch 8: 보안 권한 모드, YOLO 자동 승인 & 야전 트러블슈팅 런북
3. **서술 톤앤매너**:
   - 테르키르도 1급 메이드의 정중하고 명확한 어조.
   - 각 절마다 '🎀 테르키르도의 실전 메이드 팁 (Maid Tactical Callout)'을 수록하여 핵심 설계 의도를 직관적으로 안내.
   - 실제 소스코드 파일 및 메서드 시그니처 100% 매핑.

---

## 4. Boundaries (Scope)
- **In-Scope:**
  - 8개 전체 챕터의 상세 마크다운 원고 작성 (`docs/ebook/chapters/ch01.md` ~ `ch08.md`).
  - 단일 통합 마크다운 전자책 (`docs/ebook/Claude4Net_Field_Manual.md`).
  - 브라우저 배포 가능한 자가완결형 웹 리더 (`docs/ebook/html/index.html` 및 리소스).
  - 아키텍처 다이어그램 및 시퀀스 다이어그램 (Mermaid 형식) 내장.
- **Out-of-Scope:**
  - 외부 상용 DRM 전자책 포맷(EPUB/MOBI) 바이너리 생성.
  - 외부 백엔드 서버를 요구하는 동적 WASM 빌드 (순수 클라이언트 사이드 구동 유지).

---

## 5. Data & Deterministic State Machine

### Deterministic State Machine Table

| From State | Event | Guard | To State | Action |
| :--- | :--- | :--- | :--- | :--- |
| `Uninitialized` | 교본 생성 명령 접수 | 유효한 기획 스펙 락 검증 통과 | `DraftingMarkdown` | 8대 챕터 상세 마크다운 원고 집필 시작 |
| `DraftingMarkdown` | 8대 챕터 원고 완성 | 8개 파일 모두 존재 및 분량 충족 | `AggregatingBook` | 단일 통합본(Claude4Net_Field_Manual.md) 병합 생성 |
| `AggregatingBook` | 단일 통합본 검증 완료 | 총 바이트 수 30,000바이트 이상 | `BuildingWebReader` | 사이버네틱 HTML 인터랙티브 리더 번들 구축 |
| `BuildingWebReader` | 웹 리더 파일 생성 완료 | index.html 구동 무결성 확인 | `Completed` | 최종 산출물 주인님 결재 보고 |

---

## 6. Machine-Verifiable Acceptance Criteria

### AC-1: 8대 챕터 마크다운 원고의 완전성
- Given Claude4Net v2.5의 아키텍처와 소스코드 구현물이 존재하는 상태에서
- When `docs/ebook/chapters/` 디렉터리에 `ch01.md`부터 `ch08.md`까지 8개 챕터를 작성할 때
- Then 각 파일은 시스템의 핵심 클래스(`WorkerAgentTask`, `SubagentActorEngine`, `SubagentRolePresets`, `SharedContextBlackboard`, `SubagentTool`, `ConsoleInputManager`, `LumenTerminalRenderer`, `Claude4NetApiServer`)를 실전 코드로 인용하고 해설해야 한다.

### AC-2: 단일 통합본 및 단락 무결성
- Given 8대 챕터 원고가 작성된 상태에서
- When 이를 종합 목차와 함께 `docs/ebook/Claude4Net_Field_Manual.md`로 통합할 때
- Then 단일 파일 크기는 30,000바이트 이상이어야 하며, 모든 챕터 링크와 Mermaid 다이어그램이 올바르게 포함되어야 한다.

### AC-3: 자가완결형 웹 뷰어 배포 무결성
- Given 통합 마크다운 전자책 콘텐츠가 준비된 상태에서
- When `docs/ebook/html/index.html`을 열람할 때
- Then 외부 빌드 도구 없이 브라우저에서 사이드바 목차, 다크 테마 스타일, 코드 하이라이팅, 마크다운 아티클이 즉시 렌더링되어야 한다.

---

## 7. Execution Cards

### Card 1: 8대 챕터 상세 마크다운 집필 (AC-1)
- 대상 파일: `docs/ebook/chapters/ch01_intro.md` ~ `docs/ebook/chapters/ch08_troubleshooting.md`
- 상세 구현: 테르키르도 메이드 해설 톤앤매너, 소스코드 라인 인용, Mermaid 다이어그램 작성.

### Card 2: 단일 통합 전자책 마스터 파일 빌드 (AC-2)
- 대상 파일: `docs/ebook/Claude4Net_Field_Manual.md`
- 상세 구현: 전체 서문, 상세 목차, 8개 챕터 연속 결합본, 색인 및 용어집.

### Card 3: 자가완결형 사이버네틱 웹 리더 개발 (AC-3)
- 대상 파일: `docs/ebook/html/index.html`
- 상세 구현: 반응형 다크 테마 UI, 챕터 선택기, Marked.js 파서, 인쇄 및 PDF 저장 CSS 최적화.
