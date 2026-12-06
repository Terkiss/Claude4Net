using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;

namespace Claude4Net.Cli.Ui.Input;

public enum ConsoleEventKind
{
    None,
    Key,
    MouseWheelUp,
    MouseWheelDown,
    WindowResized
}

public readonly struct ConsoleInputEvent
{
    public ConsoleEventKind Kind { get; init; }
    public ConsoleKeyInfo KeyInfo { get; init; }
    public int WheelDeltaLines { get; init; }
}

/// <summary>
/// Manages terminal and console input, providing unified support for keyboard events,
/// native mouse wheel scrolling, window resize, and ANSI SGR escape sequences.
/// </summary>
public sealed class ConsoleInputManager : IDisposable
{
    private readonly bool _isWindows;
    private IntPtr _hIn = IntPtr.Zero;
    private uint _originalConsoleMode = 0;
    private bool _modeModified = false;
    private readonly Queue<ConsoleInputEvent> _eventQueue = new();

    public ConsoleInputManager()
    {
        _isWindows = OperatingSystem.IsWindows() && !Console.IsInputRedirected;
    }

    public void Initialize()
    {
        if (_isWindows)
        {
            try
            {
                _hIn = WindowsNative.GetStdHandle(WindowsNative.STD_INPUT_HANDLE);
                if (_hIn != IntPtr.Zero && _hIn != new IntPtr(-1))
                {
                    if (WindowsNative.GetConsoleMode(_hIn, out _originalConsoleMode))
                    {
                        // Enable mouse input and window buffer events, and disable QuickEdit so mouse wheel is delivered
                        uint newMode = (_originalConsoleMode | WindowsNative.ENABLE_MOUSE_INPUT | WindowsNative.ENABLE_EXTENDED_FLAGS | WindowsNative.ENABLE_WINDOW_INPUT)
                                       & ~WindowsNative.ENABLE_QUICK_EDIT_MODE;
                        if (WindowsNative.SetConsoleMode(_hIn, newMode))
                        {
                            _modeModified = true;
                        }
                    }
                }
            }
            catch
            {
                _modeModified = false;
            }
        }
    }

    public bool TryReadEvent(out ConsoleInputEvent inputEvent)
    {
        if (_eventQueue.Count > 0)
        {
            inputEvent = _eventQueue.Dequeue();
            return true;
        }

        if (_isWindows && _modeModified)
        {
            return TryReadWindowsEvent(out inputEvent);
        }

        // Fallback for ANSI or non-Windows input
        if (Console.KeyAvailable)
        {
            var key = Console.ReadKey(true);
            if (key.Key == ConsoleKey.Escape && Console.KeyAvailable)
            {
                if (TryReadAnsiEscapeSequence(out inputEvent))
                {
                    return true;
                }
            }

            inputEvent = new ConsoleInputEvent
            {
                Kind = ConsoleEventKind.Key,
                KeyInfo = key
            };
            return true;
        }

        inputEvent = default;
        return false;
    }

    private bool TryReadWindowsEvent(out ConsoleInputEvent inputEvent)
    {
        inputEvent = default;

        // Drain unhandled events (mouse moves, key releases) in a loop until we either find a valid event or buffer is empty
        while (_eventQueue.Count == 0 && WindowsNative.GetNumberOfConsoleInputEvents(_hIn, out uint numEvents) && numEvents > 0)
        {
            var buffer = new WindowsNative.INPUT_RECORD[Math.Min(numEvents, 64)];
            if (!WindowsNative.ReadConsoleInput(_hIn, buffer, (uint)buffer.Length, out uint eventsRead) || eventsRead == 0)
            {
                break;
            }

            for (int i = 0; i < eventsRead; i++)
            {
                var record = buffer[i];
                if (record.EventType == WindowsNative.MOUSE_EVENT)
                {
                    if ((record.MouseEvent.dwEventFlags & WindowsNative.MOUSE_WHEELED) != 0)
                    {
                        short delta = (short)(record.MouseEvent.dwButtonState >> 16);
                        if (delta > 0)
                        {
                            _eventQueue.Enqueue(new ConsoleInputEvent { Kind = ConsoleEventKind.MouseWheelUp, WheelDeltaLines = 3 });
                        }
                        else if (delta < 0)
                        {
                            _eventQueue.Enqueue(new ConsoleInputEvent { Kind = ConsoleEventKind.MouseWheelDown, WheelDeltaLines = 3 });
                        }
                    }
                }
                else if (record.EventType == WindowsNative.WINDOW_BUFFER_SIZE_EVENT)
                {
                    _eventQueue.Enqueue(new ConsoleInputEvent { Kind = ConsoleEventKind.WindowResized });
                }
                else if (record.EventType == WindowsNative.KEY_EVENT)
                {
                    var keyEvent = record.KeyEvent;
                    if (keyEvent.bKeyDown != 0)
                    {
                        // Ignore standalone modifier key downs
                        if (keyEvent.UnicodeChar == '\0' && (keyEvent.wVirtualKeyCode is 16 or 17 or 18 or 20 or 144 or 145))
                        {
                            continue;
                        }

                        bool shift = (keyEvent.dwControlKeyState & WindowsNative.SHIFT_PRESSED) != 0;
                        bool alt = (keyEvent.dwControlKeyState & (WindowsNative.LEFT_ALT_PRESSED | WindowsNative.RIGHT_ALT_PRESSED)) != 0;
                        bool ctrl = (keyEvent.dwControlKeyState & (WindowsNative.LEFT_CTRL_PRESSED | WindowsNative.RIGHT_CTRL_PRESSED)) != 0;

                        var keyInfo = new ConsoleKeyInfo(keyEvent.UnicodeChar, (ConsoleKey)keyEvent.wVirtualKeyCode, shift, alt, ctrl);
                        _eventQueue.Enqueue(new ConsoleInputEvent { Kind = ConsoleEventKind.Key, KeyInfo = keyInfo });
                    }
                }
            }
        }

        if (_eventQueue.Count > 0)
        {
            inputEvent = _eventQueue.Dequeue();
            return true;
        }

        return false;
    }

