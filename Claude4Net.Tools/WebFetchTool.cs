using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Claude4Net.SDK;

namespace Claude4Net.Tools
{
    public class WebFetchInput
    {
        public string url { get; set; } = string.Empty;
        public int max_length { get; set; } = 20000;
        public bool raw { get; set; } = false;
        public bool allow_local { get; set; } = false;
    }

    /// <summary>
    /// Fetches content from an HTTP/HTTPS URL, enforces SSRF protection against loopback/private networks,
    /// and converts HTML documents into clean readable text/markdown.
    /// </summary>
    public class WebFetchTool : ITool
    {
        private static readonly HttpClient SharedHttpClient = CreateDefaultClient();
        private readonly HttpClient _httpClient;

        public WebFetchTool(HttpClient? httpClient = null)
        {
            _httpClient = httpClient ?? SharedHttpClient;
        }

        private static HttpClient CreateDefaultClient()
        {
            var client = new HttpClient
            {
                Timeout = TimeSpan.FromSeconds(20)
            };
            client.DefaultRequestHeaders.UserAgent.ParseAdd("Claude4Net-Agent/3.0 (+https://github.com/Claude4Net)");
            return client;
        }

        public string Name => "WebFetchTool";
        public string Description => "Fetch a web page or API endpoint over HTTP/HTTPS and return clean readable text/markdown.";
        public List<string>? Aliases => new() { "web_fetch", "fetch_url" };
        public bool IsConcurrencySafe => true;

        public object? InputSchema => new
        {
            type = "object",
            properties = new
            {
                url = new { type = "string", description = "The HTTP or HTTPS URL to fetch" },
                max_length = new { type = "integer", description = "Maximum character length of returned content (default 20000)" },
                raw = new { type = "boolean", description = "Return raw response text without HTML-to-Markdown conversion" }
            },
            required = new[] { "url" }
        };

        public async Task<object> ExecuteAsync(string arguments, object context, CancellationToken ct = default)
        {
            var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
            var input = JsonSerializer.Deserialize<WebFetchInput>(arguments, options)
                        ?? throw new ArgumentException("Invalid arguments for WebFetchTool.");

            if (string.IsNullOrWhiteSpace(input.url))
            {
                throw new ArgumentException("The 'url' parameter is required.");
            }

            if (!Uri.TryCreate(input.url, UriKind.Absolute, out var uri) ||
                (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
            {
                throw new ArgumentException($"Invalid URL '{input.url}'. Only http:// and https:// URLs are supported.");
            }

            bool allowPrivate = input.allow_local &&
                (AppState.CurrentPermissionMode == PermissionMode.Yolo ||
                 AppState.CurrentPermissionMode == PermissionMode.DangerFullAccess ||
                 AppState.CurrentPermissionMode == PermissionMode.BypassPermissions);
            if (!allowPrivate && IsLoopbackOrPrivateHost(uri.Host))
            {
                throw new UnauthorizedAccessException($"SSRF Protection: Access to loopback or private network host '{uri.Host}' is blocked.");
            }

            using var response = await _httpClient.GetAsync(uri, ct);
            string contentType = response.Content.Headers.ContentType?.MediaType ?? "text/plain";
            string rawBody = await response.Content.ReadAsStringAsync(ct);

            string processed = (!input.raw && contentType.Contains("html", StringComparison.OrdinalIgnoreCase))
                ? ConvertHtmlToReadableMarkdown(rawBody)
                : rawBody;

            int maxLen = input.max_length <= 0 ? 20000 : Math.Min(input.max_length, 100000);
            bool truncated = false;
            if (processed.Length > maxLen)
            {
                processed = processed.Substring(0, maxLen) + "\n...[truncated]";
                truncated = true;
            }

            return new
            {
                url = uri.ToString(),
                statusCode = (int)response.StatusCode,
                contentType,
                truncated,
                content = processed
            };
        }

        internal static bool IsLoopbackOrPrivateHost(string host)
        {
            if (string.Equals(host, "localhost", StringComparison.OrdinalIgnoreCase) ||
                host.EndsWith(".local", StringComparison.OrdinalIgnoreCase) ||
                host.EndsWith(".internal", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            if (IPAddress.TryParse(host, out var ip))
            {
                return IsPrivateOrLoopbackIp(ip);
            }

            return false;
        }

        private static bool IsPrivateOrLoopbackIp(IPAddress ip)
        {
            if (IPAddress.IsLoopback(ip)) return true;

            if (ip.AddressFamily == AddressFamily.InterNetwork)
            {
                byte[] bytes = ip.GetAddressBytes();
                if (bytes[0] == 10) return true;
                if (bytes[0] == 127) return true;
                if (bytes[0] == 169 && bytes[1] == 254) return true;
                if (bytes[0] == 172 && bytes[1] >= 16 && bytes[1] <= 31) return true;
                if (bytes[0] == 192 && bytes[1] == 168) return true;
                if (bytes[0] == 0) return true;
            }
            else if (ip.AddressFamily == AddressFamily.InterNetworkV6)
            {
                if (ip.IsIPv6LinkLocal || ip.IsIPv6SiteLocal) return true;
            }

            return false;
        }

        public static string ConvertHtmlToReadableMarkdown(string html)
        {
            if (string.IsNullOrWhiteSpace(html)) return string.Empty;

            // Remove script, style, svg, noscript blocks
            string cleaned = Regex.Replace(html, @"<(script|style|noscript|svg|head)\b[^>]*>[\s\S]*?</\1>", "", RegexOptions.IgnoreCase);

            // Convert headings
            cleaned = Regex.Replace(cleaned, @"<h1\b[^>]*>([\s\S]*?)</h1>", "\n# $1\n", RegexOptions.IgnoreCase);
            cleaned = Regex.Replace(cleaned, @"<h2\b[^>]*>([\s\S]*?)</h2>", "\n## $1\n", RegexOptions.IgnoreCase);
            cleaned = Regex.Replace(cleaned, @"<h3\b[^>]*>([\s\S]*?)</h3>", "\n### $1\n", RegexOptions.IgnoreCase);
            cleaned = Regex.Replace(cleaned, @"<h[4-6]\b[^>]*>([\s\S]*?)</h[4-6]>", "\n#### $1\n", RegexOptions.IgnoreCase);

            // Convert list items and paragraphs/breaks
            cleaned = Regex.Replace(cleaned, @"<li\b[^>]*>([\s\S]*?)</li>", "\n- $1", RegexOptions.IgnoreCase);
            cleaned = Regex.Replace(cleaned, @"<br\s*/?>", "\n", RegexOptions.IgnoreCase);
            cleaned = Regex.Replace(cleaned, @"</(p|div|section|article|tr|blockquote)>", "\n\n", RegexOptions.IgnoreCase);

            // Strip remaining HTML tags
            cleaned = Regex.Replace(cleaned, @"<[^>]+>", "");

            // Decode HTML entities
            cleaned = WebUtility.HtmlDecode(cleaned);

            // Normalize horizontal whitespace and collapse 3+ newlines
            cleaned = Regex.Replace(cleaned, @"[ \t]+\n", "\n");
            cleaned = Regex.Replace(cleaned, @"\n{3,}", "\n\n");

            return cleaned.Trim();
        }
    }
}
