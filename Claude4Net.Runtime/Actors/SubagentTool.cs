using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Claude4Net.SDK;
using Claude4Net.SDK.Actors;

namespace Claude4Net.Runtime.Actors
{
    public class SubagentToolInput
    {
        public string action { get; set; } = "list";
        public string? name { get; set; }
        public string? role { get; set; }
        public string? provider { get; set; }
        public string? model { get; set; }
        public string? prompt { get; set; }
        public string? actor_id { get; set; }
        public string? message { get; set; }
        public string? tool_name { get; set; }
        public string? channel { get; set; }
        public long? since_seq { get; set; }
    }

    /// <summary>
    /// In-Process 다중 서브에이전트를 동적으로 스폰하고 멀티턴 도구 루프를 위임하거나
    /// #seq 전술 무전망(Tactical Radio)을 조율하는 에이전트 도구입니다.
    /// </summary>
    public class SubagentTool : ITool
    {
        private readonly IServiceProvider? _serviceProvider;

        public SubagentTool() : this(null) { }

        public SubagentTool(IServiceProvider? serviceProvider)
        {
            _serviceProvider = serviceProvider;
        }

        public string Name => "subagents";
        public string Description => "In-Process 다중 서브에이전트 액터를 스폰(spawn), 작업 실행(dispatch), 메시지 전송(message), 전술 무전(radio_post/radio_read), 도구 권한 검증(validate_tool), 목록 조회(list), 종료(kill)합니다.";
        public List<string>? Aliases => new() { "actor", "subagent" };
        public bool IsConcurrencySafe => true;

        public object? InputSchema => new
        {
            type = "object",
            properties = new
            {
                action = new
                {
                    type = "string",
                    @enum = new[] { "spawn", "dispatch", "message", "radio_post", "radio_read", "validate_tool", "list", "kill" },
                    description = "수행할 동작: spawn (생성), dispatch (멀티턴 작업/Rework 위임), message (직통 메시지), radio_post (#seq 무전 발신), radio_read (#seq 무전 수신), validate_tool (권한 검증), list (목록), kill (종료)"
                },
                name = new { type = "string", description = "서브에이전트 이름 또는 무전 발신자 이름" },
                role = new { type = "string", description = "서브에이전트 역할 (Legion-Commander, Ralph-Orchestrator, Terukirdo-Plan, AGY-Worker, Legion-Worker, First-Reviewer, Tech-Expert, Universal-Final-Controller, Final-Approach-Control)" },
                provider = new { type = "string", description = "사용할 LLM 프로바이더 (inherit, gemini, alibaba, claude, ollama 등)" },
                model = new { type = "string", description = "사용할 모델 명칭 (inherit 지정 시 활성 세션 모델 동적 상속)" },
                prompt = new { type = "string", description = "위임할 작업 프롬프트" },
                actor_id = new { type = "string", description = "대상 서브에이전트 ID" },
                message = new { type = "string", description = "전송할 메시지 또는 무전 본문" },
                tool_name = new { type = "string", description = "권한 검증 대상 도구 이름" },
                channel = new { type = "string", description = "전술 무전 채널 (기본값: general)" },
                since_seq = new { type = "integer", description = "이 #seq 이후의 신규 무전 메시지만 조회 (기본값: 0)" }
            },
            required = new[] { "action" }
        };

