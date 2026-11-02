using System.Text.Json;
using Claude4Net.SDK;
using Claude4Net.Runtime;
using Claude4Net.MyPlugins.ComputerUse;
using Claude4Net.MyPlugins.ComputerUse.Terkirdo;
using Claude4Net.MyPlugins.ComputerUse.ActionHandlers;

namespace Claude4Net.MyPlugins;

/// <summary>
/// Direct SDK computer-use tool. It is intentionally a single tool so the model
/// can observe and act on the desktop without an MCP server or transport layer.
/// </summary>
public sealed class MyTool : ITool
{
    private static readonly HashSet<string> MutatingActions = new(StringComparer.OrdinalIgnoreCase)
    {
        "move_mouse", "mouse_click", "mouse_scroll", "key_press", "type_text",
        "focus_window", "move_window", "resize_window", "close_window", "launch_application", "click_element", "write_clipboard"
    };

    public string Name => "mytool";
    public string Description =>
        "Direct Claude4Net computer-use control for the Windows desktop. " +
        "Observe screens/windows, move and click the mouse, send keys, type text, manage windows, and launch allowlisted applications. " +
        "State-changing actions require confirm=true unless Claude4Net is running in YOLO mode.";
    public IEnumerable<string>? Aliases => new[] { "computer_use", "computer-use" };
    public bool IsConcurrencySafe => false;

    public object? InputSchema => new
    {
        type = "object",
        additionalProperties = false,
        properties = new
        {
            action = new
            {
                type = "string",
                description = "Operation to perform.",
                @enum = new[]
                {
                    "get_system_state", "get_screen", "list_windows", "get_window", "list_allowed_applications",
                    "move_mouse", "mouse_click", "mouse_scroll", "key_press", "type_text", "focus_window",
                    "move_window", "resize_window", "close_window", "launch_application", "get_ui_tree", "click_element",
                    "read_clipboard", "write_clipboard"
                }
            },
            confirm = new { type = "boolean", description = "Required for state changes outside YOLO mode." },
            x = new { type = "integer" }, y = new { type = "integer" },
            duration_ms = new { type = "integer", minimum = 0, maximum = 2000 },
            button = new { type = "string", @enum = new[] { "left", "right", "middle" } },
            clicks = new { type = "integer", minimum = 1, maximum = 10 },
            delta = new { type = "integer" },
            keys = new { type = "array", items = new { type = "string" }, minItems = 1, maxItems = 8 },
            text = new { type = "string", maxLength = 4000 },
            window_id = new { type = "integer" },
            include_hidden = new { type = "boolean" }, include_empty_titles = new { type = "boolean" },
            max_results = new { type = "integer", minimum = 1, maximum = 500 },
            monitor_index = new { type = "integer", minimum = 0 },
            format = new { type = "string", @enum = new[] { "jpeg", "png" } },
            quality = new { type = "integer", minimum = 40, maximum = 100 },
            width = new { type = "integer", minimum = 1 }, height = new { type = "integer", minimum = 1 },
            application = new { type = "string" },
            query = new { type = "string" },
            element_index = new { type = "integer" }
        },
        required = new[] { "action" }
    };

    public Task<object> ExecuteAsync(string arguments, object context, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        if (!OperatingSystem.IsWindowsVersionAtLeast(6, 1))
            throw new PlatformNotSupportedException("mytool computer-use requires Windows desktop APIs.");

        using var document = JsonDocument.Parse(string.IsNullOrWhiteSpace(arguments) ? "{}" : arguments);
        var input = document.RootElement;
        if (input.ValueKind != JsonValueKind.Object) throw new ArgumentException("mytool arguments must be a JSON object.");

        string action = GetRequiredString(input, "action").Replace('-', '_').ToLowerInvariant();
        if (MutatingActions.Contains(action) && !GetBoolean(input, "confirm", false) && !IsYoloMode())
            throw new InvalidOperationException($"Action '{action}' changes the desktop and requires confirm=true (or YOLO mode).");

        object result = action switch
        {
            "get_system_state" => GetSystemState(),
            "get_screen" => ComputerScreenCapturer.Capture(GetNullableInt(input, "monitor_index"), GetString(input, "format", "jpeg"), GetInt(input, "quality", 80)),
            "list_windows" => ComputerWindowManager.List(GetBoolean(input, "include_hidden", false), GetBoolean(input, "include_empty_titles", false), GetInt(input, "max_results", 100)),
            "get_window" => GetWindow(input),
            "list_allowed_applications" => ComputerApplicationLauncher.ListAllowed(),
            "move_mouse" => MoveMouse(input, ct),
            "mouse_click" => Click(input),
            "mouse_scroll" => Scroll(input),
            "key_press" => KeyPress(input),
            "type_text" => TypeText(input, ct),
            "focus_window" => new { success = ComputerWindowManager.Focus(GetRequiredLong(input, "window_id")) },
            "move_window" => new { success = ComputerWindowManager.Move(GetRequiredLong(input, "window_id"), GetRequiredInt(input, "x"), GetRequiredInt(input, "y")) },
            "resize_window" => new { success = ComputerWindowManager.Resize(GetRequiredLong(input, "window_id"), GetRequiredInt(input, "width"), GetRequiredInt(input, "height")) },
            "close_window" => new { success = ComputerWindowManager.Close(GetRequiredLong(input, "window_id")) },
            "launch_application" => ComputerApplicationLauncher.Launch(GetRequiredString(input, "application")),
            "get_ui_tree" => GetUiTreeAction(input),
            "click_element" => ClickElementAction(input),
            "read_clipboard" => ClipboardService.GetClipboard("all"),
            "write_clipboard" => ClipboardService.SetClipboard(GetString(input, "text", "")),
            _ => throw new ArgumentException($"Unknown mytool action '{action}'.")
        };

        // Anthropic-compatible multimodal content is emitted directly for a
        // screenshot so the host can pass the image to a vision-capable model
        // instead of forcing it through a JSON/base64 text wrapper.
        if (result is ComputerScreenCapturer.ScreenFrame frame)
        {
            object[] content =
            {
                new { type = "text", text = JsonSerializer.Serialize(new { success = true, action, monitorIndex = frame.MonitorIndex, frame.X, frame.Y, frame.Width, frame.Height }) },
                new { type = "image", source = new { type = "base64", media_type = frame.MimeType, data = frame.Data } }
            };
            return Task.FromResult<object>(content);
        }

        return Task.FromResult<object>(new { success = true, action, result });
    }

