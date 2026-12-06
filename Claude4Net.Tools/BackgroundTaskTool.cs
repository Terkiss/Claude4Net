using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Claude4Net.SDK;

namespace Claude4Net.Tools
{
    public class BackgroundTaskInput
    {
        public string action { get; set; } = "list"; // start | list | status | logs | send_input | kill
        public string? command { get; set; }
        public string? task_id { get; set; }
        public string? input { get; set; }
        public int tail_lines { get; set; } = 100;
    }

    internal sealed class ManagedBackgroundTask
    {
        private readonly object _logLock = new();
        private readonly List<string> _logs = new();
        private const int MaxLogLines = 1000;

        public string TaskId { get; init; } = string.Empty;
        public string Command { get; init; } = string.Empty;
        public DateTime StartedAtUtc { get; init; } = DateTime.UtcNow;
        public Process Process { get; init; } = null!;
        public int Pid { get; init; }

        public bool IsRunning
        {
            get
            {
                try { return !Process.HasExited; }
                catch { return false; }
            }
        }

        public int? ExitCode
        {
            get
            {
                try { return Process.HasExited ? Process.ExitCode : null; }
                catch { return null; }
            }
        }

        public void AppendLog(string prefix, string? line)
        {
            if (line == null) return;
            lock (_logLock)
            {
                if (_logs.Count >= MaxLogLines)
                {
                    _logs.RemoveAt(0);
                }
                _logs.Add($"[{prefix}] {line}");
            }
        }

        public List<string> GetRecentLogs(int tailLines)
        {
            lock (_logLock)
            {
                int count = Math.Clamp(tailLines, 1, MaxLogLines);
                return _logs.TakeLast(count).ToList();
            }
        }
    }

    /// <summary>
    /// Non-blocking background process manager (Antigravity manage_task / Claude Code background bash equivalent).
    /// Supports actions: start, list, status, logs, send_input, kill.
    /// </summary>
    public class BackgroundTaskTool : ITool
    {
        private static readonly ConcurrentDictionary<string, ManagedBackgroundTask> Tasks = new(StringComparer.OrdinalIgnoreCase);
        private static int _counter = 0;

        public string Name => "BackgroundTaskTool";
        public string Description => "Manage background shell tasks asynchronously: 'start', 'list', 'status', 'logs', 'send_input', or 'kill'.";
        public List<string>? Aliases => new() { "manage_task", "bg_task" };
        public bool IsConcurrencySafe => true;

        public object? InputSchema => new
        {
            type = "object",
            properties = new
            {
                action = new { type = "string", description = "Action to perform: 'start', 'list', 'status', 'logs', 'send_input', or 'kill'" },
                command = new { type = "string", description = "Command line to start in the background (required for 'start')" },
                task_id = new { type = "string", description = "Task ID returned by 'start' (required for 'status', 'logs', 'send_input', 'kill')" },
                input = new { type = "string", description = "Text input to send to the running task's stdin (required for 'send_input')" },
                tail_lines = new { type = "integer", description = "Number of recent log lines to return (default 100)" }
            },
            required = new[] { "action" }
        };

        public async Task<object> ExecuteAsync(string arguments, object context, CancellationToken ct = default)
        {
            var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
            var input = JsonSerializer.Deserialize<BackgroundTaskInput>(arguments, options)
                        ?? throw new ArgumentException("Invalid arguments for BackgroundTaskTool.");

            string action = (input.action ?? "list").Trim().ToLowerInvariant();

            switch (action)
            {
                case "start":
                    return StartTask(input);

                case "list":
                    return ListTasks();

                case "status":
                case "logs":
                    return GetTaskStatus(input.task_id, input.tail_lines);

                case "send_input":
                    return await SendInputAsync(input.task_id, input.input, ct);

                case "kill":
                    return KillTask(input.task_id);

                default:
                    throw new ArgumentException($"Unsupported action '{action}'. Valid actions: start, list, status, logs, send_input, kill.");
            }
        }

        private static object StartTask(BackgroundTaskInput input)
        {
            if (string.IsNullOrWhiteSpace(input.command))
            {
                throw new ArgumentException("The 'command' parameter is required when action is 'start'.");
            }

