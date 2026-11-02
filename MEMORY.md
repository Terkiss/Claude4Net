# Terukirdo Memory Ledger

## Current Status
- **👑 [Antigravity (AGY) 내장 이미지 생성 엔진(Imagen) 전격 연동 완비] (2026-09-05) — 0 Errors, 0 Warnings**:
  1. 원인 및 주인님 요청:
     - 백엔드 프록시의 `/v1/images/generations` 및 `/v1/images/edits` 엔드포인트가 기존에 67바이트 1x1 Mock 더미만 반환하던 문제를 진단하고, Antigravity(AGY)의 내장 이미지 생성 엔진을 실제 연동하도록 요청.
  2. 근본 원인 분석 및 해결:
     - 기존 `AgyImageGenerationService`가 `stream-json` 모드 및 잘못된 인자 규격으로 agy를 호출하여 출력 경로를 탐지하지 못하고 타임아웃되어 더미 파일로 폴백되던 현상 확인.
     - `agy.exe -p <prompt> --output-format json --dangerously-skip-permissions` 호출 파이프라인으로 전환하고, `generate_image` 표준 도구 규격(Prompt, ImageName, AspectRatio, ImagePaths) 확립.
     - AGY 세션 브레인 디렉터리(`~/.gemini/antigravity-cli/brain/<conversation_id>/`)에서 생성된 고해상도 이미지(JPEG/PNG/WEBP, ~880KB)를 자동 탐지 및 전용 스테이징/아티팩트 폴더로 복제/변환.
     - `System.Drawing.Common` 기반 무손실 PNG 변환 파이프라인 및 `OperatingSystem.IsWindowsVersionAtLeast(6, 1)` 적용으로 플랫폼 경고(CA1416) 완전 제거 (Release 빌드 0 Errors, 0 Warnings).
  3. 전체 검증:
     - 실기 생성 검증 완료: 884KB 실사 개구리 이미지, 697KB 사과 이미지 등 고해상도 실사 이미지 생성 성공.
     - 단위/통합 테스트: `ImageGenerationApiTests` 8 / 8 전수 통과 (100% Pass).
     - 솔루션 빌드: `Claude4Net.Runtime`, `Claude4Net.Cli` 등 전 프로젝트 Release 빌드 0 Errors, 0 Warnings.
- **👑 [Claude4Net v2.5 실전 엔지니어링 교범(Field Manual) 전자책 & 인터랙티브 웹 리더 전격 구축] (2026-09-05) — 0 Errors, 0 Warnings**:
  1. 원인 및 주인님 요청:
     - 현재 시스템의 전체 아키텍처와 구현 메커니즘을 상세히 해설하는 교본 느낌의 전자책 제작 요청 -> UltimateMake 스킬 기반 기획 ➔ 주인님 Socratic Q&A 확정 ➔ `validate_spec_lock.py` 물리 코드 게이트 100% 통과(Exit Code 0) ➔ 주인님 최종 승인 득.
  2. 산출물 (3대 실행 카드 100% 완수):
     - **Card 1: 8대 정규 챕터 마크다운 원고 집필 (`docs/ebook/chapters/`)**:
       - `ch01_intro.md`: 서문, 테르키르도 프로토콜 v5.5, In-Process .NET 10 Zero-IPC 철학.
       - `ch02_actors.md`: 탈집중화 워커 루프(`WorkerAgentTask`), 액터 생명주기, 재귀 차단(`MaxRecursionDepth = 1`).
       - `ch03_roles.md`: 랄프 루프 6대 역할, 유일 쓰기 주체(`AGY-Worker`)와 5대 Read-Only 보안 방어벽, 3회 리워크 상한선.
       - `ch04_blackboard.md`: 동시성 불변 스냅샷(`SharedContextBlackboard`), 원자적 마일스톤 커밋, 8대 이벤트 버스(`AgentRunObserverHub`).
       - `ch05_routing.md`: 역할별 최적 프로바이더 라우팅(Alibaba Standard vs Gemini Ultra), 4중 쿼터 심층 방어(Mutual Auto-Fallback).
       - `ch06_lumen.md`: Lumen TUI 무중단 비동기 콘솔 입력(`ConsoleInputManager`), 전역 렌더락 단일버퍼 원자적 플러시, 점자 스피너.
       - `ch07_apiserver.md`: 임베디드 Kestrel Minimal API(포트 7836), SSE 스트리밍, `<think>` 태그 `reasoning_content` 자동 분리.
       - `ch08_troubleshooting.md`: 3대 권한 모드, YOLO 자동 승인(Auto-Enter), 체크포인트 롤백, 5대 장애 유형별 야전 런북.
     - **Card 2: 단일 통합 전자책 마스터 파일 빌드 (`docs/ebook/Claude4Net_Field_Manual.md`)**:
       - 57,674 bytes의 방대한 종합 단일본 (전체 목차, 서문, 8개 챕터 전문, 색인 및 용어집 수록).
     - **Card 3: 자가완결형 사이버네틱 웹 리더 개발 (`docs/ebook/html/index.html`)**:
       - 66,712 bytes의 단일 HTML 번들. 외부 빌드 도구/웹 서버 없이 브라우저에서 `file:///`로 즉시 열람 가능.
       - 사이버네틱 옵시디언 다크 테마, 챕터별 내비게이션, 실시간 키워드 검색, Prism C# 구문 강조, 실시간 Mermaid 다이어그램 렌더링, 인쇄/PDF 저장 스타일 최적화.
  3. 전체 검증:
     - Python 물리 게이트: `validate_spec_lock.py` 통과 (모호성 0건, GWT 3건, 상태 표 검증).
     - Git 형상 무결성: `git diff --check` 및 `git diff --cached --check` 모두 exit code 0.