    private static object GetSystemState()
    {
        var cursor = ComputerInputInjector.GetMousePosition();
        return new
        {
            platform = Environment.OSVersion.VersionString,
            machine = Environment.MachineName,
            cursor = new { x = cursor.X, y = cursor.Y },
            monitors = ComputerScreenCapturer.GetMonitors(),
            foregroundWindow = ComputerWindowManager.List(includeHidden: true, includeEmptyTitles: true, maxResults: 500)
                .FirstOrDefault(window => window.Foreground)
        };
    }

    private static object GetWindow(JsonElement input) =>
        ComputerWindowManager.Get(GetRequiredLong(input, "window_id"))
        ?? throw new InvalidOperationException("The requested window does not exist.");

    private static object MoveMouse(JsonElement input, CancellationToken ct)
    {
        ComputerInputInjector.MoveMouse(GetRequiredInt(input, "x"), GetRequiredInt(input, "y"), GetInt(input, "duration_ms", 250), ct);
        var position = ComputerInputInjector.GetMousePosition();
        return new { x = position.X, y = position.Y };
    }

    private static object Click(JsonElement input)
    {
        ComputerInputInjector.Click(GetString(input, "button", "left"), GetInt(input, "clicks", 1));
        return new { button = GetString(input, "button", "left"), clicks = GetInt(input, "clicks", 1) };
    }

    private static object Scroll(JsonElement input)
    {
        int delta = GetRequiredInt(input, "delta");
        ComputerInputInjector.Scroll(delta);
        return new { delta };
    }

    private static object KeyPress(JsonElement input)
    {
        var keysElement = input.TryGetProperty("keys", out var keys) && keys.ValueKind == JsonValueKind.Array
            ? keys.EnumerateArray().Select(item => item.GetString() ?? string.Empty).ToArray()
            : throw new ArgumentException("keys must be a non-empty array.");
        ComputerInputInjector.SendKeyChord(keysElement);
        return new { keys = keysElement };
    }

    private static object TypeText(JsonElement input, CancellationToken ct)
    {
        string text = GetRequiredString(input, "text");
        ComputerInputInjector.TypeText(text, ct);
        return new { characters = text.Length };
    }

    private static bool IsYoloMode() =>
        PermissionEnforcer.Normalize(AppState.CurrentPermissionMode) == PermissionMode.DangerFullAccess;

    private static string GetRequiredString(JsonElement input, string name)
    {
        string value = GetString(input, name, string.Empty);
        return string.IsNullOrWhiteSpace(value) ? throw new ArgumentException($"'{name}' is required.") : value;
    }

    private static int GetRequiredInt(JsonElement input, string name) =>
        input.TryGetProperty(name, out var value) && value.TryGetInt32(out int result)
            ? result
            : throw new ArgumentException($"'{name}' must be an integer.");

    private static long GetRequiredLong(JsonElement input, string name) =>
        input.TryGetProperty(name, out var value) && value.TryGetInt64(out long result)
            ? result
            : throw new ArgumentException($"'{name}' must be an integer.");

    private static int GetInt(JsonElement input, string name, int fallback) =>
        input.TryGetProperty(name, out var value) && value.TryGetInt32(out int result) ? result : fallback;

    private static int? GetNullableInt(JsonElement input, string name) =>
        input.TryGetProperty(name, out var value) && value.TryGetInt32(out int result) ? result : null;

    private static bool GetBoolean(JsonElement input, string name, bool fallback) =>
        input.TryGetProperty(name, out var value) && (value.ValueKind == JsonValueKind.True || value.ValueKind == JsonValueKind.False)
            ? value.GetBoolean()
            : fallback;

    private static string GetString(JsonElement input, string name, string fallback) =>
        input.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() ?? fallback : fallback;

    [System.Runtime.Versioning.SupportedOSPlatform("windows6.1")]
    private static object GetUiTreeAction(JsonElement input)
    {
        string query = GetRequiredString(input, "query");
        return StaDispatcher.Invoke(() => StaDispatcher.Automation.BuildSnapshot(query, 500, 1200, 64));
    }

    [System.Runtime.Versioning.SupportedOSPlatform("windows6.1")]
    private object ClickElementAction(JsonElement input)
    {
        string query = GetRequiredString(input, "query");
        int index = GetRequiredInt(input, "element_index");
        return StaDispatcher.Invoke(() =>
        {
            var el = StaDispatcher.Automation.GetElementFromSnapshot(query, index);
            if (el == null) throw new InvalidOperationException($"Element {index} not found in recent snapshot for '{query}'.");
            if (!InputInjector.TryPreferredClick(el))
            {
                throw new InvalidOperationException("Element could not be clicked via accessibility patterns.");
            }
            return new { success = true, method = "accessibility" };
        });
    }
}
