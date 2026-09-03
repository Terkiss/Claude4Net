namespace Claude4Net.Runtime;

/// <summary>
/// Host-side resource limits for SDK tool execution.
/// A non-positive timeout disables the wall-clock budget explicitly; the CLI
/// supplies a finite default so a misbehaving plugin cannot hold the agent loop
/// forever. Cancellation is still cooperative because an in-process plugin
/// cannot be forcefully terminated safely.
/// </summary>
public sealed class ToolExecutionOptions
{
    public TimeSpan Timeout { get; init; } = TimeSpan.FromMinutes(2);

    /// <summary>Maximum UTF-8 size of the serialized tool arguments.</summary>
    public int MaxArgumentBytes { get; init; } = 1 * 1024 * 1024;
}

public sealed class ToolExecutionTimeoutException : TimeoutException
{
    public ToolExecutionTimeoutException(string toolName, TimeSpan timeout)
        : base($"Tool '{toolName}' exceeded its {timeout.TotalSeconds:0.###} second execution budget.")
    {
        ToolName = toolName;
        Timeout = timeout;
    }

    public string ToolName { get; }
    public TimeSpan Timeout { get; }
}
