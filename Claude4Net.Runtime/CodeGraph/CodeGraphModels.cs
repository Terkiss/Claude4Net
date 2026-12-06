using System;
using System.Collections.Generic;

namespace Claude4Net.Runtime.CodeGraph
{
    public enum CodeSymbolType
    {
        Class,
        Interface,
        Struct,
        Enum,
        Method,
        Property,
        Field,
        Record
    }

    public class CodeSymbolLocation
    {
        public string FilePath { get; set; } = string.Empty;
        public string RelativePath { get; set; } = string.Empty;
        public int LineNumber { get; set; }
        public int ColumnNumber { get; set; }
    }

    public class CodeSymbol
    {
        public string Name { get; set; } = string.Empty;
        public string ContainerName { get; set; } = string.Empty;
        public CodeSymbolType SymbolType { get; set; }
        public CodeSymbolLocation Location { get; set; } = new();
        public string Signature { get; set; } = string.Empty;
        public List<string> OutgoingCalls { get; set; } = new();
        public List<CodeSymbolLocation> References { get; set; } = new();
        public double PageRankScore { get; set; } = 1.0;
    }

    public class CodeGraphSearchResult
    {
        public string Query { get; set; } = string.Empty;
        public List<CodeSymbol> Matches { get; set; } = new();
        public int TotalIndexedSymbols { get; set; }
        public int TotalIndexedFiles { get; set; }
        public double DurationMs { get; set; }
    }
}
