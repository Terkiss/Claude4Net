using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http;
using Spectre.Console;
using Claude4Net.SDK;
using Claude4Net.SDK.Events;
using Claude4Net.Runtime;
using Claude4Net.Api;
using Claude4Net.Tools;
using Claude4Net.Commands;
using Claude4Net.Discord;
using Claude4Net.Dashboard;
using Claude4Net.Cli.Bootstrap;

// ============================================================================
// Claude4Net CLI Entry Point
// ============================================================================

var options = CliOptions.Parse(args);

int startupValidationExitCode = CliStartupGuard.Validate(options, Console.Error);
if (startupValidationExitCode != 0)
{
    return startupValidationExitCode;
}

foreach (string warning in options.Warnings)
{
    Console.Error.WriteLine($"Warning: {warning}");
}

if (options.WorkspaceDir != null)
{
    if (!Directory.Exists(options.WorkspaceDir))
    {
        Console.Error.WriteLine($"Error: workspace directory '{options.WorkspaceDir}' does not exist.");
        return 1;
    }
    AppState.CurrentCwd = Path.GetFullPath(options.WorkspaceDir);
}
else if (string.IsNullOrEmpty(AppState.CurrentCwd))
{
    AppState.CurrentCwd = AppState.OriginalCwd ?? Environment.CurrentDirectory;
}

// Register additional allowed directories (--add-dir)
foreach (var extraDir in options.AdditionalDirectories)
{
    if (Directory.Exists(extraDir))
    {
        string fullExtra = Path.GetFullPath(extraDir);
        if (!PermissionEnforcer.ActiveProfile.AllowedFolders.Contains(fullExtra, StringComparer.OrdinalIgnoreCase))
        {
            PermissionEnforcer.ActiveProfile.AllowedFolders.Add(fullExtra);
        }
    }
}

if (!string.IsNullOrWhiteSpace(options.EffortLevel))
{
    AppState.ActiveEffort = options.EffortLevel;
    Environment.SetEnvironmentVariable("CLAUDE4NET_EFFORT_LEVEL", options.EffortLevel);
}
else if (EffortScope.IsValidEffort(Environment.GetEnvironmentVariable("CLAUDE4NET_EFFORT_LEVEL"), out string envEffort))
{
    AppState.ActiveEffort = envEffort;
}
else
{
    AppState.ActiveEffort = null;
}

// Load configuration and resolve provider/model settings precedence
var globalConfig = await SettingsManager.GetMergedSettingsAsync();
SettingsManager.ApplyPrecedence(globalConfig, options.Provider, options.Model);

// Handle session resume (-c / --continue / --resume)
if (!string.IsNullOrWhiteSpace(options.ResumeSessionId))
{
    AppState.SessionId = options.ResumeSessionId.Trim();
}
else if (options.ContinueLatestSession && !string.IsNullOrEmpty(AppState.CurrentCwd))
{
    string? latestId = AgentSessionStore.GetLatestSessionId(AppState.CurrentCwd);
    if (!string.IsNullOrEmpty(latestId))
    {
        AppState.SessionId = latestId;
    }
}

// --- 1. Dependency Injection Configuration ---
var services = new ServiceCollection();
CliServiceRegistration.ConfigureServices(services);

await using var serviceProvider = services.BuildServiceProvider();

// Handle Permission Mode
if (options.PermissionModeArg != null)
{
    if (CliOptions.TryParsePermissionMode(options.PermissionModeArg, out var parsedMode))
    {
        AppState.CurrentPermissionMode = parsedMode;
    }
    else
    {
        Console.Error.WriteLine($"Error: invalid permission mode '{options.PermissionModeArg}'.");
        return 1;
    }
}

// Doctor Command Path
if (options.IsDoctor)
{
    var cmd = CommandRegistry.FindCommand("/doctor");
    if (cmd?.Handler == null)
    {
        Console.Error.WriteLine("Error: /doctor command not found in Registry.");
        return 1;
    }

    var res = await cmd.Handler(options.DoctorArgs ?? "", serviceProvider);
    Console.WriteLine(res);
    Console.Out.Flush();
    return 0;
}

// MCP CLI Subcommand Path (claude4net mcp list|add|remove|reload)
if (options.IsMcpSubcommand)
{
    var cmd = CommandRegistry.FindCommand("/mcp");
    if (cmd?.Handler == null)
    {
        Console.Error.WriteLine("Error: /mcp command not found in Registry.");
        return 1;
    }

    var res = await cmd.Handler(options.McpSubcommandArgs ?? "list", serviceProvider);
    AnsiConsole.MarkupLine(res);
    Console.Out.Flush();
    return 0;
}

