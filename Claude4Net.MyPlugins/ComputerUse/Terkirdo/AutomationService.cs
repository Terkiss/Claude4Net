using System.Diagnostics;
using FlaUI.Core;
using FlaUI.Core.AutomationElements;
using FlaUI.Core.Definitions;
using FlaUI.UIA3;


namespace Claude4Net.MyPlugins.ComputerUse.Terkirdo;

[System.Runtime.Versioning.SupportedOSPlatform("windows6.1")]
public sealed class AutomationService : IDisposable
{
    private const int DefaultTextLimit = 500;
    private const int DefaultMaxTreeNodes = 1200;
    private const int DefaultMaxTreeDepth = 64;

    private readonly UIA3Automation _automation;
    private readonly Dictionary<string, AppSnapshot> _snapshots = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, Dictionary<int, AutomationElement>> _elementCache = new(StringComparer.OrdinalIgnoreCase);

    public AutomationService()
    {
        _automation = new UIA3Automation();
    }

    public void Dispose()
    {
        _automation.Dispose();
    }

    public string ListApps()
    {
        var processes = Process.GetProcesses()
            .Where(p => p.MainWindowHandle != IntPtr.Zero)
            .OrderBy(p => p.ProcessName, StringComparer.OrdinalIgnoreCase)
            .ThenBy(p => p.Id);

        var lines = new List<string>();
        foreach (var proc in processes)
        {
            string title = proc.MainWindowTitle;
            if (string.IsNullOrWhiteSpace(title))
            {
                title = "untitled";
            }
            lines.Add($"{proc.ProcessName} -- {proc.ProcessName} [running, pid={proc.Id}, window={title}]");
        }

        if (lines.Count == 0)
        {
            return "No running top-level apps are visible to this Windows runtime.";
        }

        return string.Join("\n", lines);
    }

