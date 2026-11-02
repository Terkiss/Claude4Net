using System.Text.Json.Serialization;

namespace Claude4Net.MyPlugins.ComputerUse.Terkirdo;

public sealed class AppDescriptor
{
    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("bundleIdentifier")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? BundleIdentifier { get; set; }

    [JsonPropertyName("pid")]
    public int PID { get; set; }
}

public sealed class Frame
{
    [JsonPropertyName("x")]
    public double X { get; set; }

    [JsonPropertyName("y")]
    public double Y { get; set; }

    [JsonPropertyName("width")]
    public double Width { get; set; }

    [JsonPropertyName("height")]
    public double Height { get; set; }

    public Frame() { }

    public Frame(double x, double y, double width, double height)
    {
        X = x;
        Y = y;
        Width = width;
        Height = height;
    }

    public string RenderedLocalFrame() =>
        $"{{x: {Math.Round(X)}, y: {Math.Round(Y)}, width: {Math.Round(Width)}, height: {Math.Round(Height)}}}";
}

public sealed class ElementRecord
{
    [JsonPropertyName("index")]
    public int Index { get; set; }

    [JsonPropertyName("runtimeId")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int[]? RuntimeId { get; set; }

    [JsonPropertyName("automationId")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? AutomationId { get; set; }

    [JsonPropertyName("name")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Name { get; set; }

    [JsonPropertyName("controlType")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? ControlType { get; set; }

    [JsonPropertyName("localizedControlType")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? LocalizedControlType { get; set; }

    [JsonPropertyName("className")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? ClassName { get; set; }

    [JsonPropertyName("value")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Value { get; set; }

    [JsonPropertyName("nativeWindowHandle")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public long? NativeWindowHandle { get; set; }

    [JsonPropertyName("frame")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Frame? Frame { get; set; }

    [JsonPropertyName("actions")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public List<string>? Actions { get; set; }
}

public sealed class AppSnapshot
{
    [JsonPropertyName("app")]
    public AppDescriptor App { get; set; } = new();

    [JsonPropertyName("windowTitle")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? WindowTitle { get; set; }

    [JsonPropertyName("windowBounds")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Frame? WindowBounds { get; set; }

    [JsonPropertyName("screenshotPngBase64")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? ScreenshotPngBase64 { get; set; }

    [JsonPropertyName("treeLines")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public List<string>? TreeLines { get; set; }

    [JsonPropertyName("focusedSummary")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? FocusedSummary { get; set; }

    [JsonPropertyName("selectedText")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? SelectedText { get; set; }

    [JsonPropertyName("elements")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public List<ElementRecord>? Elements { get; set; }

    public string RenderedText()
    {
        var appRef = string.IsNullOrEmpty(App.BundleIdentifier) ? App.Name : App.BundleIdentifier;
        var title = string.IsNullOrWhiteSpace(WindowTitle) ? App.Name : WindowTitle;

        var lines = new List<string>
        {
            $"App={appRef} (pid {App.PID})",
            $"Window: \"{title}\", App: {App.Name}."
        };

        if (TreeLines != null && TreeLines.Count > 0)
        {
            lines.AddRange(TreeLines);
        }

        if (!string.IsNullOrWhiteSpace(SelectedText))
        {
            lines.Add("");
            lines.Add($"Selected text: [{SelectedText}]");
        }
        else if (!string.IsNullOrWhiteSpace(FocusedSummary))
        {
            lines.Add("");
            lines.Add($"The focused UI element is {FocusedSummary}.");
        }

        return string.Join("\n", lines);
    }

    public ToolCallResult ToToolCallResult()
    {
        var content = new List<ContentItem>
        {
            new() { Type = "text", Text = RenderedText() }
        };

        if (!string.IsNullOrEmpty(ScreenshotPngBase64))
        {
            content.Add(new ContentItem
            {
                Type = "image",
                Data = ScreenshotPngBase64,
                MimeType = "image/png"
            });
        }

        return new ToolCallResult
        {
            Content = content,
            IsError = false
        };
    }
}

public sealed class ContentItem
{
    [JsonPropertyName("type")]
    public string Type { get; set; } = "text";

    [JsonPropertyName("text")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Text { get; set; }

    [JsonPropertyName("data")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Data { get; set; }

    [JsonPropertyName("mimeType")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? MimeType { get; set; }
}

public sealed class ToolCallResult
{
    [JsonPropertyName("content")]
    public List<ContentItem> Content { get; set; } = [];

    [JsonPropertyName("isError")]
    public bool IsError { get; set; }

    public static ToolCallResult TextResult(string text, bool isError = false) =>
        new()
        {
            Content = [new ContentItem { Type = "text", Text = text }],
            IsError = isError
        };
}

public sealed class ToolDefinition
{
    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("description")]
    public string Description { get; set; } = string.Empty;

    [JsonPropertyName("annotations")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Dictionary<string, object?>? Annotations { get; set; }

    [JsonPropertyName("inputSchema")]
    public Dictionary<string, object?> InputSchema { get; set; } = [];
}

public sealed class ClipboardData
{
    [JsonPropertyName("text")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Text { get; set; }

    [JsonPropertyName("has_image")]
    public bool HasImage { get; set; }

    [JsonPropertyName("image_base64")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? ImageBase64 { get; set; }
}

public sealed class SetClipboardResult
{
    [JsonPropertyName("success")]
    public bool Success { get; set; }

    [JsonPropertyName("bytes_written")]
    public int BytesWritten { get; set; }

    [JsonPropertyName("pasted")]
    public bool Pasted { get; set; }
}

public sealed class WindowManagementResult
{
    [JsonPropertyName("app")]
    public string App { get; set; } = string.Empty;

    [JsonPropertyName("pid")]
    public int PID { get; set; }

    [JsonPropertyName("action")]
    public string Action { get; set; } = string.Empty;

    [JsonPropertyName("bounds")]
    public Frame Bounds { get; set; } = new();
}

public sealed class DisplayDescriptor
{
    [JsonPropertyName("index")]
    public int Index { get; set; }

    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("is_primary")]
    public bool IsPrimary { get; set; }

    [JsonPropertyName("bounds")]
    public Frame Bounds { get; set; } = new();
}

public sealed class ScreenFrame
{
    [JsonPropertyName("width")]
    public int Width { get; set; }

    [JsonPropertyName("height")]
    public int Height { get; set; }

    [JsonPropertyName("base64")]
    public string Base64 { get; set; } = string.Empty;
}

public sealed class ScreenSnapshot
{
    [JsonPropertyName("display")]
    public string Display { get; set; } = "all";

    [JsonPropertyName("frame")]
    public ScreenFrame Frame { get; set; } = new();

    [JsonPropertyName("displays")]
    public List<DisplayDescriptor> Displays { get; set; } = [];
}

public sealed class ProcessLaunchResult
{
    [JsonPropertyName("pid")]
    public int PID { get; set; }

    [JsonPropertyName("process_name")]
    public string ProcessName { get; set; } = string.Empty;

    [JsonPropertyName("started_at")]
    public string StartedAt { get; set; } = string.Empty;
}

public sealed class ProcessCloseResult
{
    [JsonPropertyName("pid")]
    public int PID { get; set; }

    [JsonPropertyName("terminated")]
    public bool Terminated { get; set; }

    [JsonPropertyName("mode")]
    public string Mode { get; set; } = "graceful";
}
