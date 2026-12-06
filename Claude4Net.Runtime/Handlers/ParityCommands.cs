using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Claude4Net.SDK;
using Claude4Net.Tools;
using Microsoft.Extensions.DependencyInjection;
using Spectre.Console;

namespace Claude4Net.Runtime.Handlers
{
    /// <summary>
    /// Slash command handlers for v3.0 CLI Parity (/mcp, /compact, /diff, /review, /init, /sessions, /todo).
    /// </summary>
    public static class ParityCommands
    {
        public static async Task<string> HandleMcp(string args, IServiceProvider sp)
        {
            var tokens = (args ?? string.Empty).Split(' ', StringSplitOptions.RemoveEmptyEntries);
            string sub = tokens.Length > 0 ? tokens[0].ToLowerInvariant() : "list";

            switch (sub)
            {
                case "list":
                case "ls":
                {
                    var cfg = McpConfigManager.LoadConfig();
                    var registeredTools = McpConfigManager.ActiveRegistry.GetRegisteredTools();
                    var sb = new StringBuilder();
                    sb.AppendLine("[bold cyan]Configured MCP Servers:[/]");

                    if (cfg.McpServers.Count == 0)
                    {
                        sb.AppendLine("  [grey](No MCP servers configured. Use '/mcp add <name> <command> [[args...]]' to add one.)[/]");
                    }
                    else
                    {
                        foreach (var kvp in cfg.McpServers)
                        {
                            string status = kvp.Value.Enabled ? "[green]enabled[/]" : "[grey]disabled[/]";
                            string argStr = kvp.Value.Args.Count > 0 ? " " + string.Join(" ", kvp.Value.Args) : "";
                            sb.AppendLine($"  - [bold]{Markup.Escape(kvp.Key)}[/] ({status}): {Markup.Escape(kvp.Value.Command + argStr)}");
                        }
                    }

                    if (registeredTools.Count > 0)
                    {
                        sb.AppendLine();
                        sb.AppendLine($"[bold cyan]Active MCP Tools ({registeredTools.Count}):[/]");
                        foreach (var tool in registeredTools.Values)
                        {
                            sb.AppendLine($"  - [bold yellow]{Markup.Escape(tool.Name)}[/]: {Markup.Escape(tool.Description)}");
                        }
                    }

                    return sb.ToString().TrimEnd();
                }

                case "add":
                {
                    var remaining = tokens.Skip(1).ToList();
                    bool saveGlobal = remaining.RemoveAll(t => t.Equals("--global", StringComparison.OrdinalIgnoreCase) || t.Equals("-g", StringComparison.OrdinalIgnoreCase)) > 0;

                    if (remaining.Count < 2)
                    {
                        return "[bold yellow]Usage:[/] /mcp add [[--global]] <name> <command> [[args...]]";
                    }

                    string name = remaining[0];
                    string command = remaining[1];
                    var serverArgs = remaining.Skip(2).ToList();

                    McpConfigManager.AddServer(name, command, serverArgs, saveGlobal: saveGlobal);
                    string scope = saveGlobal ? "global (~/.claude4net/mcp.json)" : "workspace (.claude4net/mcp.json)";
                    return $"[green]✓ MCP server '{Markup.Escape(name)}' saved to {scope}.[/]";
                }

                case "remove":
                case "rm":
                {
                    var remaining = tokens.Skip(1).ToList();
                    bool fromGlobal = remaining.RemoveAll(t => t.Equals("--global", StringComparison.OrdinalIgnoreCase) || t.Equals("-g", StringComparison.OrdinalIgnoreCase)) > 0;

                    if (remaining.Count < 1)
                    {
                        return "[bold yellow]Usage:[/] /mcp remove [[--global]] <name>";
                    }

                    string name = remaining[0];
                    bool removed = McpConfigManager.RemoveServer(name, fromGlobal);
                    return removed
                        ? $"[green]✓ MCP server '{Markup.Escape(name)}' removed.[/]"
                        : $"[yellow]MCP server '{Markup.Escape(name)}' not found.[/]";
                }

                case "reload":
                {
                    var orchestrator = sp.GetRequiredService<ToolOrchestrator>();
                    int count = await McpConfigManager.InitializeServersAsync(orchestrator, quiet: true);
                    return $"[green]✓ MCP servers reloaded ({count} new tools registered, {McpConfigManager.ActiveRegistry.GetRegisteredTools().Count} total active MCP tools).[/]";
                }

                default:
                    return "[bold yellow]Usage:[/] /mcp <list|add|remove|reload>";
            }
        }

