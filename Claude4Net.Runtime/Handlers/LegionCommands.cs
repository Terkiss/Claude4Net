using System;
using System.Text;
using System.Threading.Tasks;
using Claude4Net.Runtime.Actors;
using Claude4Net.SDK;
using Claude4Net.SDK.Actors;
using Spectre.Console;

namespace Claude4Net.Runtime.Handlers
{
    /// <summary>
    /// Slash-command-only (<c>/agent-legion</c> and <c>/legion</c>) entry point for the Terukirdo Protocol v6.0
    /// Octa-Ralph Legion Commander and lock-free <c>#seq</c> Tactical Radio board.
    /// </summary>
    public static class LegionCommands
    {
        public static Task<string> HandleLegion(string args, IServiceProvider sp)
        {
            _ = sp;
            string trimmed = (args ?? string.Empty).Trim();

            if (trimmed.Equals("status", StringComparison.OrdinalIgnoreCase))
            {
                int activeActors = SubagentActorEngine.Instance.ActiveActorCount;
                var radioMsgs = SharedContextBlackboard.Instance.ReadRadioSince(0);
                string? objective = SharedContextBlackboard.Instance.GetDirective("legion_objective");
                return Task.FromResult(
                    $"[bold cyan]Agent Legion Status:[/]\n" +
                    $"  Active Actors: [bold]{activeActors}[/]\n" +
                    $"  Tactical Radio Messages: [bold]{radioMsgs.Count}[/]\n" +
                    $"  Current Objective: [bold]{Markup.Escape(objective ?? "(none)")}[/]");
            }

            if (trimmed.Equals("radio", StringComparison.OrdinalIgnoreCase))
            {
                var radioMsgs = SharedContextBlackboard.Instance.ReadRadioSince(0);
                if (radioMsgs.Count == 0)
                {
                    return Task.FromResult("[grey]Tactical Radio board is empty (0 messages).[/]");
                }

                var sb = new StringBuilder();
                sb.AppendLine($"[bold cyan]Peer Tactical Radio Board ({radioMsgs.Count} messages):[/]");
                foreach (var m in radioMsgs)
                {
                    sb.AppendLine($"  [bold yellow]#{m.Seq}[/] [[{Markup.Escape(m.Channel)}]] [cyan]{Markup.Escape(m.SenderId)}[/]: {Markup.Escape(m.Content)}");
                }
                return Task.FromResult(sb.ToString().TrimEnd());
            }

            if (trimmed.Equals("reset", StringComparison.OrdinalIgnoreCase))
            {
                SharedContextBlackboard.Instance.ResetRadio();
                return Task.FromResult("[green]Tactical Radio board has been reset (#seq = 0).[/]");
            }

            string effectiveObjective = string.IsNullOrEmpty(trimmed)
                ? "Autonomous Octa-Ralph Legion Execution"
                : trimmed;

            using var legionScope = LegionExecutionScope.Authorize();
            var commander = SubagentActorEngine.Instance.Spawn(new SubagentActorDescriptor
            {
                Name = "Legion-Commander",
                Role = SubagentRolePresets.LegionCommander,
                Provider = "inherit",
                Model = "inherit",
                WorkspaceRoot = AppState.CurrentCwd
            });

            SharedContextBlackboard.Instance.SetDirective("legion_objective", effectiveObjective);
            var kickoffRadio = SharedContextBlackboard.Instance.PostRadio("Legion-Commander", effectiveObjective, "command");

            return Task.FromResult(
                $"[bold green]✓ Agent Legion Commander Activated[/]\n" +
                $"  Commander Actor ID: [bold cyan]{Markup.Escape(commander.Id)}[/]\n" +
                $"  Role: [bold]{Markup.Escape(commander.Role)}[/] (Provider: [cyan]{Markup.Escape(commander.Descriptor.Provider ?? "")}[/], Model: [cyan]{Markup.Escape(commander.Descriptor.Model ?? "")}[/])\n" +
                $"  Kickoff Radio Seq: [bold yellow]#{kickoffRadio.Seq}[/]\n" +
                $"  Objective: {Markup.Escape(effectiveObjective)}");
        }
    }
}
