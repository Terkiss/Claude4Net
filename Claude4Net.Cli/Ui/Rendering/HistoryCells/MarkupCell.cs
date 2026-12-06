using Spectre.Console;
using Spectre.Console.Rendering;

namespace Claude4Net.Cli.Ui.Rendering.HistoryCells;

/// <summary>
/// A history cell that renders Spectre.Console markup without escaping it.
/// SECURITY: This MUST ONLY be used for [bold]trusted command markup only[/].
/// Untrusted user input or LLM responses should be escaped or handled by other cells.
/// </summary>
public class MarkupCell(string markup) : HistoryCell
{
    public string MarkupText { get; } = markup;

    public override string ToPlainText()
    {
        try
        {
            return Markup.Remove(MarkupText);
        }
        catch
        {
            return MarkupText;
        }
    }

    public override IRenderable GetRenderable()
    {
        // Trusted markup from internal commands, with graceful fallback for malformed tags
        try
        {
            return new Markup(MarkupText);
        }
        catch
        {
            return new Text(MarkupText);
        }
    }
}
