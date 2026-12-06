using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using Claude4Net.Api;
using Claude4Net.SDK;
using Microsoft.Extensions.DependencyInjection;
using Spectre.Console;

namespace Claude4Net.Runtime.Handlers
{
    public static class ProviderCommands
    {
        public static async Task<string> HandleLogin(string args, IServiceProvider sp)
        {
            var parts = args.Split(' ', 2, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0) return "Usage: !login <provider> <key_or_uri>";

            string provider = parts[0].ToLowerInvariant();
            if (provider == "geminicli" || provider == "gemini-cli" || provider == "antigravity" || provider == "antigravity-cli")
            {
                await AuthManager.SaveProviderKeyAsync(provider, "oauth");
                AppState.ActiveProvider = provider;
                AppState.IsProviderExplicitlySet = true;
                return $"[green]Logged in to {Markup.Escape(provider)}.[/] Provider enabled and saved.";
            }

            // 기존 키 존재 여부 확인 및 자동 전환
            if (parts.Length < 2)
            {
                string? existingKey = AuthManager.GetApiKey(provider);
                if (!string.IsNullOrEmpty(existingKey))
                {
                    AppState.ActiveProvider = provider;
                    AppState.IsProviderExplicitlySet = true;
                    return $"[green]기존 키를 사용하여 {Markup.Escape(provider)}로 전환했습니다.[/]";
                }
                return $"Usage: !login <provider> <key_or_uri>\n[bold red]Error:[/] API key is required for '{Markup.Escape(provider)}'.";
            }

            await AuthManager.SaveProviderKeyAsync(provider, parts[1]);
            AppState.ActiveProvider = provider;
            AppState.IsProviderExplicitlySet = true;
            return $"[green]Logged in to {Markup.Escape(provider)}.[/] API key saved and provider switched.";
        }