// Smoke Test Path
if (options.SmokeExit)
{
    var cmd = CommandRegistry.FindCommand("/exit");
    if (cmd != null && cmd.Handler != null)
    {
        var res = await cmd.Handler("", serviceProvider);
        Console.WriteLine(res);
        Console.Out.Flush();
        return 0;
    }
    else
    {
        Console.Error.WriteLine("Error: /exit command not found in Registry.");
        return 1;
    }
}

// Dynamic Plugin Loading & MCP Server Initialization
string pluginsPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "plugins");
var orchestrator = serviceProvider.GetRequiredService<ToolOrchestrator>();
orchestrator.ReloadDynamicPlugins(pluginsPath);
if (!options.IsPrintMode)
{
    foreach (var diagnostic in orchestrator.LastPluginLoadDiagnostics)
    {
        AnsiConsole.MarkupLine($"[yellow][[PLUGIN]] {Markup.Escape(diagnostic)}[/]");
    }
}
await McpConfigManager.InitializeServersAsync(orchestrator, AppState.CurrentCwd, quiet: options.IsPrintMode);

// Headless One-Shot Print Mode (-p / --print / --prompt)
if (options.IsPrintMode)
{
    AppState.IsInteractive = false;
    string promptText = options.Prompt ?? string.Empty;

    if (string.IsNullOrWhiteSpace(promptText) && Console.IsInputRedirected)
    {
        string rawStdin = await Console.In.ReadToEndAsync();
        if (options.InputFormat == "stream-json")
        {
            var extracted = new List<string>();
            foreach (var line in rawStdin.Split('\n', StringSplitOptions.RemoveEmptyEntries))
            {
                string trimmed = line.Trim();
                if (!trimmed.StartsWith("{")) continue;
                try
                {
                    using var doc = JsonDocument.Parse(trimmed);
                    if (doc.RootElement.TryGetProperty("prompt", out var p) && p.ValueKind == JsonValueKind.String)
                        extracted.Add(p.GetString() ?? "");
                    else if (doc.RootElement.TryGetProperty("content", out var c) && c.ValueKind == JsonValueKind.String)
                        extracted.Add(c.GetString() ?? "");
                    else if (doc.RootElement.TryGetProperty("text", out var t) && t.ValueKind == JsonValueKind.String)
                        extracted.Add(t.GetString() ?? "");
                }
                catch { }
            }
            promptText = string.Join("\n", extracted);
        }
        else
        {
            promptText = rawStdin.Trim();
        }
    }

    if (string.IsNullOrWhiteSpace(promptText))
    {
        Console.Error.WriteLine("Error: No prompt provided for -p / --print mode.");
        return 1;
    }

    var router = serviceProvider.GetRequiredService<ISmartRouter>();
    var decision = router.Route(promptText);
    var providerRegistry = serviceProvider.GetRequiredService<ProviderRegistry>();
    ILLMProvider provider;
    try
    {
        provider = providerRegistry.CreateProvider(decision.SelectedProvider, serviceProvider);
    }
    catch
    {
        provider = decision.SelectedProvider switch
        {
            "gemini" => serviceProvider.GetRequiredService<GeminiProvider>(),
            "gemini-cli" => serviceProvider.GetRequiredService<GeminiCliProvider>(),
            "ollama" => serviceProvider.GetRequiredService<OllamaProvider>(),
            _ => serviceProvider.GetRequiredService<ClaudeService>()
        };
    }

    var headlessObserver = new HeadlessPrintObserver(options.OutputFormat);
    var headlessOutput = new HeadlessOutputHandler(options.OutputFormat, headlessObserver);
    var cliApproval = serviceProvider.GetRequiredService<IUserApprovalHandler>();

    var agent = new AgentLoop(
        orchestrator,
        serviceProvider,
        serviceProvider.GetRequiredService<IInputBroker>(),
        router,
        serviceProvider.GetRequiredService<Claude4Net.Runtime.Services.RAGService>(),
        serviceProvider.GetRequiredService<Claude4Net.Runtime.Services.TelemetryService>(),
        serviceProvider.GetRequiredService<Claude4Net.Runtime.Services.ISelfHealingService>(),
        serviceProvider.GetRequiredService<IAppState>(),
        serviceProvider.GetService<IEmbeddingProvider>(),
        broadcaster: null,
        observer: headlessObserver);

    try
    {
        await agent.RunAsync(promptText, headlessOutput, provider, decision.SelectedModel, cliApproval);
        Console.Out.Flush();
        return headlessObserver.HasError ? 1 : 0;
    }
    catch (Exception ex)
    {
        if (options.OutputFormat is "json" or "stream-json")
        {
            Console.WriteLine(JsonSerializer.Serialize(new
            {
                type = "result",
                subtype = "error",
                is_error = true,
                session_id = AppState.SessionId,
                error = ex.Message
            }));
        }
        else
        {
            Console.Error.WriteLine($"Error: {ex.Message}");
        }
        return 1;
    }
}

