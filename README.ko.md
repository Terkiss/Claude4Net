# ⚡ Claude4Net

<p align="center">
  <img src="docs/pic/banner.png" alt="Claude4Net Hero Banner" width="100%"/>
</p>

<p align="center">
  <strong>차세대 .NET 10 고성능 자율 AI 에이전트 런타임 & 멀티 브레인 오케스트레이션 플랫폼</strong><br>
  <em>결정론적 도구 실행 • 제로-데이터 유출 가드레일 • 범용 OpenAI API 브릿지 • 실시간 Blazor 관측 제어 패널 • 동적 Roslyn 스킬 포지</em>
</p>

<p align="center">
  <a href="https://dotnet.microsoft.com/download"><img src="https://img.shields.io/badge/.NET-10.0-512BD4?style=for-the-badge&logo=dotnet&logoColor=white" alt=".NET 10"></a>
  <a href="https://learn.microsoft.com/en-us/dotnet/csharp/"><img src="https://img.shields.io/badge/C%23-13.0-239120?style=for-the-badge&logo=csharp&logoColor=white" alt="C# 13"></a>
  <a href="LICENSE"><img src="https://img.shields.io/badge/License-MIT-blue.svg?style=for-the-badge" alt="License: MIT"></a>
  <a href="https://github.com/Terkiss/Claude4Net/actions"><img src="https://img.shields.io/badge/Tests-1268%2B%20Passed%20(100%25)-brightgreen?style=for-the-badge&logo=githubactions&logoColor=white" alt="Tests"></a>
  <a href="https://modelcontextprotocol.io/"><img src="https://img.shields.io/badge/MCP-Native%20Stdio-orange?style=for-the-badge" alt="MCP Ready"></a>
  <a href="https://openai.com/"><img src="https://img.shields.io/badge/OpenAI%20API-Compatible%20Hub-412991?style=for-the-badge&logo=openai&logoColor=white" alt="OpenAI API Compatible"></a>
  <a href="https://alibabacloud.com/"><img src="https://img.shields.io/badge/Alibaba%20Coding%20Plan-Ready-FF6A00?style=for-the-badge&logo=alibabacloud&logoColor=white" alt="Alibaba Ready"></a>
</p>

<p align="center">
  <a href="README.md">🇺🇸 <strong>English</strong></a> •
  <a href="README.ko.md">🇰🇷 <strong>한국어</strong></a> •
  <a href="README.ja.md">🇯🇵 <strong>日本語</strong></a>
</p>

---

## 🌟 왜 Claude4Net을 반드시 사용해야 하는가? (Why Claude4Net?)

수많은 AI 도구와 에이전트 프레임워크가 쏟아지는 현재, **Claude4Net**은 단순한 또 하나의 LLM 래퍼가 아닌 **압도적인 성능, 무결점 보안, 동적 도구 합성, 범용 호환성**을 갖춘 차세대 엔지니어링 플랫폼입니다.

```mermaid
mindmap
  root((⚡ Claude4Net))
    🚀 초고속 .NET 10 Native
      Zero Python Overhead
      SIMD 벡터화 & 무락 동시성
      단일 경량 바이너리 배포
    🌐 범용 OpenAI API Hub
      Cursor / OpenCode / Hermes 즉시 연동
      포트 7836 인프로세스 브릿지
      무설치 프록시
    🧠 멀티 브레인 통합
      알리바바 코딩 플랜 완벽 지원
      Gemini 4 Carbon / Claude 5.5 / GLM-5.2
      100% 오프라인 Ollama
    🛠️ 동적 스킬 포지 & Roslyn 합성기
      메모리 내 C# Roslyn 실시간 컴파일
      엄격한 5계층 경로 트래버설 방어
      자기진화 및 궤적 마이닝
    🖥️ 듀얼 인터페이스 혁신
      Lumen 프레임버퍼 TUI
      사이버네틱 웹 대시보드 :5000
      90일 잔디 & 분산 추적
    👑 테르키르도 프로토콜 v6.0 & 다자간 회의
      위험도별 Tier 0~3 라우팅
      구조화된 5단계 원탁회의 스킬
      Ralph Multi-Agent 협업 루프
      9역할 액터 엔진 & TacticalRadio 무전망
    🛡️ 엔터프라이즈 보안 & 무결성
      SourceGuard 민감정보 마스킹
      하네스 vs 런타임 도메인 완전 격리
      1,268+ 자동화 테스트 통과
```

