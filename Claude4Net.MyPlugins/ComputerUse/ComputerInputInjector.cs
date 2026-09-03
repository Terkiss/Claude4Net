using System.Runtime.InteropServices;

namespace Claude4Net.MyPlugins.ComputerUse;

internal static class ComputerInputInjector
{
    private const uint InputMouse = 0;
    private const uint InputKeyboard = 1;
    private const uint MouseEventLeftDown = 0x0002;
    private const uint MouseEventLeftUp = 0x0004;
    private const uint MouseEventRightDown = 0x0008;
    private const uint MouseEventRightUp = 0x0010;
    private const uint MouseEventMiddleDown = 0x0020;
    private const uint MouseEventMiddleUp = 0x0040;
    private const uint MouseEventWheel = 0x0800;
    private const uint KeyEventKeyUp = 0x0002;
    private const uint KeyEventUnicode = 0x0004;
    private const uint WHeelDelta = 120;

    private static readonly Dictionary<string, ushort> NamedKeys = new(StringComparer.OrdinalIgnoreCase)
    {
        ["backspace"] = 0x08, ["tab"] = 0x09, ["enter"] = 0x0D, ["return"] = 0x0D,
        ["shift"] = 0x10, ["ctrl"] = 0x11, ["control"] = 0x11, ["alt"] = 0x12,
        ["pause"] = 0x13, ["capslock"] = 0x14, ["escape"] = 0x1B, ["esc"] = 0x1B,
        ["space"] = 0x20, ["pageup"] = 0x21, ["pagedown"] = 0x22, ["end"] = 0x23,
        ["home"] = 0x24, ["left"] = 0x25, ["up"] = 0x26, ["right"] = 0x27,
        ["down"] = 0x28, ["insert"] = 0x2D, ["delete"] = 0x2E,
        ["win"] = 0x5B, ["windows"] = 0x5B, ["command"] = 0x5B
    };

    internal static (int X, int Y) GetMousePosition()
    {
        return GetCursorPos(out var point) ? (point.X, point.Y) : throw new InvalidOperationException("Unable to read cursor position.");
    }

    internal static void MoveMouse(int x, int y, int durationMs, CancellationToken cancellationToken)
    {
        var start = GetMousePosition();
        int duration = Math.Clamp(durationMs, 0, 2000);
        int steps = duration == 0 ? 1 : Math.Clamp(duration / 12, 1, 160);
        for (int step = 1; step <= steps; step++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            double t = step / (double)steps;
            double eased = t * t * (3 - (2 * t));
            _ = SetCursorPos((int)Math.Round(start.X + ((x - start.X) * eased)),
                (int)Math.Round(start.Y + ((y - start.Y) * eased)));
            if (duration > 0) Thread.Sleep(Math.Max(1, duration / steps));
        }
    }

    internal static void Click(string button, int clicks)
    {
        if (clicks is < 1 or > 10) throw new ArgumentOutOfRangeException(nameof(clicks));
        (uint down, uint up) = button.ToLowerInvariant() switch
        {
            "left" => (MouseEventLeftDown, MouseEventLeftUp),
            "right" => (MouseEventRightDown, MouseEventRightUp),
            "middle" => (MouseEventMiddleDown, MouseEventMiddleUp),
            _ => throw new ArgumentException("button must be left, right, or middle", nameof(button))
        };
        for (int i = 0; i < clicks; i++)
        {
            mouse_event(down, 0, 0, 0, UIntPtr.Zero);
            mouse_event(up, 0, 0, 0, UIntPtr.Zero);
            if (i + 1 < clicks) Thread.Sleep(30);
        }
    }

    internal static void Scroll(int delta)
    {
        if (delta == 0) return;
        mouse_event(MouseEventWheel, 0, 0, unchecked((uint)(delta * (int)WHeelDelta)), UIntPtr.Zero);
    }

