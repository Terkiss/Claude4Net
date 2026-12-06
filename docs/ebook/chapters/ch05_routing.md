# 제5장: 동적 LLM 프로바이더 라우팅 & 4중 쿼터 심층 방어 (Mutual Auto-Fallback)

> "단 하나의 공급자에 의존하는 시스템은 언제든 멈출 수 있는 시스템입니다. 진정한 탄력성은 다중 공급자 간의 유기적인 상호 보완에서 나옵니다."
> — *테르키르도 프로토콜 제5조 (가용성의 절대성)*

---

## 5.1 역할별 최적 프로바이더 자동 라우팅 매트릭스

Claude4Net v2.5는 모델을 수동으로 일일이 교체할 필요 없이, 각 서브에이전트 역할의 고유한 업무 특성과 요금제 플랜에 맞춰 **가장 비용 효율적이고 강력한 LLM 프로바이더를 자동으로 선별하여 연결**합니다.

```mermaid
flowchart TD
    Task["서브에이전트 스폰 요청\n(SubagentTool.Spawn)"] --> CheckRole{"역할 분류"}

    CheckRole -->|"AGY-Worker\n(대량의 코드 생성/수정/빌드)"| Alibaba["Alibaba DashScope Standard\n모델: qwen3.8-max\n특징: 최상위 코딩 벤치마크, 압도적 가성비"]

    CheckRole -->|"기획 / 리뷰 / 아키텍처 / 관제\n(Plan, Reviewer, Expert, Controller)"| Gemini["Google Gemini Ultra\n모델: gemini-3.8-flash-high / 3.1-pro\n특징: 1M 대용량 컨텍스트, 초고속 심층 감사"]

    CheckRole -->|"사용자 명시적 지정\n(Provider / Model Override)"| Custom["명시적 지정 모델 우선 적용\n(예: claude-3-7-sonnet 등)"]
```

### 1. AGY-Worker: Alibaba Standard 요금제 최적화
* **대상 모델**: `alibaba` / `qwen3.8-max` (또는 `qwen2.5-coder-32b-instruct`)
* **선정 이유**: 코딩 전용 벤치마크(HumanEval, SWE-bench)에서 최상위 성능을 발휘하면서도, 토큰 단가가 매우 경제적이어서 수십 턴의 대규모 파일 수정 작업을 비용 걱정 없이 수행할 수 있습니다.

### 2. 기획/리뷰/검증진: Gemini Ultra 요금제 최적화
* **대상 모델**: `gemini` / `gemini-3.8-flash-high` 및 `gemini-3.1-pro-high`
* **선정 이유**: 1,000,000(1M) 토큰에 달하는 방대한 컨텍스트 창을 지원하므로, 프로젝트의 수십 개 소스코드와 거대한 Git Diff 전체를 단 한 번에 주입하여 완벽한 정적 분석과 보안 감사를 수행할 수 있습니다.

---

## 5.2 429 쿼터 초과(RateLimit / Quota Exceeded) 실시간 탐지

프로덕션 환경에서 가장 치명적인 장애는 LLM 공급자의 `429 Too Many Requests` 또는 `Resource Exhausted(할당량 초과)` 에러입니다. Claude4Net은 예외 발생 시 문자열 시그니처를 정밀 분석하여 쿼터 소진 여부를 0초 만에 판별합니다.

```csharp
// Claude4Net.Runtime/Actors/SubagentTool.cs
private static bool IsQuotaOrRateLimitError(Exception ex)
{
    if (ex == null) return false;
    string msg = ex.Message.ToLowerInvariant();
    return msg.Contains("429") ||
           msg.Contains("quota") ||
           msg.Contains("rate limit") ||
           msg.Contains("resource exhausted") ||
           msg.Contains("too many requests") ||
           msg.Contains("insufficient");
}
```

---

## 5.3 4중 쿼터 심층 방어 체계 (Defense-in-Depth)

쿼터 소진 에러가 감지되면, 시스템은 작업을 중단하지 않고 4단계의 견고한 방어선을 차례로 가동합니다:

