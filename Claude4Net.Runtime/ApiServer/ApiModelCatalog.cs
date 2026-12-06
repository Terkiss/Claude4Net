using System.Collections.Frozen;
using Claude4Net.Runtime.ApiServer.Models;
using Claude4Net.SDK;

namespace Claude4Net.Runtime.ApiServer;

internal sealed class ApiModelCatalog
{
    private readonly FrozenDictionary<string, ChatModelRoute> _chatRoutes;
    private readonly FrozenDictionary<string, IEmbeddingProvider> _embeddingRoutes;
    private readonly FrozenDictionary<string, ModelCardDto> _modelCards;

    private ApiModelCatalog(
        Dictionary<string, ChatModelRoute> chatRoutes,
        Dictionary<string, IEmbeddingProvider> embeddingRoutes,
        Dictionary<string, ModelCardDto> modelCards)
    {
        _chatRoutes = chatRoutes.ToFrozenDictionary(StringComparer.Ordinal);
        _embeddingRoutes = embeddingRoutes.ToFrozenDictionary(StringComparer.Ordinal);
        _modelCards = modelCards.ToFrozenDictionary(StringComparer.Ordinal);
        Models = _modelCards.Values.OrderBy(card => card.Id, StringComparer.Ordinal).ToArray();
    }

    public IReadOnlyList<ModelCardDto> Models { get; }
    public bool HasEmbeddingProviders => _embeddingRoutes.Count > 0;

    public bool TryGetChatRoute(string modelId, out ChatModelRoute route) =>
        _chatRoutes.TryGetValue(modelId, out route!);

    public bool TryGetEmbeddingProvider(string modelId, out IEmbeddingProvider provider) =>
        _embeddingRoutes.TryGetValue(modelId, out provider!);

    public bool TryGetModel(string modelId, out ModelCardDto card) =>
        _modelCards.TryGetValue(modelId, out card!);

    public static ApiModelCatalog Build(
        IServiceProvider serviceProvider,
        ProviderRegistry? registry,
        IEnumerable<IEmbeddingProvider> providers)
    {
        var chatRoutes = new Dictionary<string, ChatModelRoute>(StringComparer.Ordinal);
        var embeddingRoutes = new Dictionary<string, IEmbeddingProvider>(StringComparer.Ordinal);
        var modelCards = new Dictionary<string, ModelCardDto>(StringComparer.Ordinal);

        if (registry != null)
        {
            foreach (ProviderDescriptor descriptor in registry.GetApiRequestDescriptors(serviceProvider)
                .OrderBy(d => string.Equals(d.TransportKind, "cli", StringComparison.OrdinalIgnoreCase) ? 1 : 0)
                .ThenBy(d => d.Id, StringComparer.Ordinal))
            {
                foreach (string modelId in GetDescriptorModels(descriptor))
                {
                    if (chatRoutes.ContainsKey(modelId))
                    {
                        continue;
                    }

                    chatRoutes[modelId] = new ChatModelRoute(descriptor.Id, modelId);
                    AddModelCard(modelCards, modelId, descriptor.Id);
                }
            }
        }

        foreach (IEmbeddingProvider provider in providers)
        {
            if (string.IsNullOrWhiteSpace(provider.ProviderId) || string.IsNullOrWhiteSpace(provider.ModelId))
            {
                throw new InvalidOperationException("Embedding providers must declare nonblank ProviderId and ModelId values.");
            }

            if (!embeddingRoutes.TryAdd(provider.ModelId, provider))
            {
                throw new InvalidOperationException($"Embedding model '{provider.ModelId}' is registered more than once.");
            }

            AddModelCard(modelCards, provider.ModelId, provider.ProviderId);
        }

        return new ApiModelCatalog(chatRoutes, embeddingRoutes, modelCards);
    }

