using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Claude4Net.Runtime.Mcp;
using Claude4Net.SDK;
using Spectre.Console;

namespace Claude4Net.Runtime
{
    public class McpServerConfig
    {
        public string Command { get; set; } = "";
        public List<string> Args { get; set; } = new();
        public Dictionary<string, string> Env { get; set; } = new();
        public bool Enabled { get; set; } = true;
    }

    public class McpConfiguration
    {
        public Dictionary<string, McpServerConfig> McpServers { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    }

    public static class McpConfigManager
    {
        private static readonly string GlobalConfigPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
            ".claude4net",
            "mcp.json");

        public static McpRegistry ActiveRegistry { get; } = new();

        public static string GetWorkspaceConfigPath(string? workspaceDir = null)
        {
            string baseDir = workspaceDir ?? AppState.CurrentCwd ?? Directory.GetCurrentDirectory();
            return Path.Combine(baseDir, ".claude4net", "mcp.json");
        }

        public static string GetClaudeCompatibleConfigPath(string? workspaceDir = null)
        {
            string baseDir = workspaceDir ?? AppState.CurrentCwd ?? Directory.GetCurrentDirectory();
            return Path.Combine(baseDir, ".mcp.json");
        }

        public static McpConfiguration LoadConfig(string? customWorkspaceDir = null, bool includeGlobal = true)
        {
            var merged = new McpConfiguration();

            if (includeGlobal)
            {
                MergeFromFile(merged, GlobalConfigPath);
            }
            MergeFromFile(merged, GetClaudeCompatibleConfigPath(customWorkspaceDir));
            MergeFromFile(merged, GetWorkspaceConfigPath(customWorkspaceDir));

            return merged;
        }

        private static void MergeFromFile(McpConfiguration target, string filePath)
        {
            if (!File.Exists(filePath)) return;

            try
            {
                string json = File.ReadAllText(filePath);
                var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                var loaded = JsonSerializer.Deserialize<McpConfiguration>(json, options);
                if (loaded?.McpServers == null) return;

                foreach (var kvp in loaded.McpServers)
                {
                    target.McpServers[kvp.Key] = kvp.Value;
                }
            }
            catch (Exception ex)
            {
                AnsiConsole.MarkupLine($"[red]Error loading MCP config ({Markup.Escape(filePath)}):[/] {Markup.Escape(ex.Message)}");
            }
        }

        public static void SaveConfig(McpConfiguration config, bool saveGlobal = false, string? customWorkspaceDir = null)
        {
            string targetPath = saveGlobal ? GlobalConfigPath : GetWorkspaceConfigPath(customWorkspaceDir);
            try
            {
                string? dir = Path.GetDirectoryName(targetPath);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }

                string json = JsonSerializer.Serialize(config, new JsonSerializerOptions { WriteIndented = true });
                File.WriteAllText(targetPath, json);
            }
            catch (Exception ex)
            {
                AnsiConsole.MarkupLine($"[red]Error saving MCP config:[/] {Markup.Escape(ex.Message)}");
            }
        }

        public static void AddServer(
            string name,
            string command,
            IEnumerable<string>? args = null,
            Dictionary<string, string>? env = null,
            bool saveGlobal = false,
            string? customWorkspaceDir = null)
        {
            string targetPath = saveGlobal ? GlobalConfigPath : GetWorkspaceConfigPath(customWorkspaceDir);
            var cfg = new McpConfiguration();
            MergeFromFile(cfg, targetPath);

            cfg.McpServers[name] = new McpServerConfig
            {
                Command = command,
                Args = args?.ToList() ?? new List<string>(),
                Env = env ?? new Dictionary<string, string>(),
                Enabled = true
            };

            SaveConfig(cfg, saveGlobal, customWorkspaceDir);
        }

        public static bool RemoveServer(string name, bool fromGlobal = false, string? customWorkspaceDir = null)
        {
            string targetPath = fromGlobal ? GlobalConfigPath : GetWorkspaceConfigPath(customWorkspaceDir);
            var cfg = new McpConfiguration();
            MergeFromFile(cfg, targetPath);

            if (!cfg.McpServers.Remove(name))
            {
                return false;
            }

            SaveConfig(cfg, fromGlobal, customWorkspaceDir);
            return true;
        }

        public static async Task<int> InitializeServersAsync(
            ToolOrchestrator orchestrator,
            string? customWorkspaceDir = null,
            bool quiet = false,
            CancellationToken ct = default,
            bool includeGlobal = true,
            McpRegistry? customRegistry = null)
        {
            var config = LoadConfig(customWorkspaceDir, includeGlobal);
            var registry = customRegistry ?? ActiveRegistry;
            int totalAdded = 0;

            foreach (var kvp in config.McpServers)
            {
                string serverName = kvp.Key;
                var srv = kvp.Value;
                if (!srv.Enabled || string.IsNullOrWhiteSpace(srv.Command)) continue;

                try
                {
                    if (!quiet)
                    {
                        AnsiConsole.MarkupLine($"[grey]Connecting to MCP Server:[/] [bold cyan]{Markup.Escape(serverName)}[/] ({Markup.Escape(srv.Command)})");
                    }

                    var transport = new McpStdioTransport(serverName, srv.Command, srv.Args, srv.Env);

                    using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
                    timeoutCts.CancelAfter(TimeSpan.FromSeconds(15));

                    totalAdded += await registry.RegisterServerAsync(transport, orchestrator, timeoutCts.Token);

                    if (!quiet)
                    {
                        AnsiConsole.MarkupLine($"[green]✓ MCP Server '{Markup.Escape(serverName)}' connected.[/]");
                    }
                }
                catch (Exception ex)
                {
                    if (!quiet)
                    {
                        AnsiConsole.MarkupLine($"[yellow]⚠ Failed to initialize MCP server '{Markup.Escape(serverName)}': {Markup.Escape(ex.Message)}[/]");
                    }
                }
            }

            return totalAdded;
        }
    }
}
