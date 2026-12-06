using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Claude4Net.SDK;
using Claude4Net.Api;
using Microsoft.Extensions.DependencyInjection;

namespace Claude4Net.Runtime
{
    /// <summary>
    /// Factory contract for creating shared, request-scoped, or subagent-isolated <see cref="ILLMProvider"/> instances.
    /// </summary>
    public interface IProviderFactory
    {
        bool SupportsApiRequests { get; }

        bool CanCreate(ProviderDescriptor descriptor);

        ILLMProvider Create(ProviderDescriptor descriptor, IServiceProvider serviceProvider);

        ILLMProvider CreateRequestProvider(ProviderDescriptor descriptor, IServiceProvider serviceProvider);

        ILLMProvider CreateIsolatedProvider(ProviderDescriptor descriptor, IServiceProvider serviceProvider, IToolRegistry toolRegistry) =>
            CreateRequestProvider(descriptor, serviceProvider);

        RequestProviderLease CreateRequestProviderLease(ProviderDescriptor descriptor, IServiceProvider serviceProvider) =>
            RequestProviderLease.NonOwning(CreateRequestProvider(descriptor, serviceProvider));
    }

    public class AnthropicProviderFactory : IProviderFactory
    {
        public bool SupportsApiRequests => true;

        public bool CanCreate(ProviderDescriptor descriptor)
        {
            if (descriptor == null) return false;
            return descriptor.TransportKind.Equals("anthropic", StringComparison.OrdinalIgnoreCase);
        }

        public ILLMProvider Create(ProviderDescriptor descriptor, IServiceProvider serviceProvider)
        {
            if (descriptor == null) throw new ArgumentNullException(nameof(descriptor));
            return serviceProvider.GetRequiredService<ClaudeService>();
        }

        public ILLMProvider CreateRequestProvider(ProviderDescriptor descriptor, IServiceProvider serviceProvider) =>
            CreateIsolatedProvider(descriptor, serviceProvider, EmptyToolRegistry.Instance);

        public ILLMProvider CreateIsolatedProvider(ProviderDescriptor descriptor, IServiceProvider serviceProvider, IToolRegistry toolRegistry)
        {
            if (descriptor == null) throw new ArgumentNullException(nameof(descriptor));
            var httpClient = serviceProvider.GetRequiredService<IHttpClientFactory>().CreateClient("Anthropic");
            return new ClaudeService(new AnthropicClient(httpClient), toolRegistry ?? EmptyToolRegistry.Instance);
        }

        public RequestProviderLease CreateRequestProviderLease(ProviderDescriptor descriptor, IServiceProvider serviceProvider)
        {
            if (descriptor == null) throw new ArgumentNullException(nameof(descriptor));
            var httpClient = serviceProvider.GetRequiredService<IHttpClientFactory>().CreateClient("Anthropic");
            var provider = new ClaudeService(new AnthropicClient(httpClient), EmptyToolRegistry.Instance);
            return new RequestProviderLease(provider, httpClient);
        }
    }

    public class GeminiProviderFactory : IProviderFactory
    {
        public bool SupportsApiRequests => true;

        public bool CanCreate(ProviderDescriptor descriptor)
        {
            if (descriptor == null) return false;
            return descriptor.TransportKind.Equals("gemini-native", StringComparison.OrdinalIgnoreCase);
        }

        public ILLMProvider Create(ProviderDescriptor descriptor, IServiceProvider serviceProvider)
        {
            if (descriptor == null) throw new ArgumentNullException(nameof(descriptor));
            return serviceProvider.GetRequiredService<GeminiProvider>();
        }

        public ILLMProvider CreateRequestProvider(ProviderDescriptor descriptor, IServiceProvider serviceProvider) =>
            CreateIsolatedProvider(descriptor, serviceProvider, EmptyToolRegistry.Instance);

        public ILLMProvider CreateIsolatedProvider(ProviderDescriptor descriptor, IServiceProvider serviceProvider, IToolRegistry toolRegistry)
        {
            if (descriptor == null) throw new ArgumentNullException(nameof(descriptor));
            var httpClient = serviceProvider.GetRequiredService<IHttpClientFactory>().CreateClient("Gemini");
            return new GeminiProvider(httpClient, toolRegistry ?? EmptyToolRegistry.Instance);
        }