        public async Task<object> ExecuteAsync(string arguments, object context, CancellationToken ct = default)
        {
            try
            {
                var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                var input = JsonSerializer.Deserialize<SubagentToolInput>(arguments, options) ?? new SubagentToolInput();

                var engine = SubagentActorEngine.Instance;

                switch ((input.action ?? "list").ToLowerInvariant())
                {
                    case "spawn":
                        var desc = new SubagentActorDescriptor
                        {
                            Name = input.name ?? input.role ?? "Worker",
                            Role = input.role ?? SubagentRolePresets.AgyWorker,
                            Provider = input.provider,
                            Model = input.model,
                            WorkspaceRoot = AppState.CurrentCwd
                        };
                        var spawned = engine.Spawn(desc);
                        return new
                        {
                            status = "success",
                            actorId = spawned.Id,
                            name = spawned.Name,
                            role = spawned.Role,
                            provider = spawned.Descriptor.Provider,
                            model = spawned.Descriptor.Model,
                            isReadOnly = spawned.Descriptor.IsReadOnly,
                            slashOnly = spawned.Descriptor.SlashOnly,
                            maxTurns = spawned.Descriptor.MaxTurns,
                            allowedTools = spawned.Descriptor.AllowedTools
                        };

                    case "dispatch":
                        if (string.IsNullOrEmpty(input.actor_id))
                            return new { status = "error", message = "actor_id is required for dispatch." };

                        var actor = engine.GetActor(input.actor_id);
                        if (actor == null)
                            return new { status = "error", message = $"Actor with ID '{input.actor_id}' not found." };

                        if (actor.Descriptor.RecursionDepth > 0)
                            return new { status = "error", message = "Subagent recursion prohibited (MaxRecursionDepth = 1)." };

                        var result = await engine.DispatchAsync(input.actor_id, input.prompt ?? "", async (a, p, token) =>
                        {
                            return await ExecuteChildTaskAsync(a, p, token);
                        }, ct);

                        return new { status = result.IsSuccess ? "success" : "error", result = result };

                    case "validate_tool":
                        string roleToCheck = input.role ?? "";
                        if (!string.IsNullOrEmpty(input.actor_id))
                        {
                            var target = engine.GetActor(input.actor_id);
                            if (target != null) roleToCheck = target.Role;
                        }

                        string toolToCheck = input.tool_name ?? "";
                        bool allowed = SubagentRolePresets.IsToolAllowedForRole(roleToCheck, toolToCheck);
                        return new
                        {
                            status = allowed ? "success" : "error",
                            role = roleToCheck,
                            tool = toolToCheck,
                            allowed = allowed,
                            message = allowed ? "Tool execution permitted." : $"Security policy violation: Role '{roleToCheck}' is not permitted to execute tool '{toolToCheck}'."
                        };

                    case "message":
                        if (string.IsNullOrEmpty(input.actor_id)) return new { status = "error", message = "actor_id is required for message." };
                        bool sent = await engine.SendMessageAsync("Orchestrator", input.actor_id, input.message ?? "", ct);
                        return new { status = sent ? "success" : "error", sent = sent };

                    case "radio_post":
                        string senderId = !string.IsNullOrWhiteSpace(input.actor_id)
                            ? input.actor_id
                            : (!string.IsNullOrWhiteSpace(input.name) ? input.name : "Orchestrator");
                        string radioContent = input.message ?? input.prompt ?? string.Empty;
                        if (string.IsNullOrWhiteSpace(radioContent))
                            return new { status = "error", message = "message (or prompt) is required for radio_post." };

                        var posted = SharedContextBlackboard.Instance.PostRadio(senderId, radioContent, input.channel ?? "general");
                        return new
                        {
                            status = "success",
                            seq = posted.Seq,
                            channel = posted.Channel,
                            senderId = posted.SenderId,
                            message = posted
                        };

                    case "radio_read":
                        var radioMessages = SharedContextBlackboard.Instance.ReadRadioSince(input.since_seq ?? 0, input.channel);
                        long latestSeq = radioMessages.Count > 0 ? radioMessages[^1].Seq : (input.since_seq ?? 0);
                        return new
                        {
                            status = "success",
                            count = radioMessages.Count,
                            latestSeq = latestSeq,
                            messages = radioMessages
                        };

                    case "kill":
                        if (string.IsNullOrEmpty(input.actor_id)) return new { status = "error", message = "actor_id is required for kill." };
                        bool killed = engine.Kill(input.actor_id);
                        return new { status = killed ? "success" : "error", killed = killed };

                    case "list":
                    default:
                        var actors = engine.ListActors();
                        return new { status = "success", activeCount = engine.ActiveActorCount, actors = actors };
                }
            }
            catch (Exception ex)
            {
                return new { status = "error", message = ex.Message };
            }
        }

