# RESEARCH & INTELLIGENCE: Claude4Net Field Manual & Static Web Reader Architecture
**Research ID:** `RES-20260905-EBOOK-FIELD-MANUAL`
**Topic:** Claude4Net v2.5 실전 엔지니어링 교범(Field Manual) 및 자가완결형 웹 뷰어 배포 규격
**Status:** `COMPLETED`

---

## 1. Research Objectives
1. **정통 엔지니어링 교범(Field Manual) 구조 분석**: Google SRE Book, Rust Book(mdBook), Kubernetes The Hard Way 등 글로벌 최고 수준의 기술 서적 체계 분석.
2. **자가완결형(Zero-Dependency) 웹 뷰어 아키텍처**: Node.js/npm 빌드 도구 설치 없이 브라우저에서 즉시 열람 및 인쇄/PDF 저장이 가능한 모던 사이버네틱 다크 테마 웹 북 규격 도출.
3. **Claude4Net v2.5 핵심 소스코드 매핑**: 실제 클래스, 메서드, 상태 머신, 시퀀스 다이어그램을 포괄하는 8대 핵심 챕터 커리큘럼 설계.

---

## 2. Global Benchmark & Best Practices

### 2.1 Technical Book Architecture
- **Google SRE Book & Rust Book (`mdBook`)**:
  - 서론 ➔ 핵심 철학 ➔ 아키텍처 원리 ➔ 컴포넌트 심층 분석 ➔ 실전 운영 및 장애 대응(Troubleshooting) 순의 5계층 전개.
  - 단순 튜토리얼이 아닌 '시스템의 내부 메커니즘과 불변 제약'을 명확히 제시.
- **Stripe / GitHub Documentation Style**:
  - 본문과 소스코드의 1:1 대조.
  - 상태 전이 다이어그램 및 시퀀스 흐름도를 통한 인지 부하 최소화.
- **Citations**:
  - https://rust-lang.github.io/mdBook/
  - https://sre.google/sre-book/table-of-contents/
  - https://docs.github.com/en
  - https://mermaid.js.org/
  - https://github.com/markedjs/marked
  - https://prismjs.com/

### 2.2 Zero-Dependency Client-Side Web Reader
- 외부 인터넷 연결 없이 로컬 파일 시스템(`file:///`)에서도 동작 가능한 단일 HTML/CSS/JS 번들링 기법.
- 좌측 챕터 내비게이션 바(Sidebar), 본문 아티클 뷰어(Main Article Pane), 우측 페이지 내 소제목 목차(On-this-page TOC), 다크 모드 사이버네틱 스타일링 적용.
- Marked.js (마크다운 파서), Prism.js (C# 문법 하이라이팅), Mermaid.js (실시간 아키텍처 다이어그램 렌더링)의 무결점 통합.

---

## 3. Structural Curriculum Blueprint (8 Chapters)

```
[Claude4Net v2.5 실전 엔지니어링 교범 — Master's Field Manual]
├── Chapter 1: 테르키르도 프로토콜 v5.5 & In-Process .NET 10 철학
├── Chapter 2: 서브에이전트 액터 런타임 & 탈집중화 워커 루프
├── Chapter 3: 랄프 루프 6대 표준 역할과 엄격한 권한 분립 (Write 격리)
├── Chapter 4: 공유 컨텍스트 블랙보드 & 반응형 옵저버 허브
├── Chapter 5: 동적 프로바이더 라우팅 & 4중 쿼터 심층 방어 (Mutual Fallback)
├── Chapter 6: Lumen TUI 엔진 — 무중단 비동기 입력과 ANSI 단일 패스 렌더링
├── Chapter 7: 임베디드 Kestrel OpenAI 호환 API 서버 (Port 7836)
└── Chapter 8: 보안 권한 모드, YOLO 자동 승인 & 야전 트러블슈팅 런북
```

---

## 4. Key Architectural Insights for Field Manual Reader
1. **마크다운 SSOT 원칙**: 본문 챕터는 마크다운(`docs/ebook/chapters/ch01_...md` ~ `ch08_...md`)으로 저장되어 버전 관리되며, `index.html`은 단일 인터랙티브 웹 리더로 즉시 렌더링.
2. **독립 배포성**: `docs/ebook/` 디렉터리 전체를 압축하여 전달하거나 정적 호스팅(GitHub Pages 등)에 배포하면 브라우저만으로 완벽 열람 가능.
3. **테르키르도 페르소나 주석**: 교범 각 섹션마다 테르키르도의 **'메이드장의 실전 핵심 조언 (Maid's Tactical Tip)'** 콜아웃을 배치하여 실전성과 몰입감 극대화.