        public RequestProviderLease CreateRequestProviderLease(ProviderDescriptor descriptor, IServiceProvider serviceProvider)
        {
            if (descriptor == null) throw new ArgumentNullException(nameof(descriptor));
            var httpClient = serviceProvider.GetRequiredService<IHttpClientFactory>().CreateClient("Gemini");
            var provider = new GeminiProvider(httpClient, EmptyToolRegistry.Instance);
            return new RequestProviderLease(provider, httpClient);
        }
    }

    public class OllamaProviderFactory : IProviderFactory
    {
        public bool SupportsApiRequests => true;

        public bool CanCreate(ProviderDescriptor descriptor)
        {
            if (descriptor == null) return false;
            return descriptor.TransportKind.Equals("openai-compat", StringComparison.OrdinalIgnoreCase) &&
                   descriptor.Id.Equals("ollama", StringComparison.OrdinalIgnoreCase);
        }

        public ILLMProvider Create(ProviderDescriptor descriptor, IServiceProvider serviceProvider)
        {
            if (descriptor == null) throw new ArgumentNullException(nameof(descriptor));
            return serviceProvider.GetRequiredService<OllamaProvider>();
        }

        public ILLMProvider CreateRequestProvider(ProviderDescriptor descriptor, IServiceProvider serviceProvider) =>
            CreateIsolatedProvider(descriptor, serviceProvider, EmptyToolRegistry.Instance);

        public ILLMProvider CreateIsolatedProvider(ProviderDescriptor descriptor, IServiceProvider serviceProvider, IToolRegistry toolRegistry)
        {
            if (descriptor == null) throw new ArgumentNullException(nameof(descriptor));
            var httpClient = serviceProvider.GetRequiredService<IHttpClientFactory>().CreateClient("Ollama");
            return new OllamaProvider(httpClient, toolRegistry ?? EmptyToolRegistry.Instance);
        }

        public RequestProviderLease CreateRequestProviderLease(ProviderDescriptor descriptor, IServiceProvider serviceProvider)
        {
            if (descriptor == null) throw new ArgumentNullException(nameof(descriptor));
            var httpClient = serviceProvider.GetRequiredService<IHttpClientFactory>().CreateClient("Ollama");
            var provider = new OllamaProvider(httpClient, EmptyToolRegistry.Instance);
            return new RequestProviderLease(provider, httpClient);
        }
    }

    public class GeminiCliProviderFactory : IProviderFactory
    {
        public bool SupportsApiRequests => true;

        public bool CanCreate(ProviderDescriptor descriptor)
        {
            if (descriptor == null) return false;
            return descriptor.Id.Equals("gemini-cli", StringComparison.OrdinalIgnoreCase);
        }

        public ILLMProvider Create(ProviderDescriptor descriptor, IServiceProvider serviceProvider)
        {
            if (descriptor == null) throw new ArgumentNullException(nameof(descriptor));
            return serviceProvider.GetRequiredService<GeminiCliProvider>();
        }

        public ILLMProvider CreateRequestProvider(ProviderDescriptor descriptor, IServiceProvider serviceProvider) =>
            CreateIsolatedProvider(descriptor, serviceProvider, EmptyToolRegistry.Instance);

        public ILLMProvider CreateIsolatedProvider(ProviderDescriptor descriptor, IServiceProvider serviceProvider, IToolRegistry toolRegistry)
        {
            if (descriptor == null) throw new ArgumentNullException(nameof(descriptor));
            return new GeminiCliProvider(toolRegistry ?? EmptyToolRegistry.Instance);
        }

        public RequestProviderLease CreateRequestProviderLease(ProviderDescriptor descriptor, IServiceProvider serviceProvider)
        {
            var provider = CreateRequestProvider(descriptor, serviceProvider);
            return RequestProviderLease.NonOwning(provider);
        }
    }

    public class AntigravityCliProviderFactory : IProviderFactory
    {
        public bool SupportsApiRequests => true;

        public bool CanCreate(ProviderDescriptor descriptor)
        {
            if (descriptor == null) return false;
            return descriptor.Id.Equals("antigravity-cli", StringComparison.OrdinalIgnoreCase);
        }

        public ILLMProvider Create(ProviderDescriptor descriptor, IServiceProvider serviceProvider)
        {
            if (descriptor == null) throw new ArgumentNullException(nameof(descriptor));
            return serviceProvider.GetRequiredService<Claude4Net.Api.AntigravityCliProvider>();
        }

        public ILLMProvider CreateRequestProvider(ProviderDescriptor descriptor, IServiceProvider serviceProvider) =>
            CreateIsolatedProvider(descriptor, serviceProvider, EmptyToolRegistry.Instance);

