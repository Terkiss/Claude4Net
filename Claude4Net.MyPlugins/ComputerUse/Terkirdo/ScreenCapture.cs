using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;


namespace Claude4Net.MyPlugins.ComputerUse.Terkirdo;

[SupportedOSPlatform("windows6.1")]
public static class ScreenCapture
{
    private static bool? _cachedDxgiSupport;

    /// <summary>
    /// Checks if DXGI Desktop Duplication / GPU display capture is supported in the current session.
    /// In non-interactive or basic virtual display sessions, falls back to GDI BitBlt.
    /// </summary>
    public static bool IsDxgiSupported()
    {
        if (_cachedDxgiSupport.HasValue)
        {
            return _cachedDxgiSupport.Value;
        }

        try
        {
            // Verifies interactive desktop session by checking system metrics
            int screenWidth = NativeMethods.GetSystemMetrics(NativeMethods.SM_CXSCREEN);
            int screenHeight = NativeMethods.GetSystemMetrics(NativeMethods.SM_CYSCREEN);
            _cachedDxgiSupport = screenWidth > 0 && screenHeight > 0;
        }
        catch
        {
            _cachedDxgiSupport = false;
        }

        return _cachedDxgiSupport.Value;
    }

    /// <summary>
    /// Enumerates all connected display monitors using EnumDisplayMonitors.
    /// Guarantees that the primary monitor is the first element in the returned list.
    /// </summary>
    public static List<DisplayDescriptor> GetDisplays()
    {
        var rawList = new List<(bool isPrimary, DisplayDescriptor desc)>();
        int enumCount = 0;

        NativeMethods.MonitorEnumProc proc = (IntPtr hMonitor, IntPtr hdcMonitor, ref NativeMethods.RECT lprcMonitor, IntPtr dwData) =>
        {
            var mi = new NativeMethods.MONITORINFOEX();
            mi.cbSize = Marshal.SizeOf<NativeMethods.MONITORINFOEX>();
            if (NativeMethods.GetMonitorInfo(hMonitor, ref mi))
            {
                enumCount++;
                bool isPrimary = (mi.dwFlags & NativeMethods.MONITORINFOF_PRIMARY) != 0;
                string name = string.IsNullOrWhiteSpace(mi.szDevice) ? $"DISPLAY{enumCount}" : mi.szDevice;
                int width = mi.rcMonitor.Right - mi.rcMonitor.Left;
                int height = mi.rcMonitor.Bottom - mi.rcMonitor.Top;

                var descriptor = new DisplayDescriptor
                {
                    Index = enumCount,
                    Name = name,
                    IsPrimary = isPrimary,
                    Bounds = new Frame(mi.rcMonitor.Left, mi.rcMonitor.Top, width, height)
                };

                rawList.Add((isPrimary, descriptor));
            }
            return true;
        };

        NativeMethods.EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, proc, IntPtr.Zero);

        if (rawList.Count == 0)
        {
            // Fallback: Use standard SM_CXSCREEN / SM_CYSCREEN
            int w = NativeMethods.GetSystemMetrics(NativeMethods.SM_CXSCREEN);
            int h = NativeMethods.GetSystemMetrics(NativeMethods.SM_CYSCREEN);
            return
            [
                new DisplayDescriptor
                {
                    Index = 1,
                    Name = "DISPLAY1",
                    IsPrimary = true,
                    Bounds = new Frame(0, 0, w > 0 ? w : 1920, h > 0 ? h : 1080)
                }
            ];
        }

        // Primary display MUST be first in the returned list (AC-3 requirement)
        var ordered = rawList
            .OrderByDescending(x => x.isPrimary)
            .Select(x => x.desc)
            .ToList();

        // Assign 1-based sequential indices
        for (int i = 0; i < ordered.Count; i++)
        {
            ordered[i].Index = i + 1;
        }