        private async Task<SubagentTaskResult> ExecuteChildTaskAsync(SubagentActor actor, string prompt, CancellationToken ct)
        {
            // 1. If static DefaultRunner is configured, delegate to it
            if (SubagentActorEngine.DefaultRunner != null)
            {
                return await SubagentActorEngine.DefaultRunner(actor, prompt, ct);
            }

            // 2. Real LLM execution via DI service provider if available
            if (_serviceProvider != null)
            {
                var providerRegistry = _serviceProvider.GetService(typeof(ProviderRegistry)) as ProviderRegistry;
                if (providerRegistry != null)
                {
                    string primaryProviderId = !string.IsNullOrWhiteSpace(actor.Descriptor.Provider)
                        ? actor.Descriptor.Provider
                        : AppState.ActiveProvider;

                    if (string.Equals(primaryProviderId, "inherit", StringComparison.OrdinalIgnoreCase))
                    {
                        primaryProviderId = AppState.ActiveProvider;
                    }

                    string? modelName = !string.IsNullOrWhiteSpace(actor.Descriptor.Model)
                        ? actor.Descriptor.Model
                        : AppState.ActiveModel;

                    if (string.Equals(modelName, "inherit", StringComparison.OrdinalIgnoreCase))
                    {
                        modelName = AppState.ActiveModel;
                    }

                    try
                    {
                        return await ExecuteStreamWithProviderAsync(providerRegistry, actor, primaryProviderId, modelName, prompt, ct);
                    }
                    catch (Exception ex) when (IsQuotaOrRateLimitError(ex))
                    {
                        // 429 쿼터 소진 시 상호 자동 폴백 (Mutual Auto-Fallback — Ephemeral Isolated Session)
                        string fallbackProviderId = SubagentRolePresets.GetFallbackProvider(primaryProviderId);
                        string? fallbackModel = providerRegistry.GetDefaultModel(fallbackProviderId, preferLarge: true)
                            ?? providerRegistry.GetDefaultModel(fallbackProviderId, preferLarge: false);

                        await AgentRunObserverHub.Instance.PublishAsync(new WorkerAgentEvent
                        {
                            WorkerId = actor.Id,
                            Role = actor.Role,
                            Type = WorkerEventType.TokenDelta,
                            Payload = $"\n[yellow]⚠️ [Quota Alert] Provider '{primaryProviderId}' 쿼터 한도(429) 감지. 폴백 프로바이더 '{fallbackProviderId}'(으)로 자동 전환합니다...[/]\n"
                        }, ct);

                        try
                        {
                            return await ExecuteStreamWithProviderAsync(
                                providerRegistry,
                                actor,
                                fallbackProviderId,
                                fallbackModel,
                                prompt,
                                ct,
                                isFallbackAttempt: true);
                        }
                        catch (Exception fallbackEx)
                        {
                            return new SubagentTaskResult
                            {
                                SubagentId = actor.Id,
                                IsSuccess = false,
                                ErrorMessage = $"Primary provider '{primaryProviderId}' quota exceeded, and fallback '{fallbackProviderId}' failed: {fallbackEx.Message}"
                            };
                        }
                    }
                    catch (Exception ex)
                    {
                        return new SubagentTaskResult
                        {
                            SubagentId = actor.Id,
                            IsSuccess = false,
                            ErrorMessage = ex.Message
                        };
                    }
                }
            }

            // 3. Fallback deterministic execution for testing / offline environments
            await Task.CompletedTask;
            return new SubagentTaskResult
            {
                SubagentId = actor.Id,
                IsSuccess = true,
                Output = $"[Actor {actor.Name} ({actor.Role})] Task completed: {prompt}",
                ExecutedTurns = 1,
                ToolCallCount = 0
            };
        }

