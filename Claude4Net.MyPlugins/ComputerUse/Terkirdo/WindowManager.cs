using System.Diagnostics;


namespace Claude4Net.MyPlugins.ComputerUse.Terkirdo;

public static class WindowManager
{
    public static WindowManagementResult ManageWindow(
        string? app,
        int? pid,
        string action,
        double? x = null,
        double? y = null,
        double? width = null,
        double? height = null)
    {
        if (string.IsNullOrWhiteSpace(action))
        {
            throw new ArgumentException("Action is required for manage_window.");
        }

        if (string.IsNullOrWhiteSpace(app) && (!pid.HasValue || pid.Value <= 0))
        {
            throw new ArgumentException("Either 'app' or 'pid' must be specified for manage_window.");
        }

        Process? proc = null;
        if (pid.HasValue && pid.Value > 0)
        {
            try
            {
                proc = Process.GetProcessById(pid.Value);
            }
            catch { }
        }

        if ((proc == null || GetTargetHwnd(proc) == IntPtr.Zero) && !string.IsNullOrWhiteSpace(app))
        {
            string query = app.Trim();
            string procQuery = query.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? query[..^4] : query;

            // 1. Search top-level window processes first
            var processesWithWindow = Process.GetProcesses()
                .Where(p => GetTargetHwnd(p) != IntPtr.Zero)
                .ToList();

            var match = processesWithWindow.FirstOrDefault(p =>
                string.Equals(p.ProcessName, procQuery, StringComparison.OrdinalIgnoreCase) ||
                string.Equals($"{p.ProcessName}.exe", query, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(p.MainWindowTitle, query, StringComparison.OrdinalIgnoreCase) ||
                p.MainWindowTitle.Contains(query, StringComparison.OrdinalIgnoreCase));

            if (match != null)
            {
                proc = match;
            }
            else if (proc == null)
            {
                var byName = Process.GetProcessesByName(procQuery);
                if (byName.Length > 0)
                {
                    proc = byName.FirstOrDefault(p => GetTargetHwnd(p) != IntPtr.Zero) ?? byName[0];
                }
            }
        }

        if (proc == null)
        {
            throw new ArgumentException($"appNotFound(\"{app ?? pid?.ToString()}\")");
        }

        IntPtr hwnd = GetTargetHwnd(proc);
        if (hwnd == IntPtr.Zero || !NativeMethods.IsWindow(hwnd))
        {
            throw new InvalidOperationException($"Target process '{proc.ProcessName}' (pid {proc.Id}) does not have an active window handle.");
        }

        // Security Guard: Prevent HWND reuse race condition (ABA Problem)
        NativeMethods.GetWindowThreadProcessId(hwnd, out uint windowOwnerPid);
        if (windowOwnerPid != (uint)proc.Id)
        {
            throw new InvalidOperationException(
                $"Security verification failed: HWND {hwnd} is owned by PID {windowOwnerPid}, but expected PID {proc.Id}.");
        }

        string normAction = action.Trim().ToLowerInvariant();
        switch (normAction)
        {
            case "focus":
                BringWindowToForeground(hwnd);
                break;

            case "minimize":
                NativeMethods.ShowWindowAsync(hwnd, NativeMethods.SW_MINIMIZE);
                break;

            case "maximize":
                NativeMethods.ShowWindowAsync(hwnd, NativeMethods.SW_MAXIMIZE);
                break;

            case "restore":
                NativeMethods.ShowWindowAsync(hwnd, NativeMethods.SW_RESTORE);
                break;

            case "move":
                if (!x.HasValue || !y.HasValue)
                {
                    throw new ArgumentException("Action 'move' requires both 'x' and 'y' coordinates.");
                }

                if (NativeMethods.IsZoomed(hwnd) || NativeMethods.IsIconic(hwnd))
                {
                    NativeMethods.ShowWindow(hwnd, NativeMethods.SW_RESTORE);
                    Thread.Sleep(80);
                }

                if (NativeMethods.GetWindowRect(hwnd, out var curRectForMove))
                {
                    int curW = curRectForMove.Right - curRectForMove.Left;
                    int curH = curRectForMove.Bottom - curRectForMove.Top;
                    NativeMethods.SetWindowPos(
                        hwnd,
                        IntPtr.Zero,
                        (int)Math.Round(x.Value),
                        (int)Math.Round(y.Value),
                        curW,
                        curH,
                        NativeMethods.SWP_NOZORDER | NativeMethods.SWP_NOACTIVATE | NativeMethods.SWP_FRAMECHANGED);
                }
                break;

            case "resize":
                if (!width.HasValue || !height.HasValue)
                {
                    throw new ArgumentException("Action 'resize' requires both 'width' and 'height'.");
                }

                if (NativeMethods.IsZoomed(hwnd) || NativeMethods.IsIconic(hwnd))
                {
                    NativeMethods.ShowWindow(hwnd, NativeMethods.SW_RESTORE);
                    Thread.Sleep(80);
                }

                if (NativeMethods.GetWindowRect(hwnd, out var curRectForResize))
                {
                    int targetX = x.HasValue ? (int)Math.Round(x.Value) : curRectForResize.Left;
                    int targetY = y.HasValue ? (int)Math.Round(y.Value) : curRectForResize.Top;
                    NativeMethods.SetWindowPos(
                        hwnd,
                        IntPtr.Zero,
                        targetX,
                        targetY,
                        (int)Math.Round(width.Value),
                        (int)Math.Round(height.Value),
                        NativeMethods.SWP_NOZORDER | NativeMethods.SWP_NOACTIVATE | NativeMethods.SWP_FRAMECHANGED);
                }
                break;

            default:
                throw new ArgumentException(
                    $"Unsupported window action '{action}'. Valid actions are: focus, minimize, maximize, restore, move, resize.");
        }

        Thread.Sleep(120);

        Frame bounds;
        if (NativeMethods.GetWindowRect(hwnd, out var finalRect))
        {
            bounds = new Frame(
                finalRect.Left,
                finalRect.Top,
                finalRect.Right - finalRect.Left,
                finalRect.Bottom - finalRect.Top);
        }
        else
        {
            bounds = new Frame(x ?? 0, y ?? 0, width ?? 0, height ?? 0);
        }

        return new WindowManagementResult
        {
            App = proc.ProcessName,
            PID = proc.Id,
            Action = normAction,
            Bounds = bounds
        };
    }

    private static void BringWindowToForeground(IntPtr hwnd)
    {
        IntPtr fgWnd = NativeMethods.GetForegroundWindow();
        uint curThreadId = NativeMethods.GetCurrentThreadId();
        uint fgThreadId = fgWnd != IntPtr.Zero ? NativeMethods.GetWindowThreadProcessId(fgWnd, out _) : 0;
        uint targetThreadId = NativeMethods.GetWindowThreadProcessId(hwnd, out _);

        bool attachedToFg = false;
        bool attachedToTarget = false;

        try
        {
            if (fgThreadId != 0 && fgThreadId != curThreadId)
            {
                attachedToFg = NativeMethods.AttachThreadInput(curThreadId, fgThreadId, true);
            }

            if (targetThreadId != 0 && targetThreadId != curThreadId)
            {
                attachedToTarget = NativeMethods.AttachThreadInput(curThreadId, targetThreadId, true);
            }

            if (NativeMethods.IsIconic(hwnd))
            {
                NativeMethods.ShowWindow(hwnd, NativeMethods.SW_RESTORE);
            }
            else
            {
                NativeMethods.ShowWindow(hwnd, NativeMethods.SW_SHOW);
            }

            NativeMethods.SetForegroundWindow(hwnd);
            NativeMethods.BringWindowToTop(hwnd);
        }
        finally
        {
            if (attachedToFg)
            {
                NativeMethods.AttachThreadInput(curThreadId, fgThreadId, false);
            }
            if (attachedToTarget)
            {
                NativeMethods.AttachThreadInput(curThreadId, targetThreadId, false);
            }
        }
    }

    public static IntPtr GetTargetHwnd(Process proc)
    {
        IntPtr bestVisibleHwnd = IntPtr.Zero;
        int bestVisibleArea = -1;
        IntPtr bestFallbackHwnd = IntPtr.Zero;
        int bestFallbackArea = -1;

        NativeMethods.EnumWindows((hWnd, lParam) =>
        {
            NativeMethods.GetWindowThreadProcessId(hWnd, out uint pid);
            if (pid == (uint)proc.Id)
            {
                var sb = new System.Text.StringBuilder(256);
                NativeMethods.GetClassName(hWnd, sb, 256);
                string cls = sb.ToString();

                // Skip IME/UAC overlay helper windows
                if (cls.Contains("Overlay", StringComparison.OrdinalIgnoreCase) ||
                    cls.Contains("IME", StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }

                bool isVisible = NativeMethods.IsWindowVisible(hWnd);

                if (NativeMethods.IsIconic(hWnd))
                {
                    if (isVisible && bestVisibleHwnd == IntPtr.Zero)
                    {
                        bestVisibleHwnd = hWnd;
                    }
                    else if (bestFallbackHwnd == IntPtr.Zero)
                    {
                        bestFallbackHwnd = hWnd;
                    }
                    return true;
                }

                if (NativeMethods.GetWindowRect(hWnd, out var r))
                {
                    int w = r.Right - r.Left;
                    int h = r.Bottom - r.Top;
                    int area = w * h;

                    if (isVisible)
                    {
                        if (area > bestVisibleArea)
                        {
                            bestVisibleArea = area;
                            bestVisibleHwnd = hWnd;
                        }
                    }
                    else
                    {
                        if (area > bestFallbackArea)
                        {
                            bestFallbackArea = area;
                            bestFallbackHwnd = hWnd;
                        }
                    }
                }
            }
            return true;
        }, IntPtr.Zero);

        if (bestVisibleHwnd != IntPtr.Zero)
        {
            return bestVisibleHwnd;
        }

        if (bestFallbackHwnd != IntPtr.Zero)
        {
            return bestFallbackHwnd;
        }

        return proc.MainWindowHandle;
    }
}
