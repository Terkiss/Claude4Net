using System;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Claude4Net.Runtime.Actors;
using Claude4Net.SDK;
using Claude4Net.SDK.Actors;

namespace Claude4Net.Runtime.Actors
{
    public class SubagentToolInput
    {
        public string action { get; set; } = "list";
        public string? name { get; set; }
        public string? role { get; set; }
        public string? prompt { get; set; }
        public string? actor_id { get; set; }
        public string? message { get; set; }
    }

    /// <summary>
    /// In-Process 다중 서브에이전트를 동적으로 스폰하고 작업을 위임하거나 메시지를 전송하는 에이전트 도구입니다.
    /// </summary>
    public class SubagentTool : ITool
    {
        public string Name => "subagents";
        public string Description => "In-Process 다중 서브에이전트 액터를 스폰(spawn), 작업 실행(dispatch), 메시지 전송(message), 목록 조회(list), 종료(kill)합니다.";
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
                    @enum = new[] { "spawn", "dispatch", "message", "list", "kill" },
                    description = "수행할 동작: spawn (서브에이전트 생성), dispatch (작업 위임), message (메시지 전송), list (목록), kill (종료)"
                },
                name = new { type = "string", description = "서브에이전트 이름" },
                role = new { type = "string", description = "서브에이전트 역할 (Researcher, Reviewer, Worker 등)" },
                prompt = new { type = "string", description = "위임할 작업 프롬프트" },
                actor_id = new { type = "string", description = "대상 서브에이전트 ID" },
                message = new { type = "string", description = "전송할 메시지 본문" }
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
                            Name = input.name ?? "Worker",
                            Role = input.role ?? "GeneralWorker",
                            WorkspaceRoot = AppState.CurrentCwd
                        };
                        var spawned = engine.Spawn(desc);
                        return new { status = "success", actorId = spawned.Id, name = spawned.Name, role = spawned.Role };

                    case "dispatch":
                        if (string.IsNullOrEmpty(input.actor_id)) return new { status = "error", message = "actor_id is required for dispatch." };
                        var result = await engine.DispatchAsync(input.actor_id, input.prompt ?? "", async (actor, p, token) =>
                        {
                            await Task.Delay(10, token); // simulated execution
                            return new SubagentTaskResult
                            {
                                IsSuccess = true,
                                Output = $"[Actor {actor.Name} ({actor.Role})] Task completed: {p}",
                                ExecutedTurns = 1,
                                ToolCallCount = 0
                            };
                        }, ct);
                        return new { status = "success", result = result };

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
    }
}
