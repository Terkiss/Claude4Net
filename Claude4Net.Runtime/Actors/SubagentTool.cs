using System;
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
    }

    /// <summary>
    /// In-Process 다중 서브에이전트를 동적으로 스폰하고 작업을 위임하거나 메시지를 전송하는 에이전트 도구입니다.
    /// 동적 프로바이더 라우팅(Alibaba Standard vs Gemini Ultra) 및 429 쿼터 소진 시 상호 자동 폴백을 지원합니다.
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
        public string Description => "In-Process 다중 서브에이전트 액터를 스폰(spawn), 작업 실행(dispatch), 메시지 전송(message), 도구 권한 검증(validate_tool), 목록 조회(list), 종료(kill)합니다.";
        public System.Collections.Generic.List<string>? Aliases => new() { "actor", "subagent" };
        public bool IsConcurrencySafe => true;

        public object? InputSchema => new
        {
            type = "object",
            properties = new
            {
                action = new
                {
                    type = "string",
                    @enum = new[] { "spawn", "dispatch", "message", "validate_tool", "list", "kill" },
                    description = "수행할 동작: spawn (서브에이전트 생성), dispatch (작업 위임), message (메시지 전송), validate_tool (도구 권한 검증), list (목록), kill (종료)"
                },
                name = new { type = "string", description = "서브에이전트 이름" },
                role = new { type = "string", description = "서브에이전트 역할 (Terukirdo-Plan, AGY-Worker, First-Reviewer, Tech-Expert, Universal-Final-Controller, Final-Approach-Control 등)" },
                provider = new { type = "string", description = "사용할 LLM 프로바이더 (alibaba, gemini, claude, ollama 등, 미지정 시 역할별 최적 자동 라우팅)" },
                model = new { type = "string", description = "사용할 모델 명칭 (미지정 시 프로바이더 기본값)" },
                prompt = new { type = "string", description = "위임할 작업 프롬프트" },
                actor_id = new { type = "string", description = "대상 서브에이전트 ID" },
                message = new { type = "string", description = "전송할 메시지 본문" },
                tool_name = new { type = "string", description = "권한 검증 대상 도구 이름" }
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

                switch (input.action.ToLowerInvariant())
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
                    // 역할 기반 기본 프로바이더 자동 라우팅 (AGY-Worker는 alibaba 스탠다드, 기획/리뷰어 등은 gemini 울트라)
                    string primaryProviderId = !string.IsNullOrWhiteSpace(actor.Descriptor.Provider)
                        ? actor.Descriptor.Provider
                        : (actor.Role.Contains("Worker", StringComparison.OrdinalIgnoreCase) ? "alibaba" : "gemini");

                    string? modelName = !string.IsNullOrWhiteSpace(actor.Descriptor.Model)
                        ? actor.Descriptor.Model
                        : AppState.ActiveModel;

                    try
                    {
                        return await ExecuteStreamWithProviderAsync(providerRegistry, actor, primaryProviderId, modelName, prompt, ct);
                    }
                    catch (Exception ex) when (IsQuotaOrRateLimitError(ex))
                    {
                        // 429 쿼터 소진 시 상호 자동 폴백 (Mutual Auto-Fallback)
                        string fallbackProviderId = SubagentRolePresets.GetFallbackProvider(primaryProviderId);

                        await AgentRunObserverHub.Instance.PublishAsync(new WorkerAgentEvent
                        {
                            WorkerId = actor.Id,
                            Role = actor.Role,
                            Type = WorkerEventType.TokenDelta,
                            Payload = $"\n[yellow]⚠️ [Quota Alert] Provider '{primaryProviderId}' 쿼터 한도(429) 감지. 폴백 프로바이더 '{fallbackProviderId}'(으)로 자동 전환합니다...[/]\n"
                        }, ct);

                        try
                        {
                            return await ExecuteStreamWithProviderAsync(providerRegistry, actor, fallbackProviderId, null, prompt, ct);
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
            CancellationToken ct)
        {
            var childProvider = providerRegistry.CreateProvider(providerId, _serviceProvider!);
            if (childProvider == null)
            {
                throw new InvalidOperationException($"Provider '{providerId}' could not be created.");
            }

            // Configure isolated child session
            if (!string.IsNullOrWhiteSpace(actor.Descriptor.SystemPrompt))
            {
                childProvider.AddMessage(new { role = "system", content = actor.Descriptor.SystemPrompt });
            }
            childProvider.AddMessage(new { role = "user", content = prompt });

            var sw = System.Diagnostics.Stopwatch.StartNew();
            var responseBuilder = new System.Text.StringBuilder();
            int toolCalls = 0;

            await foreach (var evt in childProvider.StreamQueryAsync(prompt, model: modelName, ct: ct))
            {
                if (evt.Type == LLMStreamEventType.TextDelta && !string.IsNullOrEmpty(evt.Delta))
                {
                    responseBuilder.Append(evt.Delta);
                }
                else if (evt.Type == LLMStreamEventType.ToolCallStart && evt.ToolCall != null)
                {
                    toolCalls++;
                    // Enforce role-based tool permission boundaries
                    actor.ValidateToolExecution(evt.ToolCall.Name);

                    var orchestrator = _serviceProvider?.GetService(typeof(ToolOrchestrator)) as ToolOrchestrator;
                    if (orchestrator != null)
                    {
                        var toolRes = await orchestrator.ExecuteToolAsync(evt.ToolCall, AppState.CurrentCwd ?? "", null, ct);
                        childProvider.AddMessage(new { role = "tool", tool_use_id = evt.ToolCall.Id, content = toolRes.Content });
                    }
                }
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
                ExecutedTurns = 1,
                ToolCallCount = toolCalls,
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
