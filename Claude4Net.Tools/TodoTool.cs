using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Claude4Net.SDK;

namespace Claude4Net.Tools
{
    public class TodoItem
    {
        public string id { get; set; } = string.Empty;
        public string content { get; set; } = string.Empty;
        public string status { get; set; } = "pending"; // pending | in_progress | completed
        public string priority { get; set; } = "medium"; // high | medium | low
    }

    public class TodoToolInput
    {
        public string? action { get; set; } // read | write | clear
        public List<TodoItem>? todos { get; set; }
    }

    /// <summary>
    /// Structured session task checklist tool (Claude Code TodoWrite/TodoRead equivalent).
    /// Persists todos in memory and to .claude4net/sessions/{sessionId}/todos.json.
    /// </summary>
    public class TodoTool : ITool
    {
        private static readonly ConcurrentDictionary<string, List<TodoItem>> SessionTodos = new(StringComparer.OrdinalIgnoreCase);

        public string Name => "TodoTool";
        public string Description => "Read or update the structured task checklist (todos) for the current session. Supports statuses: pending, in_progress, completed.";
        public List<string>? Aliases => new() { "todo", "todo_write", "todo_read" };
        public bool IsConcurrencySafe => true;

        public object? InputSchema => new
        {
            type = "object",
            properties = new
            {
                action = new { type = "string", description = "Operation: 'read', 'write', or 'clear' (defaults to 'write' when todos are provided, otherwise 'read')" },
                todos = new
                {
                    type = "array",
                    description = "Full list of todo items when updating the checklist",
                    items = new
                    {
                        type = "object",
                        properties = new
                        {
                            id = new { type = "string", description = "Unique identifier for the todo item (e.g. '1', 'step-1')" },
                            content = new { type = "string", description = "Description of the task" },
                            status = new { type = "string", description = "Task status: 'pending', 'in_progress', or 'completed'" },
                            priority = new { type = "string", description = "Priority: 'high', 'medium', or 'low'" }
                        },
                        required = new[] { "id", "content", "status" }
                    }
                }
            }
        };

        public async Task<object> ExecuteAsync(string arguments, object context, CancellationToken ct = default)
        {
            var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
            var input = string.IsNullOrWhiteSpace(arguments)
                ? new TodoToolInput { action = "read" }
                : (JsonSerializer.Deserialize<TodoToolInput>(arguments, options) ?? new TodoToolInput());

            string sessionId = string.IsNullOrWhiteSpace(AppState.SessionId) ? "default" : AppState.SessionId;
            string effectiveAction = input.action?.Trim().ToLowerInvariant()
                                     ?? (input.todos != null ? "write" : "read");

            if (effectiveAction == "clear")
            {
                SessionTodos[sessionId] = new List<TodoItem>();
                await SaveToDiskAsync(sessionId, new List<TodoItem>(), ct);
                return BuildResponse(sessionId, new List<TodoItem>());
            }

            if (effectiveAction == "write" && input.todos != null)
            {
                var normalized = new List<TodoItem>();
                int idx = 1;
                foreach (var item in input.todos)
                {
                    normalized.Add(new TodoItem
                    {
                        id = string.IsNullOrWhiteSpace(item.id) ? idx.ToString() : item.id.Trim(),
                        content = item.content?.Trim() ?? string.Empty,
                        status = NormalizeStatus(item.status),
                        priority = NormalizePriority(item.priority)
                    });
                    idx++;
                }

                SessionTodos[sessionId] = normalized;
                await SaveToDiskAsync(sessionId, normalized, ct);
                return BuildResponse(sessionId, normalized);
            }

            var current = await GetTodosForSessionAsync(sessionId, ct);
            return BuildResponse(sessionId, current);
        }

        public static async Task<List<TodoItem>> GetTodosForSessionAsync(string sessionId, CancellationToken ct = default)
        {
            if (SessionTodos.TryGetValue(sessionId, out var cached))
            {
                return cached.ToList();
            }

            string? path = GetTodoFilePath(sessionId);
            if (!string.IsNullOrEmpty(path) && File.Exists(path))
            {
                try
                {
                    string json = await File.ReadAllTextAsync(path, ct);
                    var loaded = JsonSerializer.Deserialize<List<TodoItem>>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                    if (loaded != null)
                    {
                        SessionTodos[sessionId] = loaded;
                        return loaded.ToList();
                    }
                }
                catch { }
            }

            return new List<TodoItem>();
        }

        private static async Task SaveToDiskAsync(string sessionId, List<TodoItem> todos, CancellationToken ct)
        {
            string? path = GetTodoFilePath(sessionId);
            if (string.IsNullOrEmpty(path)) return;

            try
            {
                string? dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }
                string json = JsonSerializer.Serialize(todos, new JsonSerializerOptions { WriteIndented = true });
                await File.WriteAllTextAsync(path, json, ct);
            }
            catch
            {
                // Ignore disk persistence errors if workspace is read-only
            }
        }

        private static string? GetTodoFilePath(string sessionId)
        {
            string? cwd = AppState.CurrentCwd;
            if (string.IsNullOrWhiteSpace(cwd)) return null;
            return Path.Combine(cwd, ".claude4net", "sessions", sessionId, "todos.json");
        }

        private static string NormalizeStatus(string? status)
        {
            return (status?.Trim().ToLowerInvariant()) switch
            {
                "in_progress" or "in-progress" or "active" => "in_progress",
                "completed" or "done" or "complete" => "completed",
                _ => "pending"
            };
        }

        private static string NormalizePriority(string? priority)
        {
            return (priority?.Trim().ToLowerInvariant()) switch
            {
                "high" => "high",
                "low" => "low",
                _ => "medium"
            };
        }

        private static object BuildResponse(string sessionId, List<TodoItem> todos)
        {
            return new
            {
                sessionId,
                total = todos.Count,
                pending = todos.Count(t => t.status == "pending"),
                inProgress = todos.Count(t => t.status == "in_progress"),
                completed = todos.Count(t => t.status == "completed"),
                todos
            };
        }
    }
}
