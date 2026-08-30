using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Claude4Net.SDK;

namespace Claude4Net.Runtime.CodeGraph
{
    /// <summary>
    /// Microsoft.CodeAnalysis.CSharp(Roslyn) 기반의 고속 AST 심볼 인덱싱 및
    /// Personalized PageRank 알고리즘을 통한 코드베이스 인텔리전스 엔진입니다.
    /// </summary>
    public class RoslynCodeGraphEngine
    {
        private static readonly Lazy<RoslynCodeGraphEngine> _instance = new(() => new RoslynCodeGraphEngine());
        public static RoslynCodeGraphEngine Instance => _instance.Value;

        private readonly SemaphoreSlim _lock = new(1, 1);
        private readonly ConcurrentDictionary<string, CodeSymbol> _symbols = new(StringComparer.OrdinalIgnoreCase);
        private readonly ConcurrentDictionary<string, List<CodeSymbolLocation>> _callIndex = new(StringComparer.OrdinalIgnoreCase);
        private int _totalFilesIndexed = 0;
        private DateTime _lastIndexedTime = DateTime.MinValue;

        public int TotalIndexedSymbols => _symbols.Count;
        public int TotalIndexedFiles => _totalFilesIndexed;
        public DateTime LastIndexedTime => _lastIndexedTime;

        public async Task<int> IndexWorkspaceAsync(string? workspaceRoot = null, bool force = false)
        {
            await _lock.WaitAsync();
            try
            {
                string ws = workspaceRoot ?? AppState.CurrentCwd ?? Environment.CurrentDirectory;
                if (!Directory.Exists(ws)) return 0;

                var csFiles = Directory.GetFiles(ws, "*.cs", SearchOption.AllDirectories)
                    .Where(f => !f.Contains(Path.DirectorySeparatorChar + "bin" + Path.DirectorySeparatorChar) &&
                                !f.Contains(Path.DirectorySeparatorChar + "obj" + Path.DirectorySeparatorChar) &&
                                !f.Contains(Path.DirectorySeparatorChar + ".git" + Path.DirectorySeparatorChar))
                    .ToList();

                _symbols.Clear();
                _callIndex.Clear();

                await Parallel.ForEachAsync(csFiles, async (filePath, ct) =>
                {
                    try
                    {
                        string source = await File.ReadAllTextAsync(filePath, ct);
                        string relPath = Path.GetRelativePath(ws, filePath);
                        var tree = CSharpSyntaxTree.ParseText(source, cancellationToken: ct);
                        var root = await tree.GetRootAsync(ct);

                        ExtractSymbolsAndCalls(root, filePath, relPath);
                    }
                    catch { }
                });

                ComputePageRank();

                _totalFilesIndexed = csFiles.Count;
                _lastIndexedTime = DateTime.UtcNow;
                return _symbols.Count;
            }
            finally
            {
                _lock.Release();
            }
        }

        private void ExtractSymbolsAndCalls(SyntaxNode root, string filePath, string relPath)
        {
            // 1. Classes, Interfaces, Structs, Enums, Records
            var typeDecls = root.DescendantNodes().OfType<BaseTypeDeclarationSyntax>();
            foreach (var typeDecl in typeDecls)
            {
                var lineSpan = typeDecl.GetLocation().GetLineSpan();
                var symType = typeDecl switch
                {
                    InterfaceDeclarationSyntax => CodeSymbolType.Interface,
                    StructDeclarationSyntax => CodeSymbolType.Struct,
                    RecordDeclarationSyntax => CodeSymbolType.Record,
                    EnumDeclarationSyntax => CodeSymbolType.Enum,
                    _ => CodeSymbolType.Class
                };

                string keyword = typeDecl is TypeDeclarationSyntax tds ? tds.Keyword.Text : (typeDecl is EnumDeclarationSyntax ? "enum" : "class");
                string name = typeDecl.Identifier.Text;
                var symbol = new CodeSymbol
                {
                    Name = name,
                    SymbolType = symType,
                    Signature = $"{typeDecl.Modifiers} {keyword} {name}".Trim(),
                    Location = new CodeSymbolLocation
                    {
                        FilePath = filePath,
                        RelativePath = relPath,
                        LineNumber = lineSpan.StartLinePosition.Line + 1,
                        ColumnNumber = lineSpan.StartLinePosition.Character + 1
                    }
                };

                _symbols[name] = symbol;
            }

            // 2. Methods
            var methodDecls = root.DescendantNodes().OfType<MethodDeclarationSyntax>();
            foreach (var method in methodDecls)
            {
                var lineSpan = method.GetLocation().GetLineSpan();
                string name = method.Identifier.Text;
                string container = method.Parent is TypeDeclarationSyntax parentType ? parentType.Identifier.Text : string.Empty;

                var symbol = new CodeSymbol
                {
                    Name = name,
                    ContainerName = container,
                    SymbolType = CodeSymbolType.Method,
                    Signature = $"{method.Modifiers} {method.ReturnType} {name}({string.Join(", ", method.ParameterList.Parameters.Select(p => p.Type + " " + p.Identifier))})",
                    Location = new CodeSymbolLocation
                    {
                        FilePath = filePath,
                        RelativePath = relPath,
                        LineNumber = lineSpan.StartLinePosition.Line + 1,
                        ColumnNumber = lineSpan.StartLinePosition.Character + 1
                    }
                };

                // Extract outgoing calls
                var invocations = method.DescendantNodes().OfType<InvocationExpressionSyntax>();
                foreach (var inv in invocations)
                {
                    string callName = inv.Expression switch
                    {
                        MemberAccessExpressionSyntax ma => ma.Name.Identifier.Text,
                        IdentifierNameSyntax id => id.Identifier.Text,
                        _ => string.Empty
                    };

                    if (!string.IsNullOrEmpty(callName))
                    {
                        symbol.OutgoingCalls.Add(callName);

                        var callLoc = new CodeSymbolLocation
                        {
                            FilePath = filePath,
                            RelativePath = relPath,
                            LineNumber = inv.GetLocation().GetLineSpan().StartLinePosition.Line + 1,
                            ColumnNumber = inv.GetLocation().GetLineSpan().StartLinePosition.Character + 1
                        };

                        _callIndex.AddOrUpdate(callName,
                            _ => new List<CodeSymbolLocation> { callLoc },
                            (_, list) => { lock (list) { list.Add(callLoc); } return list; });
                    }
                }

                _symbols[$"{container}.{name}"] = symbol;
            }
        }

