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
                    modelsMap.Add("[cyan][[Antigravity]][/] Gemini 3.8 Flash (High)", ("antigravity-cli", "Gemini 3.8 Flash (High)"));
                    modelsMap.Add("[cyan][[Antigravity]][/] Gemini 3.8 Flash (Medium)", ("antigravity-cli", "Gemini 3.8 Flash (Medium)"));
                    modelsMap.Add("[cyan][[Antigravity]][/] Gemini 3.8 Flash (Low)", ("antigravity-cli", "Gemini 3.8 Flash (Low)"));
                    modelsMap.Add("[cyan][[Antigravity]][/] Gemini 3.7 Flash (High)", ("antigravity-cli", "Gemini 3.7 Flash (High)"));
                    modelsMap.Add("[cyan][[Antigravity]][/] Gemini 3.7 Flash (Medium)", ("antigravity-cli", "Gemini 3.7 Flash (Medium)"));
                    modelsMap.Add("[cyan][[Antigravity]][/] Gemini 3.7 Flash (Low)", ("antigravity-cli", "Gemini 3.7 Flash (Low)"));
                    modelsMap.Add("[cyan][[Antigravity]][/] Gemini 3.6 Flash (High)", ("antigravity-cli", "Gemini 3.6 Flash (High)"));
                    modelsMap.Add("[cyan][[Antigravity]][/] Gemini 3.6 Flash (Medium)", ("antigravity-cli", "Gemini 3.6 Flash (Medium)"));
                    modelsMap.Add("[cyan][[Antigravity]][/] Gemini 3.6 Flash (Low)", ("antigravity-cli", "Gemini 3.6 Flash (Low)"));
                    modelsMap.Add("[cyan][[Antigravity]][/] Gemini 3.5 Flash (High)", ("antigravity-cli", "Gemini 3.5 Flash (High)"));
                    modelsMap.Add("[cyan][[Antigravity]][/] Gemini 3.5 Flash (Medium)", ("antigravity-cli", "Gemini 3.5 Flash (Medium)"));
                    modelsMap.Add("[cyan][[Antigravity]][/] Gemini 3.5 Flash (Low)", ("antigravity-cli", "Gemini 3.5 Flash (Low)"));
                    modelsMap.Add("[cyan][[Antigravity]][/] Gemini 3.1 Pro (High)", ("antigravity-cli", "Gemini 3.1 Pro (High)"));
                    modelsMap.Add("[cyan][[Antigravity]][/] Gemini 3.1 Pro (Low)", ("antigravity-cli", "Gemini 3.1 Pro (Low)"));
                    modelsMap.Add("[cyan][[Antigravity]][/] Claude Sonnet 4.6 (Thinking)", ("antigravity-cli", "Claude Sonnet 4.6 (Thinking)"));
                    modelsMap.Add("[cyan][[Antigravity]][/] Claude Opus 4.6 (Thinking)", ("antigravity-cli", "Claude Opus 4.6 (Thinking)"));
                    modelsMap.Add("[cyan][[Antigravity]][/] GPT-OSS 120B (High)", ("antigravity-cli", "GPT-OSS 120B (High)"));
                    modelsMap.Add("[cyan][[Antigravity]][/] GPT-OSS 120B (Medium)", ("antigravity-cli", "GPT-OSS 120B (Medium)"));
                }

                if (hasGemini)
                {
                    modelsMap.Add("[yellow][[Google Gemini]][/] gemini-3.8-flash", ("gemini", "gemini-3.8-flash"));
                    modelsMap.Add("[yellow][[Google Gemini]][/] gemini-3.8-flash-cyber", ("gemini", "gemini-3.8-flash-cyber"));
                    modelsMap.Add("[yellow][[Google Gemini]][/] gemini-3.7-flash", ("gemini", "gemini-3.7-flash"));
                    modelsMap.Add("[yellow][[Google Gemini]][/] gemini-3.6-flash", ("gemini", "gemini-3.6-flash"));
                    modelsMap.Add("[yellow][[Google Gemini]][/] gemini-3.5-flash", ("gemini", "gemini-3.5-flash"));
                    modelsMap.Add("[yellow][[Google Gemini]][/] gemini-3.5-flash-lite", ("gemini", "gemini-3.5-flash-lite"));
                    modelsMap.Add("[yellow][[Google Gemini]][/] gemini-3.1-pro", ("gemini", "gemini-3.1-pro"));
                    modelsMap.Add("[yellow][[Google Gemini]][/] gemini-2.5-pro", ("gemini", "gemini-2.5-pro"));
                    modelsMap.Add("[yellow][[Google Gemini]][/] gemini-2.5-flash", ("gemini", "gemini-2.5-flash"));
                    modelsMap.Add("[yellow][[Google Gemini]][/] gemini-2.0-flash", ("gemini", "gemini-2.0-flash"));
                    modelsMap.Add("[yellow][[Google Gemini]][/] gemini-2.0-flash-lite", ("gemini", "gemini-2.0-flash-lite"));
                    modelsMap.Add("[yellow][[Google Gemini]][/] gemini-1.5-pro", ("gemini", "gemini-1.5-pro"));
                    modelsMap.Add("[yellow][[Google Gemini]][/] gemini-1.5-flash", ("gemini", "gemini-1.5-flash"));
                }

                if (hasClaude)
                {
                    modelsMap.Add("[magenta][[Anthropic Claude]][/] claude-3-5-sonnet-20241022", ("claude", "claude-3-5-sonnet-20241022"));
                    modelsMap.Add("[magenta][[Anthropic Claude]][/] claude-3-5-haiku-20241022", ("claude", "claude-3-5-haiku-20241022"));
                    modelsMap.Add("[magenta][[Anthropic Claude]][/] claude-3-opus-20240229", ("claude", "claude-3-opus-20240229"));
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

            if (AppState.ActiveProvider == "gemini-cli")
            {
                detectedProvider = "gemini-cli";
            }
            else
            {
                if (newModel.StartsWith("claude", StringComparison.OrdinalIgnoreCase) && !newModel.Contains("Thinking")) detectedProvider = "claude";
                else if (newModel.StartsWith("gemini-2.", StringComparison.OrdinalIgnoreCase) ||
                         newModel.StartsWith("gemini-1.", StringComparison.OrdinalIgnoreCase)) detectedProvider = "gemini";
                else if (newModel.StartsWith("qwen", StringComparison.OrdinalIgnoreCase) ||
                         newModel.StartsWith("deepseek-v4", StringComparison.OrdinalIgnoreCase) ||
                         newModel.StartsWith("wan", StringComparison.OrdinalIgnoreCase) ||
                         newModel.StartsWith("happyhorse", StringComparison.OrdinalIgnoreCase)) detectedProvider = "alibaba";
                else if (newModel.StartsWith("glm", StringComparison.OrdinalIgnoreCase)) detectedProvider = "glm";
                else if (newModel.StartsWith("Gemini 3.", StringComparison.OrdinalIgnoreCase) ||
                         newModel.StartsWith("Claude Sonnet 4.", StringComparison.OrdinalIgnoreCase) ||
                         newModel.StartsWith("Claude Opus 4.", StringComparison.OrdinalIgnoreCase) ||
                         newModel.StartsWith("GPT-OSS", StringComparison.OrdinalIgnoreCase)) detectedProvider = "antigravity-cli";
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

        public static Task<string> HandleReset(string args, IServiceProvider sp)
        {
            return Task.FromResult("[yellow]Session reset command issued. Provider history will be cleared on next turn.[/]");
        }
    }
}