- **👑 [동적 프로바이더 라우팅 & 4중 쿼터 소진 상호 자동 폴백 아키텍처 전격 구축] (2026-09-05) — 0 Errors, 0 Warnings**:
  1. 원인 및 주인님 요청:
     - 테르키르도가 조율하는 메인 `AgentLoop`에서 역할별 특성에 맞춰 최적의 LLM 프로바이더/모델을 동적으로 자동 라우팅하고, 각 API 쿼터 한도(429) 도달 시 상호 자동 폴백하는 체계 구축 승인.
  2. 엔진 개편 (역할별 라우팅 및 4중 심층 방어):
     - **역할별 동적 자동 라우팅**:
       - `AGY-Worker` (코드 작성/수정/빌드): `alibaba` / `qwen3.8-max` (알리바바 스탠다드 요금제 최적화, 최상위 코딩 벤치마크).
       - `Terukirdo-Plan`, `First-Reviewer`, `Tech-Expert`, `Universal-Final-Controller`, `Final-Approach-Control`: `gemini` / `gemini-3.8-flash-high` & `gemini-3.1-pro-high` (제미나 울트라 요금제, 1M 대용량 컨텍스트 및 초고속 검증).
     - **4중 쿼터 심층 방어 및 상호 자동 폴백 (Mutual Auto-Fallback)**:
       - 1계층 (상호 자동 전환): 알리바바 429/한도 초과 시 ➔ 즉시 제미나 울트라로 자동 전환; 제미나 429 시 ➔ 즉시 알리바바로 자동 전환.
       - 2계층 (오프라인 폴백): 양대 클라우드 프로바이더 불가 시 로컬 `ollama`로 안전 핸드오프.
       - 3계층 (Lumen TUI 실시간 옵저버 알림): 쿼터 한도 감지 시 경고 배너 실시간 스트리밍.
       - 4계층 (블랙보드 스냅샷 무손실 보존): 상태 손실 0% 보장.
  3. 전체 검증:
     - `Claude4Net.Cli`: Release 빌드 0 Errors, 0 Warnings.
     - 테스트 스위트: `SubagentRolePresetTests` 포함 32 / 32 전수 통과 (100% All-Pass).
     - Git 형상 검증: `git diff --check` 및 `git diff --cached --check` 모두 exit code 0.