        private async Task<SubagentTaskResult> ExecuteStreamWithProviderAsync(
            ProviderRegistry providerRegistry,
            SubagentActor actor,
            string providerId,
            string? modelName,
            string prompt,
            CancellationToken ct,
            bool isFallbackAttempt = false)
        {
            var baseTools = (_serviceProvider?.GetService(typeof(IToolRegistry)) as IToolRegistry) ??
                            (_serviceProvider?.GetService(typeof(ToolOrchestrator)) as IToolRegistry) ??
                            EmptyToolRegistry.Instance;
            var scopedTools = new RoleScopedToolRegistry(baseTools, actor.Role);

            ILLMProvider? childProvider;
            bool isFirstSessionTurn;
            string? priorActorContextBlock = null;

            if (isFallbackAttempt)
            {
                // Ephemeral isolated provider: never read or overwrite actor.SessionProvider / actor.SessionProviderId
                childProvider = providerRegistry.CreateIsolatedProvider(providerId, _serviceProvider!, scopedTools);
                if (childProvider == null)
                {
                    throw new InvalidOperationException($"Isolated fallback provider '{providerId}' could not be created.");
                }

                var existingHistory = actor.SessionProvider?.GetHistory();
                if (existingHistory != null && existingHistory.Count > 0)
                {
                    priorActorContextBlock = $"[PRIOR ACTOR CONTEXT]\n{JsonSerializer.Serialize(existingHistory)}";
                }
                isFirstSessionTurn = true;
            }
            else if (actor.SessionProvider != null &&
                     string.Equals(actor.SessionProviderId, providerId, StringComparison.OrdinalIgnoreCase))
            {
                childProvider = actor.SessionProvider;
                isFirstSessionTurn = false;
            }
            else
            {
                childProvider = providerRegistry.CreateIsolatedProvider(providerId, _serviceProvider!, scopedTools);
                if (childProvider == null)
                {
                    throw new InvalidOperationException($"Isolated provider '{providerId}' could not be created.");
                }

                actor.SessionProvider = childProvider;
                actor.SessionProviderId = providerId;
                isFirstSessionTurn = true;
            }

            var turnPromptBuilder = new StringBuilder();
            if (isFirstSessionTurn && !string.IsNullOrWhiteSpace(actor.Descriptor.SystemPrompt))
            {
                turnPromptBuilder.AppendLine("[ROLE SYSTEM DIRECTIVE]");
                turnPromptBuilder.AppendLine(actor.Descriptor.SystemPrompt);
                turnPromptBuilder.AppendLine();
            }
            if (!string.IsNullOrEmpty(priorActorContextBlock))
            {
                turnPromptBuilder.AppendLine(priorActorContextBlock);
                turnPromptBuilder.AppendLine();
            }
            turnPromptBuilder.Append(prompt);
            string turnPrompt = turnPromptBuilder.ToString();

            var orchestrator = _serviceProvider?.GetService(typeof(ToolOrchestrator)) as ToolOrchestrator;
            var sw = System.Diagnostics.Stopwatch.StartNew();
            var responseBuilder = new StringBuilder();
            int totalToolCalls = 0;
            int executedTurns = 0;
            int maxTurns = Math.Max(1, actor.Descriptor.MaxTurns);

            for (int turn = 0; turn < maxTurns; turn++)
            {
                var turnToolCalls = new List<ToolUseRequest>();
                var seenToolIds = new HashSet<string>(StringComparer.Ordinal);
                var turnTextBuilder = new StringBuilder();

                await foreach (var evt in childProvider.StreamQueryAsync(turnPrompt, model: modelName, ct: ct))
                {
                    if (evt.Type == LLMStreamEventType.ThinkingDelta && !string.IsNullOrEmpty(evt.Delta))
                    {
                        await AgentRunObserverHub.Instance.PublishAsync(new WorkerAgentEvent
                        {
                            WorkerId = actor.Id,
                            Role = actor.Role,
                            Type = WorkerEventType.ThinkingDelta,
                            Payload = evt.Delta
                        }, ct);
                    }
                    else if (evt.Type == LLMStreamEventType.TextDelta && !string.IsNullOrEmpty(evt.Delta))
                    {
                        turnTextBuilder.Append(evt.Delta);
                        await AgentRunObserverHub.Instance.PublishAsync(new WorkerAgentEvent
                        {
                            WorkerId = actor.Id,
                            Role = actor.Role,
                            Type = WorkerEventType.TokenDelta,
                            Payload = evt.Delta
                        }, ct);
                    }
                    else if (evt.Type == LLMStreamEventType.ToolCallStart && evt.ToolCall != null)
                    {
                        if (seenToolIds.Add(evt.ToolCall.Id))
                        {
                            turnToolCalls.Add(evt.ToolCall);
                        }
                    }
                    else if (evt.Type == LLMStreamEventType.Completed && evt.FinalResponse?.ToolCalls != null)
                    {
                        foreach (var tc in evt.FinalResponse.ToolCalls)
                        {
                            if (seenToolIds.Add(tc.Id))
                            {
                                turnToolCalls.Add(tc);
                            }
                        }
                    }
                }

                executedTurns++;
                if (turnTextBuilder.Length > 0)
                {
                    if (responseBuilder.Length > 0) responseBuilder.AppendLine();
                    responseBuilder.Append(turnTextBuilder);
                }

                if (turnToolCalls.Count == 0)
                {
                    break;
                }

                // Validate all tool calls before execution (throws InvalidOperationException on Read-Only violation)
                foreach (var tc in turnToolCalls)
                {
                    actor.ValidateToolExecution(tc.Name);
                }

                totalToolCalls += turnToolCalls.Count;

                if (orchestrator == null)
                {
                    break;
                }

                string workspaceDir = actor.Descriptor.WorkspaceRoot ?? AppState.CurrentCwd ?? string.Empty;
                var turnToolResults = new List<object>(turnToolCalls.Count);

                foreach (var tc in turnToolCalls)
                {
                    await AgentRunObserverHub.Instance.PublishAsync(new WorkerAgentEvent
                    {
                        WorkerId = actor.Id,
                        Role = actor.Role,
                        Type = WorkerEventType.ToolCallStarted,
                        Payload = tc.Name,
                        Data = tc.Input
                    }, ct);

                    var toolRes = await orchestrator.ExecuteToolAsync(tc, workspaceDir, null, ct);
                    string serializedContent = toolRes.Content switch
                    {
                        null => "Success",
                        string s => s,
                        _ => JsonSerializer.Serialize(toolRes.Content)
                    };

                    turnToolResults.Add(new
                    {
                        type = "tool_result",
                        tool_use_id = tc.Id,
                        content = serializedContent,
                        is_error = toolRes.IsError
                    });

                    await AgentRunObserverHub.Instance.PublishAsync(new WorkerAgentEvent
                    {
                        WorkerId = actor.Id,
                        Role = actor.Role,
                        Type = WorkerEventType.ToolCallCompleted,
                        Payload = tc.Name,
                        Data = toolRes.Content
                    }, ct);
                }

                childProvider.AddMessage(new { role = "user", content = turnToolResults });
                turnPrompt = string.Empty;
            }

            sw.Stop();
            string outputText = responseBuilder.Length > 0
                ? responseBuilder.ToString().Trim()
                : $"[Actor {actor.Name} ({actor.Role})] Task completed via {providerId}: {prompt}";

            return new SubagentTaskResult
            {
                SubagentId = actor.Id,
                IsSuccess = true,
                Output = outputText,
                ExecutedTurns = executedTurns,
                ToolCallCount = totalToolCalls,
                Duration = sw.Elapsed
            };
        }

        private static bool IsQuotaOrRateLimitError(Exception ex)
        {
            if (ex == null) return false;
            string msg = ex.Message.ToLowerInvariant();
            return msg.Contains("429") ||
                   msg.Contains("quota") ||
                   msg.Contains("rate limit") ||
                   msg.Contains("resource exhausted") ||
                   msg.Contains("too many requests") ||
                   msg.Contains("insufficient");
        }
    }
}
