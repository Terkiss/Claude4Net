using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Claude4Net.SDK;

namespace Claude4Net.Tools
{
    public class WebSearchInput
    {
        public string query { get; set; } = string.Empty;
        public string? domain { get; set; }
        public int max_results { get; set; } = 5;
    }

    public class WebSearchResultItem
    {
        public string title { get; set; } = string.Empty;
        public string url { get; set; } = string.Empty;
        public string snippet { get; set; } = string.Empty;
    }

    /// <summary>
    /// Performs zero-API-key web searches via DuckDuckGo HTML (or configurable CLAUDE4NET_SEARCH_URL)
    /// and returns structured title, URL, and snippet results.
    /// </summary>
    public class WebSearchTool : ITool
    {
        private static readonly HttpClient SharedHttpClient = CreateDefaultClient();
        private readonly HttpClient _httpClient;

        public WebSearchTool(HttpClient? httpClient = null)
        {
            _httpClient = httpClient ?? SharedHttpClient;
        }

        private static HttpClient CreateDefaultClient()
        {
            var client = new HttpClient
            {
                Timeout = TimeSpan.FromSeconds(15)
            };
            client.DefaultRequestHeaders.UserAgent.ParseAdd("Mozilla/5.0 (Windows NT 10.0; Win64; x64) Claude4Net/3.0");
            return client;
        }

        public string Name => "WebSearchTool";
        public string Description => "Perform a web search for a query and return relevant titles, URLs, and snippets.";
        public List<string>? Aliases => new() { "web_search", "search_web" };
        public bool IsConcurrencySafe => true;

        public object? InputSchema => new
        {
            type = "object",
            properties = new
            {
                query = new { type = "string", description = "The search query string" },
                domain = new { type = "string", description = "Optional domain to restrict or prioritize results (e.g. 'learn.microsoft.com')" },
                max_results = new { type = "integer", description = "Maximum number of search results to return (default 5)" }
            },
            required = new[] { "query" }
        };

        public async Task<object> ExecuteAsync(string arguments, object context, CancellationToken ct = default)
        {
            var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
            var input = JsonSerializer.Deserialize<WebSearchInput>(arguments, options)
                        ?? throw new ArgumentException("Invalid arguments for WebSearchTool.");

            if (string.IsNullOrWhiteSpace(input.query))
            {
                throw new ArgumentException("The 'query' parameter is required.");
            }

            string effectiveQuery = input.query.Trim();
            if (!string.IsNullOrWhiteSpace(input.domain))
            {
                effectiveQuery = $"site:{input.domain.Trim()} {effectiveQuery}";
            }

            int maxResults = input.max_results <= 0 ? 5 : Math.Min(input.max_results, 25);

            string baseEndpoint = Environment.GetEnvironmentVariable("CLAUDE4NET_SEARCH_URL")
                                  ?? "https://html.duckduckgo.com/html/?q=";
            string requestUrl = baseEndpoint + Uri.EscapeDataString(effectiveQuery);

            using var response = await _httpClient.GetAsync(requestUrl, ct);
            string html = await response.Content.ReadAsStringAsync(ct);

            var results = ParseDuckDuckGoHtml(html, maxResults);

            return new
            {
                query = effectiveQuery,
                resultCount = results.Count,
                results
            };
        }

        public static List<WebSearchResultItem> ParseDuckDuckGoHtml(string html, int maxResults = 5)
        {
            var list = new List<WebSearchResultItem>();
            if (string.IsNullOrWhiteSpace(html)) return list;

            var linkMatches = Regex.Matches(
                html,
                @"<a[^>]*class=""[^""]*result__a[^""]*""[^>]*href=""([^""]+)""[^>]*>([\s\S]*?)</a>",
                RegexOptions.IgnoreCase);

            var snippetMatches = Regex.Matches(
                html,
                @"<a[^>]*class=""[^""]*result__snippet[^""]*""[^>]*>([\s\S]*?)</a>|<div[^>]*class=""[^""]*result__snippet[^""]*""[^>]*>([\s\S]*?)</div>",
                RegexOptions.IgnoreCase);

            for (int i = 0; i < linkMatches.Count && list.Count < maxResults; i++)
            {
                string rawHref = WebUtility.HtmlDecode(linkMatches[i].Groups[1].Value);
                string cleanUrl = UnwrapDuckDuckGoRedirect(rawHref);
                string title = StripTags(linkMatches[i].Groups[2].Value);

                string snippet = string.Empty;
                if (i < snippetMatches.Count)
                {
                    string rawSnippet = snippetMatches[i].Groups[1].Success
                        ? snippetMatches[i].Groups[1].Value
                        : snippetMatches[i].Groups[2].Value;
                    snippet = StripTags(rawSnippet);
                }

                if (!string.IsNullOrWhiteSpace(title) && !string.IsNullOrWhiteSpace(cleanUrl))
                {
                    list.Add(new WebSearchResultItem
                    {
                        title = title,
                        url = cleanUrl,
                        snippet = snippet
                    });
                }
            }

            return list;
        }

        private static string UnwrapDuckDuckGoRedirect(string href)
        {
            var match = Regex.Match(href, @"[?&]uddg=([^&]+)", RegexOptions.IgnoreCase);
            if (match.Success)
            {
                return Uri.UnescapeDataString(match.Groups[1].Value);
            }
            if (href.StartsWith("//"))
            {
                return "https:" + href;
            }
            return href;
        }

        private static string StripTags(string input)
        {
            string noTags = Regex.Replace(input, @"<[^>]+>", "");
            return Regex.Replace(WebUtility.HtmlDecode(noTags), @"\s+", " ").Trim();
        }
    }
}