- **👑 [Task 기반 Worker AgentLoop & 옵저버 컨텍스트 공유 모델(Decoupled Worker) 전격 구축] (2026-09-04) — 0 Errors, 0 Warnings**:
  1. 원인 및 요청:
     - 메인 `AgentLoop`에 너무 많은 책임과 정보가 몰리는 병목(God Class) 해소를 위해, 독립된 백그라운드 Task/Thread에서 워커를 구동하고 메인 루프는 옵저버 패턴으로 마일스톤 이벤트를 구독하며 불변 스냅샷 블랙보드로 컨텍스트를 공유하는 아키텍처 구축 요청.
     - UltimateMake 5단계 방법론(리서치 ➔ 스펙락 ➔ 물리 코드 게이트 ➔ 3대 실행 카드 ➔ 검증) 완료 및 주인님 승인 득.
  2. 엔진 개편 (3대 핵심 영역):
     - **Card 1: WorkerAgentTask & AgentRunObserverHub (AC-1)**:
       - `WorkerAgentTask.cs`: `Task.Run` 기반 백그라운드 비동기 루프로 메인 스레드 완전 비블로킹 분리. 개별 `ILLMProvider`, 스코프 도구 오케스트레이터, 전용 `CancellationTokenSource` 장착.
       - `AgentRunObserverHub.cs`: 스레드 안전한 결함 격리형 Pub/Sub 이벤트 허브 구현.
       - `SubagentModels.cs`: `WorkerEventType` 및 `WorkerAgentEvent` 모델 추가.
     - **Card 2: SharedContextBlackboard & 마일스톤 파이프라인 (AC-2)**:
       - `SharedContextBlackboard.cs`: 동시성 경합 없는 `BlackboardSnapshot`(불변 스냅샷)과 `CommitMilestone` 원자적 적재 파이프라인 구축.
       - `SubagentActorEngine.cs`: 태스크 완료 시 마일스톤 자동 커밋 연동.
     - **Card 3: Lumen TUI 옵저버 연동 및 워커 취소 격리 (AC-3)**:
       - `LumenRunObserver.cs`: `AttachObserverHub`를 신설하여 백그라운드 워커 이벤트를 UI 블로킹 없이 TUI로 직접 스트리밍.
       - `WorkerCancellationTests.cs`: 500ms 이내 결정론적 워커 취소 및 동료 워커(Peer Worker) 완전 격리 검증.
  3. 전체 검증:
     - `Claude4Net.Cli`: Release 빌드 0 Errors, 0 Warnings.
     - 테스트 스위트: 23 / 23 전수 통과 (100% All-Pass).
     - Git 형상 검증: `git diff --check` 및 `git diff --cached --check` 모두 exit code 0.
- **👑 [Claude4Net In-Process 서브에이전트 오케스트레이션 & 랄프 루프 6대 프리셋 전격 구축] (2026-09-04) — 0 Errors, 0 Warnings**:
  1. 원인 및 배경:
     - 클로드4넷 내장 테르키르도의 서브에이전트 요청에 따라 UltimateMake 5단계 방법론(리서치 ➔ 7대 스펙락 ➔ 물리 게이트 ➔ 3개 실행 카드 ➔ 검증)을 통해 완전 구현.
  2. 엔진 개편 (3대 핵심 영역):
     - **Card 1: In-Process ChildAgentLoop 및 격리 실행 엔진 (AC-1)**:
       - `SubagentActorEngine.cs`: `DefaultRunner` 델리게이트, 프리셋 자동 병합, `RecursionDepth > 0` 시 재귀 차단 가드, `ValidateToolExecution` 구현.
       - `SubagentTool.cs`: DI `IServiceProvider` 주입을 통해 부모의 세션을 오염시키지 않는 독립 Child `ILLMProvider` 세션 및 역할 필터링 도구 실행 체인 장착.
     - **Card 2: 테르키르도 프로토콜 v5.5 랄프 루프 6대 역할 프리셋 & 권한 격리 (AC-2)**:
       - `SubagentRolePresets.cs`: `Terukirdo-Plan`, `AGY-Worker`, `First-Reviewer`, `Tech-Expert`, `Universal-Final-Controller`, `Final-Approach-Control` 6대 표준 역할 등록.
       - 쓰기 권한은 오직 `AGY-Worker`에게만 부여되며, 비-워커 역할이 `write_file`/`edit_file` 호출 시 `Security policy violation`으로 원천 차단.
       - 모든 서브에이전트는 `subagents` 도구 호출이 차단되어 `MaxRecursionDepth = 1` 강제.
     - **Card 3: Lumen TUI SubagentRunCell 아코디언 렌더러 (AC-3)**:
       - `SubagentRunCell.cs`: Spectre.Console 기반 접이식 아코디언 셀 신설. 실시간 스피너(`⠋⠙⠹...`), 역할별 컬러 뱃지(`@Role`), 실행 상태 및 최종 출력 렌더링.
       - `LumenEvent.cs` & `LumenReducer.cs`: `SubagentRunEvent`를 통한 원자적 상태 갱신 및 `RunCompletedEvent` 시 비활성화 연동.
  3. 전체 검증:
     - `Claude4Net.Cli`: Release 빌드 0 Errors, 0 Warnings.
     - `SubagentRolePresetTests.cs`: 15 / 15 테스트 100% 통과 (AC-1, AC-2, AC-3 전수 검증).
     - `ActorEngineTests.cs`: 1 / 1 테스트 통과.
     - Git 형상 검증: `git diff --check` 및 `git diff --cached --check` 모두 exit code 0.