        public static async Task<string> HandleCompact(string args, IServiceProvider sp)
        {
            var registry = sp.GetRequiredService<ProviderRegistry>();
            ILLMProvider provider;
            try
            {
                provider = registry.CreateProvider(AppState.ActiveProvider, sp);
            }
            catch
            {
                return "[red]Error: Could not resolve active LLM provider for compaction.[/]";
            }

            string cwd = AppState.CurrentCwd ?? Directory.GetCurrentDirectory();
            var sessionStore = new AgentSessionStore(cwd, AppState.SessionId);
            var history = provider.GetHistory().ToList();
            if (history.Count == 0)
            {
                history = await sessionStore.LoadConversationHistoryAsync();
            }

            if (history.Count == 0)
            {
                return "[yellow]Context is already empty (0 messages).[/]";
            }

            int beforeTokens = provider.TokenCounter.CountTokens(history);
            int targetBudget = Math.Max(256, beforeTokens / 2);
            var compacted = ContextCompressor.Compress(history, provider.TokenCounter, targetBudget);

            if (!string.IsNullOrWhiteSpace(args))
            {
                compacted.Add(new { role = "system", content = $"[Compaction Focus Note]: {args.Trim()}" });
            }

            provider.SetHistory(compacted);
            await sessionStore.SaveConversationHistoryAsync(compacted);

            int afterTokens = provider.TokenCounter.CountTokens(compacted);
            return $"[green]✓ Context compacted:[/] {history.Count} -> {compacted.Count} messages ({beforeTokens} -> {afterTokens} tokens).";
        }

        public static async Task<string> HandleDiff(string args, IServiceProvider sp)
        {
            await Task.CompletedTask;
            string cwd = AppState.CurrentCwd ?? Directory.GetCurrentDirectory();
            bool stagedOnly = (args ?? string.Empty).Contains("--staged", StringComparison.OrdinalIgnoreCase)
                              || (args ?? string.Empty).Equals("staged", StringComparison.OrdinalIgnoreCase);

            string statusOut = RunGitCommand(cwd, "status --short --branch");
            string diffStat = RunGitCommand(cwd, stagedOnly ? "diff --cached --stat" : "diff --stat");
            string diffBody = RunGitCommand(cwd, stagedOnly ? "diff --cached" : "diff");

            if (string.IsNullOrWhiteSpace(statusOut) && string.IsNullOrWhiteSpace(diffBody))
            {
                return "[grey]Working tree is clean (no git changes detected).[/]";
            }

            if (diffBody.Length > 8000)
            {
                diffBody = diffBody.Substring(0, 8000) + "\n...[diff truncated at 8000 chars]";
            }

            var sb = new StringBuilder();
            sb.AppendLine("[bold cyan]Git Status:[/]");
            sb.AppendLine(Markup.Escape(statusOut.TrimEnd()));
            if (!string.IsNullOrWhiteSpace(diffStat))
            {
                sb.AppendLine();
                sb.AppendLine("[bold cyan]Diff Stat:[/]");
                sb.AppendLine(Markup.Escape(diffStat.TrimEnd()));
            }
            if (!string.IsNullOrWhiteSpace(diffBody))
            {
                sb.AppendLine();
                sb.AppendLine("[bold cyan]Diff Preview:[/]");
                sb.AppendLine(Markup.Escape(diffBody.TrimEnd()));
            }

            return sb.ToString().TrimEnd();
        }

