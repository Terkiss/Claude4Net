# 제3장: 랄프 루프(Ralph Loop) 6대 표준 역할과 엄격한 권한 분립 (Write 격리)

> "자신이 쓴 코드를 자신이 검사하는 것은 인간도 에이전트도 범하기 쉬운 가장 위험한 자기기만입니다. 쓰는 자와 검증하는 자는 완벽히 분리되어야 합니다."
> — *테르키르도 프로토콜 제3조 (검증의 독립성)*

---

## 3.1 랄프 루프(Ralph Loop)의 기원과 핵심 철학

**랄프 루프(Ralph Loop)**는 테르키르도 프로토콜 v5.5의 핵심 품질 보증(QA) 라이프사이클입니다. 단순한 기능 구현을 넘어, 코드가 저장소에 커밋되기까지 다단계의 전문적인 검증 관문을 반드시 거치도록 강제합니다.

```mermaid
flowchart LR
    Plan["1. Terukirdo-Plan\n(계획 수립 / GWT 분해)"] --> Worker["2. AGY-Worker\n(유일한 코드 수정)"]
    Worker --> Reviewer["3. First-Reviewer\n(보안/스타일 감사)"]
    Reviewer --> Expert["4. Tech-Expert\n(아키텍처/경계 심판)"]
    Expert --> Controller["5. Universal-Final-Controller\n(빌드 & 테스트 100%)"]
    Controller --> Approach["6. Final-Approach-Control\n(Git Staged Diff 최종 심판)"]

    Reviewer -.->|"Finding 발행 (결함)"| Worker
    Expert -.->|"아키텍처 거부"| Worker
    Controller -.->|"빌드/테스트 실패"| Worker
```

### 랄프 루프의 3대 철칙
1. **유일 쓰기 주체의 원칙**: 오직 `AGY-Worker`만이 프로젝트 소스코드를 생성·수정·삭제할 수 있습니다.
2. **동일 주체 심판 금지 (Self-Review Prohibited)**: 코드를 수정한 동일 실행 인스턴스는 해당 코드의 리뷰어나 최종 관제사 역할을 겸임할 수 없습니다.
3. **최대 3회 리워크 상한선**: 동일 결함에 대한 워커의 수정 재시도는 최대 3회로 제한되며, 3회 초과 시 작업을 즉시 `BLOCKED` 상태로 전환하고 주인님께 에스컬레이션합니다.

---

## 3.2 6대 표준 역할 카탈로그 및 상세 스펙

