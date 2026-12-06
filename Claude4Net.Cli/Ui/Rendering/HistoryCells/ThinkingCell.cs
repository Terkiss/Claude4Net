using System;
using System.Text;
using Spectre.Console;
using Spectre.Console.Rendering;

namespace Claude4Net.Cli.Ui.Rendering.HistoryCells;

public class ThinkingCell(string? initialThought = null) : HistoryCell
{
    private readonly StringBuilder _buffer = new(initialThought ?? string.Empty);

    public string Content => _buffer.ToString();

    public bool IsExpanded { get; set; } = true; // Expanded by default so thinking content is immediately visible
    public bool IsActive { get; set; } = true;

    public override void AppendDelta(string delta)
    {
        _buffer.Append(delta);
    }

    public override string ToPlainText() => $"**{Content}**";

    public override IRenderable GetRenderable()
    {
        var raw = Content;
        var trimmed = string.IsNullOrWhiteSpace(raw) ? string.Empty : raw.Trim();
        var lineCount = string.IsNullOrEmpty(trimmed) ? 0 : trimmed.Split('\n').Length;

        // Parse theme colors safely
        var thinkingColor = LumenTheme.ThinkingColor;

        if (!IsExpanded)
        {
            if (IsActive)
            {
                // Dynamic spinner frame based on current time
                string[] frames = new[] { "⠋", "⠙", "⠹", "⠸", "⠼", "⠴", "⠦", "⠧", "⠇", "⠏" };
                int frameIdx = Math.Abs((int)((DateTime.UtcNow.Ticks / 1000000) % frames.Length));
                return new Markup($"[{thinkingColor}]+ {frames[frameIdx]} Thinking...[/]");
            }
            else
            {
                return new Markup($"[{thinkingColor}]+ Thought ({lineCount} lines) - Press 'T' to expand[/]");
            }
        }

        // Expanded view: formatted as **내용** as requested
        if (IsActive)
        {
            string[] frames = new[] { "⠋", "⠙", "⠹", "⠸", "⠼", "⠴", "⠦", "⠧", "⠇", "⠏" };
            int frameIdx = Math.Abs((int)((DateTime.UtcNow.Ticks / 1000000) % frames.Length));
            if (string.IsNullOrEmpty(trimmed))
            {
                return new Markup($"[{thinkingColor}]+ {frames[frameIdx]} [bold]**Thinking...**[/][/]");
            }
            return new Markup($"[{thinkingColor}]+ {frames[frameIdx]} [bold]**{Markup.Escape(trimmed)}**[/][/]");
        }
        else
        {
            if (string.IsNullOrEmpty(trimmed))
            {
                return new Markup($"[{thinkingColor}][bold]**{Markup.Escape("[사고 완료]")}**[/][/]");
            }
            return new Markup($"[{thinkingColor}][bold]**{Markup.Escape(trimmed)}**[/][/]");
        }
    }
}
