using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Claude4Net.SDK;

namespace Claude4Net.Api
{
    /// <summary>
    /// LLM provider implementation that communicates with the Anthropic Claude API.
    /// Supports streaming responses, Extended Thinking (thinking_delta &amp; signature_delta),
    /// tool use, and conversation history preservation.
    /// </summary>
    public class ClaudeService : ILLMProvider
    {
        private readonly AnthropicClient _client;
        private readonly List<object> _messageHistory = new();
        private readonly IToolRegistry _toolRegistry;

        /// <summary>
        /// Initializes a new instance of the <see cref="ClaudeService"/> class.
        /// </summary>
        /// <param name="client">The Anthropic API client for HTTP communication.</param>
        /// <param name="toolRegistry">The registry providing available tool definitions.</param>
        public ClaudeService(AnthropicClient client, IToolRegistry toolRegistry)
        {
            _client = client;
            _toolRegistry = toolRegistry;
        }

        /// <summary>
        /// Gets the unique provider name identifier.
        /// </summary>
        public string Name => "claude";

        /// <summary>
        /// Gets the token counter for this provider.
        /// </summary>
        public ITokenCounter TokenCounter { get; } = new DefaultTokenCounter();

        /// <summary>
        /// Gets the maximum context window size for this provider (200k tokens for Claude).
        /// </summary>
        public int ContextLimit => 200000;

        /// <summary>
        /// Appends a message to the conversation history.
        /// </summary>
        /// <param name="message">The message object to add.</param>
        public void AddMessage(object message) => _messageHistory.Add(message);

        /// <summary>
        /// Returns the current conversation history as a read-only list.
        /// </summary>
        /// <returns>A read-only list of message objects.</returns>
        public IReadOnlyList<object> GetHistory() => _messageHistory.AsReadOnly();

        /// <summary>
        /// Replaces the entire conversation history with a new set of messages.
        /// </summary>
        /// <param name="history">The new message collection to use as history.</param>
        public void SetHistory(IEnumerable<object> history)
        {
            _messageHistory.Clear();
            if (history != null) _messageHistory.AddRange(history);
        }

