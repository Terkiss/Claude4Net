using System.Reflection;
using Claude4Net.SDK;
using Microsoft.Extensions.DependencyInjection;

namespace Claude4Net.Runtime.Services;

/// <summary>
/// Discovers direct SDK plugins from the host plugin directory.
/// Claude4Net intentionally runs this loader in YOLO mode: there is no MCP
/// transport, manifest, trust anchor, hash pin, or process worker boundary.
/// </summary>
public sealed class PluginLoader
{
    private readonly IServiceProvider _serviceProvider;
    private readonly List<string> _diagnostics = new();

    public PluginLoader(IServiceProvider serviceProvider) => _serviceProvider = serviceProvider;

    public IReadOnlyList<string> LastDiagnostics => _diagnostics.ToList().AsReadOnly();

    public List<ITool> LoadToolsFromDirectory(string directoryPath)
    {
        _diagnostics.Clear();
        var tools = new List<ITool>();
        if (!Directory.Exists(directoryPath))
        {
            _diagnostics.Add($"Plugin directory does not exist: {directoryPath}");
            return tools;
        }

        _diagnostics.Add("YOLO mode: direct SDK plugin loading; manifest, trust store, hash, and worker isolation are disabled.");
        foreach (string dllPath in Directory.GetFiles(directoryPath, "*.dll")
                     .OrderBy(path => path, StringComparer.OrdinalIgnoreCase))
        {
            LoadAssembly(dllPath, tools);
        }
        return tools;
    }

    private void LoadAssembly(string dllPath, ICollection<ITool> tools)
    {
        try
        {
            var assembly = Assembly.Load(File.ReadAllBytes(dllPath));
            var pluginTypes = assembly.GetTypes()
                .Where(type => typeof(IClaude4NetPlugin).IsAssignableFrom(type)
                               && !type.IsInterface && !type.IsAbstract)
                .ToList();

            if (pluginTypes.Count > 0)
            {
                foreach (var pluginType in pluginTypes)
                {
                    if (ActivatorUtilities.CreateInstance(_serviceProvider, pluginType) is not IClaude4NetPlugin plugin)
                        continue;

                    foreach (ITool tool in plugin.CreateTools(_serviceProvider) ?? Enumerable.Empty<ITool>())
                        AddToolIfUnique(tools, tool);
                }
                return;
            }

            foreach (var type in assembly.GetTypes()
                         .Where(type => typeof(ITool).IsAssignableFrom(type)
                                        && !type.IsInterface && !type.IsAbstract))
            {
                AddToolIfUnique(tools, ActivatorUtilities.CreateInstance(_serviceProvider, type) as ITool);
            }
        }
        catch (Exception ex)
        {
            _diagnostics.Add($"Skipped plugin '{Path.GetFileName(dllPath)}': {ex.GetType().Name}: {ex.Message}");
        }
    }

    private static void AddToolIfUnique(ICollection<ITool> tools, ITool? tool)
    {
        if (tool == null || tools.Any(existing => existing.Name.Equals(tool.Name, StringComparison.OrdinalIgnoreCase))) return;
        tools.Add(tool);
    }
}
