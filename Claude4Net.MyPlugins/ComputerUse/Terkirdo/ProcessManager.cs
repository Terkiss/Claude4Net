using System.Diagnostics;


namespace Claude4Net.MyPlugins.ComputerUse.Terkirdo;

public static class ProcessManager
{
    public static ProcessLaunchResult LaunchApp(string path, string? args = null, string? workingDir = null)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            throw new ArgumentException("Path is required to launch an application.");
        }

        string trimmedPath = path.Trim();
        string resolvedFileName = trimmedPath;

        // Verify and resolve full path if path contains directory separators
        if (trimmedPath.Contains(Path.DirectorySeparatorChar) || trimmedPath.Contains(Path.AltDirectorySeparatorChar))
        {
            resolvedFileName = Path.GetFullPath(trimmedPath);
        }

        var startInfo = new ProcessStartInfo
        {
            FileName = resolvedFileName,
            Arguments = args ?? string.Empty,
            UseShellExecute = true
        };

        if (!string.IsNullOrWhiteSpace(workingDir))
        {
            startInfo.WorkingDirectory = Path.GetFullPath(workingDir.Trim());
        }

        Process? proc;
        try
        {
            proc = Process.Start(startInfo);
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException($"Failed to launch application '{path}': {ex.Message}", ex);
        }

        if (proc == null)
        {
            throw new InvalidOperationException($"Failed to start process for path '{path}'.");
        }

        DateTime startedAt;
        try
        {
            startedAt = proc.StartTime.ToUniversalTime();
        }
        catch
        {
            startedAt = DateTime.UtcNow;
        }

        int finalPid = proc.Id;
        string finalProcName = proc.ProcessName;

        // On Windows 11, app execution aliases (like notepad.exe) run a launcher shim
        // that exits quickly while spawning the actual packaged app process.
        for (int i = 0; i < 20; i++)
        {
            proc.Refresh();
            if (proc.HasExited)
            {
                string baseName = Path.GetFileNameWithoutExtension(trimmedPath);
                var candidates = Process.GetProcessesByName(baseName);
                var newest = candidates
                    .Where(p => !p.HasExited)
                    .OrderByDescending(p =>
                    {
                        try { return p.StartTime; } catch { return DateTime.MinValue; }
                    })
                    .FirstOrDefault();

                if (newest != null)
                {
                    finalPid = newest.Id;
                    finalProcName = newest.ProcessName;
                }
                break;
            }
            Thread.Sleep(50);
        }

        return new ProcessLaunchResult
        {
            PID = finalPid,
            ProcessName = finalProcName,
            StartedAt = startedAt.ToString("yyyy-MM-ddTHH:mm:ssZ")
        };
    }

    public static ProcessCloseResult CloseApp(string? app, int? pid = null, bool force = false, int timeoutMs = 3000)
    {
        if (string.IsNullOrWhiteSpace(app) && (!pid.HasValue || pid.Value <= 0))
        {
            throw new ArgumentException("Either 'app' or 'pid' must be specified for close_app.");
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

        if (proc == null && !string.IsNullOrWhiteSpace(app))
        {
            string query = app.Trim();
            string procQuery = query.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? query[..^4] : query;

            // Search by process name first
            var candidates = Process.GetProcessesByName(procQuery);
            if (candidates.Length > 0)
            {
                proc = candidates.FirstOrDefault(p => WindowManager.GetTargetHwnd(p) != IntPtr.Zero) ?? candidates[0];
            }
            else
            {
                // Search all processes
                var all = Process.GetProcesses();
                proc = all.FirstOrDefault(p =>
                    string.Equals(p.ProcessName, procQuery, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(p.MainWindowTitle, query, StringComparison.OrdinalIgnoreCase) ||
                    p.MainWindowTitle.Contains(query, StringComparison.OrdinalIgnoreCase));
            }
        }

        if (proc == null || proc.HasExited)
        {
            throw new ArgumentException($"appNotFound(\"{app ?? pid?.ToString()}\")");
        }

        int targetPid = proc.Id;
        string mode;

        if (force)
        {
            try
            {
                proc.Kill(entireProcessTree: true);
                proc.WaitForExit(1500);
            }
            catch { }
            mode = "killed";
        }
        else
        {
            // Give newly started processes a moment to settle into their message loop
            Thread.Sleep(350);

            try
            {
                proc.WaitForInputIdle(1000);
            }
            catch { }

            bool closedGracefully = false;
            try
            {
                int waitTimeout = timeoutMs > 0 ? timeoutMs : 3000;
                var sw = System.Diagnostics.Stopwatch.StartNew();

                while (sw.ElapsedMilliseconds < waitTimeout && !proc.HasExited)
                {
                    IntPtr targetWnd = WindowManager.GetTargetHwnd(proc);
                    if (targetWnd != IntPtr.Zero && NativeMethods.IsWindow(targetWnd))
                    {
                        NativeMethods.PostMessage(targetWnd, NativeMethods.WM_CLOSE, IntPtr.Zero, IntPtr.Zero);
                    }

                    if (proc.MainWindowHandle != IntPtr.Zero && proc.MainWindowHandle != targetWnd && NativeMethods.IsWindow(proc.MainWindowHandle))
                    {
                        NativeMethods.PostMessage(proc.MainWindowHandle, NativeMethods.WM_CLOSE, IntPtr.Zero, IntPtr.Zero);
                    }

                    proc.CloseMainWindow();

                    if (proc.WaitForExit(250))
                    {
                        closedGracefully = true;
                        break;
                    }

                    proc.Refresh();
                    if (proc.HasExited)
                    {
                        closedGracefully = true;
                        break;
                    }
                }
            }
            catch
            {
                closedGracefully = false;
            }

            if (closedGracefully || proc.HasExited)
            {
                mode = "graceful";
            }
            else
            {
                try
                {
                    proc.Kill(entireProcessTree: true);
                    proc.WaitForExit(1500);
                }
                catch { }
                mode = "killed";
            }
        }

        return new ProcessCloseResult
        {
            PID = targetPid,
            Terminated = true,
            Mode = mode
        };
    }
}