    private static IEnumerable<string> GetDescriptorModels(ProviderDescriptor descriptor)
    {
        var list = new List<string>();
        if (descriptor.Id.Equals("antigravity-cli", StringComparison.OrdinalIgnoreCase))
        {
            list.AddRange(new[]
            {
                // Active Antigravity CLI v1.5.23 Primary IDs (20 slugs with antigravity/ prefix)
                "antigravity/gemini-4-carbon-high",
                "antigravity/gemini-4-carbon-medium",
                "antigravity/gemini-4-carbon-low",
                "antigravity/gemini-4-neon-xhigh",
                "antigravity/gemini-4-neon-high",
                "antigravity/gemini-4-neon-medium",
                "antigravity/gemini-4-neon-low",
                "antigravity/gemini-4-hydrogen-xhigh",
                "antigravity/gemini-4-hydrogen-high",
                "antigravity/gemini-4-hydrogen-medium",
                "antigravity/gemini-4-hydrogen-low",
                "antigravity/gemini-pro-orchestrator",
                "antigravity/gemini-pro-orchestrator-neon",
                "antigravity/gemini-pro-orchestrator-argon",
                "antigravity/claude-opus-5-5-high",
                "antigravity/claude-opus-5-5-medium",
                "antigravity/claude-opus-5-5-low",
                "antigravity/claude-sonnet-5-5-high",
                "antigravity/claude-sonnet-5-5-medium",
                "antigravity/claude-sonnet-5-5-low",
                // Bare active v1.5.23 slug aliases
                "gemini-4-carbon-high",
                "gemini-4-carbon-medium",
                "gemini-4-carbon-low",
                "gemini-4-neon-xhigh",
                "gemini-4-neon-high",
                "gemini-4-neon-medium",
                "gemini-4-neon-low",
                "gemini-4-hydrogen-xhigh",
                "gemini-4-hydrogen-high",
                "gemini-4-hydrogen-medium",
                "gemini-4-hydrogen-low",
                "gemini-pro-orchestrator",
                "gemini-pro-orchestrator-neon",
                "gemini-pro-orchestrator-argon",
                "claude-opus-5-5-high",
                "claude-opus-5-5-medium",
                "claude-opus-5-5-low",
                "claude-sonnet-5-5-high",
                "claude-sonnet-5-5-medium",
                "claude-sonnet-5-5-low",
                // Active v1.5.23 human display names
                "Gemini 4 Carbon (High)",
                "Gemini 4 Carbon (Medium)",
                "Gemini 4 Carbon (Low)",
                "Gemini 4 Neon (XHigh)",
                "Gemini 4 Neon (High)",
                "Gemini 4 Neon (Medium)",
                "Gemini 4 Neon (Low)",
                "Gemini 4 Hydrogen (XHigh)",
                "Gemini 4 Hydrogen (High)",
                "Gemini 4 Hydrogen (Medium)",
                "Gemini 4 Hydrogen (Low)",
                "Orchestrator (Carbon)",
                "Orchestrator (Neon)",
                "Orchestrator (Argon)",
                "Claude Opus 5.5 (High)",
                "Claude Opus 5.5 (Medium)",
                "Claude Opus 5.5 (Low)",
                "Claude Sonnet 5.5 (High)",
                "Claude Sonnet 5.5 (Medium)",
                "Claude Sonnet 5.5 (Low)",
                // Legacy Antigravity backward compatibility aliases
                "antigravity/gemini-3.8-flash-high",
                "antigravity/gemini-3.8-flash-medium",
                "antigravity/gemini-3.8-flash-low",
                "antigravity/gemini-3.7-flash-high",
                "antigravity/gemini-3.7-flash-medium",
                "antigravity/gemini-3.7-flash-low",
                "antigravity/gemini-3.6-flash-high",
                "antigravity/gemini-3.6-flash-medium",
                "antigravity/gemini-3.6-flash-low",
                "antigravity/gemini-3.5-flash-high",
                "antigravity/gemini-3.5-flash-medium",
                "antigravity/gemini-3.5-flash-low",
                "antigravity/gemini-3.1-pro-high",
                "antigravity/gemini-3.1-pro-low",
                "antigravity/claude-sonnet-4-6-thinking",
                "antigravity/claude-opus-4-6-thinking",
                "antigravity/gpt-oss-120b-high",
                "antigravity/gpt-oss-120b-medium",
                "gemini-3.8-flash-high",
                "gemini-3.8-flash-medium",
                "gemini-3.8-flash-low",
                "gemini-3.7-flash-high",
                "gemini-3.7-flash-medium",
                "gemini-3.7-flash-low",
                "gemini-3.6-flash-high",
                "gemini-3.6-flash-medium",
                "gemini-3.6-flash-low",
                "gemini-3.5-flash-high",
                "gemini-3.5-flash-medium",
                "gemini-3.5-flash-low",
                "gemini-3.1-pro-high",
                "gemini-3.1-pro-low",
                "claude-sonnet-4-6-thinking",
                "claude-opus-4-6-thinking",
                "gpt-oss-120b-high",
                "gpt-oss-120b-medium",
                "Gemini 3.8 Flash (High)",
                "Gemini 3.8 Flash (Medium)",
                "Gemini 3.8 Flash (Low)",
                "Gemini 3.7 Flash (High)",
                "Gemini 3.7 Flash (Medium)",
                "Gemini 3.7 Flash (Low)",
                "Gemini 3.6 Flash (High)",
                "Gemini 3.6 Flash (Medium)",
                "Gemini 3.6 Flash (Low)",
                "Gemini 3.5 Flash (High)",
                "Gemini 3.5 Flash (Medium)",
                "Gemini 3.5 Flash (Low)",
                "Gemini 3.1 Pro (High)",
                "Gemini 3.1 Pro (Low)",
                "Claude Sonnet 4.6 (Thinking)",
                "Claude Opus 4.6 (Thinking)",
                "GPT-OSS 120B (High)",
                "GPT-OSS 120B (Medium)"
            });
        }
        else if (descriptor.Id.Equals("gemini", StringComparison.OrdinalIgnoreCase))
        {
            list.AddRange(new[]
            {
                // Gemini 4 Primary IDs with Google API prefix
                "google/gemini-4-carbon-high",
                "google/gemini-4-carbon-medium",
                "google/gemini-4-carbon-low",
                "google/gemini-4-neon-xhigh",
                "google/gemini-4-neon-high",
                "google/gemini-4-neon-medium",
                "google/gemini-4-neon-low",
                "google/gemini-4-hydrogen-xhigh",
                "google/gemini-4-hydrogen-high",
                "google/gemini-4-hydrogen-medium",
                "google/gemini-4-hydrogen-low",
                // Retained Google API prefix IDs
                "google/gemini-3.8-flash",
                "google/gemini-3.8-flash-cyber",
                "google/gemini-3.7-flash",
                "google/gemini-3.6-flash",
                "google/gemini-3.5-flash",
                "google/gemini-3.5-flash-lite",
                "google/gemini-3.1-pro",
                "google/gemini-2.5-pro",
                "google/gemini-2.5-flash",
                "google/gemini-2.0-flash",
                "google/gemini-2.0-flash-lite",
                "google/gemini-1.5-pro",
                "google/gemini-1.5-flash",
                // Bare Gemini 4 aliases
                "gemini-4-carbon-high",
                "gemini-4-carbon-medium",
                "gemini-4-carbon-low",
                "gemini-4-neon-xhigh",
                "gemini-4-neon-high",
                "gemini-4-neon-medium",
                "gemini-4-neon-low",
                "gemini-4-hydrogen-xhigh",
                "gemini-4-hydrogen-high",
                "gemini-4-hydrogen-medium",
                "gemini-4-hydrogen-low",
                // Retained bare backward compatibility aliases
                "gemini-3.8-flash",
                "gemini-3.8-flash-cyber",
                "gemini-3.7-flash",
                "gemini-3.6-flash",
                "gemini-3.5-flash",
                "gemini-3.5-flash-lite",
                "gemini-3.1-pro",
                "gemini-2.5-pro",
                "gemini-2.5-flash",
                "gemini-2.0-flash",
                "gemini-2.0-flash-lite",
                "gemini-1.5-pro",
                "gemini-1.5-flash"
            });
        }
        else if (descriptor.Id.Equals("claude", StringComparison.OrdinalIgnoreCase))
        {
            list.AddRange(new[]
            {
                // Claude 5.5 Primary IDs with Anthropic prefix
                "anthropic/claude-opus-5-5-high",
                "anthropic/claude-opus-5-5-medium",
                "anthropic/claude-opus-5-5-low",
                "anthropic/claude-sonnet-5-5-high",
                "anthropic/claude-sonnet-5-5-medium",
                "anthropic/claude-sonnet-5-5-low",
                // Retained Anthropic prefix IDs
                "anthropic/claude-3-5-sonnet-20241022",
                "anthropic/claude-3-5-haiku-20241022",
                "anthropic/claude-3-opus-20240229",
                // Bare Claude 5.5 aliases
                "claude-opus-5-5-high",
                "claude-opus-5-5-medium",
                "claude-opus-5-5-low",
                "claude-sonnet-5-5-high",
                "claude-sonnet-5-5-medium",
                "claude-sonnet-5-5-low",
                // Retained bare backward compatibility aliases
                "claude-3-5-sonnet-20241022",
                "claude-3-5-haiku-20241022",
                "claude-3-opus-20240229"
            });
        }
        else if (descriptor.Id.Equals("glm", StringComparison.OrdinalIgnoreCase))
        {
            list.AddRange(new[]
            {
                "glm/glm-4-plus",
                "glm/glm-4-flash",
                "glm/glm-4-air",
                "glm-4-plus",
                "glm-4-flash",
                "glm-4-air"
            });
        }
        else if (descriptor.Id.Equals("ollama", StringComparison.OrdinalIgnoreCase))
        {
            list.AddRange(new[]
            {
                "ollama/llama3",
                "llama3"
            });
        }
        else
        {
            list.Add(descriptor.DefaultModels.Small);
            list.Add(descriptor.DefaultModels.Large);
        }
        return list.Distinct(StringComparer.Ordinal);
    }

    private static void AddModelCard(
        Dictionary<string, ModelCardDto> modelCards,
        string modelId,
        string providerId)
    {
        if (modelCards.ContainsKey(modelId))
        {
            return;
        }

        modelCards.Add(modelId, new ModelCardDto { Id = modelId, OwnedBy = providerId });
    }
}

internal sealed record ChatModelRoute(string ProviderId, string ModelId);
