using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Channels;
using System.Threading.Tasks;

namespace Claude4Net.Runtime.Mcp
{
    /// <summary>
    /// Standard I/O (stdio) JSON-RPC 2.0 transport for local Model Context Protocol (MCP) servers.
    /// Spawns the configured child process, performs the MCP initialize handshake, and exchanges
    /// line-delimited JSON-RPC messages over stdin/stdout.
    /// </summary>
    public sealed class McpStdioTransport : IMcpTransport
    {
        private readonly string _serverName;
        private readonly string _command;
        private readonly List<string> _args;
        private readonly Dictionary<string, string> _env;
        private readonly bool _performHandshakeOnStart;
        private readonly SemaphoreSlim _writeLock = new(1, 1);
        private readonly Channel<string> _outputChannel = Channel.CreateUnbounded<string>(new UnboundedChannelOptions
        {
            SingleReader = false,
            SingleWriter = true
        });
        private Process? _process;
        private bool _disposed;

        public McpStdioTransport(
            string serverName,
            string command,
            IEnumerable<string>? args = null,
            Dictionary<string, string>? env = null,
            bool performHandshakeOnStart = true)
        {
            _serverName = serverName ?? "mcp-server";
            _command = command ?? throw new ArgumentNullException(nameof(command));
            _args = args != null ? new List<string>(args) : new List<string>();
            _env = env != null ? new Dictionary<string, string>(env) : new Dictionary<string, string>();
            _performHandshakeOnStart = performHandshakeOnStart;
        }

        public string ServerName => _serverName;
        public bool IsRunning => _process != null && !_process.HasExited;

        public async Task StartAsync(CancellationToken ct = default)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);

            if (string.IsNullOrWhiteSpace(_command))
            {
                throw new InvalidOperationException($"MCP server '{_serverName}' has an empty command.");
            }

            string? cwd = Claude4Net.SDK.AppState.CurrentCwd;
            if (string.IsNullOrWhiteSpace(cwd) || !Directory.Exists(cwd))
            {
                cwd = Directory.GetCurrentDirectory();
            }

            var psi = new ProcessStartInfo
            {
                FileName = _command,
                WorkingDirectory = cwd,
                RedirectStandardInput = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                StandardInputEncoding = new UTF8Encoding(false),
                StandardOutputEncoding = new UTF8Encoding(false),
                StandardErrorEncoding = new UTF8Encoding(false),
                UseShellExecute = false,
                CreateNoWindow = true
            };

            foreach (var arg in _args)
            {
                psi.ArgumentList.Add(arg);
            }

            foreach (var kvp in _env)
            {
                psi.Environment[kvp.Key] = kvp.Value;
            }

            _process = new Process { StartInfo = psi, EnableRaisingEvents = true };
            _process.OutputDataReceived += (_, e) =>
            {
                if (e.Data == null)
                {
                    _outputChannel.Writer.TryComplete();
                }
                else
                {
                    _outputChannel.Writer.TryWrite(e.Data);
                }
            };
            _process.ErrorDataReceived += (_, _) => { };
            _process.Exited += (_, _) => _outputChannel.Writer.TryComplete();

            if (!_process.Start())
            {
                throw new InvalidOperationException($"Failed to start MCP server process '{_command}'.");
            }

            _process.BeginOutputReadLine();
            _process.BeginErrorReadLine();

            if (_performHandshakeOnStart)
            {
                try
                {
                    var initRequest = new
                    {
                        jsonrpc = "2.0",
                        id = 0,
                        method = "initialize",
                        @params = new
                        {
                            protocolVersion = "2024-11-05",
                            capabilities = new { },
                            clientInfo = new { name = "Claude4Net", version = "3.0.0" }
                        }
                    };

                    await SendMessageAsync(JsonSerializer.Serialize(initRequest), ct);
                    string? initResponse = await ReceiveMessageAsync(ct);
                    if (initResponse == null)
                    {
                        throw new IOException($"MCP server '{_serverName}' closed stdout before completing initialize handshake.");
                    }

                    var initializedNotification = new
                    {
                        jsonrpc = "2.0",
                        method = "notifications/initialized",
                        @params = new { }
                    };
                    await SendMessageAsync(JsonSerializer.Serialize(initializedNotification), ct);
                }
                catch
                {
                    Dispose();
                    throw;
                }
            }
        }

        public async Task SendMessageAsync(string message, CancellationToken ct = default)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);

            if (_process == null || _process.HasExited)
            {
                throw new InvalidOperationException($"MCP server '{_serverName}' process is not running.");
            }

            await _writeLock.WaitAsync(ct);
            try
            {
                string compact = message.Replace("\r", "").Replace("\n", "");
                await _process.StandardInput.WriteLineAsync(compact.AsMemory(), ct);
                await _process.StandardInput.FlushAsync(ct);
            }
            finally
            {
                _writeLock.Release();
            }
        }

        public async Task<string?> ReceiveMessageAsync(CancellationToken ct = default)
        {
            if (_disposed || _process == null) return null;

            while (await _outputChannel.Reader.WaitToReadAsync(ct))
            {
                while (_outputChannel.Reader.TryRead(out string? line))
                {
                    string trimmed = line.Trim();
                    if (trimmed.StartsWith("{"))
                    {
                        return trimmed;
                    }
                }
            }

            return null;
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            _outputChannel.Writer.TryComplete();

            try
            {
                if (_process != null && !_process.HasExited)
                {
                    _process.Kill(entireProcessTree: true);
                    _process.WaitForExit(1000);
                }
            }
            catch { }
            finally
            {
                _process?.Dispose();
                _writeLock.Dispose();
            }
        }
    }
}