        public ILLMProvider CreateIsolatedProvider(ProviderDescriptor descriptor, IServiceProvider serviceProvider, IToolRegistry toolRegistry)
        {
            if (descriptor == null) throw new ArgumentNullException(nameof(descriptor));
            return new Claude4Net.Api.AntigravityCliProvider(toolRegistry ?? EmptyToolRegistry.Instance);
        }

        public RequestProviderLease CreateRequestProviderLease(ProviderDescriptor descriptor, IServiceProvider serviceProvider)
        {
            var provider = CreateRequestProvider(descriptor, serviceProvider);
            return RequestProviderLease.NonOwning(provider);
        }
    }

    public class GlmProviderFactory : IProviderFactory
    {
        public bool SupportsApiRequests => true;

        public bool CanCreate(ProviderDescriptor descriptor)
        {
            if (descriptor == null) return false;
            return descriptor.Id.Equals("glm", StringComparison.OrdinalIgnoreCase);
        }

        public ILLMProvider Create(ProviderDescriptor descriptor, IServiceProvider serviceProvider)
        {
            if (descriptor == null) throw new ArgumentNullException(nameof(descriptor));

            var httpClient = serviceProvider.GetRequiredService<IHttpClientFactory>().CreateClient("glm");
            var toolRegistry = serviceProvider.GetRequiredService<IToolRegistry>();

            return new GlmProvider(httpClient, toolRegistry);
        }

        public ILLMProvider CreateRequestProvider(ProviderDescriptor descriptor, IServiceProvider serviceProvider) =>
            CreateIsolatedProvider(descriptor, serviceProvider, EmptyToolRegistry.Instance);

        public ILLMProvider CreateIsolatedProvider(ProviderDescriptor descriptor, IServiceProvider serviceProvider, IToolRegistry toolRegistry)
        {
            if (descriptor == null) throw new ArgumentNullException(nameof(descriptor));
            var httpClient = serviceProvider.GetRequiredService<IHttpClientFactory>().CreateClient("glm");
            return new GlmProvider(httpClient, toolRegistry ?? EmptyToolRegistry.Instance);
        }

        public RequestProviderLease CreateRequestProviderLease(ProviderDescriptor descriptor, IServiceProvider serviceProvider)
        {
            if (descriptor == null) throw new ArgumentNullException(nameof(descriptor));
            var httpClient = serviceProvider.GetRequiredService<IHttpClientFactory>().CreateClient("glm");
            var provider = new GlmProvider(httpClient, EmptyToolRegistry.Instance);
            return new RequestProviderLease(provider, httpClient);
        }
    }

    public class QwenProviderFactory : IProviderFactory
    {
        public bool SupportsApiRequests => true;

        public bool CanCreate(ProviderDescriptor descriptor)
        {
            if (descriptor == null) return false;
            return descriptor.Id.Equals("qwen", StringComparison.OrdinalIgnoreCase)
                || descriptor.Id.Equals("alibaba", StringComparison.OrdinalIgnoreCase)
                || descriptor.Id.Equals("dashscope", StringComparison.OrdinalIgnoreCase)
                || descriptor.Id.Equals("qwen-coder", StringComparison.OrdinalIgnoreCase)
                || descriptor.Id.Equals("alibaba-coding", StringComparison.OrdinalIgnoreCase);
        }

        public ILLMProvider Create(ProviderDescriptor descriptor, IServiceProvider serviceProvider)
        {
            if (descriptor == null) throw new ArgumentNullException(nameof(descriptor));

            var httpClient = serviceProvider.GetRequiredService<IHttpClientFactory>().CreateClient("qwen");
            var toolRegistry = serviceProvider.GetRequiredService<IToolRegistry>();

            return new QwenProvider(httpClient, toolRegistry);
        }

        public ILLMProvider CreateRequestProvider(ProviderDescriptor descriptor, IServiceProvider serviceProvider) =>
            CreateIsolatedProvider(descriptor, serviceProvider, EmptyToolRegistry.Instance);

        public ILLMProvider CreateIsolatedProvider(ProviderDescriptor descriptor, IServiceProvider serviceProvider, IToolRegistry toolRegistry)
        {
            if (descriptor == null) throw new ArgumentNullException(nameof(descriptor));
            var httpClient = serviceProvider.GetRequiredService<IHttpClientFactory>().CreateClient("qwen");
            return new QwenProvider(httpClient, toolRegistry ?? EmptyToolRegistry.Instance);
        }

