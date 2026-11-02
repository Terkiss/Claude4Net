using System.Diagnostics;
using System.Runtime.InteropServices;
using FlaUI.Core.AutomationElements;
using FlaUI.Core.Definitions;


namespace Claude4Net.MyPlugins.ComputerUse.Terkirdo;

public static class InputInjector
{
    private static bool TestEnvFlagEnabled(string name)
    {
        var value = Environment.GetEnvironmentVariable(name);
        if (string.IsNullOrWhiteSpace(value)) return false;
        var normalized = value.Trim().ToLowerInvariant();
        return normalized is "1" or "true" or "yes" or "on";
    }

    public static NativeMethods.POINT? GetScreenPoint(Frame? localFrame, Frame? windowBounds)
    {
        if (localFrame == null || windowBounds == null) return null;
        return new NativeMethods.POINT
        {
            X = (int)Math.Round(windowBounds.X + localFrame.X + (localFrame.Width / 2.0)),
            Y = (int)Math.Round(windowBounds.Y + localFrame.Y + (localFrame.Height / 2.0))
        };
    }

    public static bool TryPreferredClick(AutomationElement element)
    {
        try
        {
            var invoke = element.Patterns.Invoke.PatternOrDefault;
            if (invoke != null)
            {
                invoke.Invoke();
                return true;
            }

            var selection = element.Patterns.SelectionItem.PatternOrDefault;
            if (selection != null)
            {
                selection.Select();
                return true;
            }

            var toggle = element.Patterns.Toggle.PatternOrDefault;
            if (toggle != null)
            {
                toggle.Toggle();
                return true;
            }
        }
        catch
        {
            // Ignore and fall back
        }
        return false;
    }

    public static void SendMouseClick(IntPtr hwnd, int screenX, int screenY, string button, int count)
    {
        var point = new NativeMethods.POINT { X = screenX, Y = screenY };
        NativeMethods.ScreenToClient(hwnd, ref point);
        var lParam = NativeMethods.ConvertToLParam(point.X, point.Y);

        uint down = NativeMethods.WM_LBUTTONDOWN;
        uint up = NativeMethods.WM_LBUTTONUP;
        var downFlag = new IntPtr(0x0001);

        if (string.Equals(button, "right", StringComparison.OrdinalIgnoreCase))
        {
            down = NativeMethods.WM_RBUTTONDOWN;
            up = NativeMethods.WM_RBUTTONUP;
            downFlag = new IntPtr(0x0002);
        }
        else if (string.Equals(button, "middle", StringComparison.OrdinalIgnoreCase))
        {
            down = NativeMethods.WM_MBUTTONDOWN;
            up = NativeMethods.WM_MBUTTONUP;
            downFlag = new IntPtr(0x0010);
        }

        int repeat = Math.Max(1, count);
        for (int i = 0; i < repeat; i++)
        {
            NativeMethods.PostMessage(hwnd, NativeMethods.WM_MOUSEMOVE, IntPtr.Zero, lParam);
            NativeMethods.PostMessage(hwnd, down, downFlag, lParam);
            Thread.Sleep(35);
            NativeMethods.PostMessage(hwnd, up, IntPtr.Zero, lParam);
            Thread.Sleep(50);
        }
    }

