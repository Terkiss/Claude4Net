using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Claude4Net.SDK;

namespace Claude4Net.Tools
{
    public class MultiEditOperation
    {
        public string old_string { get; set; } = string.Empty;
        public string new_string { get; set; } = string.Empty;
        public bool replace_all { get; set; } = false;
    }

    public class MultiEditInput
    {
        public string file_path { get; set; } = string.Empty;
        public string path { get => file_path; set => file_path = value; }
        public List<MultiEditOperation> edits { get; set; } = new();
    }

    /// <summary>
    /// Applies multiple sequential string replacements to a single file atomically.
    /// If any replacement fails to match, the entire operation is aborted and no changes are written.
    /// </summary>
    public class MultiEditTool : ITool, IPreviewableTool
    {
        public string Name => "MultiEditTool";
        public string Description => "Apply multiple sequential edits (old_string -> new_string) to a single file atomically.";
        public List<string>? Aliases => new() { "multi_edit", "multiedit" };
        public bool IsConcurrencySafe => false;

        public object? InputSchema => new
        {
            type = "object",
            properties = new
            {
                file_path = new { type = "string", description = "Path to the file to edit" },
                edits = new
                {
                    type = "array",
                    description = "Ordered list of replacements to apply sequentially",
                    items = new
                    {
                        type = "object",
                        properties = new
                        {
                            old_string = new { type = "string", description = "Exact string to find" },
                            new_string = new { type = "string", description = "Replacement string" },
                            replace_all = new { type = "boolean", description = "Replace all occurrences instead of requiring a single match" }
                        },
                        required = new[] { "old_string", "new_string" }
                    }
                }
            },
            required = new[] { "file_path", "edits" }
        };

        public async Task<FileDiffPreview?> GetPreviewAsync(string arguments)
        {
            try
            {
                var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                var input = JsonSerializer.Deserialize<MultiEditInput>(arguments, options);
                if (input == null || string.IsNullOrWhiteSpace(input.file_path))
                {
                    return null;
                }

                string fullPath = ResolvePath(input.file_path);
                if (!File.Exists(fullPath))
                {
                    return null;
                }

                string oldContent = await File.ReadAllTextAsync(fullPath);
                string newContent = oldContent;
                foreach (var edit in input.edits)
                {
                    if (!string.IsNullOrEmpty(edit.old_string) && newContent.Contains(edit.old_string))
                    {
                        newContent = newContent.Replace(edit.old_string, edit.new_string ?? string.Empty);
                    }
                }

                return DiffService.CreatePreview(oldContent, newContent, input.file_path, FileChangeType.Update);
            }
            catch
            {
                return null;
            }
        }

        public async Task<object> ExecuteAsync(string arguments, object context, CancellationToken ct = default)
        {
            var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
            var input = JsonSerializer.Deserialize<MultiEditInput>(arguments, options)
                        ?? throw new ArgumentException("Invalid arguments for MultiEditTool.");

            if (string.IsNullOrWhiteSpace(input.file_path))
            {
                throw new ArgumentException("The 'file_path' parameter is required.");
            }

            if (input.edits == null || input.edits.Count == 0)
            {
                throw new ArgumentException("At least one edit operation is required in 'edits'.");
            }

            string fullPath = ResolvePath(input.file_path);
            if (!File.Exists(fullPath))
            {
                throw new FileNotFoundException($"File not found: {input.file_path}");
            }

            string content = await File.ReadAllTextAsync(fullPath, ct);
            bool usesCrLf = content.Contains("\r\n");

            for (int i = 0; i < input.edits.Count; i++)
            {
                var edit = input.edits[i];
                if (string.IsNullOrEmpty(edit.old_string))
                {
                    throw new ArgumentException($"Edit #{i + 1}: 'old_string' cannot be empty.");
                }

                string target = edit.old_string;
                string replacement = edit.new_string ?? string.Empty;

                if (!content.Contains(target))
                {
                    // Try line-ending normalized match if exact match didn't hit
                    string normalizedTarget = usesCrLf
                        ? target.Replace("\r\n", "\n").Replace("\n", "\r\n")
                        : target.Replace("\r\n", "\n");
                    string normalizedReplacement = usesCrLf
                        ? replacement.Replace("\r\n", "\n").Replace("\n", "\r\n")
                        : replacement.Replace("\r\n", "\n");

                    if (content.Contains(normalizedTarget))
                    {
                        target = normalizedTarget;
                        replacement = normalizedReplacement;
                    }
                    else
                    {
                        throw new InvalidOperationException($"Edit #{i + 1} failed: target string not found in {input.file_path}. Aborting all edits atomically.");
                    }
                }

                if (edit.replace_all)
                {
                    content = content.Replace(target, replacement);
                }
                else
                {
                    int firstIdx = content.IndexOf(target, StringComparison.Ordinal);
                    content = string.Concat(content.AsSpan(0, firstIdx), replacement, content.AsSpan(firstIdx + target.Length));
                }
            }

            await File.WriteAllTextAsync(fullPath, content, ct);

            return new
            {
                status = "Success",
                filePath = input.file_path,
                editsApplied = input.edits.Count
            };
        }

        private static string ResolvePath(string filePath)
        {
            if (Path.IsPathRooted(filePath)) return filePath;
            string baseDir = AppState.CurrentCwd ?? Directory.GetCurrentDirectory();
            return Path.GetFullPath(Path.Combine(baseDir, filePath));
        }
    }
}