        private void ComputePageRank(int iterations = 15, double damping = 0.85)
        {
            var symbolList = _symbols.Values.ToList();
            int n = symbolList.Count;
            if (n == 0) return;

            var ranks = new double[n];
            for (int i = 0; i < n; i++) ranks[i] = 1.0 / n;

            for (int it = 0; it < iterations; it++)
            {
                var newRanks = new double[n];
                double baseRank = (1.0 - damping) / n;

                for (int i = 0; i < n; i++)
                {
                    var sym = symbolList[i];
                    double incomingSum = 0.0;
                    if (_callIndex.TryGetValue(sym.Name, out var refs))
                    {
                        incomingSum += refs.Count * (1.0 / n);
                    }

                    newRanks[i] = baseRank + damping * incomingSum;
                }

                ranks = newRanks;
            }

            for (int i = 0; i < n; i++)
            {
                symbolList[i].PageRankScore = ranks[i];
            }
        }

        public CodeGraphSearchResult SearchSymbols(string query, int maxResults = 20)
        {
            var sw = System.Diagnostics.Stopwatch.StartNew();
            string trimmed = (query ?? string.Empty).Trim();

            var matches = _symbols.Values
                .Where(s => s.Name.Contains(trimmed, StringComparison.OrdinalIgnoreCase) ||
                            s.ContainerName.Contains(trimmed, StringComparison.OrdinalIgnoreCase))
                .OrderByDescending(s => s.Name.Equals(trimmed, StringComparison.OrdinalIgnoreCase))
                .ThenByDescending(s => s.PageRankScore)
                .Take(maxResults)
                .ToList();

            sw.Stop();
            return new CodeGraphSearchResult
            {
                Query = trimmed,
                Matches = matches,
                TotalIndexedSymbols = _symbols.Count,
                TotalIndexedFiles = _totalFilesIndexed,
                DurationMs = sw.Elapsed.TotalMilliseconds
            };
        }

        public List<CodeSymbolLocation> FindReferences(string symbolName)
        {
            if (_callIndex.TryGetValue(symbolName.Trim(), out var list))
            {
                return list.ToList();
            }
            return new List<CodeSymbolLocation>();
        }

        public string GenerateRepoMap(int maxSymbols = 40)
        {
            var topSymbols = _symbols.Values
                .OrderByDescending(s => s.PageRankScore)
                .Take(maxSymbols)
                .GroupBy(s => s.Location.RelativePath);

            var sb = new System.Text.StringBuilder();
            sb.AppendLine("# Codebase Symbol Map (Personalized PageRank Centrality)");

            foreach (var group in topSymbols)
            {
                sb.AppendLine($"\n## {group.Key}");
                foreach (var sym in group)
                {
                    string container = string.IsNullOrEmpty(sym.ContainerName) ? "" : $"{sym.ContainerName}.";
                    sb.AppendLine($"- [{sym.SymbolType}] `{container}{sym.Name}` (Line {sym.Location.LineNumber})");
                }
            }

            return sb.ToString();
        }
    }
}
