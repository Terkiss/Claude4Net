using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Claude4Net.SDK;
using Claude4Net.SDK.Events;
using Claude4Net.Api;
using Claude4Net.Runtime;
using Microsoft.Extensions.DependencyInjection;
using Spectre.Console;

namespace Claude4Net.Commands.Handlers
{
    public static class AgentControlCommands
    {
        public static async Task<string> HandleResume(string args, IServiceProvider sp, Action<long>? setVersion = null, Action<ILLMProvider>? setProviderHistory = null)
        {
            if (string.IsNullOrWhiteSpace(args))
            {
                return "[bold yellow]Usage:[/] !resume <sessionId>";
            }

            if (string.IsNullOrEmpty(AppState.CurrentCwd))
            {
                return "[bold red]Error:[/] Workspace is not set. Use /setworkspace first.";
            }

            string targetId = args.Trim();
            var sessionRecord = await AgentSessionStore.LoadSessionRecordAsync(AppState.CurrentCwd, targetId);
            if (sessionRecord == null)
            {
                return $"[bold red]Error:[/] Session '{targetId}' not found in workspace.";
            }

            AnsiConsole.MarkupLine($"[bold green]Session '{targetId}' found.[/]");
            AnsiConsole.MarkupLine($"- Start Time: {sessionRecord.StartTime}");
            AnsiConsole.MarkupLine($"- Provider: {sessionRecord.Provider}");
            AnsiConsole.MarkupLine($"- Model: {sessionRecord.Model}");
            AnsiConsole.MarkupLine($"- Permission: {sessionRecord.PermissionMode}");

            var eventStore = new FileAgentEventStore(AppState.CurrentCwd);
            var resumeEvents = await eventStore.GetEventsAsync(targetId);
            var resumeSnapshot = await eventStore.GetLatestSnapshotAsync(targetId);
            var state = AgentStateReconstructor.Reconstruct(resumeEvents, resumeSnapshot);

            AppState.SessionId = targetId;
            AppState.ActiveProvider = sessionRecord.Provider;
            AppState.ActiveModel = sessionRecord.Model;
            AppState.CurrentPermissionMode = sessionRecord.PermissionMode;

            var providerRegistry = sp.GetRequiredService<ProviderRegistry>();
            var descriptor = providerRegistry.Get(sessionRecord.Provider);
            if (descriptor != null)
            {
                AnsiConsole.MarkupLine($"[grey]Provider details: {descriptor.Label} (Transport: {descriptor.TransportKind})[/]");
            }

            ILLMProvider resumeProvider;
            try
            {
                resumeProvider = providerRegistry.CreateProvider(sessionRecord.Provider, sp);
            }
            catch (Exception ex)
            {
                return $"[bold red]Failed to initialize provider '{sessionRecord.Provider}':[/] {ex.Message}";
            }

            resumeProvider.SetHistory(state.History);
            setVersion?.Invoke(state.LastVersion);
            setProviderHistory?.Invoke(resumeProvider);

            AnsiConsole.MarkupLine($"[bold green]Successfully resumed session '{targetId}' at Version {state.LastVersion}.[/]");
            AnsiConsole.MarkupLine($"[grey]Context reconstructed: {state.History.Count} messages[/]");

            return $"Session {targetId} resumed. ({state.History.Count} messages, Version {state.LastVersion})";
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