if (options.StartDashboard)
{
    AnsiConsole.MarkupLine("[grey][[INFO]] Web Dashboard starting on http://localhost:5000...[/]");
    try
    {
        await DashboardServer.StartAsync(Array.Empty<string>(), DashboardServer.DefaultPort);
        AnsiConsole.MarkupLine("[bold green][[OK]] Web Dashboard started at http://localhost:5000[/]");
    }
    catch (Exception ex)
    {
        AnsiConsole.MarkupLine($"[bold red][[ERROR]] Web Dashboard failed to start:[/] [yellow]{Markup.Escape(ex.Message)}[/]");
        AnsiConsole.MarkupLine("[grey][[INFO]] CLI will continue without Dashboard.[/]");
    }
}

if (options.StartApi)
{
    var apiServer = serviceProvider.GetRequiredService<Claude4Net.Runtime.ApiServer.Claude4NetApiServer>();
    try
    {
        await apiServer.StartAsync(new Claude4Net.Runtime.ApiServer.Claude4NetApiServerOptions
        {
            Port = options.ApiPort,
            ApiKey = options.ApiKey,
            BindAddress = options.ApiBind,
            AllowRemote = options.ApiAllowRemote,
            CertificatePath = options.ApiCertificatePath,
            CertificatePasswordEnvironmentVariable = options.ApiCertificatePasswordEnvironmentVariable,
            RequestTimeout = TimeSpan.FromSeconds(options.ApiTimeoutSeconds)
        });
        AnsiConsole.MarkupLine($"[bold green][[OK]] In-Process OpenAI API Server started at {Markup.Escape(apiServer.Url)}[/]");
        string displayKey = apiServer.TakeApiKeyForDisplay() ?? "[redacted]";
        AnsiConsole.MarkupLine($"[grey]      Bearer Auth Key:[/] [cyan]{Markup.Escape(displayKey)}[/]");
    }
    catch (Exception ex)
    {
        AnsiConsole.MarkupLine($"[bold red][[ERROR]] API Server failed to start:[/] [yellow]{Markup.Escape(ex.Message)}[/]");
    }
}

// --- 2. Initialize and Start (UI Rendering) ---
AnsiConsole.Write(new FigletText("Claude4Net").Color(Color.Orange1));
AnsiConsole.MarkupLine("[bold red]YOLO Mode Support Enabled.[/] Use [bold]!yolo[/] for root access.");
AnsiConsole.MarkupLine("[grey]Tip: Press [bold white]ESC[/] during execution to cancel current task.[/]\n");

var broker = serviceProvider.GetRequiredService<IInputBroker>();
var mainCts = new CancellationTokenSource();

