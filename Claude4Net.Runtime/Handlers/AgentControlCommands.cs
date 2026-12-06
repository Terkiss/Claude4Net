using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Claude4Net.SDK;
using Claude4Net.SDK.Events;
using Claude4Net.Api;
using Microsoft.Extensions.DependencyInjection;
using Spectre.Console;

namespace Claude4Net.Runtime.Handlers
{
    public static class AgentControlCommands
    {
        public static async Task<string> HandleResume(string args, IServiceProvider sp, Action<long>? setVersion = null, Action<ILLMProvider>? setProviderHistory = null)
        {
            if (string.IsNullOrEmpty(AppState.CurrentCwd))
            {
                return "[bold red]Error:[/] Workspace is not set. Use /setworkspace first.";
            }

            string targetId = args.Trim();
            if (string.IsNullOrWhiteSpace(targetId) || targetId.Equals("latest", StringComparison.OrdinalIgnoreCase))
            {
                string? latest = AgentSessionStore.GetLatestSessionId(AppState.CurrentCwd);
                if (string.IsNullOrEmpty(latest))
                {
                    return "[bold yellow]Usage:[/] /resume <sessionId> (No saved sessions found in workspace)";
                }
                targetId = latest;
            }

            var sessionRecord = await AgentSessionStore.LoadSessionRecordAsync(AppState.CurrentCwd, targetId);
            var sessionStore = new AgentSessionStore(AppState.CurrentCwd, targetId);
            var savedHistory = await sessionStore.LoadConversationHistoryAsync();

            if (sessionRecord == null && savedHistory.Count == 0)
            {
                return $"[bold red]Error:[/] Session '{targetId}' not found in workspace.";
            }

            string providerName = sessionRecord?.Provider ?? AppState.ActiveProvider;
            string modelName = sessionRecord?.Model ?? AppState.ActiveModel;

            var eventStore = new FileAgentEventStore(AppState.CurrentCwd);
            var resumeEvents = await eventStore.GetEventsAsync(targetId);
            var resumeSnapshot = await eventStore.GetLatestSnapshotAsync(targetId);
            var state = AgentStateReconstructor.Reconstruct(resumeEvents, resumeSnapshot);

            AppState.SessionId = targetId;
            AppState.ActiveProvider = providerName;
            AppState.ActiveModel = modelName;
            if (sessionRecord != null)
            {
                AppState.CurrentPermissionMode = sessionRecord.PermissionMode;
            }

            var providerRegistry = sp.GetRequiredService<ProviderRegistry>();
            ILLMProvider resumeProvider;
            try
            {
                resumeProvider = providerRegistry.CreateProvider(providerName, sp);
            }
            catch
            {
                resumeProvider = providerName switch
                {
                    "gemini" => sp.GetRequiredService<GeminiProvider>(),
                    "gemini-cli" => sp.GetRequiredService<GeminiCliProvider>(),
                    "ollama" => sp.GetRequiredService<OllamaProvider>(),
                    _ => sp.GetRequiredService<ClaudeService>()
                };
            }

            var effectiveHistory = savedHistory.Count >= state.History.Count ? savedHistory : state.History;
            resumeProvider.SetHistory(effectiveHistory);
            setVersion?.Invoke(state.LastVersion);
            setProviderHistory?.Invoke(resumeProvider);

            return $"Session {targetId} resumed. ({effectiveHistory.Count} messages, Version {state.LastVersion})";
        }

        public static async Task<string> HandleReplay(string args, IServiceProvider sp)
        {
            string replaySessionId = !string.IsNullOrWhiteSpace(args) ? args.Trim() : AppState.SessionId;
            string ws = AppState.CurrentCwd ?? Directory.GetCurrentDirectory();
            var eventStore = new FileAgentEventStore(ws);
            
            var events = await eventStore.GetEventsAsync(replaySessionId);
            if (!events.Any())
            {
                return $"[yellow]No events found for session {replaySessionId}[/]";
            }

            var replayTable = new Table().Border(TableBorder.Rounded);
            replayTable.AddColumn("[bold cyan]Ver[/]");
            replayTable.AddColumn("[bold yellow]Time[/]");
            replayTable.AddColumn("[bold green]Event Type[/]");
            replayTable.AddColumn("[bold white]Summary[/]");

            foreach (var e in events)
            {
                string summary = e switch
                {
                    UserPromptReceivedEvent up => up.Prompt,
                    AgentThoughtEvent at => at.Thought,
                    ToolCalledEvent tc => tc.ToolName,
                    ToolResultEvent tr => tr.Result,
                    FinalResponseGeneratedEvent fr => fr.Response,
                    _ => ""
                };
                if (summary.Length > 50) summary = summary.Substring(0, 47) + "...";
                replayTable.AddRow(e.Version.ToString(), e.Timestamp.ToString("HH:mm:ss"), e.EventType, Markup.Escape(summary));
            }
            AnsiConsole.Write(new Panel(replayTable) { Header = new PanelHeader($"Event Replay: {replaySessionId}"), Border = BoxBorder.Rounded });
            
            return $"Replayed {events.Count()} events for session {replaySessionId}";
        }
    }
}