        public static async Task<string> HandleModel(string args, IServiceProvider sp)
        {
            if (string.IsNullOrWhiteSpace(args)) {
                AnsiConsole.MarkupLine($"[bold cyan]Current Session Status:[/]");
                AnsiConsole.MarkupLine($"  Provider: [bold]{Markup.Escape(AppState.ActiveProvider)}[/]");
                AnsiConsole.MarkupLine($"  Active Model: [bold]{Markup.Escape(AppState.ActiveModel)}[/]");
                AnsiConsole.WriteLine();

                var modelsMap = new Dictionary<string, (string Provider, string ModelId)>();

                bool hasAntigravity = !string.IsNullOrEmpty(AuthManager.GetApiKey("antigravity")) ||
                                      !string.IsNullOrEmpty(AuthManager.GetApiKey("antigravity-cli")) ||
                                      !string.IsNullOrEmpty(AuthManager.GetApiKey("agy"));
                bool hasGemini = !string.IsNullOrEmpty(AuthManager.GetApiKey("gemini")) ||
                                 !string.IsNullOrEmpty(AuthManager.GetApiKey("google"));
                bool hasClaude = !string.IsNullOrEmpty(AuthManager.GetApiKey("claude")) ||
                                 !string.IsNullOrEmpty(AuthManager.GetApiKey("anthropic"));
                bool hasGlm = !string.IsNullOrEmpty(AuthManager.GetApiKey("glm")) ||
                              !string.IsNullOrEmpty(AuthManager.GetApiKey("zhipu"));
                bool hasAlibaba = !string.IsNullOrEmpty(AuthManager.GetApiKey("alibaba")) ||
                                  !string.IsNullOrEmpty(AuthManager.GetApiKey("qwen")) ||
                                  !string.IsNullOrEmpty(AuthManager.GetApiKey("dashscope")) ||
                                  !string.IsNullOrEmpty(AuthManager.GetApiKey("token-plan"));
                bool hasOllama = !string.IsNullOrEmpty(AuthManager.GetApiKey("ollama"));
                bool hasLmStudio = !string.IsNullOrEmpty(AuthManager.GetApiKey("lmstudio"));

                if (hasAntigravity)
                {
                    modelsMap.Add("[cyan][[Antigravity]][/] Gemini 4 Carbon (High)", ("antigravity-cli", "gemini-4-carbon-high"));
                    modelsMap.Add("[cyan][[Antigravity]][/] Gemini 4 Carbon (Medium)", ("antigravity-cli", "gemini-4-carbon-medium"));
                    modelsMap.Add("[cyan][[Antigravity]][/] Gemini 4 Carbon (Low)", ("antigravity-cli", "gemini-4-carbon-low"));
                    modelsMap.Add("[cyan][[Antigravity]][/] Gemini 4 Neon (XHigh)", ("antigravity-cli", "gemini-4-neon-xhigh"));
                    modelsMap.Add("[cyan][[Antigravity]][/] Gemini 4 Neon (High)", ("antigravity-cli", "gemini-4-neon-high"));
                    modelsMap.Add("[cyan][[Antigravity]][/] Gemini 4 Neon (Medium)", ("antigravity-cli", "gemini-4-neon-medium"));
                    modelsMap.Add("[cyan][[Antigravity]][/] Gemini 4 Neon (Low)", ("antigravity-cli", "gemini-4-neon-low"));
                    modelsMap.Add("[cyan][[Antigravity]][/] Gemini 4 Hydrogen (XHigh)", ("antigravity-cli", "gemini-4-hydrogen-xhigh"));
                    modelsMap.Add("[cyan][[Antigravity]][/] Gemini 4 Hydrogen (High)", ("antigravity-cli", "gemini-4-hydrogen-high"));
                    modelsMap.Add("[cyan][[Antigravity]][/] Gemini 4 Hydrogen (Medium)", ("antigravity-cli", "gemini-4-hydrogen-medium"));
                    modelsMap.Add("[cyan][[Antigravity]][/] Gemini 4 Hydrogen (Low)", ("antigravity-cli", "gemini-4-hydrogen-low"));
                    modelsMap.Add("[cyan][[Antigravity]][/] Orchestrator (Carbon)", ("antigravity-cli", "gemini-pro-orchestrator"));
                    modelsMap.Add("[cyan][[Antigravity]][/] Orchestrator (Neon)", ("antigravity-cli", "gemini-pro-orchestrator-neon"));
                    modelsMap.Add("[cyan][[Antigravity]][/] Orchestrator (Argon)", ("antigravity-cli", "gemini-pro-orchestrator-argon"));
                    modelsMap.Add("[cyan][[Antigravity]][/] Claude Opus 5.5 (High)", ("antigravity-cli", "claude-opus-5-5-high"));
                    modelsMap.Add("[cyan][[Antigravity]][/] Claude Opus 5.5 (Medium)", ("antigravity-cli", "claude-opus-5-5-medium"));
                    modelsMap.Add("[cyan][[Antigravity]][/] Claude Opus 5.5 (Low)", ("antigravity-cli", "claude-opus-5-5-low"));
                    modelsMap.Add("[cyan][[Antigravity]][/] Claude Sonnet 5.5 (High)", ("antigravity-cli", "claude-sonnet-5-5-high"));
                    modelsMap.Add("[cyan][[Antigravity]][/] Claude Sonnet 5.5 (Medium)", ("antigravity-cli", "claude-sonnet-5-5-medium"));
                    modelsMap.Add("[cyan][[Antigravity]][/] Claude Sonnet 5.5 (Low)", ("antigravity-cli", "claude-sonnet-5-5-low"));
                }

                if (hasGemini)
                {
                    modelsMap.Add("[yellow][[Google Gemini]][/] gemini-4-carbon-high", ("gemini", "gemini-4-carbon-high"));
                    modelsMap.Add("[yellow][[Google Gemini]][/] gemini-4-carbon-medium", ("gemini", "gemini-4-carbon-medium"));
                    modelsMap.Add("[yellow][[Google Gemini]][/] gemini-4-carbon-low", ("gemini", "gemini-4-carbon-low"));
                    modelsMap.Add("[yellow][[Google Gemini]][/] gemini-4-neon-xhigh", ("gemini", "gemini-4-neon-xhigh"));
                    modelsMap.Add("[yellow][[Google Gemini]][/] gemini-4-neon-high", ("gemini", "gemini-4-neon-high"));
                    modelsMap.Add("[yellow][[Google Gemini]][/] gemini-4-neon-medium", ("gemini", "gemini-4-neon-medium"));
                    modelsMap.Add("[yellow][[Google Gemini]][/] gemini-4-neon-low", ("gemini", "gemini-4-neon-low"));
                    modelsMap.Add("[yellow][[Google Gemini]][/] gemini-4-hydrogen-xhigh", ("gemini", "gemini-4-hydrogen-xhigh"));
                    modelsMap.Add("[yellow][[Google Gemini]][/] gemini-4-hydrogen-high", ("gemini", "gemini-4-hydrogen-high"));
                    modelsMap.Add("[yellow][[Google Gemini]][/] gemini-4-hydrogen-medium", ("gemini", "gemini-4-hydrogen-medium"));
                    modelsMap.Add("[yellow][[Google Gemini]][/] gemini-4-hydrogen-low", ("gemini", "gemini-4-hydrogen-low"));
                    modelsMap.Add("[yellow][[Google Gemini]][/] gemini-3.5-flash-lite", ("gemini", "gemini-3.5-flash-lite"));
                    modelsMap.Add("[yellow][[Google Gemini]][/] gemini-2.5-pro", ("gemini", "gemini-2.5-pro"));
                    modelsMap.Add("[yellow][[Google Gemini]][/] gemini-2.5-flash", ("gemini", "gemini-2.5-flash"));
                }

                if (hasClaude)
                {
                    modelsMap.Add("[magenta][[Anthropic Claude]][/] claude-opus-5-5-high", ("claude", "claude-opus-5-5-high"));
                    modelsMap.Add("[magenta][[Anthropic Claude]][/] claude-opus-5-5-medium", ("claude", "claude-opus-5-5-medium"));
                    modelsMap.Add("[magenta][[Anthropic Claude]][/] claude-opus-5-5-low", ("claude", "claude-opus-5-5-low"));
                    modelsMap.Add("[magenta][[Anthropic Claude]][/] claude-sonnet-5-5-high", ("claude", "claude-sonnet-5-5-high"));
                    modelsMap.Add("[magenta][[Anthropic Claude]][/] claude-sonnet-5-5-medium", ("claude", "claude-sonnet-5-5-medium"));
                    modelsMap.Add("[magenta][[Anthropic Claude]][/] claude-sonnet-5-5-low", ("claude", "claude-sonnet-5-5-low"));
                    modelsMap.Add("[magenta][[Anthropic Claude]][/] claude-3-5-sonnet-20241022", ("claude", "claude-3-5-sonnet-20241022"));
                    modelsMap.Add("[magenta][[Anthropic Claude]][/] claude-3-5-haiku-20241022", ("claude", "claude-3-5-haiku-20241022"));
                }

                if (hasGlm)
                {
                    modelsMap.Add("[blue][[Zhipu GLM]][/] glm-4-plus", ("glm", "glm-4-plus"));
                    modelsMap.Add("[blue][[Zhipu GLM]][/] glm-4-flash", ("glm", "glm-4-flash"));
                    modelsMap.Add("[blue][[Zhipu GLM]][/] glm-4-air", ("glm", "glm-4-air"));
                }

                if (hasAlibaba)
                {
                    modelsMap.Add("[darkorange][[Alibaba]][/] qwen3.8-max", ("alibaba", "qwen3.8-max"));
                    modelsMap.Add("[darkorange][[Alibaba]][/] qwen3.8-flash", ("alibaba", "qwen3.8-flash"));
                    modelsMap.Add("[darkorange][[Alibaba]][/] qwen3.7-plus", ("alibaba", "qwen3.7-plus"));
                    modelsMap.Add("[darkorange][[Alibaba]][/] qwen3.7-max", ("alibaba", "qwen3.7-max"));
                    modelsMap.Add("[darkorange][[Alibaba]][/] qwen3.6-flash", ("alibaba", "qwen3.6-flash"));
                    modelsMap.Add("[darkorange][[Alibaba]][/] qwen-2.5-coder-32b-instruct", ("alibaba", "qwen-2.5-coder-32b-instruct"));
                    modelsMap.Add("[darkorange][[Alibaba]][/] qwen-2.5-coder-7b-instruct", ("alibaba", "qwen-2.5-coder-7b-instruct"));
                    modelsMap.Add("[darkorange][[Alibaba]][/] deepseek-v4-pro", ("alibaba", "deepseek-v4-pro"));
                    modelsMap.Add("[darkorange][[Alibaba]][/] deepseek-v4-flash-0731", ("alibaba", "deepseek-v4-flash-0731"));
                    modelsMap.Add("[darkorange][[Alibaba]][/] glm-5.2", ("alibaba", "glm-5.2"));
                }

                try {
                    string? alibabaKey = AuthManager.GetApiKey("alibaba") ?? AuthManager.GetApiKey("qwen");
                    if (!string.IsNullOrEmpty(alibabaKey)) {
                        var qwen = sp.GetService<Claude4Net.Api.QwenProvider>();
                        if (qwen != null) {
                            var dynamicModels = await qwen.ListModelsAsync();
                            foreach (var m in dynamicModels) {
                                modelsMap[$"[darkorange][[Alibaba]][/] {Markup.Escape(m)}"] = ("alibaba", m);
                            }
                        }
                    }
                } catch { }

                try {
                    string? ollamaUri = AuthManager.GetApiKey("ollama");
                    if (!string.IsNullOrEmpty(ollamaUri)) {
                        var ollama = sp.GetRequiredService<OllamaProvider>();
                        var ollamaModels = await ollama.ListModelsAsync();
                        foreach (var m in ollamaModels) modelsMap[$"[green][[Ollama]][/] {Markup.Escape(m)}"] = ("ollama", m);
                    }
                } catch { }

                try {
                    string? lmstudioUri = AuthManager.GetApiKey("lmstudio") ?? "http://localhost:1234";
                    if (!string.IsNullOrEmpty(lmstudioUri)) {
                        var clientFactory = sp.GetRequiredService<IHttpClientFactory>();
                        var client = clientFactory.CreateClient("lmstudio");
                        client.Timeout = TimeSpan.FromSeconds(2);
                        string endpoint = lmstudioUri;
                        string? apiKey = null;
                        int spaceIdx = endpoint.IndexOf(' ');
                        if (spaceIdx > 0) {
                            apiKey = endpoint.Substring(spaceIdx + 1).Trim();
                            endpoint = endpoint.Substring(0, spaceIdx).Trim();
                        }
                        if (!string.IsNullOrEmpty(apiKey)) {
                            client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", apiKey);
                        }
                        if (!endpoint.Contains("/v1")) endpoint = endpoint.TrimEnd('/') + "/v1";
                        Uri modelsEndpoint = ProviderEndpointPolicy.ParseAndValidate($"{endpoint}/models", "lmstudioEndpoint");
                        using var response = await client.GetAsync(modelsEndpoint);
                        if (response.IsSuccessStatusCode) {
                            var jsonStr = await response.Content.ReadAsStringAsync();
                            var doc = System.Text.Json.JsonDocument.Parse(jsonStr);
                            var data = doc.RootElement.GetProperty("data");
                            foreach (var item in data.EnumerateArray()) {
                                if (item.TryGetProperty("id", out var idProp)) {
                                    string m = idProp.GetString() ?? "";
                                    modelsMap[$"[blue][[LMStudio]][/] {Markup.Escape(m)}"] = ("lmstudio", m);
                                }
                            }
                        }
                    }
                } catch { }

                if (modelsMap.Count == 0)
                {
                    AnsiConsole.MarkupLine("[yellow]등록된 API 키가 없습니다. 'api_key.json'에 API 키를 설정하거나 '/login <provider> <key>' 명령어로 먼저 등록해 주세요.[/]");
                    AnsiConsole.MarkupLine("[grey]지원 제공자: alibaba (qwen), gemini, claude, glm, ollama, lmstudio, antigravity[/]");
                    return "[yellow]사용 가능한 모델이 없습니다. API 키를 등록해 주세요.[/]";
                }

                modelsMap["[red](Cancel)[/]"] = ("", "");

                var prompt = new SelectionPrompt<string>()
                    .Title("[white]Switch Model[/]")
                    .PageSize(20)
                    .AddChoices(modelsMap.Keys)
                    .UseConverter(label =>
                    {
                        if (modelsMap.TryGetValue(label, out var info))
                        {
                            if (!string.IsNullOrEmpty(info.ModelId) && info.ModelId.Equals(AppState.ActiveModel, StringComparison.OrdinalIgnoreCase))
                            {
                                return $"{label}   [grey](current)[/]";
                            }
                        }
                        return label;
                    });

                var selectedLabel = AnsiConsole.Prompt(prompt);
                var selectedInfo = modelsMap[selectedLabel];

                if (string.IsNullOrEmpty(selectedInfo.Provider)) {
                    return "[grey]Model switch cancelled.[/]";
                }

                AppState.ActiveModel = selectedInfo.ModelId;
                AppState.ActiveProvider = selectedInfo.Provider;
                AppState.IsProviderExplicitlySet = true;
                return $"Model changed to: [bold green]{Markup.Escape(selectedInfo.ModelId)}[/] (Provider: {selectedInfo.Provider})";
            }

            string newModel = args.Trim();
            string detectedProvider = AppState.ActiveProvider;

            if (AppState.ActiveProvider == "gemini-cli" &&
                !newModel.StartsWith("antigravity/", StringComparison.OrdinalIgnoreCase) &&
                !newModel.StartsWith("agy/", StringComparison.OrdinalIgnoreCase) &&
                !newModel.StartsWith("google/", StringComparison.OrdinalIgnoreCase) &&
                !newModel.StartsWith("anthropic/", StringComparison.OrdinalIgnoreCase))
            {
                detectedProvider = "gemini-cli";
            }
            else
            {
                if (newModel.StartsWith("antigravity/", StringComparison.OrdinalIgnoreCase) ||
                    newModel.StartsWith("agy/", StringComparison.OrdinalIgnoreCase) ||
                    newModel.StartsWith("Gemini 4 ", StringComparison.OrdinalIgnoreCase) ||
                    newModel.StartsWith("Orchestrator (", StringComparison.OrdinalIgnoreCase) ||
                    newModel.StartsWith("gemini-pro-orchestrator", StringComparison.OrdinalIgnoreCase) ||
                    newModel.StartsWith("gemini-orchestrator", StringComparison.OrdinalIgnoreCase) ||
                    newModel.StartsWith("Claude Opus 5.5 (", StringComparison.OrdinalIgnoreCase) ||
                    newModel.StartsWith("Claude Sonnet 5.5 (", StringComparison.OrdinalIgnoreCase) ||
                    newModel.StartsWith("Gemini 3.", StringComparison.OrdinalIgnoreCase) ||
                    newModel.StartsWith("Claude Sonnet 4.", StringComparison.OrdinalIgnoreCase) ||
                    newModel.StartsWith("Claude Opus 4.", StringComparison.OrdinalIgnoreCase) ||
                    newModel.StartsWith("claude-sonnet-4-6", StringComparison.OrdinalIgnoreCase) ||
                    newModel.StartsWith("claude-opus-4-6", StringComparison.OrdinalIgnoreCase) ||
                    newModel.StartsWith("GPT-OSS", StringComparison.OrdinalIgnoreCase))
                {
                    detectedProvider = "antigravity-cli";
                    newModel = GeminiCliProvider.NormalizeAgyModel(newModel);
                }
                else if (newModel.StartsWith("google/", StringComparison.OrdinalIgnoreCase) ||
                         newModel.StartsWith("gemini-4", StringComparison.OrdinalIgnoreCase) ||
                         newModel.StartsWith("gemini-3", StringComparison.OrdinalIgnoreCase) ||
                         newModel.StartsWith("gemini-2.", StringComparison.OrdinalIgnoreCase) ||
                         newModel.StartsWith("gemini-1.", StringComparison.OrdinalIgnoreCase))
                {
                    if (AppState.ActiveProvider.Equals("antigravity-cli", StringComparison.OrdinalIgnoreCase) &&
                        !newModel.StartsWith("google/", StringComparison.OrdinalIgnoreCase))
                    {
                        detectedProvider = "antigravity-cli";
                        newModel = GeminiCliProvider.NormalizeAgyModel(newModel);
                    }
                    else
                    {
                        detectedProvider = "gemini";
                        if (newModel.StartsWith("google/", StringComparison.OrdinalIgnoreCase))
                        {
                            newModel = newModel["google/".Length..].Trim();
                        }
                    }
                }
                else if (newModel.StartsWith("anthropic/", StringComparison.OrdinalIgnoreCase) ||
                         (newModel.StartsWith("claude", StringComparison.OrdinalIgnoreCase) &&
                          !newModel.Contains("Thinking", StringComparison.OrdinalIgnoreCase) &&
                          !newModel.Contains("(")))
                {
                    if (newModel.StartsWith("anthropic/", StringComparison.OrdinalIgnoreCase))
                    {
                        detectedProvider = "claude";
                        newModel = newModel["anthropic/".Length..].Trim();
                    }
                    else if (AppState.ActiveProvider.Equals("antigravity-cli", StringComparison.OrdinalIgnoreCase) &&
                             newModel.StartsWith("claude-", StringComparison.OrdinalIgnoreCase) &&
                             newModel.Contains("-5-5-", StringComparison.OrdinalIgnoreCase) &&
                             string.IsNullOrEmpty(AuthManager.GetApiKey("claude")) &&
                             !string.IsNullOrEmpty(AuthManager.GetApiKey("antigravity") ?? AuthManager.GetApiKey("antigravity-cli") ?? AuthManager.GetApiKey("agy")))
                    {
                        detectedProvider = "antigravity-cli";
                        newModel = GeminiCliProvider.NormalizeAgyModel(newModel);
                    }
                    else
                    {
                        detectedProvider = "claude";
                    }
                }
                else if (newModel.StartsWith("qwen", StringComparison.OrdinalIgnoreCase) ||
                         newModel.StartsWith("deepseek-v4", StringComparison.OrdinalIgnoreCase) ||
                         newModel.StartsWith("wan", StringComparison.OrdinalIgnoreCase) ||
                         newModel.StartsWith("happyhorse", StringComparison.OrdinalIgnoreCase)) detectedProvider = "alibaba";
                else if (newModel.StartsWith("glm", StringComparison.OrdinalIgnoreCase)) detectedProvider = "glm";
                else {
                    try {
                        var ollama = sp.GetRequiredService<OllamaProvider>();
                        var ollamaModels = await ollama.ListModelsAsync();
                        if (ollamaModels.Any(m => m.Equals(newModel, StringComparison.OrdinalIgnoreCase))) detectedProvider = "ollama";
                    } catch { }

                    if (detectedProvider != "ollama") {
                        try {
                            string? lmstudioUri = AuthManager.GetApiKey("lmstudio") ?? "http://localhost:1234";
                            var clientFactory = sp.GetRequiredService<IHttpClientFactory>();
                            var client = clientFactory.CreateClient("lmstudio");
                            client.Timeout = TimeSpan.FromSeconds(2);
                            string endpoint = lmstudioUri;
                            string? apiKey = null;
                            int spaceIdx = endpoint.IndexOf(' ');
                            if (spaceIdx > 0) {
                                apiKey = endpoint.Substring(spaceIdx + 1).Trim();
                                endpoint = endpoint.Substring(0, spaceIdx).Trim();
                            }
                            if (!string.IsNullOrEmpty(apiKey)) {
                                client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", apiKey);
                            }
                            if (!endpoint.Contains("/v1")) endpoint = endpoint.TrimEnd('/') + "/v1";
                            Uri modelsEndpoint = ProviderEndpointPolicy.ParseAndValidate($"{endpoint}/models", "lmstudioEndpoint");
                            using var response = await client.GetAsync(modelsEndpoint);
                            if (response.IsSuccessStatusCode) {
                                var jsonStr = await response.Content.ReadAsStringAsync();
                                var doc = System.Text.Json.JsonDocument.Parse(jsonStr);
                                var data = doc.RootElement.GetProperty("data");
                                foreach (var item in data.EnumerateArray()) {
                                    if (item.TryGetProperty("id", out var idProp) && idProp.GetString()?.Equals(newModel, StringComparison.OrdinalIgnoreCase) == true) {
                                        detectedProvider = "lmstudio";
                                        break;
                                    }
                                }
                            }
                        } catch { }
                    }
                }
            }

            AppState.ActiveModel = newModel;
            AppState.ActiveProvider = detectedProvider;
            AppState.IsProviderExplicitlySet = true;
            return $"[green]Model changed to:[/] [bold]{Markup.Escape(newModel)}[/] (Provider switched to: [bold]{Markup.Escape(detectedProvider)}[/])";
        }

