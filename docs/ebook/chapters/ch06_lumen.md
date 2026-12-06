# 제6장: Lumen TUI 엔진 — 무중단 비동기 입력과 ANSI 단일 패스 렌더러 (Lumen TUI Engine)

> "터미널 인터페이스는 단순한 텍스트 출력이 아닙니다. 찰나의 깜빡임도, 단 1초의 키 입력 멈춤도 없는 완벽한 반응성이야말로 사용자에게 신뢰를 주는 무대입니다."
> — *테르키르도 프로토콜 제6조 (사용자 경험 무결성)*

---

## 6.1 터미널 UI의 3대 고질병과 그 원인

CLI 기반 TUI(Terminal User Interface)를 개발할 때 전 세계 개발자들을 괴롭히는 3대 치명적 결함이 있습니다:
1. **입력 먹통 / 멈춤 (UI Freeze)**: 키보드를 누르지 않으면 스피너 애니메이션이나 백그라운드 이벤트 출력이 멈추는 현상.
2. **화면 깜빡임 (Flickering & Tearing)**: 토큰이 스트리밍될 때마다 전체 화면을 지우고 다시 쓰면서 눈을 피로하게 만드는 현상.
3. **레이스 컨디션 잔상 (Render Race Condition)**: 백그라운드 스레드의 토큰 출력과 메인 UI의 상태 렌더링이 콘솔 버퍼에 동시 접근하여 ANSI 커서 위치가 꼬이는 현상.

Claude4Net v2.5의 **Lumen TUI 엔진**은 이 3대 난제를 근본적으로 해결했습니다.

```mermaid
flowchart LR
    subgraph InputPump ["1. 비동기 입력 펌프 (ConsoleInputManager)"]
        WinAPI["Windows Console API\n(PeekConsoleInput / ReadConsoleInput)"]
        Drain["Mouse Drag Fast-Drain\n(마우스 이동 폭주 0초 드레인)"]
        WinAPI --> Drain
    end

    subgraph StateReducer ["2. 상태 리듀서 (LumenReducer)"]
        Events["LumenEvent\n(Token, Subagent, Resize)"]
        State["LumenState\n(Immutable UI State)"]
        Events --> State
    end

    subgraph RenderEngine ["3. 원자적 렌더러 (LumenTerminalRenderer)"]
        Lock["전역 _renderLock\n(스레드 직렬화)"]
        Buffer["단일 ANSI 문자열 버퍼\n(커서숨김 + 지우기 + 본문 + 복원)"]
        Flush["Console.Out.Write 1회 플러시\n(깜빡임 / 티어링 0%)"]
        Lock --> Buffer --> Flush
    end

    InputPump --> StateReducer
    StateReducer --> RenderEngine
```

---

## 6.2 ConsoleInputManager: Windows 네이티브 비동기 이벤트 펌프

기존 .NET의 `Console.ReadKey(true)`는 운영체제 커널 수준에서 키 입력이 들어올 때까지 **호출 스레드를 영구적으로 동기식 블로킹(Blocking)**합니다. 이로 인해 서브에이전트가 백그라운드에서 아무리 토큰을 보내도, 사용자가 키보드를 치지 않으면 화면이 갱신되지 않는 치명적 결함이 발생합니다.

`ConsoleInputManager`는 이 문제를 Windows 네이티브 P/Invoke API로 완전히 해결했습니다:

```csharp
// Claude4Net.Cli/Ui/Input/ConsoleInputManager.cs
public bool TryReadEvent(out ConsoleKeyInfo keyInfo)
{
    if (OperatingSystem.IsWindows())
    {
        // 1. 커널 대기 없이 현재 콘솔 버퍼에 이벤트가 있는지 비파괴적 검사
        if (!GetNumberOfConsoleInputEvents(_hConsoleInput, out uint numEvents) || numEvents == 0)
        {
            keyInfo = default;
            return false; // 블로킹 없이 즉시 false 반환 -> 메인 루프 계속 회전
        }

        // 2. 마우스 이동(Mouse Move) 이벤트가 수백 개 쌓여도 0초 즉각 드레인
        while (_eventQueue.Count == 0 && PeekConsoleInput(...))
        {
            ReadConsoleInput(...);
            if (record.EventType == KEY_EVENT && record.KeyEvent.bKeyDown)
            {
                // 실제 키 다운 이벤트만 큐에 적재
            }
        }
    }
}
```
이제 키보드 입력이 없어도 메인 UI 루프는 1초에 수십 번 자유롭게 회전하며 부드러운 스피너와 스트리밍 텍스트를 표현합니다.