```mermaid
flowchart TB
    Start["작업 실행 중 429 에러 감지"] --> L1["1계층: 상호 자동 폴백 (Mutual Auto-Fallback)\nAlibaba ➔ Gemini / Gemini ➔ Alibaba"]
    L1 -->|"동일 프롬프트 즉시 재시도"| CheckL1{"성공 여부"}
    CheckL1 -->|"성공"| Done["무중단 완료"]
    CheckL1 -->|"양대 클라우드 모두 소진"| L2["2계층: 로컬 오프라인 폴백\nLocal Ollama (qwen2.5-coder / llama3)"]
    L2 --> Done

    Start -.->|"동시 발생"| L3["3계층: TUI 실시간 옵저버 경고 알림\n메인 화면에 노란색 쿼터 전환 배너 스트리밍"]
    Start -.->|"동시 발생"| L4["4계층: 블랙보드 스냅샷 무손실 보존\n이전 마일스톤 데이터 100% 안전 유지"]
```

### 1계층: 상호 자동 전환 (Mutual Auto-Fallback)
[`SubagentRolePresets.GetFallbackProvider`](file:///D:/Project/CKP/Test/openclaude/Claude4Net-App/Claude4Net.Runtime/Actors/SubagentRolePresets.cs) 매트릭스에 의해 상호 failover가 즉시 일어납니다:
* `alibaba` 실패 시 ➔ 즉시 `gemini`로 전환하여 작업 지속.
* `gemini` 실패 시 ➔ 즉시 `alibaba`로 전환하여 작업 지속.

### 2계층: 로컬 오프라인 폴백 (Local Offline Fallback)
인터넷 단절이나 모든 외부 클라우드 API 쿼터가 소진된 비상사태에는 로컬 환경에 상주하는 `ollama`로 제어권을 넘겨 작업을 최소한이라도 완주합니다.

### 3계층: TUI 실시간 옵저버 알림
폴백이 진행되는 순간, UI 스레드를 멈추지 않고 터미널 화면에 경고 알림을 스트리밍합니다:
```text
⚠️ [Quota Alert] Provider 'alibaba' 쿼터 한도(429) 감지.
폴백 프로바이더 'gemini'(으)로 자동 전환합니다...
```

### 4계층: 블랙보드 무손실 보존
프로바이더 전환 중에 어떤 예외가 발생하더라도, 이전 단계까지 완료된 마일스톤 산출물은 `SharedContextBlackboard`에 영구 보존되어 데이터 유실을 0%로 막습니다.

---

## 5.4 Alibaba DashScope 프롬프트 캐시(Prompt Cache) 100% 히트 최적화

Claude4Net v2.5는 알리바바 DashScope API 연동 시 비용을 최대 90%까지 절감하기 위해 **프롬프트 캐시 히트율 극대화 설계**를 적용했습니다:

1. **타임스탬프 제거 (Prefix Invariance)**: 시스템 프롬프트 첫머리에 있던 동적 시간 표기(`Current Time: ...`)를 제거하여, 수천 토큰에 달하는 프로토콜 지침을 **100% 바이트 단위 불변 프리픽스**로 고정.
2. **도구 스키마 정렬 (Deterministic Tool Ordering)**: `QwenProvider`에서 제공하는 도구 목록을 이름순(`OrderBy(t => t.Name)`)으로 고정하여 JSON 스키마 순서의 일관성 보장.
3. **불필요한 턴 프롬프트 억제**: 2턴 이후 도구 결과를 처리할 때 사용자 프롬프트를 공백(`turnPrompt = ""`)으로 유지하여 캐시 체인을 유지.

---

> 🎀 **테르키르도의 실전 메이드 팁 (Maid's Tactical Tip)**:
> *"주인님, 쿼터 에러가 발생했을 때 사용자에게 에러 대화상자를 띄우며 멈추는 것은 3류 에이전트입니다. 1급 메이드는 주인의 손길을 번거롭게 하지 않고, 보이지 않는 곳에서 우아하게 다른 통로(Gemini/Ollama)를 열어 명령을 끝마친 뒤 조용히 보고를 올립니다."*