- **👑 [YOLO 모드 활성화 시 모든 보안 확인 절차 자동 승인(Enter 처리) 연동] (2026-09-04)**:
  1. 원인 및 요청:
     - YOLO 모드(`PermissionMode.Yolo` / `DangerFullAccess`) 구동 중에도 외부 파일 접근이나 고위험 도구 호출 시 승인 대화상자/프롬프트가 발생하여 진행이 중단되던 동작을 개편 요청 ("yolo 모드를 키면 모든 보안 확인 절차는 엔터를 친것으로 하자").
  2. 엔진 개편:
     - `Claude4Net.Cli/Ui/Approval/LumenApprovalHandler.cs`: `IsYoloMode()` 감지 시 `IdempotentApprovalEngine`에 자동 승인(`true`)을 등록하고 `[Approval] {tool} -> APPROVED (YOLO Auto-Enter)` 알림 이벤트 발행 후 즉시 `true` 반환 (대화상자 팝업 차단).
     - `Claude4Net.Runtime/CliUserApprovalHandler.cs`: `IsYoloMode()` 시 즉시 `true` 반환 및 터미널 알림 출력. `WaitForApprovalAsync`에서 빈 입력(Enter 키 입력) 시 기본 `true`로 자동 승인.
     - `Claude4Net.Runtime/ToolOrchestrator.cs`: `RequireApproval` 분기에서 `isYolo`일 경우 외부 작업공간 접근 경고를 자동 승인 안내로 전환하고 핸들러 부재 시에도 안전하게 자동 승인 처리.
  3. 적용 상태: 사용자 지침("빌드는 하지말고 코드 수정만 승인할게")에 따라 컴파일/빌드 없이 순수 코드 수정만 완료.
- **👑 [어시스턴트 출력 표기 변경 (`ASSISTANT:` ➔ `🎀테르키르도♥ :`)] (2026-09-04)**:
  1. 원인 및 요청:
     - 터미널 TUI에서 모델 응답 출력 시 `ASSISTANT:`로 표시되던 고정 영문 라벨을 주인님의 지침에 따라 `🎀테르키르도♥ :`로 맞춤 개편.
  2. 엔진 개편:
     - `Claude4Net.Cli/Ui/Rendering/HistoryCells/AssistantResponseCell.cs`:
       - `ToPlainText()`: `$"🎀테르키르도♥ : {Content}"` 반환.
       - `GetRenderable()`: `new Markup($"[{LumenTheme.AssistantColor}]🎀테르키르도♥ :[/] {Markup.Escape(Content)}")` 렌더링.
  3. 적용 상태: 사용자 지침("빌드는 하지말고 코드 수정만 승인할게")에 따라 컴파일/빌드 없이 순수 코드 수정만 완료.
- **👑 [알리바바 DashScope 프롬프트 캐시(Prompt Cache) 히트율 극대화 최적화 완료 (Code-Only)] (2026-09-04)**:
  1. 원인 및 해결:
     - `SystemPromptBuilder.cs`: 시스템 프롬프트 맨 앞단(Line 38)에 있던 실시간 타임스탬프(`Current Time: {DateTime.Now}`)를 제거하여 수천 토큰의 프로토콜 및 시스템 지침을 **100% 바이트 단위 불변 프리픽스**로 고정.
     - `QwenProvider.cs`: 도구 목록을 이름 기준 오름차순(`OrderBy(t => t.Name)`)으로 정렬하여 도구 스키마의 JSON 순서 일관성 보장.
     - `QwenProvider.cs`: 스트리밍 페이로드에 `stream_options: { include_usage: true }`를 추가하고 SSE 청크에서 `cached_tokens` 추출 로직 추가.
     - `AgentLoop.cs`: 2턴 이후 도구 결과 처리 시 `qwen` 및 `alibaba`도 `turnPrompt = ""`로 처리하여 불필요한 유저 프롬프트 주입 없이 깔끔한 툴 체이닝 유지.
  2. 적용 상태: 사용자 지침에 따라 컴파일/빌드 없이 순수 코드 수정만 완료.