        /// <summary>
        /// Executes a user query and streams the response asynchronously.
        /// Handles Extended Thinking budgets, thinking/signature blocks, tool call detection,
        /// JSON input accumulation, and conversation history updates.
        /// </summary>
        /// <param name="prompt">The user input prompt to send to Claude.</param>
        /// <param name="model">Optional model name override. Defaults to the active model from AppState.</param>
        /// <param name="ct">Cancellation token to abort the streaming operation.</param>
        /// <returns>An asynchronous stream of LLM stream events including thinking deltas, text deltas, and tool calls.</returns>
        public async IAsyncEnumerable<LLMStreamEvent> StreamQueryAsync(string prompt, string? model = null, [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken ct = default)
        {
            if (!string.IsNullOrEmpty(prompt) || _messageHistory.Count == 0)
            {
                _messageHistory.Add(new { role = "user", content = prompt });
            }

            string actualModel = model ?? AppState.ActiveModel;

            // Extract tool definitions from the registry and convert to Anthropic format
            var tools = _toolRegistry.GetTools();
            var anthropicTools = new List<object>();
            if (tools != null)
            {
                var toolsList = tools.ToList();
                for (int i = 0; i < toolsList.Count; i++)
                {
                    var t = toolsList[i];
                    object parameters = t.InputSchema ?? (object)new { type = "object", properties = new { }, required = new string[] { } };

                    if (i == toolsList.Count - 1)
                    {
                        anthropicTools.Add(new { name = t.Name, description = t.Description, input_schema = parameters, cache_control = new { type = "ephemeral" } });
                    }
                    else
                    {
                        anthropicTools.Add(new { name = t.Name, description = t.Description, input_schema = parameters });
                    }
                }
            }

            // Build the system prompt with cache_control
            string systemPromptStr = new SystemPromptBuilder().Build("claude");
            var systemPromptObj = new[]
            {
                new { type = "text", text = systemPromptStr, cache_control = new { type = "ephemeral" } }
            };

            // Inject cache_control to the latest message
            var clonedMessages = new List<object>();
            for (int i = 0; i < _messageHistory.Count; i++)
            {
                var originalMsg = JsonSerializer.Deserialize<JsonElement>(JsonSerializer.Serialize(_messageHistory[i]));
                if (i == _messageHistory.Count - 1)
                {
                    var role = originalMsg.GetProperty("role").GetString();
                    var contentElement = originalMsg.GetProperty("content");

                    var newContent = new List<object>();
                    if (contentElement.ValueKind == JsonValueKind.String)
                    {
                        newContent.Add(new { type = "text", text = contentElement.GetString(), cache_control = new { type = "ephemeral" } });
                    }
                    else if (contentElement.ValueKind == JsonValueKind.Array)
                    {
                        var arr = contentElement.EnumerateArray().ToList();
                        for (int j = 0; j < arr.Count; j++)
                        {
                            var blockJson = arr[j].GetRawText();
                            if (j == arr.Count - 1)
                            {
                                var dict = JsonSerializer.Deserialize<Dictionary<string, object>>(blockJson) ?? new Dictionary<string, object>();
                                dict["cache_control"] = new { type = "ephemeral" };
                                newContent.Add(dict);
                            }
                            else
                            {
                                newContent.Add(JsonSerializer.Deserialize<object>(blockJson)!);
                            }
                        }
                    }
                    clonedMessages.Add(new { role = role, content = newContent.ToArray() });
                }
                else
                {
                    clonedMessages.Add(_messageHistory[i]);
                }
            }

            string? explicitEffort = EffortScope.ResolveExplicitEffort();
            bool isLegacyNonThinkingModel =
                actualModel.Contains("claude-3-5", StringComparison.OrdinalIgnoreCase) ||
                actualModel.Contains("claude-3.5", StringComparison.OrdinalIgnoreCase) ||
                actualModel.Equals("claude-3-opus-20240229", StringComparison.OrdinalIgnoreCase) ||
                actualModel.Contains("claude-3-haiku", StringComparison.OrdinalIgnoreCase) ||
                actualModel.Contains("claude-3-sonnet-20240229", StringComparison.OrdinalIgnoreCase);

            bool modelSupportsThinking =
                actualModel.Contains("-5-5", StringComparison.OrdinalIgnoreCase) ||
                actualModel.Contains("-5.5", StringComparison.OrdinalIgnoreCase) ||
                actualModel.Contains("3-7", StringComparison.OrdinalIgnoreCase) ||
                actualModel.Contains("3.7", StringComparison.OrdinalIgnoreCase) ||
                actualModel.Contains("opus-4", StringComparison.OrdinalIgnoreCase) ||
                actualModel.Contains("sonnet-4", StringComparison.OrdinalIgnoreCase) ||
                actualModel.Contains("think", StringComparison.OrdinalIgnoreCase);

            bool enableThinking = !isLegacyNonThinkingModel && (!string.IsNullOrEmpty(explicitEffort) || modelSupportsThinking);

            object payload;
            if (enableThinking)
            {
                string effectiveEffort = EffortScope.ResolveEffectiveEffort(actualModel, "high");
                int budgetTokens = effectiveEffort switch
                {
                    "low" => 2048,
                    "medium" => 8192,
                    "high" => 16000,
                    "xhigh" => 24000,
                    "max" => 32000,
                    _ => 16000
                };
                int maxTokens = budgetTokens + 8192;

                payload = new
                {
                    model = actualModel,
                    max_tokens = maxTokens,
                    thinking = new { type = "enabled", budget_tokens = budgetTokens },
                    system = systemPromptObj,
                    messages = clonedMessages,
                    tools = anthropicTools.Any() ? anthropicTools : null,
                    stream = true
                };
            }
            else
            {
                payload = new
                {
                    model = actualModel,
                    max_tokens = 8192,
                    system = systemPromptObj,
                    messages = clonedMessages,
                    tools = anthropicTools.Any() ? anthropicTools : null,
                    stream = true
                };
            }

            var finalResult = new LLMResponse();
            var toolCallsMap = new Dictionary<string, ToolUseRequest>();
            var toolInputsMap = new Dictionary<string, StringBuilder>();
            var blockIndexToToolId = new Dictionary<int, string>();
            var thinkingBlocksByIndex = new SortedDictionary<int, (StringBuilder Thinking, StringBuilder Signature)>();

            // Process Anthropic streaming events
            await foreach (var evt in _client.CreateMessageStreamAsync(payload, ct))
            {
                if (evt.Type == "message_start")
                {
                    if (evt.Data.TryGetProperty("message", out var msg) && msg.TryGetProperty("usage", out var usage))
                    {
                        if (usage.TryGetProperty("input_tokens", out var input)) finalResult.InputTokens = input.GetInt32();
                        if (usage.TryGetProperty("cache_creation_input_tokens", out var create)) finalResult.CacheCreationInputTokens = create.GetInt32();
                        if (usage.TryGetProperty("cache_read_input_tokens", out var read)) finalResult.CacheReadInputTokens = read.GetInt32();
                    }
                }
                else if (evt.Type == "message_delta")
                {
                    if (evt.Data.TryGetProperty("usage", out var usage))
                    {
                        if (usage.TryGetProperty("output_tokens", out var output)) finalResult.OutputTokens = output.GetInt32();
                    }
                }
                else if (evt.Type == "content_block_start")
                {
                    int blockIndex = evt.Data.TryGetProperty("index", out var idxProp) ? idxProp.GetInt32() : 0;
                    var block = evt.Data.GetProperty("content_block");
                    string? blockType = block.GetProperty("type").GetString();

                    if (blockType == "thinking")
                    {
                        var thBuilder = new StringBuilder();
                        var sigBuilder = new StringBuilder();
                        if (block.TryGetProperty("thinking", out var initTh) && initTh.ValueKind == JsonValueKind.String)
                        {
                            string initThStr = initTh.GetString() ?? string.Empty;
                            if (initThStr.Length > 0)
                            {
                                thBuilder.Append(initThStr);
                                yield return new LLMStreamEvent { Type = LLMStreamEventType.ThinkingDelta, Delta = initThStr };
                            }
                        }
                        if (block.TryGetProperty("signature", out var initSig) && initSig.ValueKind == JsonValueKind.String)
                        {
                            sigBuilder.Append(initSig.GetString());
                        }
                        thinkingBlocksByIndex[blockIndex] = (thBuilder, sigBuilder);
                    }
                    else if (blockType == "tool_use")
                    {
                        object? initialInput = null;
                        if (block.TryGetProperty("input", out var inputProp) && inputProp.ValueKind == JsonValueKind.Object)
                        {
                            initialInput = inputProp.Clone();
                        }
                        var toolCall = new ToolUseRequest
                        {
                            Id = block.GetProperty("id").GetString()!,
                            Name = block.GetProperty("name").GetString()!,
                            Input = initialInput
                        };
                        toolCallsMap[toolCall.Id] = toolCall;
                        toolInputsMap[toolCall.Id] = new StringBuilder();
                        blockIndexToToolId[blockIndex] = toolCall.Id;
                        yield return new LLMStreamEvent { Type = LLMStreamEventType.ToolCallStart, ToolCall = toolCall };
                    }
                }
                else if (evt.Type == "content_block_delta")
                {
                    int blockIndex = evt.Data.TryGetProperty("index", out var idxProp) ? idxProp.GetInt32() : 0;
                    var delta = evt.Data.GetProperty("delta");
                    string type = delta.GetProperty("type").GetString()!;

                    if (type == "thinking_delta")
                    {
                        if (delta.TryGetProperty("thinking", out var thProp) && thProp.ValueKind == JsonValueKind.String)
                        {
                            string thText = thProp.GetString() ?? string.Empty;
                            if (!thinkingBlocksByIndex.TryGetValue(blockIndex, out var entry))
                            {
                                entry = (new StringBuilder(), new StringBuilder());
                                thinkingBlocksByIndex[blockIndex] = entry;
                            }
                            entry.Thinking.Append(thText);
                            if (thText.Length > 0)
                            {
                                yield return new LLMStreamEvent { Type = LLMStreamEventType.ThinkingDelta, Delta = thText };
                            }
                        }
                    }
                    else if (type == "signature_delta")
                    {
                        if (delta.TryGetProperty("signature", out var sigProp) && sigProp.ValueKind == JsonValueKind.String)
                        {
                            if (!thinkingBlocksByIndex.TryGetValue(blockIndex, out var entry))
                            {
                                entry = (new StringBuilder(), new StringBuilder());
                                thinkingBlocksByIndex[blockIndex] = entry;
                            }
                            entry.Signature.Append(sigProp.GetString());
                        }
                    }
                    else if (type == "text_delta")
                    {
                        string text = delta.GetProperty("text").GetString()!;
                        finalResult.Text += text;
                        yield return new LLMStreamEvent { Type = LLMStreamEventType.TextDelta, Delta = text };
                    }
                    else if (type == "input_json_delta")
                    {
                        if (!blockIndexToToolId.TryGetValue(blockIndex, out var toolId))
                        {
                            toolId = toolCallsMap.Keys.ElementAtOrDefault(blockIndex);
                        }
                        if (toolId != null && delta.TryGetProperty("partial_json", out var partialProp))
                        {
                            toolInputsMap[toolId].Append(partialProp.GetString());
                        }
                    }
                }
                else if (evt.Type == "message_stop")
                {
                    // Build the final result and update conversation history with thinking blocks prepended
                    var assistantContent = new List<object>();

                    foreach (var thinkingEntry in thinkingBlocksByIndex.Values)
                    {
                        if (thinkingEntry.Thinking.Length > 0 || thinkingEntry.Signature.Length > 0)
                        {
                            assistantContent.Add(new
                            {
                                type = "thinking",
                                thinking = thinkingEntry.Thinking.ToString(),
                                signature = thinkingEntry.Signature.ToString()
                            });
                        }
                    }

                    if (!string.IsNullOrEmpty(finalResult.Text))
                    {
                        assistantContent.Add(new { type = "text", text = finalResult.Text });
                    }

                    foreach (var kvp in toolCallsMap)
                    {
                        string rawInputJson = toolInputsMap[kvp.Key].ToString();
                        if (!string.IsNullOrWhiteSpace(rawInputJson))
                        {
                            kvp.Value.Input = JsonSerializer.Deserialize<JsonElement>(rawInputJson);
                        }
                        else if (kvp.Value.Input is not JsonElement)
                        {
                            kvp.Value.Input = JsonSerializer.Deserialize<JsonElement>("{}");
                        }

                        finalResult.ToolCalls.Add(kvp.Value);
                        assistantContent.Add(new
                        {
                            type = "tool_use",
                            id = kvp.Value.Id,
                            name = kvp.Value.Name,
                            input = kvp.Value.Input
                        });
                    }

                    _messageHistory.Add(new { role = "assistant", content = assistantContent.ToArray() });
                    yield return new LLMStreamEvent { Type = LLMStreamEventType.Completed, FinalResponse = finalResult };
                }
            }
        }
    }
}
