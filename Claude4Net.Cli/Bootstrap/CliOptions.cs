using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Claude4Net.SDK;

namespace Claude4Net.Cli.Bootstrap;

/// <summary>
/// CLI options for Claude4Net.
/// </summary>
public sealed class CliOptions
{
    public const string LiteralApiKeyDeprecationWarning = "--api-key is deprecated; use --api-key-env <NAME>.";

    /// <summary>
    /// Whether to start the web dashboard (Default: true).
    /// </summary>
    public bool StartDashboard { get; set; } = true;

    /// <summary>
    /// Permission mode argument.
    /// </summary>
    public string? PermissionModeArg { get; set; }

    /// <summary>
    /// Whether to exit immediately after a smoke test.
    /// </summary>
    public bool SmokeExit { get; set; }

    /// <summary>
    /// Whether to run the doctor command.
    /// </summary>
    public bool IsDoctor { get; set; }

    /// <summary>
    /// Arguments for the doctor command.
    /// </summary>
    public string? DoctorArgs { get; set; }

    /// <summary>
    /// Whether to run the mcp CLI subcommand (e.g. claude4net mcp list|add|remove).
    /// </summary>
    public bool IsMcpSubcommand { get; set; }

    /// <summary>
    /// Arguments for the mcp CLI subcommand.
    /// </summary>
    public string? McpSubcommandArgs { get; set; }

    /// <summary>
    /// Headless one-shot print mode (-p / --print / --prompt).
    /// </summary>
    public bool IsPrintMode { get; set; }

    /// <summary>
    /// One-shot prompt string when -p / --print / --prompt is used.
    /// </summary>
    public string? Prompt { get; set; }

    /// <summary>
    /// Initial kickoff prompt for interactive TUI (-i / --prompt-interactive).
    /// </summary>
    public string? InteractivePrompt { get; set; }

    /// <summary>
    /// Output format for headless mode: "text" (default), "json", or "stream-json".
    /// </summary>
    public string OutputFormat { get; set; } = "text";

    /// <summary>
    /// Input format for headless/piped mode: "text" (default) or "stream-json".
    /// </summary>
    public string InputFormat { get; set; } = "text";

    /// <summary>
    /// Whether to resume the most recent conversation session in the workspace (-c / --continue).
    /// </summary>
    public bool ContinueLatestSession { get; set; }

    /// <summary>
    /// Specific session ID to resume (-r / --resume / --conversation).
    /// </summary>
    public string? ResumeSessionId { get; set; }

    /// <summary>
    /// Reasoning effort level (--effort low|medium|high|xhigh|max).
    /// </summary>
    public string? EffortLevel { get; set; }

    /// <summary>
    /// Additional allowed workspace directories (--add-dir <dir>).
    /// </summary>
    public List<string> AdditionalDirectories { get; } = new();

    /// <summary>
    /// Whether to use the legacy CLI interface. (Reserved for Lumen migration)
    /// </summary>
    public bool LegacyCli { get; set; }

    /// <summary>
    /// Whether to use the new Lumen interactive CLI. (Default: true)
    /// </summary>
    public bool UseLumen { get; set; } = true;

    /// <summary>
    /// Directory path for workspace option.
    /// </summary>
    public string? WorkspaceDir { get; set; }

    public string? Provider { get; set; }
    public string? Model { get; set; }

    /// <summary>
    /// Whether to start the in-process OpenAI-compatible API server.
    /// </summary>
    public bool StartApi { get; set; }

    /// <summary>
    /// Port for the in-process API server (Default: 7836).
    /// </summary>
    public int ApiPort { get; set; } = 7836;

    /// <summary>
    /// Authentication API Key for the API server (Optional, auto-generated if omitted).
    /// </summary>
    public string? ApiKey { get; set; }

    public string ApiBind { get; set; } = "127.0.0.1";

    public bool ApiAllowRemote { get; set; }

    public string? ApiCertificatePath { get; set; }

    public string? ApiCertificatePasswordEnvironmentVariable { get; set; }

    /// <summary>
    /// Request timeout in seconds for API server (Default: 600 seconds / 10 minutes).
    /// </summary>
    public int ApiTimeoutSeconds { get; set; } = 600;

    /// <summary>
    /// Validation or migration error message if invalid/deprecated arguments are supplied.
    /// </summary>
    public string? ValidationError { get; set; }

    internal string? HardValidationError { get; set; }

    public List<string> Warnings { get; } = new();

    /// <summary>
    /// Remaining non-option arguments.
    /// </summary>
    public string[] RemainingArgs { get; set; } = Array.Empty<string>();

