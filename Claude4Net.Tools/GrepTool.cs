using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Claude4Net.SDK;

namespace Claude4Net.Tools
{
    public class GrepInput
    {
        public string pattern { get; set; } = string.Empty;
        public string? path { get; set; }
        public string? glob { get; set; }
        public string? include { get => glob; set => glob = value; }
        public bool case_insensitive { get; set; } = false;
        public int context_lines { get; set; } = 0;
        public int max_results { get; set; } = 100;
        public bool literal { get; set; } = false;
    }

    public class GrepMatchResult
    {
        public string file { get; set; } = string.Empty;
        public int line { get; set; }
        public string content { get; set; } = string.Empty;
        public List<string>? context { get; set; }
    }

    /// <summary>
    /// Fast regex/literal content search across files in the workspace (ripgrep/grep style).
    /// </summary>
    public class GrepTool : ITool
    {
        private static readonly HashSet<string> ExcludedDirectories = new(StringComparer.OrdinalIgnoreCase)
        {
            ".git", "bin", "obj", "node_modules", ".vs", ".idea", "publish", "TestResults"
        };

        private static readonly HashSet<string> BinaryExtensions = new(StringComparer.OrdinalIgnoreCase)
        {
            ".exe", ".dll", ".pdb", ".png", ".jpg", ".jpeg", ".gif", ".webp", ".ico",
            ".zip", ".tar", ".gz", ".7z", ".pdf", ".woff", ".woff2", ".ttf", ".eot", ".mp3", ".mp4", ".avi"
        };

        public string Name => "GrepTool";
        public string Description => "Search file contents using regular expressions or literal strings (ripgrep/grep style). Automatically skips .git, bin, obj, node_modules, and binary files.";
        public List<string>? Aliases => new() { "grep", "ripgrep", "search_content" };
        public bool IsConcurrencySafe => true;

        public object? InputSchema => new
        {
            type = "object",
            properties = new
            {
                pattern = new { type = "string", description = "Regular expression or literal string to search for" },
                path = new { type = "string", description = "Directory or file path to search in (defaults to current workspace)" },
                glob = new { type = "string", description = "Optional file name glob filter (e.g. '*.cs', '*.json')" },
                case_insensitive = new { type = "boolean", description = "Perform case-insensitive matching" },
                context_lines = new { type = "integer", description = "Number of context lines before and after each match" },
                max_results = new { type = "integer", description = "Maximum number of matches to return (default 100)" },
                literal = new { type = "boolean", description = "Treat pattern as a literal string instead of a regex" }
            },
            required = new[] { "pattern" }
        };