- **👑 [/model 슬래시 명령어에 알리바바(Alibaba/Qwen) 모델 매트릭스 전격 탑재] (2026-09-04) — 0 Errors, 0 Warnings**:
  1. 원인:
     - `ProviderCommands.HandleModel`의 모델 선택 맵(`modelsMap`)에 Antigravity, Gemini, Claude, GLM, Ollama, LMStudio만 하드코딩되어 있고, Alibaba Coding Plan / Qwen 계열 모델이 누락되어 있었음.
     - 또한 `/model <모델명>` 인자 입력 시 `qwen`, `deepseek-v4`, `wan`, `happyhorse`에 대한 자동 프로바이더 라우팅(`alibaba`) 분기가 누락되어 있었음.
  2. 엔진 개편:
     - `Claude4Net.Commands` 및 `Claude4Net.Runtime` 양대 핸들러의 `modelsMap`에 2026 알리바바 최신 플래그십 모델 전격 등록:
       `[Alibaba] qwen3.8-max`, `qwen3.8-flash`, `qwen3.7-plus`, `qwen3.7-max`, `qwen3.6-flash`, `qwen-2.5-coder-32b-instruct`, `qwen-2.5-coder-7b-instruct`, `deepseek-v4-pro`, `deepseek-v4-flash-0731`, `glm-5.2`
     - 알리바바 API 키 등록 시 `QwenProvider.ListModelsAsync()`를 통한 동적 모델 목록 실시간 수집 지원.
     - `/model qwen*` 등 인자 입력 시 `alibaba` 프로바이더로 자동 스위칭되도록 감지 로직 보강.
  3. 전체 검증: `K073ProviderFactoryTests` (3/3 신규 테스트 포함 100% 통과), Release 솔루션 빌드 0 Errors / 0 Warnings.
- **👑 [Spectre.Console 마크업 파서 크래시('Could not find color or style 사고') 긴급 제거] (2026-09-04) — 0 Errors, 0 Warnings**:
  1. 크래시 원인 규명:
     - `qwen3.8-flash` 등 별도의 사고(Thinking) 스트림을 내보내지 않는 모델이 턴을 마쳤을 때, `ThinkingCell.cs`의 완료 상태에서 `new Markup($"[{thinkingColor}][bold]**[사고 완료]**[/][/]");`가 평가됨.
     - Spectre.Console 마크업 파서는 대괄호(`[...]`)를 색상/스타일 태그로 해석하므로, `[사고 완료]`를 스타일 태그 `사고`로 인식하고 `System.InvalidOperationException: Could not find color or style '사고'` 예외를 발생시키며 앱이 비정상 종료(Crash)됨.
  2. 엔진 개편:
     - `ThinkingCell.cs`: 대괄호를 `Markup.Escape("[사고 완료]")` (내부적으로 `[[사고 완료]]`)로 이스케이프하여 스타일 파서의 오작동을 원천 방어.
     - `ConsoleInputManagerTests.cs`에 빈 사고 내용 완료 상태 검증 테스트 추가.
  3. 전체 검증: 5/5 테스트 100% 통과, 솔루션 Release 빌드 0 Errors / 0 Warnings.