    /// <summary>
    /// Parses the command-line arguments into a <see cref="CliOptions"/> instance.
    /// </summary>
    public static CliOptions Parse(string[] args)
    {
        var options = new CliOptions();
        var remaining = new List<string>();

        for (int i = 0; i < args.Length; i++)
        {
            var arg = args[i];

            if (arg.Equals("--dashboard", StringComparison.OrdinalIgnoreCase))
            {
                options.StartDashboard = true;
                options.ValidationError = $"{arg}: Dashboard and Lumen now start automatically. Legacy UI has been removed.";
            }
            else if (arg.Equals("--no-dashboard", StringComparison.OrdinalIgnoreCase))
            {
                options.StartDashboard = false;
            }
            else if (arg.Equals("--smoke-exit", StringComparison.OrdinalIgnoreCase))
            {
                options.SmokeExit = true;
            }
            else if (arg.Equals("--legacy-cli", StringComparison.OrdinalIgnoreCase))
            {
                options.LegacyCli = true;
                options.ValidationError = $"{arg}: Dashboard and Lumen now start automatically. Legacy UI has been removed.";
            }
            else if (arg.Equals("--lumen", StringComparison.OrdinalIgnoreCase))
            {
                options.UseLumen = true;
                options.ValidationError = $"{arg}: Dashboard and Lumen now start automatically. Legacy UI has been removed.";
            }
            else if (arg.Equals("--yolo", StringComparison.OrdinalIgnoreCase) ||
                     arg.Equals("--dangerously-skip-permissions", StringComparison.OrdinalIgnoreCase))
            {
                options.PermissionModeArg = "yolo";
            }
            else if ((arg.Equals("-p", StringComparison.Ordinal) ||
                      arg.Equals("--print", StringComparison.OrdinalIgnoreCase) ||
                      arg.Equals("--prompt", StringComparison.OrdinalIgnoreCase)))
            {
                options.IsPrintMode = true;
                options.StartDashboard = false;
                if (i + 1 < args.Length && !args[i + 1].StartsWith("-"))
                {
                    options.Prompt = args[++i];
                }
            }
            else if ((arg.Equals("-i", StringComparison.Ordinal) ||
                      arg.Equals("--prompt-interactive", StringComparison.OrdinalIgnoreCase)) && i + 1 < args.Length)
            {
                options.InteractivePrompt = args[++i];
            }
            else if (arg.Equals("--output-format", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
            {
                string fmt = args[++i].Trim().ToLowerInvariant();
                if (fmt is "text" or "json" or "stream-json")
                {
                    options.OutputFormat = fmt;
                }
                else
                {
                    options.HardValidationError = $"Invalid --output-format '{fmt}'. Valid values: text, json, stream-json.";
                    options.ValidationError = options.HardValidationError;
                }
            }
            else if (arg.Equals("--input-format", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
            {
                string fmt = args[++i].Trim().ToLowerInvariant();
                if (fmt is "text" or "stream-json")
                {
                    options.InputFormat = fmt;
                }
                else
                {
                    options.HardValidationError = $"Invalid --input-format '{fmt}'. Valid values: text, stream-json.";
                    options.ValidationError = options.HardValidationError;
                }
            }
            else if (arg.Equals("-c", StringComparison.Ordinal) ||
                     arg.Equals("--continue", StringComparison.OrdinalIgnoreCase))
            {
                options.ContinueLatestSession = true;
            }
            else if (arg.Equals("-r", StringComparison.Ordinal) ||
                     arg.Equals("--resume", StringComparison.OrdinalIgnoreCase) ||
                     arg.Equals("--conversation", StringComparison.OrdinalIgnoreCase))
            {
                if (i + 1 < args.Length && !args[i + 1].StartsWith("-"))
                {
                    options.ResumeSessionId = args[++i];
                }
                else
                {
                    options.ContinueLatestSession = true;
                }
            }
            else if (arg.Equals("--effort", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
            {
                string effort = args[++i].Trim().ToLowerInvariant();
                if (effort is "low" or "medium" or "high" or "xhigh" or "max")
                {
                    options.EffortLevel = effort;
                }
                else
                {
                    options.HardValidationError = $"Invalid --effort '{effort}'. Valid values: low, medium, high, xhigh, max.";
                    options.ValidationError = options.HardValidationError;
                }
            }
            else if (arg.Equals("--add-dir", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
            {
                options.AdditionalDirectories.Add(args[++i]);
            }
            else if (arg.Equals("--setworkspace", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
            {
                options.WorkspaceDir = args[++i];
            }
            else if (arg.Equals("--permission-mode", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
            {
                options.PermissionModeArg = args[++i];
            }
            else if (i == 0 && arg.Equals("doctor", StringComparison.OrdinalIgnoreCase))
            {
                options.IsDoctor = true;
                options.StartDashboard = false;
                options.DoctorArgs = string.Join(" ", args.Skip(1));
                break;
            }
            else if (i == 0 && arg.Equals("mcp", StringComparison.OrdinalIgnoreCase))
            {
                options.IsMcpSubcommand = true;
                options.StartDashboard = false;
                options.McpSubcommandArgs = string.Join(" ", args.Skip(1));
                break;
            }
            else if ((arg.Equals("--provider", StringComparison.OrdinalIgnoreCase) || arg.Equals("-P", StringComparison.Ordinal)) && i + 1 < args.Length)
            {
                options.Provider = args[++i];
            }
            else if ((arg.Equals("--model", StringComparison.OrdinalIgnoreCase) || arg.Equals("-m", StringComparison.Ordinal)) && i + 1 < args.Length)
            {
                options.Model = args[++i];
            }
            else if (arg.Equals("--api", StringComparison.OrdinalIgnoreCase))
            {
                if (i + 1 < args.Length && (args[i + 1].Equals("on", StringComparison.OrdinalIgnoreCase) || args[i + 1].Equals("off", StringComparison.OrdinalIgnoreCase)))
                {
                    options.StartApi = args[++i].Equals("on", StringComparison.OrdinalIgnoreCase);
                }
                else
                {
                    options.StartApi = true;
                }
            }
            else if (arg.Equals("--api-port", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
            {
                if (int.TryParse(args[++i], out int port) && port > 0)
                {
                    options.ApiPort = port;
                }
            }
            else if (arg.Equals("--api-key-env", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
            {
                string? apiKey = Environment.GetEnvironmentVariable(args[++i]);
                if (string.IsNullOrWhiteSpace(apiKey))
                {
                    options.ApiKey = null;
                    options.HardValidationError = "The environment variable specified by --api-key-env is not set or is empty.";
                    options.ValidationError = options.HardValidationError;
                }
                else
                {
                    options.ApiKey = apiKey;
                }
            }
            else if ((arg.Equals("--api-key", StringComparison.OrdinalIgnoreCase) || arg.Equals("-k", StringComparison.OrdinalIgnoreCase)) && i + 1 < args.Length)
            {
                options.ApiKey = args[++i];
                options.Warnings.Add(LiteralApiKeyDeprecationWarning);
            }
            else if (arg.Equals("--api-bind", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
            {
                options.ApiBind = args[++i];
            }
            else if (arg.Equals("--api-allow-remote", StringComparison.OrdinalIgnoreCase))
            {
                options.ApiAllowRemote = true;
            }
            else if (arg.Equals("--api-certificate", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
            {
                options.ApiCertificatePath = args[++i];
            }
            else if (arg.Equals("--api-certificate-password-env", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
            {
                options.ApiCertificatePasswordEnvironmentVariable = args[++i];
            }
            else if (arg.Equals("--api-certificate-password", StringComparison.OrdinalIgnoreCase))
            {
                if (i + 1 < args.Length) i++;
                options.StartApi = false;
                options.ValidationError = "Literal API certificate passwords are not accepted. Use --api-certificate-password-env.";
            }
            else if (arg.Equals("--api-timeout", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
            {
                if (int.TryParse(args[++i], out int timeoutSec) && timeoutSec > 0)
                {
                    options.ApiTimeoutSeconds = timeoutSec;
                }
            }
            else
            {
                remaining.Add(arg);
            }
        }

        if (options.IsPrintMode && string.IsNullOrEmpty(options.Prompt) && remaining.Count > 0)
        {
            options.Prompt = string.Join(" ", remaining);
            remaining.Clear();
        }

        options.RemainingArgs = remaining.ToArray();
        return options;
    }

    /// <summary>
    /// Helper to parse permission mode.
    /// </summary>
    public static bool TryParsePermissionMode(string raw, out PermissionMode mode)
    {
        string normalized = raw.Replace("-", "", StringComparison.OrdinalIgnoreCase)
            .Replace("_", "", StringComparison.OrdinalIgnoreCase)
            .ToLowerInvariant();

        mode = normalized switch
        {
            "readonly" => PermissionMode.ReadOnly,
            "workspacewrite" => PermissionMode.WorkspaceWrite,
            "prompt" => PermissionMode.Prompt,
            "dangerfullaccess" => PermissionMode.DangerFullAccess,
            "default" => PermissionMode.Default,
            "yolo" => PermissionMode.Yolo,
            "bypasspermissions" => PermissionMode.BypassPermissions,
            _ => default
        };

        return normalized is "readonly" or "workspacewrite" or "prompt" or "dangerfullaccess" or "default" or "yolo" or "bypasspermissions";
    }
}

internal static class CliStartupGuard
{
    internal static int Validate(CliOptions options, TextWriter errorOutput)
    {
        if (options.HardValidationError == null) return 0;

        errorOutput.WriteLine($"Error: {options.HardValidationError}");
        return 1;
    }
}
