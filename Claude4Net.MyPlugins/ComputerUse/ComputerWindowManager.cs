using System.Diagnostics;
using System.Runtime.InteropServices;

namespace Claude4Net.MyPlugins.ComputerUse;

internal static class ComputerWindowManager
{
    private const int SwRestore = 9;
    private const uint WmClose = 0x0010;
    private const uint SwpNoZOrder = 0x0004;
    private const uint SwpNoActivate = 0x0010;

    internal sealed record WindowInfo(
        long WindowId,
        string Title,
        string ProcessName,
        int ProcessId,
        int X,
        int Y,
        int Width,
        int Height,
        bool Visible,
        bool Enabled,
        bool Minimized,
        bool Maximized,
        bool Foreground);

    internal static IReadOnlyList<WindowInfo> List(bool includeHidden, bool includeEmptyTitles, int maxResults)
    {
        var windows = new List<WindowInfo>();
        EnumWindows((handle, _) =>
        {
            if (windows.Count >= maxResults || (!includeHidden && !IsWindowVisible(handle))) return true;
            var info = Read(handle);
            if (info == null || (!includeEmptyTitles && string.IsNullOrWhiteSpace(info.Title))) return true;
            windows.Add(info);
            return true;
        }, IntPtr.Zero);
        return windows;
    }

    internal static WindowInfo? Get(long windowId) => IsWindow((nint)windowId) ? Read((nint)windowId) : null;

    internal static bool Focus(long windowId)
    {
        var handle = (nint)windowId;
        if (!IsWindow(handle)) return false;
        if (IsIconic(handle)) ShowWindow(handle, SwRestore);
        return SetForegroundWindow(handle);
    }

    internal static bool Move(long windowId, int x, int y)
    {
        return SetWindowPos((nint)windowId, IntPtr.Zero, x, y, 0, 0, SwpNoZOrder | SwpNoActivate | 0x0001);
    }

    internal static bool Resize(long windowId, int width, int height)
    {
        if (width < 1 || height < 1) return false;
        return SetWindowPos((nint)windowId, IntPtr.Zero, 0, 0, width, height, SwpNoZOrder | SwpNoActivate | 0x0002);
    }

    internal static bool Close(long windowId)
    {
        var handle = (nint)windowId;
        return IsWindow(handle) && PostMessage(handle, WmClose, IntPtr.Zero, IntPtr.Zero);
    }

    private static WindowInfo? Read(nint handle)
    {
        var titleBuilder = new System.Text.StringBuilder(512);
        _ = GetWindowText(handle, titleBuilder, titleBuilder.Capacity);
        if (!GetWindowRect(handle, out var rect)) return null;

        int processId;
        _ = GetWindowThreadProcessId(handle, out processId);
        string processName = string.Empty;
        try { processName = Process.GetProcessById(processId).ProcessName; } catch { }

        return new WindowInfo(
            handle.ToInt64(),
            titleBuilder.ToString(),
            processName,
            processId,
            rect.Left,
            rect.Top,
            Math.Max(0, rect.Right - rect.Left),
            Math.Max(0, rect.Bottom - rect.Top),
            IsWindowVisible(handle),
            IsWindowEnabled(handle),
            IsIconic(handle),
            IsZoomed(handle),
            GetForegroundWindow() == handle);
    }

    private delegate bool EnumWindowsProc(nint handle, nint lParam);

    [DllImport("user32.dll")] private static extern bool EnumWindows(EnumWindowsProc callback, nint lParam);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetWindowText(nint handle, System.Text.StringBuilder text, int maxCount);
    [DllImport("user32.dll")] private static extern bool IsWindowVisible(nint handle);
    [DllImport("user32.dll")] private static extern bool IsWindowEnabled(nint handle);
    [DllImport("user32.dll")] private static extern bool IsWindow(nint handle);
    [DllImport("user32.dll")] private static extern bool IsIconic(nint handle);
    [DllImport("user32.dll")] private static extern bool IsZoomed(nint handle);
    [DllImport("user32.dll")] private static extern nint GetForegroundWindow();
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(nint handle, out int processId);
    [DllImport("user32.dll")] private static extern bool GetWindowRect(nint handle, out Rect rect);
    [DllImport("user32.dll")] private static extern bool SetForegroundWindow(nint handle);
    [DllImport("user32.dll")] private static extern bool ShowWindow(nint handle, int command);
    [DllImport("user32.dll")] private static extern bool SetWindowPos(nint handle, nint insertAfter, int x, int y, int width, int height, uint flags);
    [DllImport("user32.dll")] private static extern bool PostMessage(nint handle, uint message, nint wParam, nint lParam);

    [StructLayout(LayoutKind.Sequential)] private readonly struct Rect
    {
        internal readonly int Left;
        internal readonly int Top;
        internal readonly int Right;
        internal readonly int Bottom;
    }
}