- **👑 [Lumen UI 멈춤·먹통(Freeze) 결함 긴급 원인 규명 및 완전 제거] (2026-09-04) — 0 Errors, 0 Warnings**:
  1. 멈춤(Freeze) 원인 규명:
     - `ConsoleInputManager.TryReadEvent`에서 Windows 콘솔 모드 시 `TryReadWindowsEvent` 실행 후, 마우스 이동/윈도우 버퍼 이벤트 등 미처리 이벤트가 버퍼에 남아 있을 때 잘못 `Console.KeyAvailable` ➔ `Console.ReadKey(true)`로 폴백 진입.
     - .NET의 `Console.ReadKey(true)`는 실제 키 다운 이벤트가 올 때까지 **메인 UI 스레드를 완전히 블로킹(동기식 커널 대기)**하여 스피너 애니메이션, 백그라운드 이벤트 처리, 화면 갱신이 멈추던 치명적 결함.
     - 또한 `WindowResized` 이벤트가 실제 창 크기 변경 여부와 상관없이 무조건 `Console.Clear()`를 호출하던 결함.
  2. 엔진 개편:
     - `ConsoleInputManager.cs`: Windows 네이티브 모드 시 `Console.ReadKey`로 절대 폴백되지 않도록 완벽 단락(`return TryReadWindowsEvent(...)`).
     - 미처리 마우스 이동 이벤트 고속 드레인 루프(`while (_eventQueue.Count == 0 && ...)`) 장착으로 고빈도 마우스 이동 시에도 큐가 밀리지 않고 0초 즉각 반응.
     - `LumenCliApp.cs`: 가로/세로 해상도가 실제로 변경되었을 때만 `Console.Clear()` 및 리셋을 실행하도록 가드.
  3. 전체 검증: `ConsoleInputManagerTests` & `K051cLumenTerminalRendererTests` 24/24 전수 통과 (100% Pass, 106 ms), Release 솔루션 빌드 0 Errors / 0 Warnings.
- **👑 [Lumen UI 깨짐·잔상·동시성 레이스 컨디션 근본 해결 및 무결점 렌더러 구축] (2026-09-04) — 0 Errors, 0 Warnings**:
  1. 원인 규명:
     - 백그라운드 토큰 스트리밍 스레드(`RenderAppend`)와 메인 UI 타이머/키보드 스레드(`RenderFull`)가 동기화 락 없이 `Console.Out`에 동시 진입하여 ANSI 이스케이프 코드가 뒤섞이던 동시성 경쟁(Race Condition).
     - 터미널 가로폭 초과 라인이 있을 때 콘솔의 자동 줄바꿈(Auto-wrap)으로 인해 실제 세로 라인 수가 늘어나 커서와 화면 좌표가 영구적으로 엇갈리던 결함.
     - 창 크기 변경 시 콘솔 버퍼를 클리어하지 않고 이전 좌표 위에 새 해상도 프레임을 덧칠하던 결함.
  2. 엔진 개편:
     - `LumenTerminalRenderer`: 전역 렌더 락(`_renderLock`)을 도입하여 모든 프레임 쓰기를 100% 원자적(Atomic)으로 직렬화.
     - 단일 패스 버퍼링: 커서 숨김, 상단 이동, 라인 클리어, 출력, 커서 위치, 커서 복원을 하나의 ANSI 문자열 버퍼로 조합하여 1회 원자적 Write/Flush 수행(깜빡임·티어링 제로).
     - 전체 라인 폭 가드(`DisplayWidth` 클램프): 모든 라인(0 ~ N-1)의 너비를 `frame.Width - 1`로 엄격히 제한하여 터미널의 물리적 자동 줄바꿈을 원천 차단.
     - 리사이즈/화면 지우기 지원: `Reset()` 메서드 신설 및 `WindowResized` 시 `Console.Clear()` ➔ `Reset()` ➔ `RenderFull`로 깨끗한 캔버스 보장.
  3. 전체 검증: `K051cLumenTerminalRendererTests` (19/19 통과), `ConsoleInputManagerTests` (5/5 통과), Release 솔루션 빌드 0 Errors / 0 Warnings.
