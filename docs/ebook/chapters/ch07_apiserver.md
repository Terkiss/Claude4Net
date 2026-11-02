# 제7장: 임베디드 Kestrel OpenAI 호환 API 서버 (Port 7836)

> "우리의 시스템은 닫힌 섬이 아닙니다. 외부의 훌륭한 도구와 에이전트들이 언제든 손쉽게 문을 두드릴 수 있도록 표준의 다리를 놓아야 합니다."
> — *테르키르도 프로토콜 제7조 (개방형 상호운용성)*

---

## 7.1 임베디드 API 서버의 존재 목적

Claude4Net v2.5는 강력한 CLI 도구인 동시에, 컴퓨터 내부의 다른 AI 코딩 도구(Open WebUI, Continue.dev, LibreChat, Hermes Agent, OpenCode 등)에게 지능을 공급하는 **범용 AI API 허브** 역할을 수행합니다.

별도의 복잡한 웹 서버나 파이썬 프록시를 설치할 필요 없이, Claude4Net 실행 시 `--api on` 플래그를 주면 C# 고성능 웹 엔진인 **ASP.NET Core Kestrel Minimal API**가 인프로세스 내부에서 즉시 구동됩니다.

```mermaid
flowchart LR
    subgraph Clients ["외부 연동 클라이언트 (Clients)"]
        WebUI["Open WebUI / LibreChat"]
        IDE["Continue.dev (VS Code / JetBrains)"]
        Agent["Hermes Agent / OpenCode"]
    end

    subgraph Server ["Claude4Net 임베디드 Kestrel 서버 (:7836)"]
        Auth["Strict Bearer / x-api-key Auth"]
        Routes["Minimal API Route Handlers"]
        Parser["Incremental Streaming & Reasoning Parser"]
        ServerCore["Claude4Net.Runtime Engine"]

        Auth --> Routes --> Parser --> ServerCore
    end

    subgraph LLMs ["다중 백엔드 모델"]
        DashScope["Alibaba Qwen"]
        Gemini["Google Gemini"]
        Claude["Anthropic Claude"]
    end

    Clients -->|"OpenAI Standard REST / SSE (:7836)"| Auth
    ServerCore --> LLMs
```

---

## 7.2 표준 엔드포인트 규격 및 라우팅

서버는 기본 포트 **7836**에서 수신 대기하며, OpenAI v1 사양을 100% 충족합니다:

| 엔드포인트 | 메서드 | 설명 및 반환 형태 |
| :--- | :---: | :--- |
| `/v1/chat/completions` | `POST` | OpenAI 표준 대화 완성 (SSE 실시간 청크 스트리밍 및 비스트리밍 지원) |
| `/v1/models` | `GET` | 사용 가능한 전체 모델 목록 (`id`, `owned_by: "claude4net"`) |
| `/v1/models/{*modelId}` | `GET` | 단일 모델 메타데이터 카드 조회 (슬래시 포함 모델 ID 지원) |
| `/v1/embeddings` | `POST` | 텍스트 임베딩 벡터 생성 (L2 정규화 1536차원) |
| `/api/v1/status` | `GET` | 서버 구동 상태, 활성 프로바이더, 메모리 점유율 |
| `/api/v1/usage` | `GET` | 토큰 사용량 게이지 및 80% 압축 임계치 정보 |
| `/api/v1/health` | `GET` | 인프라 상태 검사 (`{"status": "ok"}`) |

---

## 7.3 스트리밍 추론 파서: reasoning_content 자동 분리

DeepSeek-R1이나 Qwen, Gemini의 사고형(Thinking) 모델들은 `<think>...</think>` 태그 안에 사고 과정을 내보냅니다. 만약 이를 가공하지 않고 원문 그대로 클라이언트에 전송하면, Open WebUI의 사고 접기 아코디언 UI가 깨지거나 마크다운이 망가집니다.

Claude4Net은 **증분 스트리밍 파서(`IncrementalReasoningParser`)**를 내장하여, 스트리밍 도중 실시간으로 태그를 인식하고 OpenAI 표준 필드로 변환합니다:

```csharp
// Claude4Net.Runtime/ApiServer/IncrementalReasoningParser.cs
// SSE 스트리밍 청크 변환 예시:
// <think>안녕하세요 -> choices[0].delta.reasoning_content: "안녕하세요"
// </think>반갑습니다 -> choices[0].delta.content: "반갑습니다"
```

```json
{
  "id": "chatcmpl-7836",
  "object": "chat.completion.chunk",
  "choices": [
    {
      "index": 0,
      "delta": {
        "reasoning_content": "코드 영향 범위를 분석 중입니다..."
      }
    }
  ]
}
```

---

## 7.4 외부 클라이언트 실전 연동 가이드

### 1. Open WebUI 연동
* **OpenAI API Base URL**: `http://localhost:7836/v1`
* **API Key**: CLI 실행 시 출력된 토큰(`c4n-sk-...`) 또는 사용자 지정 키
* **효과**: 알리바바 Qwen 모델이나 Gemini 모델을 Open WebUI의 세련된 채팅 창에서 완벽한 사고 스트림과 함께 사용 가능.

### 2. Continue.dev (VS Code) 연동 (`config.json`)
```json
{
  "models": [
    {
      "title": "Claude4Net Qwen 3.8",
      "provider": "openai",
      "model": "alibaba/qwen3.8-max",
      "apiBase": "http://localhost:7836/v1",
      "apiKey": "c4n-sk-local"
    }
  ]
}
```

---

> 🎀 **테르키르도의 실전 메이드 팁 (Maid's Tactical Tip)**:
> *"주인님, 외부에서 장시간 생각하는 심층 추론(Deep Thinking) 모델을 호출할 때는 타임아웃 설정을 잊지 마셔야 합니다. Claude4Net은 대규모 리팩터링 작업이 끊기지 않도록 기본 타임아웃을 10분(600초)으로 넉넉하게 확장해 두었으니 안심하고 대형 태스크를 맡기셔도 좋습니다."*