### 1. 🚀 파이썬 오버헤드가 전혀 없는 극강의 .NET 10 네이티브 성능
* **Zero Python Dependency**: 파이썬 기반 프레임워크(LangChain, CrewAI, AutoGen 등)의 고질적인 GIL 병목, 수백 MB 메모리 누수, 복잡한 가상환경 종속성을 완전히 제거했습니다.
* **초저지연(Ultra-Low Latency)**: C# 13의 SIMD 벡터화 연산과 락-프리(Lock-Free) 비동기 파이프라인으로 수십 밀리초(ms) 단위의 신속한 응답을 보장합니다.
* **단일 바이너리(Self-Contained Executable)**: 복잡한 설치 없이 단 하나의 파일(`Claude4Net.Cli.exe`)만으로 즉시 구동됩니다.

### 2. 🌐 인프로세스 OpenAI 호환 API 게이트웨이 (`:7836`)
* **모든 IDE 및 AI 도구 즉시 연동**: Cursor, OpenCode, Hermes, VS Code, Roo Code, Aider 등 **기존의 모든 OpenAI SDK 기반 도구**에서 Claude4Net의 강력한 추론 모델을 로컬 주소(`http://127.0.0.1:7836/v1`) 하나로 즉시 활용할 수 있습니다.
* **무설치 경량 브릿지**: 별도의 프록시 서버나 복잡한 포워더 없이 CLI 내부에서 인프로세스로 안전하게 실행됩니다.
* **요청별 무상태 추론 강도 격리 (`reasoning_effort`)**: `/v1/chat/completions`에서 OpenAI 표준 `reasoning_effort`(`low | medium | high | xhigh | max`)를 스레드 안전 `AsyncLocal` `EffortScope`로 격리 처리하여, 전역 CLI 상태를 변경하지 않고 모든 `:7836` HTTP 요청을 엄격한 무상태(Stateless)로 유지합니다.

### 3. 🧠 알리바바 코딩 플랜(Alibaba Coding Plan) & 글로벌 6대 LLM 완벽 지원
* **2026 최신 Alibaba Coding Plan 공식 지원**: `qwen3.8-max`, `qwen3.7-plus`, `qwen3.6-flash`, `wan2.7-image`, `happyhorse-1.1`, `deepseek-v4-pro`, `glm-5.2` 등 알리바바 토큰 플랜 모델을 기본 탑재했습니다.
* **벤더 락인 제로(No Vendor Lock-In)**: Google Gemini 4 Carbon / Neon / Hydrogen, Anthropic Claude Opus/Sonnet 5.5, Zhipu GLM-5.2, 로컬 Ollama(Qwen 2.5 Coder, Llama 3.3)까지 단 한 번의 명령(`/provider`, `/model`)으로 자유롭게 핫스왑할 수 있습니다.
* **풀스택 추론 강도 제어 (`--effort` / `/effort`) & Extended Thinking**: 스레드 안전 `EffortScope`(`low | medium | high | xhigh | max`)가 네이티브 `agy --effort`, Gemini `thinkingLevel` 및 동적 확장 `maxOutputTokens`(최대 `65,536`), Anthropic Extended Thinking(`budget_tokens` 및 `tool_use` 턴 간 `thinking_delta`·`signature_delta` 무손실 보존)을 일관되게 제어합니다.
* **하이브리드 Antigravity `--conversation <id>` 델타 세션**: 상태 유지형 CLI 및 서브에이전트 턴은 `conversation_id`를 자동 포착하여 `agy --conversation <id>` 경량 델타 프롬프트로 재개(실패 시 콜드 부트스트랩 자동 폴백)하며, `:7836` HTTP 요청은 엄격한 무상태 모드를 유지합니다.

### 4. 🛠️ 동적 Roslyn 스킬 포지 & 자기진화 (`/skills`)
* **메모리 내 C# Roslyn 실시간 컴파일**: 서버 재시작 없이 C# 도구 코드와 마크다운 에이전트 스킬을 런타임에서 즉시 합성, 컴파일, 핫리로딩합니다.
* **5계층 심층 경로 트래버설 방어**: 화이트리스트 정규식 `^[a-zA-Z0-9_-]+$`, OS 독립적 Tilde(`~`)의 `UserProfile` 명시적 확장, `Path.GetFullPath` 정규화, 베이스 경로 이탈 검증(`StartsWith`), 위험 확장자 차단(`.exe`, `.dll`, `.bat`, `.cmd`, `.sh`).
* **하네스 vs 런타임 도메인 격리**: 개발자 메타 하네스(`.agents/`)와 애플리케이션 런타임(`.claude4net/skills/`)을 엄격히 분리하여 안전한 격리 환경 제공.

