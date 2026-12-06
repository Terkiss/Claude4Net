using System;
using System.Text;
using Spectre.Console;
using Spectre.Console.Rendering;

namespace Claude4Net.Cli.Ui.Rendering.HistoryCells;

/// <summary>
/// Lumen TUI에서 백그라운드 서브에이전트의 실행 상태, 스피너 틱, 역할 뱃지 및 출력 요약을
/// 아코디언 형태로 렌더링하는 전용 히스토리 셀입니다.
/// </summary>
public class SubagentRunCell : HistoryCell
{
    private readonly StringBuilder _outputBuffer = new();

    public string ActorId { get; }
    public string Role { get; }
    public string TaskSnippet { get; }
    public string Status { get; set; }
    public string Output
    {
        get => _outputBuffer.ToString();
        set
        {
            _outputBuffer.Clear();
            if (!string.IsNullOrEmpty(value))
            {
                _outputBuffer.Append(value);
            }
        }
    }

    public bool IsExpanded { get; set; } = true;
    public bool IsActive { get; set; } = true;

    public SubagentRunCell(string actorId, string role, string taskSnippet, string status = "Running")
    {
        ActorId = actorId;
        Role = role;
        TaskSnippet = taskSnippet;
        Status = status;
        IsActive = status.Equals("Running", StringComparison.OrdinalIgnoreCase);
    }

    public override void AppendDelta(string delta)
    {
        _outputBuffer.Append(delta);
    }

    public override string ToPlainText()
    {
        var sb = new StringBuilder();
        sb.AppendLine($"[Subagent: {Role} ({ActorId})] Status: {Status} | Task: {TaskSnippet}");
        if (_outputBuffer.Length > 0)
        {
            sb.AppendLine(_outputBuffer.ToString());
        }
        return sb.ToString().TrimEnd();
    }

    public override IRenderable GetRenderable()
    {
        string statusMarkup;
        if (IsActive)
        {
            string[] frames = new[] { "⠋", "⠙", "⠹", "⠸", "⠼", "⠴", "⠦", "⠧", "⠇", "⠏" };
            int frameIdx = Math.Abs((int)((DateTime.UtcNow.Ticks / 1000000) % frames.Length));
            statusMarkup = $"[yellow]{frames[frameIdx]} {Markup.Escape(Status)}...[/]";
        }
        else if (Status.Equals("Completed", StringComparison.OrdinalIgnoreCase) || Status.Equals("Success", StringComparison.OrdinalIgnoreCase))
        {
            statusMarkup = "[green]✔ Completed[/]";
        }
        else
        {
            statusMarkup = $"[red]✖ {Markup.Escape(Status)}[/]";
        }

        string roleColor = Role.Contains("Worker", StringComparison.OrdinalIgnoreCase) ? "green" :
                           Role.Contains("Reviewer", StringComparison.OrdinalIgnoreCase) ? "yellow" :
                           Role.Contains("Expert", StringComparison.OrdinalIgnoreCase) ? "blue" :
                           Role.Contains("Controller", StringComparison.OrdinalIgnoreCase) ? "red" :
                           Role.Contains("Control", StringComparison.OrdinalIgnoreCase) ? "maroon" : "magenta";

        var sb = new StringBuilder();

        if (!IsExpanded)
        {
            sb.Append($"[cyan]+ SUBAGENT:[/] [{roleColor} bold]@{Markup.Escape(Role)}[/] [grey]({Markup.Escape(ActorId)})[/] {statusMarkup}");
            if (!string.IsNullOrWhiteSpace(TaskSnippet))
            {
                string truncated = TaskSnippet.Length > 60 ? TaskSnippet[..57] + "..." : TaskSnippet;
                sb.Append($" - [grey]{Markup.Escape(truncated)}[/]");
            }
            sb.Append(" [grey](Press 'T' to expand)[/]");
            return new Markup(sb.ToString());
        }

        sb.AppendLine($"[cyan]- SUBAGENT:[/] [{roleColor} bold]@{Markup.Escape(Role)}[/] [grey]({Markup.Escape(ActorId)})[/] {statusMarkup}");
        if (!string.IsNullOrWhiteSpace(TaskSnippet))
        {
            sb.AppendLine($"  [grey]Task:[/] [dim]{Markup.Escape(TaskSnippet)}[/]");
        }

        string output = Output.Trim();
        if (!string.IsNullOrEmpty(output))
        {
            const int maxOutputLength = 1200;
            string displayOutput = output.Length > maxOutputLength
                ? output[..maxOutputLength] + $"\n... (Truncated. Total length: {output.Length} chars)"
                : output;
            sb.Append($"  [white]{Markup.Escape(displayOutput)}[/]");
        }

        return new Markup(sb.ToString().TrimEnd());
    }
}
