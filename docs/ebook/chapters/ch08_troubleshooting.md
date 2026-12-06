# 제8장: 보안 권한 모드, YOLO 자동 승인 & 야전 트러블슈팅 런북 (Security & Troubleshooting Runbook)

> "완벽한 시스템이란 결함이 없는 시스템이 아니라, 어떤 재난 앞에서도 당황하지 않고 규정된 절차에 따라 침착하게 복구하는 시스템입니다."
> — *테르키르도 프로토콜 제8조 (회복탄력성과 야전 수칙)*

---

## 8.1 3대 권한 모드 및 안전 정책

Claude4Net은 운영 환경의 민감도에 따라 3단계의 권한 집행 정책을 제공합니다:

| 권한 모드 | 플래그 | 외부 경로 접근 | 셸 명령(Bash) 실행 | 대화상자 발생 여부 |
| :--- | :--- | :---: | :---: | :---: |
| **Safe Mode** | 기본값 | 엄격 차단 | 매회 명시적 승인 | 상시 팝업 승인 요구 |
| **Standard Mode** | `/mode standard` | 작업공간 내부 허용 | 민감 명령어만 승인 | 고위험 시에만 팝업 |
| **YOLO Mode** | `/yolo` 또는 `--yolo` | **자동 승인** | **자동 승인** | **팝업 0건 (Auto-Enter)** |

---

## 8.2 YOLO 모드 자동 승인(Auto-Enter)의 동작 원리

개발자가 장시간 자율 코딩이나 야간 배치 빌드를 수행할 때, 화면에 승인 대화상자가 떠서 작업이 멈추는 것은 큰 생산성 손실입니다.
Claude4Net의 YOLO 모드(`PermissionMode.Yolo` / `DangerFullAccess`)는 승인 인터셉터 레벨에서 **사용자가 키보드의 Enter 키를 친 것으로 간주하여 자동 승인(Auto-Enter)**을 처리합니다.

```csharp
// Claude4Net.Runtime/ToolOrchestrator.cs
if (isYolo)
{
    // 대화상자 팝업을 띄우지 않고, 감사 로그 기록 후 즉시 승인(true) 처리
    AnsiConsole.MarkupLine("[bold yellow]⚡ [[YOLO]] Outside workspace access auto-approved (Enter).[/]");
    approved = true;
}
```
동시에 터미널 화면에 노란색 번개 아이콘(`⚡ [[YOLO]]`)과 함께 어떤 외부 자원이 접근되었는지 명확한 추적 로그를 실시간으로 남겨 투명성을 보장합니다.

---

## 8.3 CheckpointStore와 자동 롤백 (Safety Net)

`AGY-Worker`가 여러 파일을 수정하다가 도중에 컴파일 에러나 예외를 일으켰을 때, 이전 상태로 깨끗하게 되돌리기 위해 **자동 체크포인트 섀도우 복사(`CheckpointStore`)**가 동작합니다:
* **수정 전 원본 스냅샷**: 파일이 수정되기 직전 `.claude4net/transactions/` 디렉터리에 타임스탬프와 파일 원본 해시를 백업.
* **`!undo` 명령 복원**: 작업이 비정상 종료되거나 마음에 들지 않을 경우, `!undo` 명령어 한 번으로 이전의 완벽한 상태로 원상 복구.

---

## 8.4 야전 트러블슈팅 런북 (Field Troubleshooting Runbook)

실전 배포 및 장기 운용 중 마주칠 수 있는 5대 핵심 장애 증상과 그 즉각 조치 절차입니다.

### [증상 1] LLM 공급자 429 쿼터 초과 / Too Many Requests 발생
* **원인**: 알리바바 DashScope 또는 제미나 API의 분당 요청량/일일 쿼터 일시 소진.
* **시스템 동작**: 서브에이전트 툴(`SubagentTool`)이 429 시그니처를 감지하고, **상호 자동 폴백(`SubagentRolePresets.GetFallbackProvider`)**을 가동하여 반대편 클라우드 프로바이더로 무중단 자동 전환.
* **현장 조치**: 사용자가 별도로 조치할 필요가 없으며, 터미널에 노란색 쿼터 경고 배너가 나타난 후 작업이 정상 지속되는지 확인하기만 하면 됩니다.

### [증상 2] Security policy violation: Role 'xxx' is not permitted to execute tool 'write_file'
* **원인**: 리뷰어나 테크 전문가 등 Read-Only 에이전트가 직접 코드를 수정하려 시도함.
* **시스템 동작**: 런타임 보안 가드가 도구 실행을 즉시 거부하고 에러 반환.
* **현장 조치**: 정상적인 동작입니다. 리뷰어는 코드를 고칠 수 없으며, 리뷰어가 발행한 Finding을 `AGY-Worker`에게 디스패치하여 수정하도록 지시하십시오.

### [증상 3] 터미널 TUI 화면 잔상 또는 가로 줄바꿈 깨짐
* **원인**: 콘솔 창의 가로폭이 극도로 좁아져 ANSI 커서 좌표가 어긋남.
* **현장 조치**: 터미널 창 가로폭을 최소 80컬럼 이상으로 넓히십시오. 창 크기가 조절되면 `ConsoleInputManager`가 `WindowResized` 이벤트를 받아 자동으로 레이아웃을 재계산합니다.

### [증상 4] 비대화형 환경(CI/CD, Windows Session 0)에서 마우스 커서 읽기 실패
* **원인**: 헤드리스 세션에서 `GetCursorPos` Windows API 호출 실패.
* **시스템 동작**: `ComputerInputInjector.GetMousePosition()`이 크래시 없이 자동으로 `(0, 0)` 좌표로 폴백 처리되어 시스템 상태 조회가 안전하게 성공합니다.

### [증상 5] 외부 도구 실행 중 무한 대기 / 좀비 프로세스 발생
* **원인**: `bash` 명령어 또는 외부 컴파일러가 무한 루프에 진입함.
* **시스템 동작**: `ToolExecutionTimeoutException`이 발동하여 지정된 타임아웃 예산 만료 시 강제 `kill` 신호를 보내고 루프를 정상 복구합니다.

---

> 🎀 **테르키르도의 실전 메이드 팁 (Maid's Tactical Tip)**:
> *"주인님, 시스템에 이상 징후가 발생했을 때는 당황하지 마시고 언제든 `/status` 슬래시 명령어를 입력해 주십시오. 현재 활동 중인 서브에이전트 목록, 메모리 사용량, 활성 프로바이더의 헬스체크 상태가 한눈에 일목요연하게 보고됩니다."*