    public Process ResolveApp(string query)
    {
        string normalized = query.Trim();
        string processQuery = normalized;
        if (processQuery.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
        {
            processQuery = processQuery[..^4];
        }

        var processes = Process.GetProcesses()
            .Where(p => p.MainWindowHandle != IntPtr.Zero)
            .ToList();

        if (int.TryParse(normalized, out int pidValue))
        {
            var byPid = processes.FirstOrDefault(p => p.Id == pidValue);
            if (byPid != null) return byPid;
        }

        var match = processes.FirstOrDefault(p =>
            string.Equals(p.ProcessName, processQuery, StringComparison.OrdinalIgnoreCase) ||
            string.Equals($"{p.ProcessName}.exe", normalized, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(p.MainWindowTitle, normalized, StringComparison.OrdinalIgnoreCase) ||
            p.MainWindowTitle.Contains(normalized, StringComparison.OrdinalIgnoreCase));

        if (match != null) return match;

        if (TestEnvFlagEnabled("OPEN_COMPUTER_USE_WINDOWS_ALLOW_APP_LAUNCH"))
        {
            try
            {
                var started = Process.Start(new ProcessStartInfo(normalized) { UseShellExecute = true });
                if (started != null)
                {
                    for (int i = 0; i < 20; i++)
                    {
                        Thread.Sleep(250);
                        started.Refresh();
                        if (started.MainWindowHandle != IntPtr.Zero)
                        {
                            return started;
                        }
                    }
                }
            }
            catch
            {
                // Fall through to exception
            }
        }

        throw new InvalidOperationException($"appNotFound(\"{query}\")");
    }

    public AutomationElement GetMainElement(Process process)
    {
        if (process.MainWindowHandle != IntPtr.Zero)
        {
            try
            {
                var el = _automation.FromHandle(process.MainWindowHandle);
                if (el != null) return el;
            }
            catch
            {
                // Fallback to desktop child search
            }
        }

        try
        {
            var condition = _automation.ConditionFactory.ByProcessId(process.Id);
            var children = _automation.GetDesktop().FindAllChildren(condition);
            if (children.Length > 0)
            {
                return children[0];
            }
        }
        catch
        {
            // Ignore
        }

        throw new InvalidOperationException(
            $"No top-level UI Automation window is available for {process.ProcessName}. Run the Windows runtime in the signed-in desktop session.");
    }

    public Frame? GetWindowBounds(Process process, AutomationElement element)
    {
        var hwnd = process.MainWindowHandle;
        if (hwnd != IntPtr.Zero)
        {
            if (NativeMethods.GetWindowRect(hwnd, out var rect))
            {
                return new Frame(rect.Left, rect.Top, rect.Right - rect.Left, rect.Bottom - rect.Top);
            }
        }

        try
        {
            var bounds = element.BoundingRectangle;
            if (bounds.Width > 0 && bounds.Height > 0)
            {
                return new Frame(bounds.X, bounds.Y, bounds.Width, bounds.Height);
            }
        }
        catch
        {
            // Ignore
        }

        return null;
    }

    public AppSnapshot BuildSnapshot(
        string query,
        int? textLimit = DefaultTextLimit,
        int maxTreeNodes = DefaultMaxTreeNodes,
        int maxTreeDepth = DefaultMaxTreeDepth)
    {
        var process = ResolveApp(query);
        var mainElement = GetMainElement(process);
        var bounds = GetWindowBounds(process, mainElement);
        string? screenshot = ScreenCapture.CaptureWindowPngBase64(bounds, process.MainWindowHandle);

        int effectiveMaxNodes = maxTreeNodes > 0 ? maxTreeNodes : DefaultMaxTreeNodes;
        int effectiveMaxDepth = maxTreeDepth > 0 ? maxTreeDepth : DefaultMaxTreeDepth;

        var elementCache = new Dictionary<int, AutomationElement>();
        var (records, lines) = RenderTree(mainElement, bounds, textLimit, effectiveMaxNodes, effectiveMaxDepth, elementCache);

        string? focusedSummary = GetFocusedSummary(process.Id, textLimit);
        string? selectedText = GetSelectedText(process.Id, textLimit);

        var snapshot = new AppSnapshot
        {
            App = new AppDescriptor
            {
                Name = process.ProcessName,
                BundleIdentifier = process.ProcessName,
                PID = process.Id
            },
            WindowTitle = LimitText(process.MainWindowTitle, textLimit),
            WindowBounds = bounds,
            ScreenshotPngBase64 = screenshot,
            TreeLines = lines,
            FocusedSummary = focusedSummary,
            SelectedText = selectedText,
            Elements = records
        };

        RememberSnapshot(query, snapshot, elementCache);
        return snapshot;
    }

    public AppSnapshot? GetCurrentSnapshot(string app)
    {
        _snapshots.TryGetValue(app.Trim(), out var snapshot);
        return snapshot;
    }

    public AutomationElement? GetElementFromSnapshot(string app, int elementIndex)
    {
        string key = app.Trim();
        if (_elementCache.TryGetValue(key, out var cache) && cache.TryGetValue(elementIndex, out var element))
        {
            return element;
        }

        // Search in current snapshot elements
        var snapshot = GetCurrentSnapshot(app);
        if (snapshot != null)
        {
            var record = snapshot.Elements?.FirstOrDefault(e => e.Index == elementIndex);
            if (record != null)
            {
                try
                {
                    var process = ResolveApp(app);
                    return FindElement(process, record);
                }
                catch
                {
                    return null;
                }
            }
        }

        return null;
    }

    public AutomationElement? FindElement(Process process, ElementRecord record)
    {
        var root = GetMainElement(process);
        var all = GetAllElements(root);

        if (record.RuntimeId != null && record.RuntimeId.Length > 0)
        {
            foreach (var el in all)
            {
                try
                {
                    var id = el.Properties.RuntimeId.ValueOrDefault;
                    if (id != null && id.SequenceEqual(record.RuntimeId))
                    {
                        return el;
                    }
                }
                catch { }
            }
        }

        foreach (var el in all)
        {
            try
            {
                bool sameAutoId = !string.IsNullOrWhiteSpace(record.AutomationId) &&
                                  string.Equals(el.AutomationId, record.AutomationId, StringComparison.Ordinal);
                bool sameName = !string.IsNullOrWhiteSpace(record.Name) &&
                                string.Equals(el.Name, record.Name, StringComparison.Ordinal);
                bool sameType = string.Equals($"ControlType.{el.ControlType}", record.ControlType, StringComparison.Ordinal);

                if ((sameAutoId || sameName) && sameType)
                {
                    return el;
                }
            }
            catch { }
        }

        return null;
    }

    public bool InvokeTypeText(Process process, string text)
    {
        var (entryElement, targetHwnd) = FindTextEntryElementAndHandle(process);
        if (targetHwnd != IntPtr.Zero && InputInjector.SendTextToEditHandle(targetHwnd, text, entryElement))
        {
            return true;
        }

        if (entryElement != null)
        {
            var valPattern = entryElement.Patterns.Value.PatternOrDefault;
            if (valPattern != null && !valPattern.IsReadOnly.ValueOrDefault)
            {
                if (!TestEnvFlagEnabled("OPEN_COMPUTER_USE_WINDOWS_ALLOW_UIA_TEXT_FALLBACK"))
                {
                    throw new InvalidOperationException(
                        "UIA ValuePattern text fallback is disabled by default because it may bring the target app to the foreground; set OPEN_COMPUTER_USE_WINDOWS_ALLOW_UIA_TEXT_FALLBACK=1 to enable it.");
                }

                string current = valPattern.Value.ValueOrDefault ?? "";
                valPattern.SetValue(current + text);
                return true;
            }
        }

        return false;
    }

    private (AutomationElement? Element, IntPtr Hwnd) FindTextEntryElementAndHandle(Process process)
    {
        AutomationElement? candidate = null;
        try
        {
            var focused = _automation.FocusedElement();
            if (focused != null && focused.Properties.ProcessId.ValueOrDefault == process.Id)
            {
                var val = focused.Patterns.Value.PatternOrDefault;
                if (val != null && !val.IsReadOnly.ValueOrDefault)
                {
                    candidate = focused;
                }
            }
        }
        catch { }

        if (candidate == null)
        {
            var root = GetMainElement(process);
            var all = GetAllElements(root);
            foreach (var el in all)
            {
                var val = el.Patterns.Value.PatternOrDefault;
                if (val != null && !val.IsReadOnly.ValueOrDefault)
                {
                    string ctrlType = el.ControlType.ToString();
                    if (ctrlType.Contains("Edit", StringComparison.OrdinalIgnoreCase) ||
                        ctrlType.Contains("Document", StringComparison.OrdinalIgnoreCase))
                    {
                        candidate = el;
                        break;
                    }
                }
            }

            if (candidate == null)
            {
                foreach (var el in all)
                {
                    var val = el.Patterns.Value.PatternOrDefault;
                    if (val != null && !val.IsReadOnly.ValueOrDefault)
                    {
                        candidate = el;
                        break;
                    }
                }
            }
        }

        IntPtr targetHwnd = IntPtr.Zero;
        if (candidate != null)
        {
            var handle = candidate.Properties.NativeWindowHandle.ValueOrDefault;
            if (handle != IntPtr.Zero && handle != process.MainWindowHandle)
            {
                targetHwnd = handle;
            }
        }

        return (candidate, targetHwnd);
    }

    private void RememberSnapshot(string query, AppSnapshot snapshot, Dictionary<int, AutomationElement> elementCache)
    {
        var keys = new[]
        {
            query,
            snapshot.App.Name,
            snapshot.App.BundleIdentifier,
            snapshot.App.PID.ToString()
        };

        foreach (var key in keys)
        {
            if (!string.IsNullOrWhiteSpace(key))
            {
                string norm = key.Trim();
                _snapshots[norm] = snapshot;
                _elementCache[norm] = elementCache;
            }
        }
    }

    private (List<ElementRecord> Records, List<string> Lines) RenderTree(
        AutomationElement root,
        Frame? windowBounds,
        int? textLimit,
        int maxTreeNodes,
        int maxTreeDepth,
        Dictionary<int, AutomationElement> elementCache)
    {
        var records = new List<ElementRecord>();
        var lines = new List<string>();
        var visited = new HashSet<string>();
        int nextIndex = 0;

        void Visit(AutomationElement node, int depth)
        {
            if (nextIndex >= maxTreeNodes || depth > maxTreeDepth)
            {
                return;
            }

            string runtimeIdKey;
            try
            {
                var id = node.Properties.RuntimeId.ValueOrDefault;
                runtimeIdKey = id != null && id.Length > 0 ? string.Join(".", id) : Guid.NewGuid().ToString();
            }
            catch
            {
                runtimeIdKey = Guid.NewGuid().ToString();
            }

            if (!visited.Add(runtimeIdKey))
            {
                return;
            }

            int index = nextIndex++;
            elementCache[index] = node;

            var record = GetElementRecord(node, index, windowBounds, textLimit);
            records.Add(record);

            string role = !string.IsNullOrWhiteSpace(record.LocalizedControlType)
                ? record.LocalizedControlType
                : record.ControlType ?? "";

            string title = GetElementTitle(record);

            string actionsSegment = "";
            if (record.Actions != null && record.Actions.Count > 0)
            {
                actionsSegment = " Secondary Actions: " + string.Join(", ", record.Actions);
            }

            string valueSegment = "";
            if (!string.IsNullOrWhiteSpace(record.Value) && record.Value != title)
            {
                string safeValue = record.Value.Replace("\r", "\\r").Replace("\n", "\\n");
                valueSegment = $" Value: {safeValue}";
            }

            string frameSegment = "";
            if (record.Frame != null)
            {
                frameSegment = $" Frame: {{x: {Math.Round(record.Frame.X)}, y: {Math.Round(record.Frame.Y)}, width: {Math.Round(record.Frame.Width)}, height: {Math.Round(record.Frame.Height)}}}";
            }

            string indent = new('\t', depth + 1);
            lines.Add($"{indent}{index} {role} {title}{valueSegment}{actionsSegment}{frameSegment}");

            try
            {
                var children = node.FindAllChildren();
                foreach (var child in children)
                {
                    Visit(child, depth + 1);
                }
            }
            catch
            {
                // Ignore COM errors on detachment
            }
        }

        Visit(root, 0);
        return (records, lines);
    }

    private ElementRecord GetElementRecord(AutomationElement element, int index, Frame? windowBounds, int? textLimit)
    {
        var frame = GetElementFrame(element, windowBounds);
        int[]? runtimeId = null;
        try { runtimeId = element.Properties.RuntimeId.ValueOrDefault; } catch { }

        string? autoId = null;
        try { autoId = element.AutomationId; } catch { }

        string? name = null;
        try { name = LimitText(element.Name, textLimit); } catch { }

        string? controlType = null;
        try { controlType = $"ControlType.{element.ControlType}"; } catch { }

        string? localizedType = null;
        try { localizedType = element.Properties.LocalizedControlType.ValueOrDefault; } catch { }

        string? className = null;
        try { className = element.ClassName; } catch { }

        string? value = GetElementValue(element, textLimit);

        long? nativeWindowHandle = null;
        try
        {
            var h = element.Properties.NativeWindowHandle.ValueOrDefault;
            if (h != IntPtr.Zero) nativeWindowHandle = h.ToInt64();
        }
        catch { }

        var actions = GetPatternNames(element);

        return new ElementRecord
        {
            Index = index,
            RuntimeId = runtimeId,
            AutomationId = autoId,
            Name = name,
            ControlType = controlType,
            LocalizedControlType = localizedType,
            ClassName = className,
            Value = value,
            NativeWindowHandle = nativeWindowHandle,
            Frame = frame,
            Actions = actions
        };
    }

    private Frame? GetElementFrame(AutomationElement element, Frame? windowBounds)
    {
        try
        {
            var rect = element.BoundingRectangle;
            if (rect.Width <= 0 || rect.Height <= 0) return null;

            if (windowBounds != null)
            {
                return new Frame(rect.X - windowBounds.X, rect.Y - windowBounds.Y, rect.Width, rect.Height);
            }
            return new Frame(rect.X, rect.Y, rect.Width, rect.Height);
        }
        catch
        {
            return null;
        }
    }

    private string? GetElementValue(AutomationElement element, int? textLimit)
    {
        try
        {
            var valPattern = element.Patterns.Value.PatternOrDefault;
            if (valPattern != null)
            {
                return LimitText(valPattern.Value.ValueOrDefault, textLimit);
            }
        }
        catch { }
        return null;
    }

    private List<string> GetPatternNames(AutomationElement element)
    {
        var names = new List<string>();
        try
        {
            if (element.Patterns.Invoke.IsSupported) names.Add("Invoke");
            if (element.Patterns.Toggle.IsSupported) names.Add("Toggle");
            if (element.Patterns.SelectionItem.IsSupported) names.Add("Select");
            if (element.Patterns.ExpandCollapse.IsSupported)
            {
                try
                {
                    var ec = element.Patterns.ExpandCollapse.PatternOrDefault;
                    if (ec != null)
                    {
                        var state = ec.ExpandCollapseState.ValueOrDefault;
                        if (state == ExpandCollapseState.Collapsed) names.Add("Expand");
                        else if (state == ExpandCollapseState.Expanded) names.Add("Collapse");
                        else
                        {
                            names.Add("Expand");
                            names.Add("Collapse");
                        }
                    }
                }
                catch
                {
                    names.Add("Expand");
                    names.Add("Collapse");
                }
            }
            if (element.Patterns.ScrollItem.IsSupported) names.Add("ScrollIntoView");
            if (element.Patterns.Scroll.IsSupported) names.Add("Scroll");
            if (element.Patterns.Value.IsSupported) names.Add("SetValue");
        }
        catch { }

        return names.Distinct().ToList();
    }

    private string GetElementTitle(ElementRecord record)
    {
        if (!string.IsNullOrWhiteSpace(record.Name)) return record.Name;
        if (!string.IsNullOrWhiteSpace(record.AutomationId)) return $"ID: {record.AutomationId}";
        return "";
    }

    private string? GetFocusedSummary(int processId, int? textLimit)
    {
        try
        {
            var focused = _automation.FocusedElement();
            if (focused != null && focused.Properties.ProcessId.ValueOrDefault == processId)
            {
                string role = focused.Properties.LocalizedControlType.ValueOrDefault ?? focused.ControlType.ToString();
                string? name = LimitText(focused.Name, textLimit);
                if (string.IsNullOrWhiteSpace(name))
                {
                    return role;
                }
                return $"{role} {name}";
            }
        }
        catch { }
        return null;
    }

    private string? GetSelectedText(int processId, int? textLimit)
    {
        try
        {
            var focused = _automation.FocusedElement();
            if (focused == null || focused.Properties.ProcessId.ValueOrDefault != processId)
            {
                return null;
            }

            var textPattern = focused.Patterns.Text.PatternOrDefault;
            if (textPattern != null)
            {
                var selection = textPattern.GetSelection();
                if (selection != null && selection.Length > 0)
                {
                    int maxLength = textLimit.HasValue ? textLimit.Value + 1 : -1;
                    return LimitText(selection[0].GetText(maxLength), textLimit);
                }
            }
        }
        catch { }
        return null;
    }

    private List<AutomationElement> GetAllElements(AutomationElement root)
    {
        var items = new List<AutomationElement> { root };
        try
        {
            var descendants = root.FindAllDescendants();
            if (descendants != null)
            {
                items.AddRange(descendants);
            }
        }
        catch { }
        return items;
    }

    private static string? LimitText(string? text, int? limit)
    {
        if (text == null) return null;
        if (!limit.HasValue) return text;
        if (text.Length > limit.Value)
        {
            return text[..limit.Value] + "...";
        }
        return text;
    }

    private static bool TestEnvFlagEnabled(string name)
    {
        var value = Environment.GetEnvironmentVariable(name);
        if (string.IsNullOrWhiteSpace(value)) return false;
        var normalized = value.Trim().ToLowerInvariant();
        return normalized is "1" or "true" or "yes" or "on";
    }
}