    public static void SendGlobalClick(int screenX, int screenY, string button, int count)
    {
        int screenWidth = NativeMethods.GetSystemMetrics(NativeMethods.SM_CXSCREEN);
        int screenHeight = NativeMethods.GetSystemMetrics(NativeMethods.SM_CYSCREEN);
        if (screenWidth <= 0) screenWidth = 1920;
        if (screenHeight <= 0) screenHeight = 1080;

        int normX = (int)Math.Round(screenX * 65535.0 / (screenWidth - 1));
        int normY = (int)Math.Round(screenY * 65535.0 / (screenHeight - 1));

        uint downFlag = NativeMethods.MOUSEEVENTF_LEFTDOWN;
        uint upFlag = NativeMethods.MOUSEEVENTF_LEFTUP;
        if (string.Equals(button, "right", StringComparison.OrdinalIgnoreCase))
        {
            downFlag = NativeMethods.MOUSEEVENTF_RIGHTDOWN;
            upFlag = NativeMethods.MOUSEEVENTF_RIGHTUP;
        }
        else if (string.Equals(button, "middle", StringComparison.OrdinalIgnoreCase))
        {
            downFlag = NativeMethods.MOUSEEVENTF_MIDDLEDOWN;
            upFlag = NativeMethods.MOUSEEVENTF_MIDDLEUP;
        }

        int repeat = Math.Max(1, count);
        for (int i = 0; i < repeat; i++)
        {
            var moveInput = new NativeMethods.INPUT
            {
                type = NativeMethods.INPUT_MOUSE,
                u = new NativeMethods.InputUnion
                {
                    mi = new NativeMethods.MOUSEINPUT
                    {
                        dx = normX,
                        dy = normY,
                        dwFlags = NativeMethods.MOUSEEVENTF_MOVE | NativeMethods.MOUSEEVENTF_ABSOLUTE
                    }
                }
            };

            var downInput = new NativeMethods.INPUT
            {
                type = NativeMethods.INPUT_MOUSE,
                u = new NativeMethods.InputUnion
                {
                    mi = new NativeMethods.MOUSEINPUT
                    {
                        dx = normX,
                        dy = normY,
                        dwFlags = downFlag
                    }
                }
            };

            var upInput = new NativeMethods.INPUT
            {
                type = NativeMethods.INPUT_MOUSE,
                u = new NativeMethods.InputUnion
                {
                    mi = new NativeMethods.MOUSEINPUT
                    {
                        dx = normX,
                        dy = normY,
                        dwFlags = upFlag
                    }
                }
            };

            NativeMethods.SendInput(1, [moveInput], Marshal.SizeOf<NativeMethods.INPUT>());
            Thread.Sleep(20);
            NativeMethods.SendInput(1, [downInput], Marshal.SizeOf<NativeMethods.INPUT>());
            Thread.Sleep(35);
            NativeMethods.SendInput(1, [upInput], Marshal.SizeOf<NativeMethods.INPUT>());
            Thread.Sleep(50);
        }
    }