    private bool TryReadAnsiEscapeSequence(out ConsoleInputEvent inputEvent)
    {
        inputEvent = default;
        var sb = new StringBuilder();
        while (Console.KeyAvailable)
        {
            var next = Console.ReadKey(true);
            sb.Append(next.KeyChar);
            if (next.KeyChar == 'M' || next.KeyChar == 'm' || next.KeyChar == '~')
                break;
        }

        string seq = sb.ToString();
        // SGR Mouse format: [<btn;col;rowM
        if (seq.StartsWith("[<") && (seq.EndsWith("M") || seq.EndsWith("m")))
        {
            string body = seq.Substring(2, seq.Length - 3);
            var parts = body.Split(';');
            if (parts.Length >= 1 && int.TryParse(parts[0], out int btn))
            {
                if (btn == 64)
                {
                    inputEvent = new ConsoleInputEvent { Kind = ConsoleEventKind.MouseWheelUp, WheelDeltaLines = 3 };
                    return true;
                }
                if (btn == 65)
                {
                    inputEvent = new ConsoleInputEvent { Kind = ConsoleEventKind.MouseWheelDown, WheelDeltaLines = 3 };
                    return true;
                }
            }
            return false;
        }

        // PageUp / PageDown escape sequences: [5~ / [6~
        if (seq == "[5~")
        {
            inputEvent = new ConsoleInputEvent { Kind = ConsoleEventKind.Key, KeyInfo = new ConsoleKeyInfo('\0', ConsoleKey.PageUp, false, false, false) };
            return true;
        }
        if (seq == "[6~")
        {
            inputEvent = new ConsoleInputEvent { Kind = ConsoleEventKind.Key, KeyInfo = new ConsoleKeyInfo('\0', ConsoleKey.PageDown, false, false, false) };
            return true;
        }

        inputEvent = new ConsoleInputEvent { Kind = ConsoleEventKind.Key, KeyInfo = new ConsoleKeyInfo('\x1b', ConsoleKey.Escape, false, false, false) };
        foreach (char c in seq)
        {
            _eventQueue.Enqueue(new ConsoleInputEvent
            {
                Kind = ConsoleEventKind.Key,
                KeyInfo = new ConsoleKeyInfo(c, 0, false, false, false)
            });
        }
        return true;
    }

    public void Dispose()
    {
        if (_isWindows && _modeModified && _hIn != IntPtr.Zero)
        {
            try
            {
                WindowsNative.SetConsoleMode(_hIn, _originalConsoleMode);
            }
            catch { }
            _modeModified = false;
        }
    }

    private static class WindowsNative
    {
        public const int STD_INPUT_HANDLE = -10;

        public const uint ENABLE_WINDOW_INPUT = 0x0008;
        public const uint ENABLE_MOUSE_INPUT = 0x0010;
        public const uint ENABLE_QUICK_EDIT_MODE = 0x0040;
        public const uint ENABLE_EXTENDED_FLAGS = 0x0080;

        public const ushort KEY_EVENT = 0x0001;
        public const ushort MOUSE_EVENT = 0x0002;
        public const ushort WINDOW_BUFFER_SIZE_EVENT = 0x0004;

        public const uint MOUSE_WHEELED = 0x0004;

        public const uint RIGHT_ALT_PRESSED = 0x0001;
        public const uint LEFT_ALT_PRESSED = 0x0002;
        public const uint RIGHT_CTRL_PRESSED = 0x0004;
        public const uint LEFT_CTRL_PRESSED = 0x0008;
        public const uint SHIFT_PRESSED = 0x0010;

        [StructLayout(LayoutKind.Explicit)]
        public struct INPUT_RECORD
        {
            [FieldOffset(0)] public ushort EventType;
            [FieldOffset(4)] public KEY_EVENT_RECORD KeyEvent;
            [FieldOffset(4)] public MOUSE_EVENT_RECORD MouseEvent;
            [FieldOffset(4)] public WINDOW_BUFFER_SIZE_RECORD WindowBufferSizeEvent;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct COORD
        {
            public short X;
            public short Y;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct MOUSE_EVENT_RECORD
        {
            public COORD dwMousePosition;
            public uint dwButtonState;
            public uint dwControlKeyState;
            public uint dwEventFlags;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct KEY_EVENT_RECORD
        {
            public int bKeyDown;
            public ushort wRepeatCount;
            public ushort wVirtualKeyCode;
            public ushort wVirtualScanCode;
            public char UnicodeChar;
            public uint dwControlKeyState;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct WINDOW_BUFFER_SIZE_RECORD
        {
            public COORD dwSize;
        }

        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern IntPtr GetStdHandle(int nStdHandle);

        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern bool GetConsoleMode(IntPtr hConsoleHandle, out uint lpMode);

        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern bool SetConsoleMode(IntPtr hConsoleHandle, uint dwMode);

        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        public static extern bool ReadConsoleInput(IntPtr hConsoleInput, [Out] INPUT_RECORD[] lpBuffer, uint nLength, out uint lpNumberOfEventsRead);

        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern bool GetNumberOfConsoleInputEvents(IntPtr hConsoleInput, out uint lpcNumberOfEvents);
    }
}