// Process input based on mode (Piped vs Interactive)
if (Console.IsInputRedirected)
{
    // --- Piped Input Path ---
    var cliOutput = new CliOutputHandler();
    var cliApproval = serviceProvider.GetRequiredService<IUserApprovalHandler>();
    string? rawLine;
    while (!mainCts.Token.IsCancellationRequested && (rawLine = Console.ReadLine()) != null)
    {
        string input = rawLine.Trim();
        if (string.IsNullOrWhiteSpace(input)) continue;

        if (input.StartsWith("!") || input.StartsWith("/"))
        {
            string cmdName = input.Split(' ')[0];
            string cmdArgs = input.Contains(' ') ? input.Substring(input.IndexOf(' ') + 1) : "";

            var cmd = CommandRegistry.FindCommand(cmdName);
            if (cmd != null && cmd.Handler != null)
            {
                var res = await cmd.Handler(cmdArgs, serviceProvider);
                AnsiConsole.MarkupLine(res);
                Console.Out.Flush();

                if (cmd.Name == "exit")
                {
                    mainCts.Cancel();
                    break;
                }
                continue;
            }
        }

        var router = serviceProvider.GetRequiredService<ISmartRouter>();
        var decision = router.Route(input);
        var providerRegistry = serviceProvider.GetRequiredService<ProviderRegistry>();
        ILLMProvider provider;
        try
        {
            provider = providerRegistry.CreateProvider(decision.SelectedProvider, serviceProvider);
        }
        catch
        {
            provider = decision.SelectedProvider switch
            {
                "gemini" => serviceProvider.GetRequiredService<GeminiProvider>(),
                "gemini-cli" => serviceProvider.GetRequiredService<GeminiCliProvider>(),
                "ollama" => serviceProvider.GetRequiredService<OllamaProvider>(),
                _ => serviceProvider.GetRequiredService<ClaudeService>()
            };
        }

        var agent = serviceProvider.GetRequiredService<AgentLoop>();

        try
        {
            await agent.RunAsync(input, cliOutput, provider, decision.SelectedModel, cliApproval, mainCts.Token);
        }
        catch (OperationCanceledException) { }
        catch (Exception ex)
        {
            AnsiConsole.MarkupLine($"[bold red]Error:[/] {Markup.Escape(ex.Message)}");
        }
    }
}
else
{
    // --- Interactive Mode Path (Producer-Consumer Model) ---

    // Start Discord Listener for all interactive branches
    var discordService = serviceProvider.GetRequiredService<DiscordListenerService>();
    _ = discordService.StartAsync();

    // Use LumenCliApp if requested via --lumen
    if (options.UseLumen && !options.LegacyCli)
    {
        var app = new Claude4Net.Cli.Ui.LumenCliApp(serviceProvider);
        await app.RunAsync(mainCts.Token, options.InteractivePrompt);
    }
    else
    {
        // --- Legacy Interactive Mode Path ---

        // ESC Watcher Task
        _ = Task.Run(() =>
        {
            while (!mainCts.Token.IsCancellationRequested)
            {
                if (Console.KeyAvailable)
                {
                    var key = Console.ReadKey(true);
                    if (key.Key == ConsoleKey.Escape)
                    {
                        mainCts.Cancel();
                        AnsiConsole.MarkupLine("\n[bold red] Cancellation requested via ESC.[/]");
                    }
                }
                Thread.Sleep(100);
            }
        });

        // [Producer] Task to capture user input
        var producerTask = Task.Run(async () =>
        {
            var cliOutput = new CliOutputHandler();
            var cliApproval = serviceProvider.GetRequiredService<IUserApprovalHandler>();
            while (!mainCts.Token.IsCancellationRequested)
            {
                try
                {
                    if (CliUserApprovalHandler.PendingApproval == null)
                        Console.Write("> ");

                    string? rawInput = Console.ReadLine();
                    if (rawInput == null)
                    {
                        mainCts.Cancel();
                        break;
                    }

                    string input = rawInput.Trim();

                    if (CliUserApprovalHandler.PendingApproval != null)
                    {
                        var tcs = CliUserApprovalHandler.PendingApproval;
                        CliUserApprovalHandler.PendingApproval = null;
                        tcs.TrySetResult(input);
                        continue;
                    }

                    var sb = new System.Text.StringBuilder(input);
                    Thread.Sleep(15);
                    while (Console.KeyAvailable)
                    {
                        string? nextLine = Console.ReadLine();
                        if (nextLine != null)
                        {
                            sb.AppendLine();
                            sb.Append(nextLine);
                        }
                        Thread.Sleep(15);
                    }
                    input = sb.ToString();

                    if (string.IsNullOrWhiteSpace(input)) continue;

                    if (input.StartsWith("!") || input.StartsWith("/"))
                    {
                        string[] parts = input.Split(' ', 2);
                        string cmdName = parts[0];
                        string cmdArgs = parts.Length > 1 ? parts[1] : "";

                        var cmd = CommandRegistry.FindCommand(cmdName);
                        if (cmd != null && cmd.Handler != null)
                        {
                            var res = await cmd.Handler(cmdArgs, serviceProvider);
                            AnsiConsole.MarkupLine(res);
                            Console.Out.Flush();

                            if (cmd.Name == "exit")
                            {
                                mainCts.Cancel();
                                break;
                            }
                            continue;
                        }
                    }

                    broker.TryWrite(new InputContext(input, cliOutput, cliApproval));
                }
                catch (Exception ex)
                {
                    AnsiConsole.Console.Write(new Markup($"[bold red][[CLI]] Error:[/] {Markup.Escape(ex.Message)}\n"));
                }
            }
        });

        // [Consumer] Main loop to execute AgentLoop from broker messages
        while (!mainCts.Token.IsCancellationRequested)
        {
            var agent = serviceProvider.GetRequiredService<AgentLoop>();

            try
            {
                await agent.ListenAsync(mainCts.Token);
            }
            catch (OperationCanceledException) { }
        }

        await producerTask;
    }
}

AnsiConsole.MarkupLine("[grey]Exiting main loop...[/]");
Console.Out.Flush();
Thread.Sleep(200);
return 0;