    internal static void SendKeyChord(IReadOnlyList<string> keys)
    {
        if (keys.Count == 0 || keys.Count > 8) throw new ArgumentException("keys must contain 1 to 8 key names", nameof(keys));
        var virtualKeys = keys.Select(ResolveVirtualKey).ToArray();
        foreach (var key in virtualKeys.Take(virtualKeys.Length - 1)) SendVirtualKey(key, keyUp: false);
        SendVirtualKey(virtualKeys[^1], keyUp: false);
        SendVirtualKey(virtualKeys[^1], keyUp: true);
        foreach (var key in virtualKeys.Reverse().Skip(1)) SendVirtualKey(key, keyUp: true);
    }

    internal static void TypeText(string text, CancellationToken cancellationToken)
    {
        if (text.Length > 4000) throw new ArgumentException("text is limited to 4000 characters", nameof(text));
        foreach (char character in text)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var input = new INPUT
            {
                Type = InputKeyboard,
                Keyboard = new KEYBDINPUT { Scan = character, Flags = KeyEventUnicode }
            };
            SendInput(1, new[] { input }, Marshal.SizeOf<INPUT>());
            var keyUp = input.Keyboard;
            keyUp.Flags = KeyEventUnicode | KeyEventKeyUp;
            input.Keyboard = keyUp;
            SendInput(1, new[] { input }, Marshal.SizeOf<INPUT>());
        }
    }

    private static ushort ResolveVirtualKey(string key)
    {
        if (string.IsNullOrWhiteSpace(key)) throw new ArgumentException("key cannot be empty", nameof(key));
        if (NamedKeys.TryGetValue(key, out var named)) return named;
        if (key.Length == 1)
        {
            short resolved = VkKeyScan(key[0]);
            if (resolved != -1) return (ushort)(resolved & 0xFF);
        }
        if (key.Length > 1 && key[0] is 'F' or 'f' && int.TryParse(key[1..], out int function) && function is >= 1 and <= 24)
            return (ushort)(0x70 + function - 1);
        throw new ArgumentException($"Unsupported key '{key}'.", nameof(key));
    }

    private static void SendVirtualKey(ushort key, bool keyUp)
    {
        var input = new INPUT
        {
            Type = InputKeyboard,
            Keyboard = new KEYBDINPUT { VirtualKey = key, Flags = keyUp ? KeyEventKeyUp : 0 }
        };
        if (SendInput(1, new[] { input }, Marshal.SizeOf<INPUT>()) != 1)
            throw new InvalidOperationException("Windows rejected the keyboard input.");
    }

    [DllImport("user32.dll")] private static extern bool GetCursorPos(out POINT point);
    [DllImport("user32.dll")] private static extern bool SetCursorPos(int x, int y);
    [DllImport("user32.dll")] private static extern void mouse_event(uint flags, uint dx, uint dy, uint data, UIntPtr extraInfo);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern short VkKeyScan(char character);
    [DllImport("user32.dll", SetLastError = true)] private static extern uint SendInput(uint count, INPUT[] inputs, int size);

    [StructLayout(LayoutKind.Sequential)] private readonly struct POINT { internal readonly int X; internal readonly int Y; }
    [StructLayout(LayoutKind.Sequential)] private struct INPUT
    {
        internal uint Type;
        internal INPUT_UNION Data;

        internal MOUSEINPUT Mouse { readonly get => Data.Mouse; set => Data.Mouse = value; }
        internal KEYBDINPUT Keyboard { readonly get => Data.Keyboard; set => Data.Keyboard = value; }
    }

    [StructLayout(LayoutKind.Explicit)] private struct INPUT_UNION
    {
        [FieldOffset(0)] internal MOUSEINPUT Mouse;
        [FieldOffset(0)] internal KEYBDINPUT Keyboard;
        [FieldOffset(0)] internal HARDWAREINPUT Hardware;
    }
    [StructLayout(LayoutKind.Sequential)] private struct MOUSEINPUT { internal int X, Y; internal uint MouseData, Flags, Time; internal UIntPtr ExtraInfo; }
    [StructLayout(LayoutKind.Sequential)] private struct KEYBDINPUT { internal ushort VirtualKey, Scan; internal uint Flags, Time; internal UIntPtr ExtraInfo; }
    [StructLayout(LayoutKind.Sequential)] private struct HARDWAREINPUT { internal uint Msg, ParamL, ParamH; }
}