### 5. 🖥️ 듀얼 인터페이스: Lumen TUI + 사이버네틱 웹 관제 대시보드 (`:5000`)
* **Lumen Interactive TUI (기본 모드)**: 대화 영역과 프롬프트 입력기가 분리된 프레임버퍼 기반 상/하단 분할 뷰, 실시간 AI 사고(Thought) 셀, 인라인 보안 결재 팝업을 제공합니다.
* **TeruTeruPandas 실시간 대시보드**: 90일 GitHub 스타일 활동 히트맵 잔디, 00~23시 시간대별 토큰 소모 분석, 분산 추적(Distributed Tracing) 워터폴 차트, 웹 실시간 2방향 보안 결재 큐를 제공합니다.

### 6. 👑 테르키르도 프로토콜 v6.0 & 다자간 회의 스킬 (`multi-agent-conference`)
* **다자간 에이전트 원탁회의 스킬**: 복수 모델(Claude Opus 5.5 거시 설계 ➔ Claude Sonnet 5.5 정밀 구현 ➔ Gemini 4 Carbon / Hydrogen XHigh 적대적 레드팀 감사 ➔ Gemini 4 Hydrogen 최종 관제) 간 5단계 토론을 통해 결함 없는 합의안(ADR)을 도출합니다.
* **9역할 멀티턴 액터 엔진 & `TacticalRadio` (`/agent-legion`)**: 인프로세스 9역할 Zero-Tax 서브에이전트 엔진(`Legion-Commander`는 `/agent-legion`·`/legion` 슬래시 잠금, 쓰기 도구는 `AGY-Worker`·`Legion-Worker`로만 엄격 제한), 액터별 독립 `ILLMProvider` 인스턴스(`model="inherit"`), `MaxTurns` 멀티턴 도구 루프, Rework 핸들 재사용(`SessionProvider`), `SharedContextBlackboard` 기반 무락 `#seq` `TacticalRadio` 무전망을 제공합니다.
* **바이너리 내장 프로토콜 v6.0 매니페스트 (`<EmbeddedResource>`)**: 1,912줄 분량의 `Terukirdo_Protocol_v6.0.md` 전문을 `Claude4Net.SDK.dll` 내부에 직접 컴파일(`AppContext.BaseDirectory` 오버라이드 탐색 지원)하여 외부 `.md` 파일 없는 단독·단일 파일 배포를 보장합니다.
* **Adaptive Risk Tiers (Tier 0~3)**: 작업 위험도에 따라 Companion(Tier 0)부터 First Reviewer, Tech Expert, Final Controller(Tier 2~3)까지 검증 단계를 지능적으로 동적 조율합니다.
* **Default-Fail 자동 검증 게이트 (`!verify`)**: 코드 수정 후 `dotnet build`와 `dotnet test`를 읽기 전용 샌드박스에서 자동 실행하여 결함이 있는 코드는 절대 통과시키지 않습니다.