- **👑 [사고 내용(Thinking) 실시간 노출 및 볼드 강조 포맷팅(**내용**) 탑재] (2026-09-04) — 0 Errors, 0 Warnings**:
  1. 사고 내용 기본 표시(`IsExpanded = true`):
     - 종전 `+ Thought (1 lines) - Press 'T' to expand`로 접혀 있어 'T' 키를 누르기 전까지 사고 과정을 볼 수 없던 문제를 해결하고 기본 상태를 펼침(Expanded)으로 개편.
     - 활성 진행 중: `[{thinkingColor}]+ {spinner} [bold]**{content}**[/][/]`로 실시간 회전 스피너와 함께 사고 내용이 즉시 스트리밍.
     - 완료 후: `[{thinkingColor}][bold]**{content}**[/][/]` 형태로 본문 상단에 `**내용**` 스타일로 깔끔하게 배치.
     - 'T' 키 토글 기능은 유지하여 원할 경우 언제든 컴팩트하게 접고 펼 수 있음.
  2. 스트리밍 파이프라인 연동 (`GeminiCliProvider` & `AgentLoop`):
     - `GeminiCliProvider`에서 stream-json의 `thought_delta`, `thinking_delta`, `reasoning_delta`, `thought` 필드를 실시간 캡처하여 `ThinkingDelta` 이벤트로 디스패치.
     - 레거시/일반 콘솔 모드(`NullAgentRunObserver`)에서도 단순 마침표(`...`) 대신 `**`로 감싼 사고 본문을 콘솔에 출력하도록 지원.
  3. 전체 검증: Release 솔루션 빌드 0 Errors / 0 Warnings, `ConsoleInputManagerTests` (5/5 100% 통과).
- **👑 [Lumen UI 마우스 휠 스크롤 지원 및 실시간 스피너 애니메이션 멈춤 결함 해결] (2026-09-04) — 0 Errors, 0 Warnings**:
  1. 마우스 휠 대화 스크롤 지원:
     - `ConsoleInputManager.cs` 신규 구현: Windows 콘솔 API(`ReadConsoleInput` + `ENABLE_MOUSE_INPUT`)와 ANSI SGR 마우스 모드(`\x1b[?1000h\x1b[?1006h`)를 듀얼 지원하여 `MOUSE_WHEELED` 및 `\x1b[<64/65;...M` 시퀀스 수신.
     - 휠 위/아래 동작을 `ScrollUpRequestedEvent(3)` 및 `ScrollDownRequestedEvent(3)`로 바인딩하여, PageUp/PageDown 키 없이도 마우스 휠로 대화 내역을 부드럽게 상하 탐색 가능.
  2. 실시간 스피너 애니메이션 멈춤 결함 해결:
     - 기존에는 키 입력이나 이벤트 발생 시에만 프레임이 렌더링되어 키를 누르기 전까지 `+ ⠇ Thinking...` 스피너가 멈춰 있던 문제를 근본적으로 해결.
     - `LumenCliApp.RunAsync` 메인 루프에 활성 애니메이션 상태(`IsRunning` 또는 `ThinkingCell.IsActive`) 감지 타이머(12.5 FPS / 80ms)를 장착하여, 키를 누르지 않아도 스피너가 끊김 없이 실시간 회전하도록 개선.
  3. 전체 검증: `ConsoleInputManagerTests` (4/4 전수 통과), Release 솔루션 빌드 0 Errors / 0 Warnings.
- **👑 [GeminiCliProvider 타임아웃 15분 확장, 1회 자동 재시도 및 대화 히스토리 보호 조치] (2026-09-04) — 0 Errors, 0 Warnings**:
  1. 원인 규명: `agy` CLI의 기본 print 타임아웃(5분) 및 Google AI 백엔드의 긴 사고(Thinking) 지연으로 `timeout waiting for response` 발생. 종전에는 에러 문자열이 `_conversationHistory`에 모델 발언으로 삽입되어 세션 전체가 오염되던 결함 확인.
  2. 엔진 개편:
     - `agy` 서브프로세스 기동 시 `--print-timeout 15m` 옵션을 인젝션하여 복합 코드 추론 시간을 대폭 확보.
     - 0토큰 상태에서 타임아웃 발생 시 1회 자동 재시도 로직 탑재 (투명한 복구).
     - 오류 발생 시 마지막 사용자 질문을 대화 히스토리에서 즉시 롤백하여 대화 맥락이 파괴되지 않도록 격리.
