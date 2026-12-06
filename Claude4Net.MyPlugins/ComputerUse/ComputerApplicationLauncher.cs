using System.Diagnostics;

namespace Claude4Net.MyPlugins.ComputerUse;

internal static class ComputerApplicationLauncher
{
    private static readonly IReadOnlyDictionary<string, string> BuiltIns =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["notepad"] = "notepad.exe",
            ["calculator"] = "calc.exe",
            ["paint"] = "mspaint.exe",
            ["explorer"] = "explorer.exe"
        };

    internal static IReadOnlyList<object> ListAllowed()
    {
        var values = BuiltIns.Select(item => (object)new { name = item.Key, path = item.Value, builtIn = true }).ToList();
        foreach (var path in ReadEnvironmentPaths())
            values.Add(new { name = Path.GetFileNameWithoutExtension(path), path, builtIn = false });
        return values;
    }

    internal static object Launch(string application)
    {
        if (string.IsNullOrWhiteSpace(application)) throw new ArgumentException("application is required", nameof(application));
        string? executable = null;
        if (BuiltIns.TryGetValue(application.Trim(), out var builtIn)) executable = builtIn;
        else
        {
            executable = ReadEnvironmentPaths().FirstOrDefault(path =>
                path.Equals(application, StringComparison.OrdinalIgnoreCase)
                || Path.GetFileName(path).Equals(application, StringComparison.OrdinalIgnoreCase)
                || Path.GetFileNameWithoutExtension(path).Equals(application, StringComparison.OrdinalIgnoreCase));
        }

        if (executable == null) throw new InvalidOperationException(
            $"Application '{application}' is not allowed. Use list_allowed_applications or CLAUDE4NET_ALLOWED_APPLICATIONS.");

        var process = Process.Start(new ProcessStartInfo { FileName = executable, UseShellExecute = true });
        return new { application = executable, processId = process?.Id };
    }

    private static IEnumerable<string> ReadEnvironmentPaths()
    {
        string? raw = Environment.GetEnvironmentVariable("CLAUDE4NET_ALLOWED_APPLICATIONS");
        if (string.IsNullOrWhiteSpace(raw)) yield break;
        foreach (var path in raw.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (Path.IsPathFullyQualified(path) && path.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) yield return path;
        }
    }
}