---

## 6.3 LumenTerminalRenderer: 전역 _renderLock과 단일 버퍼 원자적 렌더링

백그라운드 워커가 토큰을 추가하는 스레드와 메인 UI 렌더링 스레드가 충돌하면 터미널 커서 위치가 망가집니다. Lumen 렌더러는 이를 **전역 렌더 락(`_renderLock`)**과 **단일 패스 버퍼링**으로 해결합니다:

```csharp
// Claude4Net.Cli/Ui/Rendering/LumenTerminalRenderer.cs
public void RenderFull(LumenFrame frame)
{
    lock (_renderLock) // 모든 화면 쓰기를 100% 원자적으로 직렬화
    {
        var sb = new StringBuilder();

        // 1. 커서 숨김
        sb.Append("\x1b[?25l");
        // 2. 화면 상단 원점(1,1) 이동
        sb.Append("\x1b[1;1H");

        // 3. 전체 라인 출력 및 줄 끝 클리어(\x1b[K)
        foreach (var line in frame.Lines)
        {
            sb.Append(line.Text).Append("\x1b[K\n");
        }

        // 4. 커서 위치 복원 및 커서 표시
        sb.Append($"\x1b[{frame.CursorY};{frame.CursorX}H\x1b[?25h");

        // 5. 단 1회의 콘솔 출력으로 원자적 전송 (Flicker Zero)
        Console.Out.Write(sb.ToString());
        Console.Out.Flush();
    }
}
```

---

## 6.4 특화 UI 컴포넌트 딥다이브

### 1. 10프레임 동적 점자 스피너
워커가 실행 중일 때 타임스탬프 틱(Tick)을 기반으로 수학적으로 계산되는 10프레임 스피너가 작동합니다:
`⠋`, `⠙`, `⠹`, `⠸`, `⠼`, `⠴`, `⠦`, `⠧`, `⠇`, `⠏`

### 2. SubagentRunCell 아코디언 셀
수백 줄에 달하는 서브에이전트의 중간 툴 호출 결과가 메인 대화창을 지저분하게 오염시키지 않도록, 진행 중일 때는 스피너와 상태 요약만 표시하고 완료 시 접어둘 수 있는 아코디언 컴포넌트를 지원합니다.

### 3. 어시스턴트 표기 커스터마이징
무미건조한 `ASSISTANT:` 라벨 대신, 테르키르도 전용 브랜드인 `🎀테르키르도♥ :`로 출력되어 주인님을 보좌하는 따뜻한 분위기를 연출합니다.

### 4. Spectre.Console 마크업 파서 크래시 방어벽
사고(Thinking) 스트림 완료 시 대괄호(`[...]`)가 스타일 태그로 오작동하여 앱이 크래시되는 현상을 막기 위해, 모든 대괄호는 `[[사고 완료]]` 및 `Markup.Escape`로 철저히 보호됩니다.

---

> 🎀 **테르키르도의 실전 메이드 팁 (Maid's Tactical Tip)**:
> *"주인님, 콘솔 화면을 다시 그릴 때 절대로 `Console.Clear()`를 남발해서는 안 됩니다. 화면 전체를 하얗게 지우고 다시 그리면 사람의 눈은 피로를 느끼게 됩니다. 이전 좌표 위에 새 프레임을 덮어씌우고 줄 끝만 지우는 ANSI 단일 패스 방식이야말로 현대 터미널이 가져야 할 예의입니다."*