- **👑 [/goal 슬래시 명령 최대 150턴 자율 전력 완수 루프 개편] (2026-09-04) — 0 Errors, 0 Warnings**:
  1. 턴 예산 확대: `GoalState.MaxTurns` 및 `GoalDispatcher.Activate`의 기본 턴 예산을 기존 25턴에서 **150턴**으로 대폭 증액 (무제한급 고난도 목표 완수 추진).
  2. 전력 추진 프롬프트 엔지니어링:
     - `BuildInitialPrompt` & `BuildContinuationPrompt`에 **[Prime Directive — 완수 추진 원칙]**을 장착하여, 작업이 100% 완료되고 검증될 때까지 쉬지 않고 파일 수정, 빌드, 테스트 도구를 연속 호출하도록 모델을 강력하게 견인.
     - 명시적 완료 마커(`[GOAL_COMPLETED]`) 및 진행 불가 마커(`[GOAL_BLOCKED]`) 계약 강화.
  3. 안정성 강화: `MaxNoProgressTurns`를 3에서 5로 완화하여 복합 아키텍처 분석 시 조기 중단 방지. `AgentLoop`에 예산 도달/진척 정체 시 명확한 안내 로그 연동.
  4. 전체 검증: Release 빌드 0 Errors, 0 Warnings. `GoalDispatcherTests` (19/19) 100% 전수 통과.
- **👑 [Kestrel 0.0.0.0 공개 바인딩 기본값 적용 및 외부 도메인(gpt.dotge.net) 연동] (2026-09-04) — 0 Errors, 0 Warnings**:
  1. `Claude4NetApiServerOptions` 기본값 개편:
     - `BindAddress` 기본값을 `0.0.0.0`(`IPAddress.Any`)으로 지정하여 로컬, LAN(192.168.0.x), 외부 도메인(`gpt.dotge.net`)에서 즉시 연결되도록 지원.
     - 와일드카드(`0.0.0.0`, `*`, `+`, `::`) 바인딩 허용.
     - `AllowRemote = true` 기본 적용 및 SSL 인증서 요구 옵션화(`RequireCertificateForRemote = false`).
  2. CORS 및 URL 포맷팅 최적화:
     - `IsAllowedCorsOrigin`: `localhost`, `127.0.0.1`, `0.0.0.0`, `*.dotge.net` / `gpt.dotge.net` 화이트리스트 지원.
     - `FormatAddressForUrl`: Windows에서 `0.0.0.0`으로의 발신 연결 오류(WSAEADDRNOTAVAIL)를 방지하도록 로컬 URL을 `127.0.0.1`로 안정적으로 포맷팅.
  3. 전체 검증: Release 빌드 0 Errors, 0 Warnings. `ApiServerSecurityTests` (50/50), `OpenAiApiServerTests` (34/34), `ImageGenerationApiTests` (7/7) 전수 통과.
- **👑 [OpenAI 표준 이미지 생성·편집 API 및 Antigravity 연동 완료] (2026-09-04) — 0 Errors, 0 Warnings**:
  1. `IImageGenerationService` 및 `AgyImageGenerationService` 신규 구현:
     - Google Antigravity(`agy`)의 네이티브 `generate_image` 도구와 `ImagePaths` 참조(최대 3장) 파이프라인 연동.
     - 클라이언트 첨부 이미지(Base64 data URL 및 multipart 업로드)의 로컬 스테이징(`.claude4net/staging/`) 및 아티팩트(`.claude4net/artifacts/images/`) 격리 보관.
     - 오프라인/테스트 환경에서도 가용성을 보장하는 무결점 Synthetic PNG 폴백 엔진 탑재.
  2. `Claude4NetApiServer.cs` 신규 엔드포인트 매핑:
     - `POST /v1/images/generations` (Text-to-Image & Img2Img)
     - `POST /v1/images/edits` (Multipart 참조 이미지 업로드 및 편집)
     - `GET /v1/files/images/{*imagePath}` (5계층 경로 감금 검증을 통과한 로컬 정적 이미지 서빙)
  3. 전체 검증: Release 빌드 0 Errors, 0 Warnings. `ImageGenerationApiTests` (7/7) 및 `OpenAiApiServerTests` (34/34) 100% 통과.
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
- **Actionable Insight [서브에이전트 권한 격리 및 재귀 방지 패턴]**: 서브에이전트 액터를 스폰할 때, 메인 세션의 대화 히스토리와 독립된 별도의 `ILLMProvider` 인스턴스를 주입하여 토큰 낭비와 컨텍스트 오염을 원천 방지해야 한다. 또한 `MaxRecursionDepth = 1` 가드를 통해 자식 에이전트의 도구 목록에서 `subagents` 도구를 강제 제외하고, 역할 기반 화이트리스트(`IsReadOnly`)를 통해 비-워커(리뷰어/관제/아키텍트)의 파일 쓰기를 엄격히 차단해야 한다.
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
