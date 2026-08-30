using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Claude4Net.SDK;

namespace Claude4Net.Runtime.CodeGraph
{
    public class CodeGraphInput
    {
        public string action { get; set; } = "search";
        public string query { get; set; } = string.Empty;
        public int? max_results { get; set; }
    }

    /// <summary>
    /// Roslyn AST 기반 C# 코드베이스 심볼 검색, 참조 위치 역추적 및 PageRank 기반 고밀도 Repo Map을 제공하는 도구입니다.
    /// </summary>
    public class CodeGraphTool : ITool
    {
        public string Name => "codegraph";
        public string Description => "Roslyn AST 기반 C# 코드베이스 심볼 검색, 참조 위치 역추적 및 PageRank 기반 고밀도 Repo Map을 제공합니다.";
        public List<string>? Aliases => new() { "symbols", "repomap" };
        public bool IsConcurrencySafe => true;

        public object? InputSchema => new
        {
            type = "object",
            properties = new
            {
                action = new
                {
                    type = "string",
                    @enum = new[] { "search", "references", "repomap", "index" },
                    description = "수행할 동작: search (심볼 검색), references (참조 위치 찾기), repomap (Repo Map 생성), index (재인덱싱)"
                },
                query = new
                {
                    type = "string",
                    description = "검색할 클래스, 인터페이스, 메서드 등의 심볼명"
                },
                max_results = new
                {
                    type = "integer",
                    description = "반환할 최대 결과 수 (기본값: 20)"
                }
            },
            required = new[] { "action" }
        };

        public async Task<object> ExecuteAsync(string arguments, object context, CancellationToken ct = default)
        {
            try
            {
                var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                var input = JsonSerializer.Deserialize<CodeGraphInput>(arguments, options) ?? new CodeGraphInput();

                var engine = RoslynCodeGraphEngine.Instance;

                if (engine.TotalIndexedSymbols == 0 || input.action.Equals("index", StringComparison.OrdinalIgnoreCase))
                {
                    await engine.IndexWorkspaceAsync();
                }

                switch (input.action.ToLowerInvariant())
                {
                    case "references":
                        var refs = engine.FindReferences(input.query);
                        return new { status = "success", query = input.query, referencesCount = refs.Count, references = refs };

                    case "repomap":
                        int max = input.max_results ?? 40;
                        string repoMap = engine.GenerateRepoMap(max);
                        return new { status = "success", repoMap = repoMap };

                    case "search":
                    default:
                        int limit = input.max_results ?? 20;
                        var searchRes = engine.SearchSymbols(input.query, limit);
                        return new { status = "success", searchResults = searchRes };
                }
            }
            catch (Exception ex)
            {
                return new { status = "error", message = ex.Message };
            }
        }
    }
}