            string cwd = AppState.CurrentCwd ?? Directory.GetCurrentDirectory();
            bool isWindows = RuntimeInformation.IsOSPlatform(OSPlatform.Windows);

            var psi = new ProcessStartInfo
            {
                FileName = isWindows ? "powershell.exe" : "/bin/sh",
                WorkingDirectory = cwd,
                RedirectStandardInput = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            if (isWindows)
            {
                psi.ArgumentList.Add("-NoProfile");
                psi.ArgumentList.Add("-NonInteractive");
                psi.ArgumentList.Add("-Command");
                psi.ArgumentList.Add(input.command);
            }
            else
            {
                psi.ArgumentList.Add("-c");
                psi.ArgumentList.Add(input.command);
            }

            var process = new Process { StartInfo = psi, EnableRaisingEvents = true };
            if (!process.Start())
            {
                throw new InvalidOperationException("Failed to start background process.");
            }

            string taskId = $"task-{Interlocked.Increment(ref _counter)}";
            var managed = new ManagedBackgroundTask
            {
                TaskId = taskId,
                Command = input.command,
                StartedAtUtc = DateTime.UtcNow,
                Process = process,
                Pid = process.Id
            };

            process.OutputDataReceived += (_, e) => managed.AppendLog("OUT", e.Data);
            process.ErrorDataReceived += (_, e) => managed.AppendLog("ERR", e.Data);
            process.BeginOutputReadLine();
            process.BeginErrorReadLine();

            Tasks[taskId] = managed;

            return new
            {
                taskId = managed.TaskId,
                pid = managed.Pid,
                command = managed.Command,
                isRunning = managed.IsRunning,
                startedAtUtc = managed.StartedAtUtc
            };
        }

        private static object ListTasks()
        {
            var list = Tasks.Values
                .OrderBy(t => t.StartedAtUtc)
                .Select(t => new
                {
                    taskId = t.TaskId,
                    pid = t.Pid,
                    command = t.Command,
                    isRunning = t.IsRunning,
                    exitCode = t.ExitCode,
                    startedAtUtc = t.StartedAtUtc
                })
                .ToList();

            return new
            {
                count = list.Count,
                tasks = list
            };
        }

        private static object GetTaskStatus(string? taskId, int tailLines)
        {
            if (string.IsNullOrWhiteSpace(taskId) || !Tasks.TryGetValue(taskId, out var task))
            {
                throw new KeyNotFoundException($"Background task '{taskId}' not found.");
            }

            var logs = task.GetRecentLogs(tailLines <= 0 ? 100 : tailLines);
            return new
            {
                taskId = task.TaskId,
                pid = task.Pid,
                command = task.Command,
                isRunning = task.IsRunning,
                exitCode = task.ExitCode,
                startedAtUtc = task.StartedAtUtc,
                logs
            };
        }

        private static async Task<object> SendInputAsync(string? taskId, string? text, CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(taskId) || !Tasks.TryGetValue(taskId, out var task))
            {
                throw new KeyNotFoundException($"Background task '{taskId}' not found.");
            }

            if (!task.IsRunning)
            {
                throw new InvalidOperationException($"Task '{taskId}' has already exited.");
            }

            await task.Process.StandardInput.WriteLineAsync((text ?? string.Empty).AsMemory(), ct);
            await task.Process.StandardInput.FlushAsync(ct);

            return new
            {
                taskId = task.TaskId,
                status = "InputSent",
                isRunning = task.IsRunning
            };
        }

        private static object KillTask(string? taskId)
        {
            if (string.IsNullOrWhiteSpace(taskId) || !Tasks.TryGetValue(taskId, out var task))
            {
                throw new KeyNotFoundException($"Background task '{taskId}' not found.");
            }

            try
            {
                if (!task.Process.HasExited)
                {
                    task.Process.Kill(entireProcessTree: true);
                    task.Process.WaitForExit(2000);
                }
            }
            catch { }

            return new
            {
                taskId = task.TaskId,
                pid = task.Pid,
                status = "Killed",
                isRunning = task.IsRunning
            };
        }
    }
}
