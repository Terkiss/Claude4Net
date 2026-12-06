using System;
using System.Collections.Generic;
using System.Text;

namespace Claude4Net.Cli.Ui.Rendering;

/// <summary>
/// Interface for low-level terminal frame rendering.
/// </summary>
public interface ILumenTerminalRenderer
{
    /// <summary>
    /// Renders a frame to the terminal.
    /// </summary>
    void Render(LumenFrame frame);

    /// <summary>
    /// Prepares the terminal for rendering (e.g., hiding cursor).
    /// </summary>
    void Setup();

    /// <summary>
    /// Restores terminal state (e.g., showing cursor).
    /// </summary>
    void Cleanup();

    /// <summary>
    /// Resets internal coordinate tracking (e.g., after Console.Clear or resize).
    /// </summary>
    void Reset();
}

/// <summary>
/// ANSI-based terminal renderer for Lumen frames.
/// </summary>
public sealed class LumenTerminalRenderer(System.IO.TextWriter? writer = null) : ILumenTerminalRenderer
{
    private readonly System.IO.TextWriter _writer = writer ?? Console.Out;
    private readonly object _renderLock = new();
    private bool _isSetup = false;
    private int _lastLineCount = 0;

    /// <summary>
    /// Gets or sets whether the output is redirected, disabling ANSI control sequences.
    /// </summary>
    public bool IsRedirected { get; set; } = Console.IsOutputRedirected;

    public void Setup()
    {
        lock (_renderLock)
        {
            if (_isSetup || IsRedirected) return;

            // Initial setup for the terminal session
            _writer.Write("\x1b[?25l"); // Hide cursor as baseline
            _writer.Write("\x1b[?1000h\x1b[?1006h"); // Enable SGR mouse tracking for wheel scrolling
            _isSetup = true;
        }
    }

    public void Cleanup()
    {
        lock (_renderLock)
        {
            if (!_isSetup || IsRedirected) return;
            // Restore terminal state at the end of session
            _writer.Write("\x1b[?1006l\x1b[?1000l"); // Disable SGR mouse tracking
            _writer.Write("\x1b[?25h"); // Ensure cursor is visible
            _isSetup = false;
            _lastLineCount = 0;
        }
    }

    public void Reset()
    {
        lock (_renderLock)
        {
            _lastLineCount = 0;
        }
    }

    public void Render(LumenFrame frame)
    {
        lock (_renderLock)
        {
            if (IsRedirected)
            {
                RenderFallback(frame);
                return;
            }

            Setup();

            // Single atomic buffer collects all ANSI sequences to eliminate tearing and intermediate flicker
            var sb = new StringBuilder();

            // 0. Hide cursor at the start of every render to prevent flickering during repaint
            sb.Append("\x1b[?25l");

            // 1. Move cursor back to the start of the UI region
            if (_lastLineCount > 1)
            {
                sb.Append($"\x1b[{_lastLineCount - 1}A\r");
            }
            else if (_lastLineCount == 1)
            {
                sb.Append("\r");
            }

            // 2. Render all lines with width clamp guard to prevent physical terminal auto-wrapping
            for (int i = 0; i < frame.Lines.Count; i++)
            {
                // \x1b[2K: Clear entire line, \r: move to start of line
                sb.Append("\r\x1b[2K");
                string text = frame.Lines[i].Text;
                if (frame.Width > 0)
                {
                    int displayWidth = TerminalText.DisplayWidth(text);
                    if (displayWidth >= frame.Width)
                    {
                        // Clamp to frame.Width - 1 so rightmost console margin is never breached,
                        // eliminating unexpected auto-wrap that pushes vertical lines down.
                        text = TerminalText.TruncateByDisplayWidth(text, frame.Width - 1, "");
                    }
                }
                sb.Append(text);

                // Only add newline if it's not the last line to prevent terminal scrolling
                if (i < frame.Lines.Count - 1)
                {
                    sb.Append("\r\n");
                }
            }

            // 3. Position Cursor to target
            int targetTop = Math.Clamp(frame.Cursor.Top, 0, Math.Max(0, frame.Lines.Count - 1));
            int moveUp = (frame.Lines.Count - 1) - targetTop;
            if (moveUp > 0)
            {
                sb.Append($"\x1b[{moveUp}A");
            }
            else if (moveUp < 0)
            {
                sb.Append($"\x1b[{Math.Abs(moveUp)}B");
            }

            if (frame.Cursor.Left > 0)
            {
                sb.Append($"\x1b[{frame.Cursor.Left + 1}G");
            }
            else
            {
                sb.Append("\r");
            }

            // 4. Restore Cursor Visibility based on frame state
            if (frame.Cursor.Visible)
            {
                sb.Append("\x1b[?25h");
            }
            else
            {
                sb.Append("\x1b[?25l");
            }

            try
            {
                // Atomic write of the entire frame pass
                _writer.Write(sb.ToString());
                _writer.Flush();
                _lastLineCount = frame.Lines.Count;
            }
            finally
            {
                // Safety net if writer threw during write
                if (frame.Cursor.Visible)
                {
                    try { _writer.Write("\x1b[?25h"); } catch { }
                }
            }
        }
    }

    private void RenderFallback(LumenFrame frame)
    {
        var sb = new StringBuilder();
        foreach (var line in frame.Lines)
        {
            sb.AppendLine(line.Text);
        }
        _writer.Write(sb.ToString());
    }
}