### 7. 🛡️ 철통 보안 가드레일 & 1,268+ 테스트 무결점 통과
* **SourceGuard & 샌드박스**: API 키 및 비밀번호 자동 마스킹, 워크스페이스 외부 경로 탈출(Path Traversal) 원천 차단.
* **사전 시뮬레이션 모드 (`/plan`)**: 실제 파일 쓰기 전에 에이전트의 작업 계획을 안전하게 드라이 런으로 사전 검증.
* **엔터프라이즈 신뢰성**: **1,268개 이상의 단위 및 통합 테스트 슈트 통과** (`1,268`개 자동화 테스트 검증 완료, C# 및 Node 테스트 실패 `0`건, 컴파일 경고 `0`건).

---

## 📖 개요 (Overview)

**Claude4Net**은 **.NET 10**과 **C# 13**의 고성능 플랫폼 위에서 작동하는 엔터프라이즈급 오픈소스 AI 에이전트 런타임이자 **범용 멀티 LLM 오케스트레이터**입니다.

이벤트 소싱(Event-Sourcing) CQRS 아키텍처, 엄격한 샌드박스 보안 가드레일, 네이티브 Stdio MCP(Model Context Protocol), TeruTeruPandas 실시간 텔레메트리 대시보드, 그리고 **OpenCode / Hermes / Cursor / Roo Code**를 위한 내장 **OpenAI-Compatible API 서버**를 일체형으로 제공합니다.

> [!TIP]
> **100% 오프라인 & 완전 프라이버시 보장**: Claude4Net은 로컬 **Ollama** 모델과 즉시 연동되어 외부 네트워크 연결이 없는 폐쇄망 환경에서도 완벽한 자율 코딩 페어 프로그래밍을 지원합니다.

---

## ✨ 핵심 기능 (Key Highlights)

| 기능 | 설명 | 핵심 가치 |
| :--- | :--- | :--- |
| 🌐 **범용 OpenAI API 브릿지** | 무상태 요청별 `reasoning_effort`(`low..max`) 격리를 지원하는 표준 REST 엔드포인트 (`:7836`) | OpenCode, Hermes, Cursor, Roo Code에서 심층 추론 모델 즉시 활용 |
| 🧠 **알리바바 & 멀티 프로바이더** | 알리바바 코딩 플랜(Qwen 3.8/Wan/HappyHorse), Claude, Gemini, GLM, Ollama | `/model`, `/effort`, `/login`을 통한 1초 핫스왑 |
| ⚡ **풀스택 추론 강도 & 델타 세션** | `EffortScope`(`low..max`), Gemini `thinkingLevel`(`65,536` 토큰), Claude Extended Thinking 및 `agy --conversation <id>` 델타 재개 | 서명 손실 없는 심층 추론 제어 및 저토큰 세션 연속성 |
| 🎭 **9역할 액터 엔진 & TacticalRadio** | 테르키르도 v6.0 9역할 서브에이전트(`/agent-legion` 슬래시 잠금), 독립 `model="inherit"` 프로바이더, `SessionProvider` 재사용 & `#seq` 무전망 | 엄격한 쓰기 권한 격리 기반 Zero-Tax 병렬 멀티턴 조율 |
| 🛠️ **동적 스킬 포지 & Roslyn** | 메모리 내 C# 도구 합성, 5계층 경로 보안, 웹 관리 (`:5000/skills`) | 서버 재시작 없는 무한 동적 확장성 |
| 🏛️ **다자간 에이전트 원탁회의** | 5단계 다자간 토론 프로토콜 (Claude 5.5, Gemini 4 Carbon, Hydrogen) | 결함 제로의 아키텍처 합의 및 ADR 자동 생성 |
| 🎯 **자율 목표 달성 루프** | 적응형 자가 복구 엔진을 갖춘 목표 주도형 자율 개발 루프 (`!goal`, `!coordinate`) | 무인 다단계 소프트웨어 개발 및 자동 검증 |
| 🛡️ **철통 보안 가드레일** | 엄격한 경로 감금, 파괴적 명령어 사전 차단, SourceGuard 마스킹 | 무결점 엔터프라이즈 데이터 보호 |
| 🔌 **네이티브 프로토콜 지원** | Stdio MCP (Model Context Protocol) 및 LSP (Language Server Protocol) 지원 | 표준화된 도구 생태계 및 코드 인텔리전스 |
| 📊 **실시간 Blazor 관제 패널** | SignalR 스트리밍 기반의 ASP.NET Core & Blazor WebAssembly 대시보드 | 90일 잔디, 실시간 토큰 지표, 분산 추적 |
| 🩺 **자가 치유 루프 (Self-Healing)** | 에러 자동 분류기, 의미론적 반성 캡처, 테스트 주도 자동 패치 | 자율 진단 및 TDD 기반 자동 결함 복구 |
| 💾 **이벤트 소싱 영속성** | 전체 실행 궤적 보존, 스냅샷 롤백 및 재생 기능 | 100% 결정론적 재현성 및 감사 추적 |

---

## 🏛️ 시스템 아키텍처

<p align="center">
  <img src="docs/pic/api_hub.png" alt="Claude4Net AI Architecture & Hub" width="100%"/>
</p>

```mermaid
flowchart TB
    subgraph Client_Layer ["🌐 클라이언트 & 개발자 인터페이스"]
        CLI_TUI["💻 Lumen 대화형 터미널 (Frame-Buffer TUI)"]
        BLAZOR_DASH["📊 Blazor WebAssembly 관제 대시보드 (:5000)"]
        OPENCODE["⚡ OpenCode CLI / IDE"]
        HERMES["🤖 Hermes AI Agent"]
        CURSOR["📝 Cursor / VS Code / Roo Code"]
    end

    subgraph Server_Layer ["🚀 Claude4Net API 브릿지 & 런타임 코어 (:7836)"]
        API_ROUTER["🔀 Minimal API 라우트 디스패처 (/v1/*)"]
        AUTH_GATE["🔐 Bearer & API Key 보안 게이트웨이"]
        STREAM_ENG["⚡ Chunked SSE & Stdin 스트림 파이프라인"]
        AGENT_LOOP["🔄 AgentLoop (자율 실행 엔진)"]
        ACTOR_ENG["🎭 9역할 SubagentActorEngine & 전술 무전망 (TacticalRadio)"]
        SKILL_FORGE["🛠️ SkillForgeEngine & Roslyn 컴파일러"]
        APPROVAL["🛡️ 샌드박스 경로 감금 & 결재 가드레일"]
        EVENT_STORE["💾 CQRS EventStore & 실시간 텔레메트리"]
    end

    subgraph Provider_Layer ["🧠 멀티 브레인 프로바이더 허브 (LLM Providers)"]
        PROV_REG["ProviderRegistry & Factory"]
        ALIBABA_PLAN["Alibaba Coding Plan (Qwen 3.8 Max / Wan 2.7 / HappyHorse / DeepSeek-V4)"]
        AGY_THINK["Google Antigravity Thinking Engine (Gemini 4 Carbon / Neon / Hydrogen / Claude 5.5)"]
        GEMINI_NATIVE["Google Gemini Official API (Gemini 4 Carbon / Neon / Hydrogen)"]
        ANTHROPIC_NATIVE["Anthropic Official API (Claude Opus 5.5 / Sonnet 5.5)"]
        GLM_NATIVE["Zhipu GLM-5.2 / GLM-4 Official API"]
        OLLAMA_LOCAL["Local Ollama Engine (Qwen2.5-Coder / Llama 3.3 / DeepSeek-R1)"]
    end

    subgraph Tool_Layer ["🛠️ 도구 오케스트레이션 & 프로토콜 계층"]
        TOOL_ORCH["⚙️ ToolOrchestrator"]
        FILES["📁 안전한 파일 I/O (Read / Write / Edit)"]
        SHELL["⚡ 셸 명령 실행 (Bash / PowerShell)"]
        MCP_STDIO["🔌 Stdio MCP 클라이언트"]
        LSP_CLIENT["🔎 Language Server LSP 클라이언트"]
        SKILL_STORAGE["📂 .claude4net/skills/ (로컬 및 글로벌 저장소)"]
    end

    Client_Layer --> API_ROUTER
    Client_Layer --> CLI_TUI
    API_ROUTER --> AUTH_GATE
    AUTH_GATE --> STREAM_ENG
    STREAM_ENG --> PROV_REG
    CLI_TUI --> AGENT_LOOP
    BLAZOR_DASH --> SKILL_FORGE
    AGENT_LOOP --> APPROVAL
    AGENT_LOOP --> ACTOR_ENG
    ACTOR_ENG --> PROV_REG
    AGENT_LOOP --> PROV_REG
    AGENT_LOOP --> TOOL_ORCH
    AGENT_LOOP --> SKILL_FORGE
    AGENT_LOOP --> EVENT_STORE

    PROV_REG --> ALIBABA_PLAN
    PROV_REG --> AGY_THINK
    PROV_REG --> GEMINI_NATIVE
    PROV_REG --> ANTHROPIC_NATIVE
    PROV_REG --> GLM_NATIVE
    PROV_REG --> OLLAMA_LOCAL

    TOOL_ORCH --> FILES
    TOOL_ORCH --> SHELL
    TOOL_ORCH --> MCP_STDIO
    TOOL_ORCH --> LSP_CLIENT
    SKILL_FORGE --> SKILL_STORAGE
```

---

## 🛠️ 동적 Roslyn 스킬 포지 & 도메인 격리 아키텍처

Claude4Net은 개발자 메타 하네스와 프로그램 실행 런타임 간의 **엄격한 도메인 경계 분리**를 보장합니다.

```text
├── [개발자 메타 하네스] (Antigravity CLI / Terukirdo 전용)
│   ├── .agents/skills/              <-- 오케스트레이터 메타 스킬
│   └── .agents/rules/               <-- 안전 및 프로토콜 규격
│
└── [Claude4Net 실행 런타임] (Application 런타임 전용)
    ├── <Workspace>/.claude4net/skills/   <-- 로컬 프로젝트 동적 스킬
    ├── ~/.claude4net/skills/             <-- 사용자 전역 동적 스킬
    └── <Workspace>/.claude4net/state/    <-- 세션 데이터베이스 & 텔레메트리
```

### 5계층 심층 경로 트래버설 방어 (`Claude4NetPathValidator`)
1. **식별자 정규식 화이트리스트**: `^[a-zA-Z0-9_-]+$` (공백, 특수문자, `../` 유입 원천 차단).
2. **OS 독립적 Tilde 확장**: `~`를 `Environment.SpecialFolder.UserProfile`로 명시적 변환.
3. **경로 표준 정규화**: `Path.GetFullPath` 및 링크 타깃 확인.
4. **베이스 경로 포함 일치 검증**: `combinedPath.StartsWith(basePathWithSeparator)`.
5. **실행 파일 확장자 차단**: `.exe`, `.dll`, `.bat`, `.cmd`, `.sh` 금지.

---

## 🏛️ 다자간 에이전트 원탁회의 프로토콜 (`multi-agent-conference`)

복잡한 시스템 트레이드오프 발생 시, Claude4Net은 전문 모델 간의 5단계 원탁회의를 가동합니다.

```text
[Stage 1: 안건 및 제약조건 프레이밍]
       │
       ▼
[Stage 2: 도메인별 독립 제안 발제 (Round 1)]
       │ (Claude Opus 5.5 수석 아키텍트 + Claude Sonnet 5.5 정밀 구현관)
       ▼
[Stage 3: 적대적 교차 비판 및 결함 공격 (Round 2)]
       │ (Gemini 4 Carbon / Hydrogen XHigh 적대적 레드팀 침투 감사)
       ▼
[Stage 4: 갈등 중재 및 통합 합의안(ADR) 도출 (Round 3)]
       │ (테르키르도 주재관이 통합 아키텍처 결정서 작성)
       ▼
[Stage 5: 주인님 결재 상정 및 실행 위임]
       │ (Gemini 4 Hydrogen 최종 검증 게이트 심사 -> 주인님 승인)
       ▼
[implement-feature로 즉시 구현 착수]
```

---

## 🖥️ UI & 대시보드 관측성

<p align="center">
  <img src="docs/pic/dashboard_tui.png" alt="Claude4Net Split-View TUI & Dashboard" width="100%"/>
</p>

* **Lumen Interactive TUI (기본 모드)**: 대화 영역과 프롬프트 입력기가 분리된 상/하단 분할 뷰, 실시간 AI 사고(Thought) 셀, 키보드 네비게이션 (`ESC`, `Ctrl+L`, `Ctrl+C`, `PgUp/PgDn`).
* **Blazor Web Dashboard (`:5000`)**: 동적 스킬 포지(`/skills`), 90일 활동 잔디 히트맵, 24시간 시간대별 토큰 소모 분석, 분산 추적(Distributed Tracing) 워터폴, 양방향 실시간 보안 결재 큐(`/approvals`).

---

## 🤖 지원하는 LLM 모델 라인업

| 프로바이더 접두사 | 지원 모델 (2026 최신) | 프로토콜 / 전송 방식 | 핵심 특징 |
| :--- | :--- | :--- | :--- |
| **`qwen/*`**, **`alibaba/*`** | `qwen3.8-max`, `qwen3.7-plus`, `qwen3.6-flash`, `deepseek-v4-pro`, `glm-5.2` | Alibaba Coding Plan API (SSE) | 알리바바 클라우드 공식 코딩 플랜, 멀티모달 & 심층 추론 |
| **`antigravity/*`** | `gemini-4-carbon-high`, `gemini-4-neon-high`, `gemini-4-hydrogen-high`, `gemini-pro-orchestrator`, `claude-opus-5-5-high`, `claude-sonnet-5-5-high` | 서브프로세스 Stdin IPC 스트림 | Antigravity CLI v1.5.23 공식 20슬러그, `--effort` 및 `--conversation <id>` 델타 세션 |
| **`google/*`** | `gemini-4-carbon-high`, `gemini-4-neon-high`, `gemini-4-hydrogen-high`, `gemini-3.5-flash-lite`, `gemini-2.5-pro` | Google 공식 REST API (SSE) | 2M Carbon 컨텍스트, `thinkingLevel` + 확장 `maxOutputTokens`(`65,536`), 초고속 멀티모달 추론 |
| **`anthropic/*`** | `claude-opus-5-5-high`, `claude-sonnet-5-5-high`, `claude-3-5-sonnet-20241022`, `claude-3-5-haiku-20241022` | Anthropic 공식 REST API | Claude 5.5 Extended Thinking(`budget_tokens` + `signature_delta` 보존) 및 도구 호출 |
| **`glm/*`** | `glm-5.2`, `glm-4-plus`, `glm-4-flash`, `glm-4-air` | Zhipu Open REST API | 고동시성, 다단계 에이전트 추론, 강력한 도구 실행 |
| **`ollama/*`** | `qwen2.5-coder`, `llama3.3`, `deepseek-r1` | Local Ollama REST API | 100% 오프라인, 로컬 GPU 가속, 제로 데이터 유출 |
| **`openai/*`** | 모든 호환 엔드포인트 (DeepSeek, Groq, vLLM, LocalAI) | OpenAI Chat Completions REST | 범용 호환성, 사용자 지정 Base URL 지원 |

---

## 🚀 빠른 시작 가이드 (Quick Start)

### 1. 사전 요구사항
* [.NET 10 SDK](https://dotnet.microsoft.com/download) (10.0 이상)
* (선택 사항) 오프라인 로컬 실행을 위한 [Ollama](https://ollama.ai/)

### 2. 빌드 및 테스트
```bash
# 1. 저장소 클론
git clone https://github.com/Terkiss/Claude4Net.git
cd Claude4Net

# 2. 솔루션 Release 빌드
dotnet build Claude4Net.slnx -c Release

# 3. 전체 테스트 슈트 실행 (1,268+ 테스트 통과)
dotnet test
```

---

## 💻 실행 모드

### 모드 A: Lumen 대화형 TUI 모드 (기본)
```bash
dotnet run --project Claude4Net.Cli

# 선택 사항: 명시적 추론 강도 티어 지정 실행 (low|medium|high|xhigh|max)
dotnet run --project Claude4Net.Cli -- --effort xhigh
```

### 모드 B: 웹 관제 대시보드 실행
```bash
dotnet run --project Claude4Net.Dashboard
```
> 브라우저에서 [http://localhost:5000](http://localhost:5000) 접속

### 모드 C: OpenAI 호환 API 서버 실행
```bash
dotnet run --project Claude4Net.Cli -- --api on --api-port 7836 --api-key-env OPENAI_API_KEY
```
> 또는 대화형 터미널 내에서: `/api on 7836`

---

## 🔌 외부 도구 연동 가이드 (OpenCode & Hermes)

Claude4Net은 표준 OpenAI REST API 엔드포인트(`http://127.0.0.1:7836/v1`)를 제공합니다.

### 1. OpenCode (`opencode.json`) 설정
```json
{
  "$schema": "https://opencode.ai/config.json",
  "provider": {
    "claude4net": {
      "npm": "@ai-sdk/openai-compatible",
      "name": "Claude4Net AI Hub",
      "options": {
        "baseURL": "http://127.0.0.1:7836/v1",
        "apiKey": "c4n-sk-mykey"
      },
      "models": {
        "qwen/qwen3.8-max": {
          "name": "Alibaba Qwen 3.8 Max (Coding Plan)"
        },
        "antigravity/gemini-4-carbon-high": {
          "name": "Gemini 4 Carbon (High)"
        },
        "antigravity/gemini-4-neon-high": {
          "name": "Gemini 4 Neon (High)"
        },
        "antigravity/claude-sonnet-5-5-high": {
          "name": "Claude Sonnet 5.5 (High)"
        }
      }
    }
  }
}
```

### 2. Hermes & Cursor / Roo Code 설정
* **API Base URL**: `http://127.0.0.1:7836/v1`
* **API Key**: 아무 문자열이나 지정된 환경변수
* **Model ID**: `antigravity/gemini-4-carbon-high`, `antigravity/claude-sonnet-5-5-high` 또는 `qwen/qwen3.8-max`
* **Reasoning Effort (`reasoning_effort`)**: `/v1/chat/completions` 요청 시 `"reasoning_effort": "xhigh"` (`low | medium | high | xhigh | max`) 지정 지원 (요청별 무상태 `EffortScope` 격리)

### 3. OpenAI 표준 이미지 생성 및 편집 API (`/v1/images/*`)
* **이미지 생성 (Text-to-Image / Img2Img)**: `POST http://127.0.0.1:7836/v1/images/generations`
  * JSON 본문: `{"prompt": "...", "model": "antigravity/generate_image", "response_format": "url", "image": "data:image/png;base64,..."}`
* **이미지 편집 및 참조 합성 (Multipart Reference Upload)**: `POST http://127.0.0.1:7836/v1/images/edits`
  * 첨부 이미지(최대 3장)를 Antigravity CLI의 네이티브 `generate_image(ImagePaths)` 도구로 연동하여 참조 생성/편집.
* **로컬 정적 이미지 서빙**: `GET http://127.0.0.1:7836/v1/files/images/{id}.png` (5계층 경로 감금 검증 완료)

---

## ⌨️ 명령어 일람표 (Command Cheat Sheet)

| 명령어 | 설명 | 예시 |
| :--- | :--- | :--- |
| `/help` | 명령어 사용법 및 도움말 표시 | `/help` |
| `/login` | 프로바이더 API 키 등록 및 저장 (`qwen`, `alibaba`, `gemini`, `claude`, `glm`, `ollama`) | `/login qwen sk-...` |
| `/model` | 활성 LLM 모델 탐색 및 변경 | `/model qwen3.8-max` |
| `/effort` | 활성 추론 강도 티어 설정 및 조회 (`low\|medium\|high\|xhigh\|max`) | `/effort xhigh` |
| `/usage` | 토큰 사용량, 비용, 컨텍스트 용량 실시간 조회 | `/usage` |
| `/api` | 인프로세스 OpenAI API 서버 제어 | `/api on 7836` |
| `/doctor` | 시스템 및 프로바이더 종합 진단 실행 | `/doctor` |
| `/audit` | 최근 보안 감사 로그 조회 | `/audit` |
| `/plan` | Plan/Dry-Run 시뮬레이션 모드 토글 | `/plan` |
| `/setworkspace` | 작업 디렉터리 경로 설정 | `/setworkspace D:\Projects\App` |
| `/goal` | 자율 목표 달성 루프 설정 (기본 최대 150턴 완수 추진, `goal <목표> [--max=150] \| show \| clear`) | `/goal 인증 API 구현` |
| `/coordinate` | 태스크 분해 및 기획-실행-검증 조정 | `/coordinate list` |
| `/verify` | 코드 및 테스트 자동 검증 실행 | `/verify` |
| `/spec` | SeedSpec 사양서 및 수락 기준 관리 | `/spec show` |
| `/skill` | 동적 스킬 포지 및 Roslyn 도구 관리 | `/skill analyze` |
| `/maid`, `/terukirdo` | 1급 메이드 오케스트레이터 테르키르도 제어 | `/maid status` |
| `/agent-legion`, `/legion` | 슬래시 잠금된 테르키르도 v6.0 Octa-Ralph 병렬 멀티에이전트 웨이브 및 `TacticalRadio` 가동 | `/agent-legion Implement telemetry exporter` |
| `/yolo` | ROOT YOLO 권한 모드 토글 | `/yolo` |
| `/clear` | 터미널 콘솔 화면 지우기 | `/clear` |
| `/exit` | CLI 안전 종료 | `/exit` |

---

## 🧪 품질 보증 & 벤치마크

* **빌드 무결성**: .NET 10 Release 빌드 `0 Errors, 0 Warnings`.
* **단위 및 통합 테스트**: **1,268개 이상 자동화 테스트 통과** (`1,268`개 검증 테스트 전수 통과, C# 및 Node 테스트 실패 `0`건, 컴파일 경고 `0`건).
* **블랙박스 SDK 검증**: 공식 OpenAI .NET, Python, Node.js SDK 100% 호환성 검증 완료.
* **보안 가드레일**: 경로 탈출 방지, SSRF 차단, 평문 유출 방지 100% 차단.

---

## 📄 라이선스 (License)

본 프로젝트는 [MIT 라이선스](LICENSE)에 따라 배포됩니다.