        public static Task<string> HandleEffort(string args, IServiceProvider sp)
        {
            string trimmed = (args ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(trimmed))
            {
                string activeDisplay = AppState.ActiveEffort ?? "auto (model default)";
                string effective = EffortScope.ResolveEffectiveEffort(AppState.ActiveModel);
                return Task.FromResult(
                    $"[bold cyan]Reasoning Effort Status:[/]\n" +
                    $"  Active Effort: [bold]{Markup.Escape(activeDisplay)}[/]\n" +
                    $"  Effective Effort ({Markup.Escape(AppState.ActiveModel)}): [bold green]{Markup.Escape(effective)}[/]");
            }

            if (trimmed.Equals("auto", StringComparison.OrdinalIgnoreCase) ||
                trimmed.Equals("clear", StringComparison.OrdinalIgnoreCase) ||
                trimmed.Equals("reset", StringComparison.OrdinalIgnoreCase) ||
                trimmed.Equals("default", StringComparison.OrdinalIgnoreCase))
            {
                AppState.ActiveEffort = null;
                Environment.SetEnvironmentVariable("CLAUDE4NET_EFFORT_LEVEL", null);
                string effective = EffortScope.ResolveEffectiveEffort(AppState.ActiveModel);
                return Task.FromResult(
                    $"[green]Reasoning effort reset to:[/] [bold]auto (model default)[/] (Effective for {Markup.Escape(AppState.ActiveModel)}: [bold]{Markup.Escape(effective)}[/])");
            }

            if (EffortScope.IsValidEffort(trimmed, out string normalized))
            {
                AppState.ActiveEffort = normalized;
                Environment.SetEnvironmentVariable("CLAUDE4NET_EFFORT_LEVEL", normalized);
                return Task.FromResult(
                    $"[green]Reasoning effort set to:[/] [bold]{Markup.Escape(normalized)}[/]");
            }

            return Task.FromResult(
                $"[bold red]Error:[/] Invalid effort level '{Markup.Escape(trimmed)}'. Valid values: low, medium, high, xhigh, max, auto.");
        }

        public static Task<string> HandleReset(string args, IServiceProvider sp)
        {
            return Task.FromResult("[yellow]Session reset command issued. Provider history will be cleared on next turn.[/]");
        }
    }
}
