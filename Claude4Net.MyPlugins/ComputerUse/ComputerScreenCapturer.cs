#pragma warning disable CA1416 // mytool performs an explicit OperatingSystem.IsWindows guard.
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace Claude4Net.MyPlugins.ComputerUse;

internal static class ComputerScreenCapturer
{
    internal sealed record MonitorInfo(int Index, string Name, int X, int Y, int Width, int Height, bool Primary);
    internal sealed record ScreenFrame(string Data, string MimeType, int X, int Y, int Width, int Height, int MonitorIndex);

    internal static IReadOnlyList<MonitorInfo> GetMonitors()
    {
        var result = new List<MonitorInfo>();
        EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, (handle, _, _, _) =>
        {
            if (GetMonitorInfo(handle, out var info))
            {
                var area = info.Monitor;
                result.Add(new MonitorInfo(result.Count, info.DeviceName.TrimEnd('\0'), area.Left, area.Top,
                    area.Right - area.Left, area.Bottom - area.Top, (info.Flags & 1) != 0));
            }
            return true;
        }, IntPtr.Zero);
        return result;
    }

    internal static ScreenFrame Capture(int? monitorIndex, string format, int quality)
    {
        var monitors = GetMonitors();
        if (monitors.Count == 0) throw new InvalidOperationException("No display monitor is available.");
        int index = monitorIndex ?? 0;
        if (index < 0 || index >= monitors.Count) throw new ArgumentOutOfRangeException(nameof(monitorIndex));

        var monitor = monitors[index];
        using var bitmap = new Bitmap(monitor.Width, monitor.Height, PixelFormat.Format32bppArgb);
        using (var graphics = Graphics.FromImage(bitmap))
        {
            graphics.CopyFromScreen(monitor.X, monitor.Y, 0, 0, bitmap.Size, CopyPixelOperation.SourceCopy);
        }

        using var stream = new MemoryStream();
        string normalizedFormat = format.Equals("png", StringComparison.OrdinalIgnoreCase) ? "png" : "jpeg";
        if (normalizedFormat == "png")
        {
            bitmap.Save(stream, ImageFormat.Png);
        }
        else
        {
            var encoder = ImageCodecInfo.GetImageEncoders().FirstOrDefault(item => item.FormatID == ImageFormat.Jpeg.Guid);
            if (encoder == null) bitmap.Save(stream, ImageFormat.Jpeg);
            else using (var parameters = new EncoderParameters(1))
            {
                parameters.Param[0] = new EncoderParameter(Encoder.Quality, Math.Clamp(quality, 40, 100));
                bitmap.Save(stream, encoder, parameters);
            }
        }

        return new ScreenFrame(Convert.ToBase64String(stream.ToArray()),
            normalizedFormat == "png" ? "image/png" : "image/jpeg",
            monitor.X, monitor.Y, monitor.Width, monitor.Height, monitor.Index);
    }

    private delegate bool MonitorEnumProc(IntPtr monitor, IntPtr hdc, IntPtr rect, IntPtr data);
    [DllImport("user32.dll")] private static extern bool EnumDisplayMonitors(IntPtr hdc, IntPtr clip, MonitorEnumProc callback, IntPtr data);
    [DllImport("user32.dll", CharSet = CharSet.Unicode, EntryPoint = "GetMonitorInfo")]
    private static extern bool GetMonitorInfoNative(IntPtr monitor, ref MonitorInfoNative info);

    private static bool GetMonitorInfo(IntPtr monitor, out MonitorInfoNative info)
    {
        info = new MonitorInfoNative { Size = Marshal.SizeOf<MonitorInfoNative>() };
        return GetMonitorInfoNative(monitor, ref info);
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct MonitorInfoNative
    {
        internal int Size;
        internal Rect Monitor;
        internal Rect Work;
        internal uint Flags;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] internal string DeviceName;
    }

    [StructLayout(LayoutKind.Sequential)] private readonly struct Rect
    {
        internal readonly int Left;
        internal readonly int Top;
        internal readonly int Right;
        internal readonly int Bottom;
    }
}
#pragma warning restore CA1416
