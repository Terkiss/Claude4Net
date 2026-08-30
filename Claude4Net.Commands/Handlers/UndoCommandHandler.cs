using System;
using System.Linq;
using System.Threading.Tasks;
using Claude4Net.Runtime.Transactions;
using Claude4Net.SDK;
using Spectre.Console;

namespace Claude4Net.Commands.Handlers
{
    public static class UndoCommandHandler
    {
        public static async Task<string> HandleUndo(string args, IServiceProvider sp)
        {
            string trimmed = (args ?? string.Empty).Trim();

            if (trimmed.Equals("list", StringComparison.OrdinalIgnoreCase))
            {
                var history = await FileTransactionManager.Instance.ListTransactionsAsync();
                if (history.Count == 0)
                {
                    return "[yellow]No file transaction history found.[/]";
                }

                var table = new Table().Border(TableBorder.Rounded);
                table.AddColumn("[bold]Transaction ID[/]");
                table.AddColumn("[bold]Timestamp (UTC)[/]");
                table.AddColumn("[bold]Status[/]");
                table.AddColumn("[bold]Files[/]");
                table.AddColumn("[bold]Description[/]");

                foreach (var tx in history.Take(10))
                {
                    string statusColor = tx.Status switch
                    {
                        TransactionStatus.Active => "cyan",
                        TransactionStatus.Committed => "green",
                        TransactionStatus.RolledBack => "grey",
                        _ => "red"
                    };

                    table.AddRow(
                        Markup.Escape(tx.Id),
                        tx.Timestamp.ToString("yyyy-MM-dd HH:mm:ss"),
                        $"[{statusColor}]{tx.Status}[/]",
                        tx.Snapshots.Count.ToString(),
                        Markup.Escape(tx.Description)
                    );
                }

                var sw = new System.IO.StringWriter();
                AnsiConsole.Create(new AnsiConsoleSettings { Out = new AnsiConsoleOutput(sw) }).Write(table);
                return sw.ToString();
            }

            string? targetTxId = string.IsNullOrWhiteSpace(trimmed) ? null : trimmed;
            var result = await FileTransactionManager.Instance.RollbackAsync(targetTxId);

            if (!result.Success && result.Errors.Count == 0 && result.RestoredFiles.Count == 0 && result.DeletedCreatedFiles.Count == 0)
            {
                return $"[yellow]{Markup.Escape(result.Message)}[/]";
            }

            var sb = new System.Text.StringBuilder();
            if (result.Success)
            {
                sb.AppendLine($"[bold green]✓ {Markup.Escape(result.Message)}[/]");
            }
            else
            {
                sb.AppendLine($"[bold red]✗ {Markup.Escape(result.Message)}[/]");
            }

            if (result.RestoredFiles.Count > 0)
            {
                sb.AppendLine("[cyan]Restored Files:[/]");
                foreach (var f in result.RestoredFiles)
                {
                    sb.AppendLine($"  [green]↺[/] {Markup.Escape(f)}");
                }
            }

            if (result.DeletedCreatedFiles.Count > 0)
            {
                sb.AppendLine("[cyan]Deleted Uncommitted New Files:[/]");
                foreach (var f in result.DeletedCreatedFiles)
                {
                    sb.AppendLine($"  [red]✕[/] {Markup.Escape(f)}");
                }
            }

            if (result.Errors.Count > 0)
            {
                sb.AppendLine("[red]Errors encountered:[/]");
                foreach (var err in result.Errors)
                {
                    sb.AppendLine($"  [bold red]![/] {Markup.Escape(err)}");
                }
            }

            return sb.ToString();
        }
    }
}
