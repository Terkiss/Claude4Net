using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Claude4Net.SDK;

namespace Claude4Net.Tools
{
    public class GlobInput
    {
        public string pattern { get; set; } = string.Empty;
        public string? path { get; set; }
        public int max_results { get; set; } = 100;
    }

    public class GlobFileEntry
    {
        public string path { get; set; } = string.Empty;
        public long sizeBytes { get; set; }
        public DateTime lastModifiedUtc { get; set; }
    }

    /// <summary>
    /// Fast file pattern matching tool that works with any codebase size (supports **/*.cs, *.json, etc.)
    /// and returns matching file paths sorted by modification time (most recent first).
    /// </summary>
    public class GlobTool : ITool
    {
        public string Name => "GlobTool";
        public string Description => "Fast file pattern matching tool (e.g. '**/*.cs', 'src/**/*.json'). Returns matching file paths sorted by modification time descending.";
        public List<string>? Aliases => new() { "glob", "find_by_name", "find_files" };
        public bool IsConcurrencySafe => true;

        public object? InputSchema => new
        {
            type = "object",
            properties = new
            {
                pattern = new { type = "string", description = "Glob pattern to match files (e.g. '**/*.cs', '*.md')" },
                path = new { type = "string", description = "Base directory to search in (defaults to current workspace)" },
                max_results = new { type = "integer", description = "Maximum number of files to return (default 100)" }
            },
            required = new[] { "pattern" }
        };

        public Task<object> ExecuteAsync(string arguments, object context, CancellationToken ct = default)
        {
            var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
            var input = JsonSerializer.Deserialize<GlobInput>(arguments, options)
                        ?? throw new ArgumentException("Invalid arguments for GlobTool.");

            if (string.IsNullOrWhiteSpace(input.pattern))
            {
                throw new ArgumentException("The 'pattern' parameter is required.");
            }

            string baseDir = AppState.CurrentCwd ?? Directory.GetCurrentDirectory();
            string targetDir = string.IsNullOrWhiteSpace(input.path)
                ? baseDir
                : (Path.IsPathRooted(input.path) ? input.path : Path.GetFullPath(Path.Combine(baseDir, input.path)));

            if (!Directory.Exists(targetDir))
            {
                throw new DirectoryNotFoundException($"Directory not found: {targetDir}");
            }

            int maxResults = input.max_results <= 0 ? 100 : Math.Min(input.max_results, 1000);
            var globRegex = CompileGlobRegex(input.pattern);

            var entries = new List<GlobFileEntry>();

            foreach (var file in EnumerateMatchingFiles(targetDir, globRegex, ct))
            {
                try
                {
                    var info = new FileInfo(file);
                    string relPath = Path.GetRelativePath(baseDir, file).Replace('\\', '/');
                    if (relPath.StartsWith(".."))
                    {
                        relPath = file.Replace('\\', '/');
                    }

                    entries.Add(new GlobFileEntry
                    {
                        path = relPath,
                        sizeBytes = info.Length,
                        lastModifiedUtc = info.LastWriteTimeUtc
                    });
                }
                catch
                {
                    // Ignore inaccessible files
                }
            }

            var sorted = entries
                .OrderByDescending(e => e.lastModifiedUtc)
                .ThenBy(e => e.path, StringComparer.OrdinalIgnoreCase)
                .ToList();

            bool truncated = sorted.Count > maxResults;
            var results = sorted.Take(maxResults).ToList();

            return Task.FromResult<object>(new
            {
                pattern = input.pattern,
                totalMatches = sorted.Count,
                truncated,
                files = results.Select(r => r.path).ToList(),
                entries = results
            });
        }

        private static IEnumerable<string> EnumerateMatchingFiles(string rootDir, Regex globRegex, CancellationToken ct)
        {
            var excluded = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                ".git", "bin", "obj", "node_modules", ".vs", ".idea", "publish", "TestResults"
            };

            var stack = new Stack<string>();
            stack.Push(rootDir);

            while (stack.Count > 0)
            {
                ct.ThrowIfCancellationRequested();
                string currentDir = stack.Pop();

                IEnumerable<string> subDirs;
                try
                {
                    subDirs = Directory.EnumerateDirectories(currentDir);
                }
                catch
                {
                    continue;
                }

                foreach (var dir in subDirs)
                {
                    string name = Path.GetFileName(dir);
                    if (excluded.Contains(name)) continue;
                    stack.Push(dir);
                }

                IEnumerable<string> files;
                try
                {
                    files = Directory.EnumerateFiles(currentDir);
                }
                catch
                {
                    continue;
                }

                foreach (var file in files)
                {
                    string relPath = Path.GetRelativePath(rootDir, file).Replace('\\', '/');
                    string fileName = Path.GetFileName(file);
                    if (globRegex.IsMatch(relPath) || globRegex.IsMatch(fileName))
                    {
                        yield return file;
                    }
                }
            }
        }

        internal static Regex CompileGlobRegex(string pattern)
        {
            string normalized = pattern.Trim().Replace('\\', '/');
            var sb = new StringBuilder("^");

            for (int i = 0; i < normalized.Length; i++)
            {
                char c = normalized[i];
                if (c == '*')
                {
                    bool isDoubleStar = (i + 1 < normalized.Length && normalized[i + 1] == '*');
                    if (isDoubleStar)
                    {
                        i++; // skip second '*'
                        if (i + 1 < normalized.Length && normalized[i + 1] == '/')
                        {
                            i++; // skip '/'
                            sb.Append("(?:.*/)?");
                        }
                        else
                        {
                            sb.Append(".*");
                        }
                    }
                    else
                    {
                        sb.Append("[^/]*");
                    }
                }
                else if (c == '?')
                {
                    sb.Append("[^/]");
                }
                else
                {
                    sb.Append(Regex.Escape(c.ToString()));
                }
            }

            sb.Append('$');
            return new Regex(sb.ToString(), RegexOptions.IgnoreCase | RegexOptions.Compiled);
        }
    }
}