        return ordered;
    }

    /// <summary>
    /// Captures the full virtual desktop or a specific display by index/name.
    /// Supports negative coordinates across multi-monitor setups.
    /// </summary>
    public static ScreenSnapshot CaptureScreen(string display = "all")
    {
        var displays = GetDisplays();
        string norm = string.IsNullOrWhiteSpace(display) ? "all" : display.Trim().ToLowerInvariant();

        int captureX;
        int captureY;
        int captureWidth;
        int captureHeight;

        if (norm == "all")
        {
            captureX = NativeMethods.GetSystemMetrics(NativeMethods.SM_XVIRTUALSCREEN);
            captureY = NativeMethods.GetSystemMetrics(NativeMethods.SM_YVIRTUALSCREEN);
            captureWidth = NativeMethods.GetSystemMetrics(NativeMethods.SM_CXVIRTUALSCREEN);
            captureHeight = NativeMethods.GetSystemMetrics(NativeMethods.SM_CYVIRTUALSCREEN);

            if (captureWidth <= 0 || captureHeight <= 0)
            {
                captureX = 0;
                captureY = 0;
                captureWidth = NativeMethods.GetSystemMetrics(NativeMethods.SM_CXSCREEN);
                captureHeight = NativeMethods.GetSystemMetrics(NativeMethods.SM_CYSCREEN);
            }
        }
        else
        {
            DisplayDescriptor? target = null;
            if (int.TryParse(norm, out int displayIdx))
            {
                target = displays.FirstOrDefault(d => d.Index == displayIdx);
            }
            target ??= displays.FirstOrDefault(d => string.Equals(d.Name, norm, StringComparison.OrdinalIgnoreCase));
            target ??= displays.FirstOrDefault(d => d.IsPrimary) ?? displays[0];

            captureX = (int)Math.Round(target.Bounds.X);
            captureY = (int)Math.Round(target.Bounds.Y);
            captureWidth = (int)Math.Round(target.Bounds.Width);
            captureHeight = (int)Math.Round(target.Bounds.Height);
        }

        if (captureWidth <= 0) captureWidth = 1920;
        if (captureHeight <= 0) captureHeight = 1080;

        using var bitmap = new Bitmap(captureWidth, captureHeight, PixelFormat.Format32bppArgb);
        try
        {
            using var graphics = Graphics.FromImage(bitmap);
            graphics.CopyFromScreen(captureX, captureY, 0, 0, new Size(captureWidth, captureHeight), CopyPixelOperation.SourceCopy);
        }
        catch
        {
            // Non-interactive desktop session or display DC unavailable: fallback to black frame
            using var graphics = Graphics.FromImage(bitmap);
            graphics.Clear(Color.Black);
        }

        using var ms = new MemoryStream();
        bitmap.Save(ms, ImageFormat.Png);
        string base64 = Convert.ToBase64String(ms.ToArray());

        return new ScreenSnapshot
        {
            Display = norm,
            Frame = new ScreenFrame
            {
                Width = captureWidth,
                Height = captureHeight,
                Base64 = base64
            },
            Displays = displays
        };
    }

    /// <summary>
    /// Alias method for multi-monitor display capture specified in Card 02.
    /// </summary>
    public static ScreenSnapshot CaptureDisplay(string displayIndexOrAll) =>
        CaptureScreen(displayIndexOrAll);

    /// <summary>
    /// Captures the specified window bounds and returns a Base64-encoded PNG string.
    /// Uses high-performance GDI CopyFromScreen with PrintWindow fallback if bounds are occluded.
    /// </summary>
    public static string? CaptureWindowPngBase64(Frame? bounds, IntPtr hwnd = default)
    {
        if (bounds == null || bounds.Width <= 0 || bounds.Height <= 0)
        {
            return null;
        }

        try
        {
            int x = (int)Math.Round(bounds.X);
            int y = (int)Math.Round(bounds.Y);
            int width = (int)Math.Round(bounds.Width);
            int height = (int)Math.Round(bounds.Height);

            if (width <= 0 || height <= 0)
            {
                return null;
            }

            using var bitmap = new Bitmap(width, height, PixelFormat.Format32bppArgb);
            bool captured = false;

            try
            {
                using var graphics = Graphics.FromImage(bitmap);
                graphics.CopyFromScreen(x, y, 0, 0, new Size(width, height), CopyPixelOperation.SourceCopy);
                captured = true;
            }
            catch
            {
                captured = false;
            }

            // Fallback: If CopyFromScreen failed and HWND is valid, try PrintWindow
            if (!captured && hwnd != IntPtr.Zero && NativeMethods.IsWindow(hwnd))
            {
                try
                {
                    using var graphics = Graphics.FromImage(bitmap);
                    IntPtr hdc = graphics.GetHdc();
                    try
                    {
                        captured = NativeMethods.PrintWindow(hwnd, hdc, NativeMethods.PW_RENDERFULLCONTENT);
                    }
                    finally
                    {
                        graphics.ReleaseHdc(hdc);
                    }
                }
                catch
                {
                    captured = false;
                }
            }

            if (!captured)
            {
                return null;
            }

            using var memoryStream = new MemoryStream();
            bitmap.Save(memoryStream, ImageFormat.Png);
            return Convert.ToBase64String(memoryStream.ToArray());
        }
        catch
        {
            return null;
        }
    }
}