        public static async Task<string> HandleReview(string args, IServiceProvider sp)
        {
            await Task.CompletedTask;
            string cwd = AppState.CurrentCwd ?? Directory.GetCurrentDirectory();
            string nameStatus = RunGitCommand(cwd, "diff --name-status HEAD");
            if (string.IsNullOrWhiteSpace(nameStatus))
            {
                nameStatus = RunGitCommand(cwd, "status --short");
            }

            string diffCheck = RunGitCommand(cwd, "diff --check");
            string diffText = RunGitCommand(cwd, "diff HEAD");
            if (string.IsNullOrWhiteSpace(diffText))
            {
                diffText = RunGitCommand(cwd, "diff");
            }

            if (string.IsNullOrWhiteSpace(nameStatus) && string.IsNullOrWhiteSpace(diffText))
            {
                return "[green]✓ Code Review:[/] Working tree is clean. No uncommitted changes to review.";
            }

            var findings = new List<string>();
            if (!string.IsNullOrWhiteSpace(diffCheck))
            {
                findings.Add($"[yellow]Whitespace/Formatting issue (git diff --check):[/] {Markup.Escape(diffCheck.Trim())}");
            }

            var addedLines = diffText.Split('\n')
                .Where(l => l.StartsWith("+") && !l.StartsWith("+++"))
                .ToList();

            int todoCount = addedLines.Count(l => l.Contains("TODO", StringComparison.OrdinalIgnoreCase) || l.Contains("FIXME", StringComparison.OrdinalIgnoreCase));
            if (todoCount > 0)
            {
                findings.Add($"[yellow]Found {todoCount} newly added TODO/FIXME comment(s).[/]");
            }

            bool hasSecretKeyword = addedLines.Any(l =>
                l.Contains("sk-ant-", StringComparison.OrdinalIgnoreCase) ||
                l.Contains("AIzaSy", StringComparison.Ordinal) ||
                l.Contains("ghp_", StringComparison.Ordinal));
            if (hasSecretKeyword)
            {
                findings.Add("[bold red]CRITICAL: Potential hardcoded API key or token detected in added lines![/]");
            }

            var sb = new StringBuilder();
            sb.AppendLine("[bold cyan]Automated Git Code Review Summary:[/]");
            sb.AppendLine("[bold]Changed Files:[/]");
            sb.AppendLine(Markup.Escape(string.IsNullOrWhiteSpace(nameStatus) ? "(none)" : nameStatus.TrimEnd()));
            sb.AppendLine();
            sb.AppendLine($"[bold]Added Lines:[/] {addedLines.Count}");

            if (findings.Count == 0)
            {
                sb.AppendLine("[green]✓ No static formatting, whitespace, or secret-leak findings detected.[/]");
            }
            else
            {
                sb.AppendLine("[bold yellow]Findings:[/]");
                foreach (var f in findings)
                {
                    sb.AppendLine($"  - {f}");
                }
            }

            return sb.ToString().TrimEnd();
        }

        public static async Task<string> HandleInit(string args, IServiceProvider sp)
        {
            string cwd = AppState.CurrentCwd ?? Directory.GetCurrentDirectory();
            string claudeDir = Path.Combine(cwd, ".claude4net");
            if (!Directory.Exists(claudeDir))
            {
                Directory.CreateDirectory(claudeDir);
            }

            string targetFile = Path.Combine(claudeDir, "CLAUDE.md");
            bool force = (args ?? string.Empty).Contains("--force", StringComparison.OrdinalIgnoreCase);

            if (File.Exists(targetFile) && !force)
            {
                return $"[yellow]CLAUDE.md already exists at {Markup.Escape(targetFile)}. Pass '/init --force' to overwrite.[/]";
            }

            var csprojs = Directory.Exists(cwd)
                ? Directory.EnumerateFiles(cwd, "*.csproj", SearchOption.AllDirectories)
                    .Where(p => !p.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}") &&
                                !p.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}"))
                    .Select(p => Path.GetRelativePath(cwd, p).Replace('\\', '/'))
                    .OrderBy(p => p)
                    .ToList()
                : new List<string>();

            bool hasPackageJson = File.Exists(Path.Combine(cwd, "package.json"));
            bool hasPyProject = File.Exists(Path.Combine(cwd, "pyproject.toml")) || File.Exists(Path.Combine(cwd, "requirements.txt"));

