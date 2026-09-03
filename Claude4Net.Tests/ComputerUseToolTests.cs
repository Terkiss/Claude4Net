using System.Text.Json;
using Claude4Net.MyPlugins;
using Claude4Net.SDK;
using Claude4Net.Runtime.Services;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Claude4Net.Tests;

public sealed class ComputerUseToolTests
{
    [Fact]
    public void MyTool_exposes_direct_sdk_contract()
    {
        var tool = new MyTool();

        Assert.Equal("mytool", tool.Name);
        Assert.Contains("computer-use", tool.Aliases!);
        Assert.NotNull(tool.InputSchema);
        Assert.Contains("get_screen", JsonSerializer.Serialize(tool.InputSchema));
    }

    [Fact]
    public async Task Mutating_action_requires_confirmation_outside_yolo()
    {
        var previous = AppState.CurrentPermissionMode;
        AppState.CurrentPermissionMode = PermissionMode.Prompt;
        try
        {
            var tool = new MyTool();
            var error = await Assert.ThrowsAsync<InvalidOperationException>(() =>
                tool.ExecuteAsync("{\"action\":\"move_mouse\",\"x\":1,\"y\":1}", new { }));
            Assert.Contains("confirm=true", error.Message);
        }
        finally
        {
            AppState.CurrentPermissionMode = previous;
        }
    }

    [Fact]
    public async Task Unknown_action_is_rejected_before_desktop_call()
    {
        var tool = new MyTool();
        var error = await Assert.ThrowsAsync<ArgumentException>(() =>
            tool.ExecuteAsync("{\"action\":\"does_not_exist\"}", new { }));
        Assert.Contains("Unknown mytool action", error.Message);
    }

    [Fact]
    public void Yolo_loader_discovers_mytool_from_plugin_directory_without_manifest()
    {
        string source = Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "Claude4Net.Cli", "bin", "Release", "net10.0", "plugins", "Claude4Net.MyPlugins.dll");
        source = Path.GetFullPath(source);
        Assert.True(File.Exists(source), $"Built plugin was not found at {source}");

        string directory = Directory.CreateTempSubdirectory("claude4net-yolo-plugin-").FullName;
        try
        {
            File.Copy(source, Path.Combine(directory, Path.GetFileName(source)));
            using var services = new ServiceCollection().BuildServiceProvider();
            var loader = new PluginLoader(services);

            var tools = loader.LoadToolsFromDirectory(directory);

            Assert.Contains(tools, tool => tool.Name.Equals("mytool", StringComparison.OrdinalIgnoreCase));
            Assert.Contains(loader.LastDiagnostics, diagnostic => diagnostic.Contains("YOLO mode", StringComparison.Ordinal));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public async Task System_state_reads_desktop_on_windows()
    {
        if (!OperatingSystem.IsWindows()) return;

        var result = await new MyTool().ExecuteAsync("{\"action\":\"get_system_state\"}", new { });
        string json = JsonSerializer.Serialize(result);

        Assert.Contains("monitors", json, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("cursor", json, StringComparison.OrdinalIgnoreCase);
    }
}