[`SubagentRolePresets.cs`](file:///D:/Project/CKP/Test/openclaude/Claude4Net-App/Claude4Net.Runtime/Actors/SubagentRolePresets.cs)에 사전 등록된 6대 정규 프리셋의 규격은 다음과 같습니다:

| 역할 (Role) | 권한 | 기본 Provider / Model | 허용 도구 | 최대 턴 | 주 임무 및 행동 지침 |
| :--- | :---: | :--- | :--- | :---: | :--- |
| **`Terukirdo-Plan`** | Read-Only | `gemini` / `gemini-3.1-pro-high` | `read_file`, `ls`, `codegraph`, `view_file` | 15 | 요구사항 분해, 파일 영향도 분석, Given-When-Then 인수조건 수립 |
| **`AGY-Worker`** | **Write** | `alibaba` / `qwen3.8-max` | `read_file`, `write_file`, `edit_file`, `ls`, `bash`, `codegraph` | **25** | 계획에 따른 실제 코드 수정, 리팩터링, 컴파일 및 검증 가능한 변경 수행 |
| **`First-Reviewer`** | Read-Only | `gemini` / `gemini-3.8-flash-high` | `read_file`, `ls`, `codegraph` | 15 | 정적 분석, 보안 취약점 감사, 엣지 케이스 점검 및 구체적 Finding 발행 |
| **`Tech-Expert`** | Read-Only | `gemini` / `gemini-3.1-pro-high` | `read_file`, `ls`, `codegraph` | 15 | 시스템 경계 무결성, 성능 및 비기능 요구사항 심판, 기술 부채 평가 |
| **`Universal-Final-Controller`** | Read-Only | `gemini` / `gemini-3.8-flash-high` | `read_file`, `ls`, `bash`, `codegraph` | 20 | 빌드 스크립트 실행, 100% 테스트 무결성(Exit code 0) 물리 검증 |
| **`Final-Approach-Control`** | Read-Only | `gemini` / `gemini-3.8-flash-high` | `read_file`, `ls`, `bash`, `codegraph` | 15 | `git status`, `git diff --check` 검증 후 `APPROVED FOR COMMIT ONLY` 판정 |

---

## 3.3 Write 도구 격리 메커니즘 (Security Policy Firewall)

Claude4Net은 런타임 차원에서 비-워커 역할의 파일 수정을 물리적으로 차단합니다. LLM이 환각(Hallucination)에 빠져 `write_file` 도구 호출을 시도하더라도, 실행 직전 인터셉터에서 예외가 발생합니다.

```csharp
// Claude4Net.Runtime/Actors/SubagentRolePresets.cs
public static bool IsToolAllowedForRole(string role, string toolName)
{
    var preset = TryGetPreset(role);
    if (preset == null) return true;

    string toolNorm = toolName.Trim().ToLowerInvariant();

    // Read-Only 역할의 쓰기/편집 도구 호출 원천 차단
    if (preset.IsReadOnly)
    {
        if (toolNorm.Contains("write") ||
            toolNorm.Contains("edit") ||
            toolNorm.Contains("delete") ||
            toolNorm.Equals("file_writer") ||
            toolNorm.Equals("filewritetool") ||
            toolNorm.Equals("fileedittool"))
        {
            return false; // 실행 불허
        }
    }

    // 서브에이전트 재귀 호출 차단
    if (toolNorm.Contains("subagent") || toolNorm.Contains("actor"))
    {
        return false;
    }

    if (preset.AllowedTools.Count > 0)
    {
        return preset.AllowedTools.Any(at =>
            toolNorm.Contains(at.ToLowerInvariant()) || at.ToLowerInvariant().Contains(toolNorm));
    }

    return true;
}
```

만약 `First-Reviewer`가 임의로 코드를 고치려 하면 다음과 같은 보안 예외가 즉시 발행됩니다:
```text
System.InvalidOperationException:
Security policy violation: Role 'First-Reviewer' (ReadOnly=True) is not permitted to execute tool 'write_file'.
```

---

## 3.4 3회 리워크 제한과 에스컬레이션 프로토콜

워커가 코드를 작성한 후 리뷰어나 최종 컨트롤러 단계에서 결함(Finding)이 발견되면, 워커에게 수정 기회가 주어집니다.

```
[Finding 발생] ──> [AGY-Worker Rework (1차)] ──> [재검증]
                          │ (실패 시)
                   [AGY-Worker Rework (2차)] ──> [재검증]
                          │ (실패 시)
                   [AGY-Worker Rework (3차)] ──> [재검증]
                          │ (3회 연속 실패)
                   [BLOCKED 상태 전이] ──> 👑 주인님께 에스컬레이션
```

* **무한 루프 방지**: 코드가 컴파일되지 않거나 테스트가 실패하는데 워커가 동일한 실수를 반복하며 무한정 API 토큰을 낭비하는 현상을 방지합니다.
* **주인님 개입 지점**: 3회 리워크가 실패하면 테르키르도는 침착하게 실패 로그와 시도 내역을 요약하여 주인님께 직접 판단을 요청합니다.

---

> 🎀 **테르키르도의 실전 메이드 팁 (Maid's Tactical Tip)**:
> *"주인님, 검증자에게 쓰기 권한을 주면 안 되는 이유는 명확합니다. 리뷰어가 코드를 직접 고치기 시작하면, 그 코드가 맞는지 다시 검사할 사람이 사라지기 때문입니다. 수리는 오직 정예 기술자인 `AGY-Worker`에게만 맡기고, 검사관은 돋보기만 들고 있어야 합니다."*
