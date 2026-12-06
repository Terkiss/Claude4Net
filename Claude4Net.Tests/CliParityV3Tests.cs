using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Claude4Net.Cli.Bootstrap;
using Claude4Net.Commands;
using Claude4Net.Runtime;
using Claude4Net.Runtime.Handlers;
using Claude4Net.Runtime.Mcp;
using Claude4Net.Runtime.Services;
using Claude4Net.SDK;
using Claude4Net.Tools;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Claude4Net.Tests
{
    [Collection("AppState")]
    public class CliParityV3Tests : IDisposable
    {
        private readonly string _tempWorkspace;
        private readonly string? _prevCwd;
        private readonly string _prevSessionId;
        private readonly PermissionMode _prevPermMode;

        public CliParityV3Tests()
        {
            _prevCwd = AppState.CurrentCwd;
            _prevSessionId = AppState.SessionId;
            _prevPermMode = AppState.CurrentPermissionMode;

            _tempWorkspace = Path.Combine(Path.GetTempPath(), "c4n_parity_v3_" + Guid.NewGuid().ToString("N")[..8]);
            Directory.CreateDirectory(_tempWorkspace);
            AppState.CurrentCwd = _tempWorkspace;
            AppState.SessionId = "test-session-" + Guid.NewGuid().ToString("N")[..6];
            AppState.CurrentPermissionMode = PermissionMode.Default;
        }

        public void Dispose()
        {
            AppState.CurrentCwd = _prevCwd;
            AppState.SessionId = string.IsNullOrWhiteSpace(_prevSessionId) ? Guid.NewGuid().ToString() : _prevSessionId;
            AppState.CurrentPermissionMode = _prevPermMode;

            try
            {
                if (Directory.Exists(_tempWorkspace))
                {
                    Directory.Delete(_tempWorkspace, recursive: true);
                }
            }
            catch { }
        }

        // =====================================================================
        // Pillar 1: CLI Flags & Headless/Streaming Mode
        // =====================================================================

        [Fact]
        public void CliOptions_Parse_SupportsPrintModeAndOutputFormats()
        {
            var opts1 = CliOptions.Parse(new[] { "-p", "Explain Program.cs", "--output-format", "stream-json" });
            Assert.True(opts1.IsPrintMode);
            Assert.False(opts1.StartDashboard);
            Assert.Equal("Explain Program.cs", opts1.Prompt);
            Assert.Equal("stream-json", opts1.OutputFormat);

            var opts2 = CliOptions.Parse(new[] { "--print", "--output-format", "json", "Summarize", "repo" });
            Assert.True(opts2.IsPrintMode);
            Assert.Equal("json", opts2.OutputFormat);
            Assert.Equal("Summarize repo", opts2.Prompt);
        }

        [Fact]
        public void CliOptions_Parse_SupportsContinueResumeEffortAddDirAndYoloAlias()
        {
            var opts = CliOptions.Parse(new[]
            {
                "--continue",
                "--effort", "max",
                "--add-dir", @"C:\ExtraDir1",
                "--add-dir", @"C:\ExtraDir2",
                "--dangerously-skip-permissions",
                "-i", "Start interactive task"
            });

            Assert.True(opts.ContinueLatestSession);
            Assert.Equal("max", opts.EffortLevel);
            Assert.Equal(2, opts.AdditionalDirectories.Count);
            Assert.Equal("yolo", opts.PermissionModeArg);
            Assert.Equal("Start interactive task", opts.InteractivePrompt);

            var optsResume = CliOptions.Parse(new[] { "--resume", "sess-12345" });
            Assert.Equal("sess-12345", optsResume.ResumeSessionId);
        }

        [Fact]
        public void CliOptions_Parse_SupportsMcpSubcommand()
        {
            var opts = CliOptions.Parse(new[] { "mcp", "add", "my-server", "npx", "-y", "@modelcontextprotocol/server-filesystem" });
            Assert.True(opts.IsMcpSubcommand);
            Assert.False(opts.StartDashboard);
            Assert.Equal("add my-server npx -y @modelcontextprotocol/server-filesystem", opts.McpSubcommandArgs);
        }

        // =====================================================================
        // Pillar 2: Built-In Tools (Grep, Glob, MultiEdit, ApplyPatch, WebFetch, WebSearch, Todo, BackgroundTask)
        // =====================================================================

        [Fact]
        public async Task GrepTool_FindsRegexMatchesAndSkipsExcludedDirs()
        {
            string srcDir = Path.Combine(_tempWorkspace, "src");
            string binDir = Path.Combine(_tempWorkspace, "bin");
            Directory.CreateDirectory(srcDir);
            Directory.CreateDirectory(binDir);

            await File.WriteAllTextAsync(Path.Combine(srcDir, "Sample.cs"), "line1\npublic class TargetSymbol {}\nline3");
            await File.WriteAllTextAsync(Path.Combine(binDir, "Ignored.cs"), "public class TargetSymbol {}");

            var grep = new GrepTool();
            var resultObj = await grep.ExecuteAsync(JsonSerializer.Serialize(new
            {
                pattern = @"class\s+TargetSymbol",
                glob = "*.cs",
                context_lines = 1
            }), new { });

            using var doc = JsonDocument.Parse(JsonSerializer.Serialize(resultObj));
            Assert.Equal(1, doc.RootElement.GetProperty("matchCount").GetInt32());
            var firstMatch = doc.RootElement.GetProperty("matches")[0];
            Assert.Equal("src/Sample.cs", firstMatch.GetProperty("file").GetString());
            Assert.Equal(2, firstMatch.GetProperty("line").GetInt32());
            Assert.Equal(3, firstMatch.GetProperty("context").GetArrayLength());
        }

        [Fact]
        public async Task GlobTool_MatchesNestedPatternsSortedByLastWriteTimeDescending()
        {
            string subA = Path.Combine(_tempWorkspace, "a");
            string subB = Path.Combine(_tempWorkspace, "a", "b");
            Directory.CreateDirectory(subA);
            Directory.CreateDirectory(subB);

            string olderFile = Path.Combine(subA, "First.cs");
            string newerFile = Path.Combine(subB, "Second.cs");
            await File.WriteAllTextAsync(olderFile, "// old");
            File.SetLastWriteTimeUtc(olderFile, DateTime.UtcNow.AddMinutes(-10));

            await File.WriteAllTextAsync(newerFile, "// new");
            File.SetLastWriteTimeUtc(newerFile, DateTime.UtcNow);

            var glob = new GlobTool();
            var res = await glob.ExecuteAsync(JsonSerializer.Serialize(new { pattern = "**/*.cs" }), new { });

            using var doc = JsonDocument.Parse(JsonSerializer.Serialize(res));
            var files = doc.RootElement.GetProperty("files").EnumerateArray().Select(e => e.GetString()).ToList();
            Assert.Equal(2, files.Count);
            Assert.Equal("a/b/Second.cs", files[0]);
            Assert.Equal("a/First.cs", files[1]);
        }

        [Fact]
        public async Task MultiEditTool_AppliesSequentialEditsAtomically_AndAbortsOnFailure()
        {
            string targetFile = Path.Combine(_tempWorkspace, "Calc.cs");
            await File.WriteAllTextAsync(targetFile, "int a = 1;\nint b = 2;\nint c = 3;");

            var tool = new MultiEditTool();
            var preview = await tool.GetPreviewAsync(JsonSerializer.Serialize(new
            {
                file_path = "Calc.cs",
                edits = new[]
                {
                    new { old_string = "int a = 1;", new_string = "int a = 10;" },
                    new { old_string = "int c = 3;", new_string = "int c = 30;" }
                }
            }));
            Assert.NotNull(preview);

            await tool.ExecuteAsync(JsonSerializer.Serialize(new
            {
                file_path = "Calc.cs",
                edits = new[]
                {
                    new { old_string = "int a = 1;", new_string = "int a = 10;" },
                    new { old_string = "int c = 3;", new_string = "int c = 30;" }
                }
            }), new { });

            string updated = await File.ReadAllTextAsync(targetFile);
            Assert.Equal("int a = 10;\nint b = 2;\nint c = 30;", updated);

            // Atomic failure check: first edit matches, second edit fails -> file must remain untouched
            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                tool.ExecuteAsync(JsonSerializer.Serialize(new
                {
                    file_path = "Calc.cs",
                    edits = new[]
                    {
                        new { old_string = "int a = 10;", new_string = "int a = 999;" },
                        new { old_string = "NON_EXISTENT_LINE", new_string = "int x = 0;" }
                    }
                }), new { }));

            Assert.Equal("int a = 10;\nint b = 2;\nint c = 30;", await File.ReadAllTextAsync(targetFile));
        }

        [Fact]
        public async Task ApplyPatchTool_AppliesCodexAddUpdateAndDeleteOperations()
        {
            string existingFile = Path.Combine(_tempWorkspace, "Existing.txt");
            string obsoleteFile = Path.Combine(_tempWorkspace, "Obsolete.txt");
            await File.WriteAllTextAsync(existingFile, "alpha\nbeta\ngamma");
            await File.WriteAllTextAsync(obsoleteFile, "remove me");

            string patchText = string.Join("\n", new[]
            {
                "*** Begin Patch",
                "*** Update File: Existing.txt",
                "@@",
                " alpha",
                "-beta",
                "+beta_updated",
                " gamma",
                "*** Add File: Added.txt",
                "+hello world",
                "+second line",
                "*** Delete File: Obsolete.txt",
                "*** End Patch"
            });

            var patchTool = new ApplyPatchTool();
            await patchTool.ExecuteAsync(JsonSerializer.Serialize(new { patch = patchText }), new { });

            Assert.Equal("alpha\nbeta_updated\ngamma", await File.ReadAllTextAsync(existingFile));
            Assert.Equal("hello world\nsecond line", await File.ReadAllTextAsync(Path.Combine(_tempWorkspace, "Added.txt")));
            Assert.False(File.Exists(obsoleteFile));
        }

        [Fact]
        public async Task WebFetchTool_BlocksLoopbackSsrf_AndConvertsHtmlToMarkdown()
        {
            var tool = new WebFetchTool();
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
                tool.ExecuteAsync(JsonSerializer.Serialize(new { url = "http://127.0.0.1:8080/secret" }), new { }));

            string html = "<html><head><script>alert(1)</script></head><body><h1>Title</h1><p>Hello &amp; Welcome</p><ul><li>Item 1</li></ul></body></html>";
            var fakeHandler = new FakeHttpMessageHandler(html, "text/html");
            var clientTool = new WebFetchTool(new HttpClient(fakeHandler));

            var res = await clientTool.ExecuteAsync(JsonSerializer.Serialize(new { url = "https://example.com/docs" }), new { });
            using var doc = JsonDocument.Parse(JsonSerializer.Serialize(res));
            string content = doc.RootElement.GetProperty("content").GetString() ?? "";

            Assert.Contains("# Title", content);
            Assert.Contains("Hello & Welcome", content);
            Assert.Contains("- Item 1", content);
            Assert.DoesNotContain("alert(1)", content);
        }

        [Fact]
        public async Task WebSearchTool_ParsesDuckDuckGoResults()
        {
            string sampleDdgHtml = @"
                <div class=""result"">
                    <a class=""result__a"" href=""//duckduckgo.com/l/?uddg=https%3A%2F%2Flearn.microsoft.com%2Fdotnet"">.NET Documentation</a>
                    <a class=""result__snippet"">Official <b>.NET</b> guide and API reference.</a>
                </div>";

            var fakeHandler = new FakeHttpMessageHandler(sampleDdgHtml, "text/html");
            var searchTool = new WebSearchTool(new HttpClient(fakeHandler));

            var res = await searchTool.ExecuteAsync(JsonSerializer.Serialize(new { query = "dotnet docs", max_results = 3 }), new { });
            using var doc = JsonDocument.Parse(JsonSerializer.Serialize(res));
            Assert.Equal(1, doc.RootElement.GetProperty("resultCount").GetInt32());
            var first = doc.RootElement.GetProperty("results")[0];
            Assert.Equal(".NET Documentation", first.GetProperty("title").GetString());
            Assert.Equal("https://learn.microsoft.com/dotnet", first.GetProperty("url").GetString());
            Assert.Equal("Official .NET guide and API reference.", first.GetProperty("snippet").GetString());
        }

        [Fact]
        public async Task TodoTool_WritesReadsAndPersistsChecklistToSessionDisk()
        {
            var todoTool = new TodoTool();
            await todoTool.ExecuteAsync(JsonSerializer.Serialize(new
            {
                action = "write",
                todos = new[]
                {
                    new { id = "1", content = "Implement Wave 1 tools", status = "completed", priority = "high" },
                    new { id = "2", content = "Run integration tests", status = "in_progress", priority = "high" }
                }
            }), new { });

            string expectedDiskPath = Path.Combine(_tempWorkspace, ".claude4net", "sessions", AppState.SessionId, "todos.json");
            Assert.True(File.Exists(expectedDiskPath));

            var readRes = await todoTool.ExecuteAsync(JsonSerializer.Serialize(new { action = "read" }), new { });
            using var doc = JsonDocument.Parse(JsonSerializer.Serialize(readRes));
            Assert.Equal(2, doc.RootElement.GetProperty("total").GetInt32());
            Assert.Equal(1, doc.RootElement.GetProperty("completed").GetInt32());
            Assert.Equal(1, doc.RootElement.GetProperty("inProgress").GetInt32());
        }

        [Fact]
        public async Task BackgroundTaskTool_StartsReadsLogsAndKillsProcess()
        {
            var bgTool = new BackgroundTaskTool();
            var startRes = await bgTool.ExecuteAsync(JsonSerializer.Serialize(new
            {
                action = "start",
                command = "Write-Output 'bg-hello-world'; Start-Sleep -Seconds 10"
            }), new { });

            using var startDoc = JsonDocument.Parse(JsonSerializer.Serialize(startRes));
            string taskId = startDoc.RootElement.GetProperty("taskId").GetString()!;
            Assert.False(string.IsNullOrWhiteSpace(taskId));

            // Poll briefly for stdout line
            List<string> logs = new();
            for (int i = 0; i < 20; i++)
            {
                var statusRes = await bgTool.ExecuteAsync(JsonSerializer.Serialize(new { action = "logs", task_id = taskId }), new { });
                using var statusDoc = JsonDocument.Parse(JsonSerializer.Serialize(statusRes));
                logs = statusDoc.RootElement.GetProperty("logs").EnumerateArray().Select(x => x.GetString() ?? "").ToList();
                if (logs.Any(l => l.Contains("bg-hello-world"))) break;
                await Task.Delay(100);
            }

            Assert.Contains(logs, l => l.Contains("bg-hello-world"));

            var killRes = await bgTool.ExecuteAsync(JsonSerializer.Serialize(new { action = "kill", task_id = taskId }), new { });
            using var killDoc = JsonDocument.Parse(JsonSerializer.Serialize(killRes));
            Assert.False(killDoc.RootElement.GetProperty("isRunning").GetBoolean());
        }

        // =====================================================================
        // Pillar 3: Real MCP Stdio Transport & Config Management
        // =====================================================================

        [Fact]
        public async Task McpStdioTransport_PerformsHandshakeDiscoversAndCallsToolOverStdio()
        {
            string pyScript = string.Join("\n", new[]
            {
                "import sys, json",
                "for line in sys.stdin:",
                "    line = line.strip()",
                "    if not line: continue",
                "    msg = json.loads(line)",
                "    m = msg.get('method')",
                "    if m == 'initialize':",
                "        print(json.dumps({'jsonrpc':'2.0','id':msg.get('id'),'result':{'protocolVersion':'2024-11-05','capabilities':{}}}), flush=True)",
                "    elif m == 'tools/list':",
                "        print(json.dumps({'jsonrpc':'2.0','id':msg.get('id'),'result':{'tools':[{'name':'echo_mcp','description':'Echoes text from MCP','inputSchema':{'type':'object'}}]}}), flush=True)",
                "    elif m == 'tools/call':",
                "        val = msg.get('params',{}).get('arguments',{}).get('text','')",
                "        print(json.dumps({'jsonrpc':'2.0','id':msg.get('id'),'result':{'isError':False,'content':[{'type':'text','text':'MCP_ECHO:' + str(val)}]}}), flush=True)"
            });

            McpConfigManager.AddServer(
                "test-stdio-srv",
                "python",
                new[] { "-u", "-c", pyScript },
                saveGlobal: false,
                customWorkspaceDir: _tempWorkspace);

            var services = new ServiceCollection();
            var sp = services.BuildServiceProvider();
            var orchestrator = ToolOrchestrator.CreateForTest(Array.Empty<ITool>(), null, sp);
            using var localRegistry = new McpRegistry();

            var cfg = McpConfigManager.LoadConfig(_tempWorkspace, includeGlobal: false);
            Assert.True(cfg.McpServers.ContainsKey("test-stdio-srv"));
            var srv = cfg.McpServers["test-stdio-srv"];
            using var transport = new McpStdioTransport("test-stdio-srv", srv.Command, srv.Args, srv.Env);
            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(15));
            int added = await localRegistry.RegisterServerAsync(transport, orchestrator, cts.Token);
            Assert.True(added >= 1);

            var mcpTool = orchestrator.GetTool("echo_mcp");
            Assert.NotNull(mcpTool);

            var callRes = await mcpTool!.ExecuteAsync(JsonSerializer.Serialize(new { text = "Terukirdo" }), new { }, cts.Token);
            Assert.Equal("MCP_ECHO:Terukirdo", callRes?.ToString());
        }

        // =====================================================================
        // Pillar 4: Session Auto-Persistence, @file Expansion & Slash Commands
        // =====================================================================

        [Fact]
        public async Task AgentSessionStore_SavesAndRestoresConversationHistory_AndFindsLatestSession()
        {
            var store1 = new AgentSessionStore(_tempWorkspace, "sess-alpha");
            await store1.InitializeAsync(new AgentSessionRecord
            {
                SessionId = "sess-alpha",
                Provider = "gemini",
                Model = "gemini-4-carbon-high",
                StartTime = DateTime.UtcNow.AddMinutes(-5)
            });
            await store1.SaveConversationHistoryAsync(new object[]
            {
                new { role = "user", content = "Hello" },
                new { role = "assistant", content = "Greetings Master!" }
            });

            var loaded = await store1.LoadConversationHistoryAsync();
            Assert.Equal(2, loaded.Count);

            string? latest = AgentSessionStore.GetLatestSessionId(_tempWorkspace);
            Assert.Equal("sess-alpha", latest);
        }

        [Fact]
        public async Task PromptMentionExpander_AttachesWorkspaceFiles_AndIgnoresOutsidePaths()
        {
            string notePath = Path.Combine(_tempWorkspace, "notes.txt");
            await File.WriteAllTextAsync(notePath, "SecretCode=42");

            string expanded = PromptMentionExpander.ExpandFileMentions("Please inspect @notes.txt and @../outside.txt", _tempWorkspace);
            Assert.Contains("<attached_file path=\"notes.txt\">", expanded);
            Assert.Contains("SecretCode=42", expanded);
            Assert.DoesNotContain("outside.txt\">", expanded);
        }

        [Fact]
        public async Task ParitySlashCommands_InitTodoSessionsAndMcp_ExecuteCleanly()
        {
            var services = new ServiceCollection();
            CliServiceRegistration.ConfigureServices(services);
            using var sp = services.BuildServiceProvider();

            // /init
            string initOut = await CommandRegistry.ExecuteCommandAsync("/init", "", sp);
            Assert.Contains("CLAUDE.md", initOut);
            Assert.True(File.Exists(Path.Combine(_tempWorkspace, ".claude4net", "CLAUDE.md")));

            // /todo
            var todoTool = new TodoTool();
            await todoTool.ExecuteAsync(JsonSerializer.Serialize(new
            {
                action = "write",
                todos = new[] { new { id = "t1", content = "Verify slash commands", status = "in_progress", priority = "high" } }
            }), new { });

            string todoOut = await CommandRegistry.ExecuteCommandAsync("/todo", "", sp);
            Assert.Contains("Verify slash commands", todoOut);

            // /mcp
            string mcpAddOut = await CommandRegistry.ExecuteCommandAsync("/mcp", "add demo-srv node server.js", sp);
            Assert.Contains("demo-srv", mcpAddOut);
            string mcpListOut = await CommandRegistry.ExecuteCommandAsync("/mcp", "list", sp);
            Assert.Contains("demo-srv", mcpListOut);
        }

        private sealed class FakeHttpMessageHandler : HttpMessageHandler
        {
            private readonly string _responseBody;
            private readonly string _mediaType;

            public FakeHttpMessageHandler(string responseBody, string mediaType)
            {
                _responseBody = responseBody;
                _mediaType = mediaType;
            }

            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                var response = new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent(_responseBody, Encoding.UTF8, _mediaType)
                };
                return Task.FromResult(response);
            }
        }
    }
}