        public RequestProviderLease CreateRequestProviderLease(ProviderDescriptor descriptor, IServiceProvider serviceProvider)
        {
            if (descriptor == null) throw new ArgumentNullException(nameof(descriptor));
            var httpClient = serviceProvider.GetRequiredService<IHttpClientFactory>().CreateClient("qwen");
            var provider = new QwenProvider(httpClient, EmptyToolRegistry.Instance);
            return new RequestProviderLease(provider, httpClient);
        }
    }

    public class OpenAiCompatProviderFactory : IProviderFactory
    {
        public bool SupportsApiRequests => true;

        public bool CanCreate(ProviderDescriptor descriptor)
        {
            if (descriptor == null) return false;
            return descriptor.TransportKind.Equals("openai-compat", StringComparison.OrdinalIgnoreCase) &&
                   !descriptor.Id.Equals("ollama", StringComparison.OrdinalIgnoreCase);
        }

        public ILLMProvider Create(ProviderDescriptor descriptor, IServiceProvider serviceProvider)
        {
            ValidateDescriptor(descriptor);

            var httpClient = serviceProvider.GetRequiredService<IHttpClientFactory>().CreateClient("OpenAiCompat");
            var toolRegistry = serviceProvider.GetRequiredService<IToolRegistry>();

            return new OpenAiCompatProvider(httpClient, toolRegistry, descriptor);
        }

        public ILLMProvider CreateRequestProvider(ProviderDescriptor descriptor, IServiceProvider serviceProvider) =>
            CreateIsolatedProvider(descriptor, serviceProvider, EmptyToolRegistry.Instance);

        public ILLMProvider CreateIsolatedProvider(ProviderDescriptor descriptor, IServiceProvider serviceProvider, IToolRegistry toolRegistry)
        {
            ValidateDescriptor(descriptor);
            var httpClient = serviceProvider.GetRequiredService<IHttpClientFactory>().CreateClient("OpenAiCompat");
            return new OpenAiCompatProvider(httpClient, toolRegistry ?? EmptyToolRegistry.Instance, descriptor);
        }

        public RequestProviderLease CreateRequestProviderLease(ProviderDescriptor descriptor, IServiceProvider serviceProvider)
        {
            ValidateDescriptor(descriptor);
            var httpClient = serviceProvider.GetRequiredService<IHttpClientFactory>().CreateClient("OpenAiCompat");
            var provider = new OpenAiCompatProvider(httpClient, EmptyToolRegistry.Instance, descriptor);
            return new RequestProviderLease(provider, httpClient);
        }

        private static void ValidateDescriptor(ProviderDescriptor descriptor)
        {
            if (descriptor == null) throw new ArgumentNullException(nameof(descriptor));
            if (string.IsNullOrWhiteSpace(descriptor.Endpoint))
                throw new ArgumentException("Endpoint cannot be empty for OpenAI-compatible provider.", nameof(descriptor));
            ProviderEndpointPolicy.ParseAndValidate(descriptor.Endpoint, nameof(descriptor));

            if (descriptor.Auth?.Mode.Equals("api-key", StringComparison.OrdinalIgnoreCase) == true)
            {
                if (descriptor.Auth.EnvVars == null || descriptor.Auth.EnvVars.Count == 0)
                    throw new ArgumentException("API key authorization mode requires at least one environment variable defined.", nameof(descriptor));
                bool hasKey = descriptor.Auth.EnvVars.Any(envVar =>
                    !string.IsNullOrEmpty(Environment.GetEnvironmentVariable(envVar)) ||
                    !string.IsNullOrEmpty(AuthManager.GetApiKey(descriptor.Id)) ||
                    !string.IsNullOrEmpty(AuthManager.GetApiKey(envVar)));
                if (!hasKey)
                    throw new InvalidOperationException($"Missing required API key environment variable or key store entry for provider '{descriptor.Id}'.");
            }
            else if (descriptor.Auth is not null &&
                !descriptor.Auth.Mode.Equals("none", StringComparison.OrdinalIgnoreCase) &&
                !descriptor.Auth.Mode.Equals("oauth", StringComparison.OrdinalIgnoreCase))
            {
                throw new ArgumentException($"Unsupported authorization mode '{descriptor.Auth.Mode}' for OpenAI-compatible provider.", nameof(descriptor));
            }
        }
    }
}