public class CliOutputHandler : IOutputHandler
{
    public Task WriteAsync(string text) => Task.CompletedTask;

    public Task CompleteAsync(string finalMessage) => Task.CompletedTask;

    public Task SendFileAsync(string filePath, string? text = null)
    {
        if (!string.IsNullOrEmpty(text))
            AnsiConsole.Console.Write(new Markup($"[bold blue][[CLI]][/] {Markup.Escape(text)}\n"));

        AnsiConsole.Console.Write(new Markup($"[bold blue][[CLI]][/] File available at: [underlined]{Markup.Escape(filePath)}[/]\n"));
        return Task.CompletedTask;
    }
}

public sealed class HeadlessPrintObserver : IAgentRunObserver
{
    private readonly string _outputFormat;
    private string _provider = string.Empty;
    private string _model = string.Empty;
    public string LastAssistantMessage { get; private set; } = string.Empty;
    public bool HasError { get; private set; }

    public HeadlessPrintObserver(string outputFormat)
    {
        _outputFormat = outputFormat;
    }

    public Task OnEventAsync(IAgentRunEvent e)
    {
        switch (e)
        {
            case RunStartedEvent started:
                _provider = started.Provider;
                _model = started.Model;
                if (_outputFormat == "stream-json")
                {
                    Console.WriteLine(JsonSerializer.Serialize(new
                    {
                        type = "system",
                        subtype = "init",
                        session_id = started.SessionId,
                        provider = started.Provider,
                        model = started.Model
                    }));
                }
                break;

            case ThinkingDeltaEvent thinking:
                if (_outputFormat == "stream-json" && !string.IsNullOrEmpty(thinking.Delta))
                {
                    Console.WriteLine(JsonSerializer.Serialize(new
                    {
                        type = "assistant",
                        subtype = "thinking_delta",
                        delta = thinking.Delta
                    }));
                }
                break;

            case TextDeltaEvent text:
                if (!string.IsNullOrEmpty(text.Delta))
                {
                    LastAssistantMessage += text.Delta;
                }
                if (_outputFormat == "stream-json" && !string.IsNullOrEmpty(text.Delta))
                {
                    Console.WriteLine(JsonSerializer.Serialize(new
                    {
                        type = "assistant",
                        subtype = "text_delta",
                        delta = text.Delta
                    }));
                }
                else if (_outputFormat == "text" && !string.IsNullOrEmpty(text.Delta))
                {
                    Console.Write(text.Delta);
                }
                break;

            case AssistantMessageCompletedEvent:
                if (_outputFormat == "text")
                {
                    Console.WriteLine();
                }
                break;

            case ToolCallQueuedEvent toolCall:
                if (_outputFormat == "stream-json")
                {
                    Console.WriteLine(JsonSerializer.Serialize(new
                    {
                        type = "tool_call",
                        id = toolCall.ToolCallId,
                        name = toolCall.ToolName,
                        input = toolCall.Arguments
                    }));
                }
                break;

            case ToolResultReceivedEvent toolResult:
                if (_outputFormat == "stream-json")
                {
                    Console.WriteLine(JsonSerializer.Serialize(new
                    {
                        type = "tool_result",
                        tool_use_id = toolResult.ToolCallId,
                        is_error = toolResult.IsError,
                        content = toolResult.Content?.ToString() ?? string.Empty
                    }));
                }
                break;

            case RunErrorEvent err:
                HasError = true;
                if (_outputFormat == "stream-json")
                {
                    Console.WriteLine(JsonSerializer.Serialize(new
                    {
                        type = "error",
                        session_id = AppState.SessionId,
                        error = err.ErrorMessage
                    }));
                }
                break;

            case RunCompletedEvent completed:
                if (_outputFormat is "json" or "stream-json")
                {
                    Console.WriteLine(JsonSerializer.Serialize(new
                    {
                        type = "result",
                        subtype = HasError ? "error" : "success",
                        is_error = HasError,
                        session_id = completed.SessionId,
                        provider = _provider,
                        model = _model,
                        result = LastAssistantMessage,
                        duration_ms = (long)completed.Duration.TotalMilliseconds
                    }));
                }
                break;
        }

        return Task.CompletedTask;
    }
}

public sealed class HeadlessOutputHandler : IOutputHandler
{
    public HeadlessOutputHandler(string outputFormat, HeadlessPrintObserver observer)
    {
        _ = outputFormat;
        _ = observer;
    }

    public Task WriteAsync(string text) => Task.CompletedTask;

    public Task CompleteAsync(string finalMessage) => Task.CompletedTask;

    public Task SendFileAsync(string filePath, string? text = null) => Task.CompletedTask;
}