        public async Task<object> ExecuteAsync(string arguments, object context, CancellationToken ct = default)
        {
            var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
            var input = JsonSerializer.Deserialize<GrepInput>(arguments, options)
                        ?? throw new ArgumentException("Invalid arguments for GrepTool.");

            if (string.IsNullOrEmpty(input.pattern))
            {
                throw new ArgumentException("The 'pattern' parameter is required.");
            }

            string baseDir = AppState.CurrentCwd ?? Directory.GetCurrentDirectory();
            string targetPath = string.IsNullOrWhiteSpace(input.path)
                ? baseDir
                : (Path.IsPathRooted(input.path) ? input.path : Path.GetFullPath(Path.Combine(baseDir, input.path)));

            int maxResults = input.max_results <= 0 ? 100 : Math.Min(input.max_results, 1000);
            int contextLines = Math.Clamp(input.context_lines, 0, 10);

            var regexOptions = RegexOptions.Compiled;
            if (input.case_insensitive) regexOptions |= RegexOptions.IgnoreCase;

            string regexPattern = input.literal ? Regex.Escape(input.pattern) : input.pattern;
            var regex = new Regex(regexPattern, regexOptions, TimeSpan.FromSeconds(2));

            Regex? globRegex = null;
            if (!string.IsNullOrWhiteSpace(input.glob))
            {
                globRegex = GlobTool.CompileGlobRegex(input.glob);
            }

            var matches = new List<GrepMatchResult>();
            bool truncated = false;

            IEnumerable<string> filesToSearch;
            if (File.Exists(targetPath))
            {
                filesToSearch = new[] { targetPath };
            }
            else if (Directory.Exists(targetPath))
            {
                filesToSearch = EnumerateSourceFiles(targetPath, baseDir, globRegex);
            }
            else
            {
                throw new FileNotFoundException($"Path not found: {targetPath}");
            }

            foreach (var file in filesToSearch)
            {
                ct.ThrowIfCancellationRequested();
                if (matches.Count >= maxResults)
                {
                    truncated = true;
                    break;
                }

                string[] lines;
                try
                {
                    if (IsBinaryFile(file)) continue;
                    lines = await File.ReadAllLinesAsync(file, ct);
                }
                catch
                {
                    continue;
                }

                string displayPath = GetDisplayPath(baseDir, file);

                for (int i = 0; i < lines.Length; i++)
                {
                    bool isMatch;
                    try
                    {
                        isMatch = regex.IsMatch(lines[i]);
                    }
                    catch (RegexMatchTimeoutException)
                    {
                        break;
                    }

                    if (isMatch)
                    {
                        List<string>? ctx = null;
                        if (contextLines > 0)
                        {
                            ctx = new List<string>();
                            int start = Math.Max(0, i - contextLines);
                            int end = Math.Min(lines.Length - 1, i + contextLines);
                            for (int c = start; c <= end; c++)
                            {
                                string prefix = c == i ? ">" : " ";
                                ctx.Add($"{prefix} {c + 1}: {lines[c]}");
                            }
                        }

                        matches.Add(new GrepMatchResult
                        {
                            file = displayPath,
                            line = i + 1,
                            content = lines[i],
                            context = ctx
                        });

                        if (matches.Count >= maxResults)
                        {
                            truncated = true;
                            break;
                        }
                    }
                }
            }

            return new
            {
                pattern = input.pattern,
                matchCount = matches.Count,
                truncated,
                matches
            };
        }

        internal static IEnumerable<string> EnumerateSourceFiles(string rootDir, string workspaceRoot, Regex? globRegex)
        {
            var stack = new Stack<string>();
            stack.Push(rootDir);

            while (stack.Count > 0)
            {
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

                foreach (var dir in subDirs.OrderByDescending(d => d, StringComparer.OrdinalIgnoreCase))
                {
                    string dirName = Path.GetFileName(dir);
                    if (ExcludedDirectories.Contains(dirName)) continue;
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
                    string ext = Path.GetExtension(file);
                    if (BinaryExtensions.Contains(ext)) continue;

                    if (globRegex != null)
                    {
                        string relPath = GetDisplayPath(rootDir, file).Replace('\\', '/');
                        string fileName = Path.GetFileName(file);
                        if (!globRegex.IsMatch(relPath) && !globRegex.IsMatch(fileName))
                        {
                            continue;
                        }
                    }

                    yield return file;
                }
            }
        }

        private static bool IsBinaryFile(string filePath)
        {
            string ext = Path.GetExtension(filePath);
            if (BinaryExtensions.Contains(ext)) return true;

            try
            {
                using var fs = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
                int toRead = (int)Math.Min(512, fs.Length);
                if (toRead == 0) return false;
                byte[] buffer = new byte[toRead];
                int read = fs.Read(buffer, 0, toRead);
                for (int i = 0; i < read; i++)
                {
                    if (buffer[i] == 0) return true;
                }
                return false;
            }
            catch
            {
                return true;
            }
        }

        private static string GetDisplayPath(string baseDir, string fullPath)
        {
            try
            {
                string rel = Path.GetRelativePath(baseDir, fullPath);
                return rel.StartsWith("..") ? fullPath : rel.Replace('\\', '/');
            }
            catch
            {
                return fullPath;
            }
        }
    }
}