            var md = new StringBuilder();
            md.AppendLine("# Project Guide (CLAUDE.md)");
            md.AppendLine();
            md.AppendLine($"Generated by Claude4Net `/init` for workspace `{Path.GetFileName(cwd)}`.");
            md.AppendLine();
            md.AppendLine("## Build & Test Commands");
            if (csprojs.Count > 0)
            {
                md.AppendLine("- **Build**: `dotnet build -c Release`");
                md.AppendLine("- **Test**: `dotnet test -c Release --no-build`");
            }
            if (hasPackageJson)
            {
                md.AppendLine("- **Node Build/Test**: `npm run build` / `npm test`");
            }
            if (hasPyProject)
            {
                md.AppendLine("- **Python Test**: `pytest`");
            }
            if (csprojs.Count == 0 && !hasPackageJson && !hasPyProject)
            {
                md.AppendLine("- Document your primary build and test commands here.");
            }

            if (csprojs.Count > 0)
            {
                md.AppendLine();
                md.AppendLine("## Detected .NET Projects");
                foreach (var proj in csprojs)
                {
                    md.AppendLine($"- `{proj}`");
                }
            }

            md.AppendLine();
            md.AppendLine("## Coding Conventions");
            md.AppendLine("- Maintain 0 Errors and 0 Warnings on builds.");
            md.AppendLine("- Keep changes scoped to the requested files and verify with unit tests.");

            await File.WriteAllTextAsync(targetFile, md.ToString());
            return $"[green]✓ Generated workspace guide at {Markup.Escape(Path.GetRelativePath(cwd, targetFile).Replace('\\', '/'))}[/]";
        }

        public static async Task<string> HandleSessions(string args, IServiceProvider sp)
        {
            await Task.CompletedTask;
            string cwd = AppState.CurrentCwd ?? Directory.GetCurrentDirectory();
            var sessions = AgentSessionStore.ListSessions(cwd, limit: 15);
            if (sessions.Count == 0)
            {
                return "[grey]No saved sessions found in .claude4net/sessions.[/]";
            }

            var sb = new StringBuilder();
            sb.AppendLine($"[bold cyan]Recent Workspace Sessions ({sessions.Count}):[/]");
            foreach (var s in sessions)
            {
                string currentMarker = string.Equals(s.SessionId, AppState.SessionId, StringComparison.OrdinalIgnoreCase)
                    ? " [green](active)[/]"
                    : "";
                string provider = s.Record?.Provider ?? "unknown";
                string model = s.Record?.Model ?? "unknown";
                sb.AppendLine($"  - [bold]{Markup.Escape(s.SessionId)}[/]{currentMarker} | {Markup.Escape(provider)}/{Markup.Escape(model)} | {s.MessageCount} msgs | {s.LastModifiedUtc:yyyy-MM-dd HH:mm:ss} UTC");
            }
            sb.AppendLine("[grey]Use '/resume <sessionId>' (or '/resume' for latest) to restore a session.[/]");
            return sb.ToString().TrimEnd();
        }

        public static async Task<string> HandleTodo(string args, IServiceProvider sp)
        {
            string sessionId = string.IsNullOrWhiteSpace(AppState.SessionId) ? "default" : AppState.SessionId;
            var todos = await TodoTool.GetTodosForSessionAsync(sessionId);

            if (todos.Count == 0)
            {
                return "[grey]No todo items in the current session checklist.[/]";
            }

            var sb = new StringBuilder();
            sb.AppendLine($"[bold cyan]Session Todo Checklist ({todos.Count(t => t.status == "completed")}/{todos.Count} completed):[/]");
            foreach (var item in todos)
            {
                string icon = item.status switch
                {
                    "completed" => "[green]✓[/]",
                    "in_progress" => "[yellow]⟳[/]",
                    _ => "[grey]○[/]"
                };
                sb.AppendLine($"  {icon} [[{Markup.Escape(item.id)}]] {Markup.Escape(item.content)} [grey]({Markup.Escape(item.status)}, {Markup.Escape(item.priority)})[/]");
            }
            return sb.ToString().TrimEnd();
        }

        private static string RunGitCommand(string workingDir, string gitArgs)
        {
            try
            {
                var psi = new ProcessStartInfo
                {
                    FileName = "git",
                    Arguments = gitArgs,
                    WorkingDirectory = workingDir,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                    CreateNoWindow = true
                };

                using var proc = Process.Start(psi);
                if (proc == null) return string.Empty;
                string output = proc.StandardOutput.ReadToEnd();
                proc.WaitForExit(5000);
                return output;
            }
            catch
            {
                return string.Empty;
            }
        }
    }
}