    public static void Click(
        IntPtr hwnd,
        Frame? windowBounds,
        ElementRecord? elementRecord,
        double? x,
        double? y,
        int clickCount,
        string mouseButton,
        string clickMethod,
        AutomationElement? automationElement)
    {
        string method = string.IsNullOrWhiteSpace(clickMethod) ? "auto" : clickMethod.Trim().ToLowerInvariant();

        if (method == "accessibility")
        {
            if (automationElement == null)
            {
                throw new InvalidOperationException("click_method 'accessibility' requires element_index");
            }
            if (string.Equals(mouseButton, "right", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(mouseButton, "middle", StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException($"click_method 'accessibility' does not support mouse_button '{mouseButton}'");
            }
            if (!TryPreferredClick(automationElement))
            {
                throw new InvalidOperationException("click_method 'accessibility' could not click the requested element");
            }
            return;
        }

        if (method == "sky_click")
        {
            throw new NotSupportedException("click_method 'sky_click' is not supported on Windows");
        }

        NativeMethods.POINT point;
        if (elementRecord?.Frame != null && windowBounds != null)
        {
            var p = GetScreenPoint(elementRecord.Frame, windowBounds);
            point = p ?? new NativeMethods.POINT { X = (int)Math.Round(windowBounds.X + (x ?? 0)), Y = (int)Math.Round(windowBounds.Y + (y ?? 0)) };
        }
        else if (windowBounds != null && x.HasValue && y.HasValue)
        {
            point = new NativeMethods.POINT
            {
                X = (int)Math.Round(windowBounds.X + x.Value),
                Y = (int)Math.Round(windowBounds.Y + y.Value)
            };
        }
        else if (x.HasValue && y.HasValue)
        {
            point = new NativeMethods.POINT
            {
                X = (int)Math.Round(x.Value),
                Y = (int)Math.Round(y.Value)
            };
        }
        else
        {
            throw new InvalidOperationException("click requires either element_index or x/y coordinates");
        }

        if (method == "global")
        {
            SendGlobalClick(point.X, point.Y, mouseButton, clickCount);
            return;
        }

        if (method == "app_post")
        {
            SendMouseClick(hwnd, point.X, point.Y, mouseButton, clickCount);
            return;
        }

        if (method == "auto")
        {
            bool handled = false;
            if (automationElement != null &&
                !string.Equals(mouseButton, "right", StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(mouseButton, "middle", StringComparison.OrdinalIgnoreCase))
            {
                handled = TryPreferredClick(automationElement);
            }

            if (!handled)
            {
                SendMouseClick(hwnd, point.X, point.Y, mouseButton, clickCount);
            }
            return;
        }

        throw new InvalidOperationException($"Invalid click_method '{clickMethod}'");
    }

    public static void PerformSecondaryAction(AutomationElement element, string action, int elementIndex)
    {
        string normalized = action.Trim().ToLowerInvariant();
        switch (normalized)
        {
            case "invoke":
                var invoke = element.Patterns.Invoke.PatternOrDefault;
                if (invoke != null) { invoke.Invoke(); return; }
                break;
            case "toggle":
                var toggle = element.Patterns.Toggle.PatternOrDefault;
                if (toggle != null) { toggle.Toggle(); return; }
                break;
            case "select":
                var select = element.Patterns.SelectionItem.PatternOrDefault;
                if (select != null) { select.Select(); return; }
                break;
            case "expand":
                var expand = element.Patterns.ExpandCollapse.PatternOrDefault;
                if (expand != null) { expand.Expand(); return; }
                break;
            case "collapse":
                var collapse = element.Patterns.ExpandCollapse.PatternOrDefault;
                if (collapse != null) { collapse.Collapse(); return; }
                break;
            case "scrollintoview":
                var scrollItem = element.Patterns.ScrollItem.PatternOrDefault;
                if (scrollItem != null) { scrollItem.ScrollIntoView(); return; }
                break;
            case "setfocus":
                if (!TestEnvFlagEnabled("OPEN_COMPUTER_USE_WINDOWS_ALLOW_FOCUS_ACTIONS"))
                {
                    throw new InvalidOperationException("SetFocus is disabled by default to avoid stealing user focus; set OPEN_COMPUTER_USE_WINDOWS_ALLOW_FOCUS_ACTIONS=1 to enable it.");
                }
                element.Focus();
                return;
        }

        throw new InvalidOperationException($"{action} is not a valid secondary action for {elementIndex}");
    }

    public static bool InvokeScroll(AutomationElement? element, string direction, double pages)
    {
        if (element == null) return false;
        try
        {
            var scroll = element.Patterns.Scroll.PatternOrDefault;
            if (scroll == null) return false;

            var horizontal = ScrollAmount.NoAmount;
            var vertical = ScrollAmount.NoAmount;

            switch (direction.ToLowerInvariant())
            {
                case "up":
                    vertical = ScrollAmount.LargeDecrement;
                    break;
                case "down":
                    vertical = ScrollAmount.LargeIncrement;
                    break;
                case "left":
                    horizontal = ScrollAmount.LargeDecrement;
                    break;
                case "right":
                    horizontal = ScrollAmount.LargeIncrement;
                    break;
            }

            int repeat = Math.Max(1, (int)Math.Ceiling(pages));
            for (int i = 0; i < repeat; i++)
            {
                scroll.Scroll(horizontal, vertical);
                Thread.Sleep(40);
            }
            return true;
        }
        catch
        {
            return false;
        }
    }

    public static void SendScroll(IntPtr hwnd, int screenX, int screenY, string direction, double pages)
    {
        var point = new NativeMethods.POINT { X = screenX, Y = screenY };
        NativeMethods.ScreenToClient(hwnd, ref point);
        var lParam = NativeMethods.ConvertToLParam(point.X, point.Y);

        int delta = (int)Math.Round(120 * pages);
        uint message = NativeMethods.WM_MOUSEWHEEL;

        if (direction.Equals("down", StringComparison.OrdinalIgnoreCase) ||
            direction.Equals("right", StringComparison.OrdinalIgnoreCase))
        {
            delta = -delta;
        }

        if (direction.Equals("left", StringComparison.OrdinalIgnoreCase) ||
            direction.Equals("right", StringComparison.OrdinalIgnoreCase))
        {
            message = NativeMethods.WM_MOUSEHWHEEL;
        }

        NativeMethods.PostMessage(hwnd, message, NativeMethods.ConvertToWheelWParam(delta), lParam);
    }

    public static void SendDrag(IntPtr hwnd, int fromX, int fromY, int toX, int toY)
    {
        var start = new NativeMethods.POINT { X = fromX, Y = fromY };
        NativeMethods.ScreenToClient(hwnd, ref start);
        var end = new NativeMethods.POINT { X = toX, Y = toY };
        NativeMethods.ScreenToClient(hwnd, ref end);

        int steps = 12;
        var startParam = NativeMethods.ConvertToLParam(start.X, start.Y);
        NativeMethods.PostMessage(hwnd, NativeMethods.WM_MOUSEMOVE, IntPtr.Zero, startParam);
        NativeMethods.PostMessage(hwnd, NativeMethods.WM_LBUTTONDOWN, new IntPtr(1), startParam);

        for (int i = 1; i <= steps; i++)
        {
            int x = (int)Math.Round(start.X + ((end.X - start.X) * i / (double)steps));
            int y = (int)Math.Round(start.Y + ((end.Y - start.Y) * i / (double)steps));
            NativeMethods.PostMessage(hwnd, NativeMethods.WM_MOUSEMOVE, new IntPtr(1), NativeMethods.ConvertToLParam(x, y));
            Thread.Sleep(20);
        }

        NativeMethods.PostMessage(hwnd, NativeMethods.WM_LBUTTONUP, IntPtr.Zero, NativeMethods.ConvertToLParam(end.X, end.Y));
    }

    public static void SendText(IntPtr hwnd, string text)
    {
        foreach (char c in text)
        {
            NativeMethods.PostMessage(hwnd, NativeMethods.WM_CHAR, new IntPtr((int)c), IntPtr.Zero);
            Thread.Sleep(8);
        }
    }

    public static bool SendTextToEditHandle(IntPtr hwnd, string text, AutomationElement? element)
    {
        if (hwnd == IntPtr.Zero) return false;

        try
        {
            NativeMethods.SendMessage(hwnd, NativeMethods.EM_SETSEL, new IntPtr(-1), new IntPtr(-1));
            NativeMethods.SendMessage(hwnd, NativeMethods.EM_REPLACESEL, new IntPtr(1), text);
            return true;
        }
        catch
        {
            // Try WM_SETTEXT
        }

        try
        {
            string current = "";
            if (element != null)
            {
                var valPattern = element.Patterns.Value.PatternOrDefault;
                if (valPattern != null) current = valPattern.Value.Value ?? "";
            }
            NativeMethods.SendMessage(hwnd, NativeMethods.WM_SETTEXT, IntPtr.Zero, current + text);
            return true;
        }
        catch
        {
            return false;
        }
    }

    public static int GetVirtualKey(string key)
    {
        string normalized = key.ToLowerInvariant().Trim();
        var map = new Dictionary<string, int>
        {
            ["return"] = 0x0D, ["enter"] = 0x0D, ["tab"] = 0x09, ["escape"] = 0x1B, ["esc"] = 0x1B,
            ["backspace"] = 0x08, ["back_space"] = 0x08, ["delete"] = 0x2E, ["space"] = 0x20,
            ["left"] = 0x25, ["up"] = 0x26, ["right"] = 0x27, ["down"] = 0x28,
            ["home"] = 0x24, ["end"] = 0x23, ["page_up"] = 0x21, ["prior"] = 0x21, ["page_down"] = 0x22, ["next"] = 0x22
        };

        if (map.TryGetValue(normalized, out int mapped))
        {
            return mapped;
        }

        if (System.Text.RegularExpressions.Regex.IsMatch(normalized, @"^f([1-9]|1[0-2])$"))
        {
            int fNum = int.Parse(normalized[1..]);
            return 0x70 + fNum - 1;
        }

        if (System.Text.RegularExpressions.Regex.IsMatch(normalized, @"^kp_([0-9])$"))
        {
            int kpNum = int.Parse(normalized[3..]);
            return 0x60 + kpNum;
        }

        if (normalized.Length == 1)
        {
            char c = char.ToUpperInvariant(normalized[0]);
            if ((c >= '0' && c <= '9') || (c >= 'A' && c <= 'Z'))
            {
                return (int)c;
            }
        }

        throw new ArgumentException($"Unsupported key: {key}");
    }

    public static void SendKey(IntPtr hwnd, string key)
    {
        var parts = key.Split('+');
        string mainKey = parts[^1];
        var modifiers = new List<int>();

        for (int i = 0; i < parts.Length - 1; i++)
        {
            switch (parts[i].ToLowerInvariant().Trim())
            {
                case "ctrl":
                case "control":
                    modifiers.Add(0x11);
                    break;
                case "shift":
                    modifiers.Add(0x10);
                    break;
                case "alt":
                    modifiers.Add(0x12);
                    break;
                case "super":
                case "win":
                case "cmd":
                    modifiers.Add(0x5B);
                    break;
            }
        }

        foreach (int modifier in modifiers)
        {
            NativeMethods.PostMessage(hwnd, NativeMethods.WM_KEYDOWN, new IntPtr(modifier), IntPtr.Zero);
        }

        int vk = GetVirtualKey(mainKey);
        NativeMethods.PostMessage(hwnd, NativeMethods.WM_KEYDOWN, new IntPtr(vk), IntPtr.Zero);
        Thread.Sleep(25);
        NativeMethods.PostMessage(hwnd, NativeMethods.WM_KEYUP, new IntPtr(vk), IntPtr.Zero);

        modifiers.Reverse();
        foreach (int modifier in modifiers)
        {
            NativeMethods.PostMessage(hwnd, NativeMethods.WM_KEYUP, new IntPtr(modifier), IntPtr.Zero);
        }
    }

    public static void SetValue(AutomationElement? element, string value, int elementIndex)
    {
        if (element == null)
        {
            throw new InvalidOperationException($"unknown element_index '{elementIndex}'");
        }

        var valPattern = element.Patterns.Value.PatternOrDefault;
        if (valPattern == null)
        {
            throw new InvalidOperationException("Cannot set a value for an element that is not settable");
        }

        valPattern.SetValue(value);
    }
}
