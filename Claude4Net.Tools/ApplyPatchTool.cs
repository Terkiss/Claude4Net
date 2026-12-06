using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Claude4Net.SDK;

namespace Claude4Net.Tools
{
    public class ApplyPatchInput
    {
        public string patch { get; set; } = string.Empty;
        public string? diff { get => patch; set => patch = value ?? string.Empty; }
    }

    /// <summary>
    /// Applies Codex-style patches (*** Begin Patch / *** Update File: / *** Add File: / *** Delete File:)
    /// or unified diffs (--- a/file, +++ b/file, @@ ... @@) atomically across one or more files.
    /// </summary>
    public class ApplyPatchTool : ITool, IPreviewableTool
    {
        public string Name => "ApplyPatchTool";
        public string Description => "Apply a multi-file or single-file patch (supports '*** Begin Patch' Codex format and standard unified diff format).";
        public List<string>? Aliases => new() { "apply_patch", "patch" };
        public bool IsConcurrencySafe => false;

        public object? InputSchema => new
        {
            type = "object",
            properties = new
            {
                patch = new { type = "string", description = "The patch text in '*** Begin Patch' format or unified diff format" }
            },
            required = new[] { "patch" }
        };

        public Task<FileDiffPreview?> GetPreviewAsync(string arguments)
        {
            try
            {
                var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                var input = JsonSerializer.Deserialize<ApplyPatchInput>(arguments, options);
                if (input == null || string.IsNullOrWhiteSpace(input.patch))
                {
                    return Task.FromResult<FileDiffPreview?>(null);
                }

                return Task.FromResult<FileDiffPreview?>(
                    DiffService.CreatePreview(string.Empty, input.patch, "patch", FileChangeType.Update));
            }
            catch
            {
                return Task.FromResult<FileDiffPreview?>(null);
            }
        }

        public async Task<object> ExecuteAsync(string arguments, object context, CancellationToken ct = default)
        {
            var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
            var input = JsonSerializer.Deserialize<ApplyPatchInput>(arguments, options)
                        ?? throw new ArgumentException("Invalid arguments for ApplyPatchTool.");

            if (string.IsNullOrWhiteSpace(input.patch))
            {
                throw new ArgumentException("The 'patch' parameter cannot be empty.");
            }

            string baseDir = AppState.CurrentCwd ?? Directory.GetCurrentDirectory();
            var operations = ParsePatch(input.patch);
            if (operations.Count == 0)
            {
                throw new InvalidOperationException("No valid file operations found in patch.");
            }

            // Stage all changes in memory first for atomic execution
            var stagedWrites = new List<(string fullPath, string relPath, string content, string action)>();
            var stagedDeletes = new List<(string fullPath, string relPath)>();

            foreach (var op in operations)
            {
                string fullPath = Path.IsPathRooted(op.FilePath)
                    ? op.FilePath
                    : Path.GetFullPath(Path.Combine(baseDir, op.FilePath));

                if (op.Kind == PatchOpKind.Delete)
                {
                    if (!File.Exists(fullPath))
                    {
                        throw new FileNotFoundException($"Cannot delete non-existent file: {op.FilePath}");
                    }
                    stagedDeletes.Add((fullPath, op.FilePath));
                }
                else if (op.Kind == PatchOpKind.Add)
                {
                    var addedLines = new List<string>();
                    foreach (var hunk in op.Hunks)
                    {
                        foreach (var line in hunk.Lines)
                        {
                            if (line.StartsWith("+")) addedLines.Add(line.Substring(1));
                            else if (!line.StartsWith("-")) addedLines.Add(line.StartsWith(" ") ? line.Substring(1) : line);
                        }
                    }
                    stagedWrites.Add((fullPath, op.FilePath, string.Join("\n", addedLines), "Added"));
                }
                else if (op.Kind == PatchOpKind.Update)
                {
                    if (!File.Exists(fullPath))
                    {
                        throw new FileNotFoundException($"Cannot update non-existent file: {op.FilePath}");
                    }

                    string originalContent = await File.ReadAllTextAsync(fullPath, ct);
                    bool usesCrLf = originalContent.Contains("\r\n");
                    string updatedContent = ApplyHunksToContent(originalContent, op.Hunks, op.FilePath, usesCrLf);
                    stagedWrites.Add((fullPath, op.FilePath, updatedContent, "Updated"));
                }
            }

            var modifiedFiles = new List<string>();

            foreach (var write in stagedWrites)
            {
                string? dir = Path.GetDirectoryName(write.fullPath);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }
                await File.WriteAllTextAsync(write.fullPath, write.content, ct);
                modifiedFiles.Add($"{write.action}: {write.relPath}");
            }

            foreach (var del in stagedDeletes)
            {
                File.Delete(del.fullPath);
                modifiedFiles.Add($"Deleted: {del.relPath}");
            }

            return new
            {
                status = "Success",
                filesChanged = modifiedFiles.Count,
                changes = modifiedFiles
            };
        }

        private enum PatchOpKind { Update, Add, Delete }

        private sealed class PatchHunk
        {
            public List<string> Lines { get; } = new();
        }

        private sealed class PatchFileOperation
        {
            public PatchOpKind Kind { get; set; }
            public string FilePath { get; set; } = string.Empty;
            public List<PatchHunk> Hunks { get; } = new();
        }

        private static List<PatchFileOperation> ParsePatch(string rawPatch)
        {
            var lines = rawPatch.Replace("\r\n", "\n").Split('\n');
            var ops = new List<PatchFileOperation>();
            PatchFileOperation? currentOp = null;
            PatchHunk? currentHunk = null;

            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i];

                if (line.StartsWith("*** Begin Patch", StringComparison.OrdinalIgnoreCase) ||
                    line.StartsWith("*** End Patch", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                if (line.StartsWith("*** Update File:", StringComparison.OrdinalIgnoreCase))
                {
                    currentOp = new PatchFileOperation
                    {
                        Kind = PatchOpKind.Update,
                        FilePath = line.Substring("*** Update File:".Length).Trim()
                    };
                    ops.Add(currentOp);
                    currentHunk = new PatchHunk();
                    currentOp.Hunks.Add(currentHunk);
                    continue;
                }

                if (line.StartsWith("*** Add File:", StringComparison.OrdinalIgnoreCase))
                {
                    currentOp = new PatchFileOperation
                    {
                        Kind = PatchOpKind.Add,
                        FilePath = line.Substring("*** Add File:".Length).Trim()
                    };
                    ops.Add(currentOp);
                    currentHunk = new PatchHunk();
                    currentOp.Hunks.Add(currentHunk);
                    continue;
                }

                if (line.StartsWith("*** Delete File:", StringComparison.OrdinalIgnoreCase))
                {
                    currentOp = new PatchFileOperation
                    {
                        Kind = PatchOpKind.Delete,
                        FilePath = line.Substring("*** Delete File:".Length).Trim()
                    };
                    ops.Add(currentOp);
                    currentHunk = null;
                    continue;
                }

                // Unified diff header support: --- a/path followed by +++ b/path
                if (line.StartsWith("--- ") && i + 1 < lines.Length && lines[i + 1].StartsWith("+++ "))
                {
                    string oldFile = StripDiffPrefix(line.Substring(4).Trim());
                    string newFile = StripDiffPrefix(lines[i + 1].Substring(4).Trim());
                    i++; // consume +++ line

                    if (newFile == "/dev/null")
                    {
                        currentOp = new PatchFileOperation { Kind = PatchOpKind.Delete, FilePath = oldFile };
                    }
                    else if (oldFile == "/dev/null")
                    {
                        currentOp = new PatchFileOperation { Kind = PatchOpKind.Add, FilePath = newFile };
                    }
                    else
                    {
                        currentOp = new PatchFileOperation { Kind = PatchOpKind.Update, FilePath = newFile };
                    }
                    ops.Add(currentOp);
                    currentHunk = null;
                    continue;
                }

                if (line.StartsWith("@@"))
                {
                    if (currentOp != null)
                    {
                        if (currentHunk == null || currentHunk.Lines.Count > 0)
                        {
                            currentHunk = new PatchHunk();
                            currentOp.Hunks.Add(currentHunk);
                        }
                    }
                    continue;
                }

                if (currentOp != null && currentOp.Kind != PatchOpKind.Delete)
                {
                    if (currentHunk == null)
                    {
                        currentHunk = new PatchHunk();
                        currentOp.Hunks.Add(currentHunk);
                    }
                    currentHunk.Lines.Add(line);
                }
            }

            return ops;
        }

        private static string StripDiffPrefix(string path)
        {
            int tabIdx = path.IndexOf('\t');
            if (tabIdx >= 0) path = path.Substring(0, tabIdx);
            if (path.StartsWith("a/") || path.StartsWith("b/"))
            {
                return path.Substring(2);
            }
            return path;
        }

        private static string ApplyHunksToContent(string originalContent, List<PatchHunk> hunks, string filePath, bool usesCrLf)
        {
            string working = originalContent.Replace("\r\n", "\n");

            foreach (var hunk in hunks)
            {
                if (hunk.Lines.Count == 0 || hunk.Lines.All(string.IsNullOrEmpty))
                {
                    continue;
                }

                var oldBlock = new List<string>();
                var newBlock = new List<string>();

                // Trim trailing empty line added by newline split if it wasn't a context line
                int count = hunk.Lines.Count;
                if (count > 0 && hunk.Lines[count - 1] == string.Empty)
                {
                    count--;
                }

                for (int i = 0; i < count; i++)
                {
                    string l = hunk.Lines[i];
                    if (l.StartsWith("-"))
                    {
                        oldBlock.Add(l.Substring(1));
                    }
                    else if (l.StartsWith("+"))
                    {
                        newBlock.Add(l.Substring(1));
                    }
                    else if (l.StartsWith(" "))
                    {
                        oldBlock.Add(l.Substring(1));
                        newBlock.Add(l.Substring(1));
                    }
                    else if (l.StartsWith("\\ No newline"))
                    {
                        continue;
                    }
                    else
                    {
                        oldBlock.Add(l);
                        newBlock.Add(l);
                    }
                }

                string oldStr = string.Join("\n", oldBlock);
                string newStr = string.Join("\n", newBlock);

                if (string.IsNullOrEmpty(oldStr))
                {
                    working = working.Length == 0 ? newStr : working + "\n" + newStr;
                    continue;
                }

                int idx = working.IndexOf(oldStr, StringComparison.Ordinal);
                if (idx < 0)
                {
                    throw new InvalidOperationException($"Patch hunk failed to apply in {filePath}: context/target lines did not match.");
                }

                working = string.Concat(working.AsSpan(0, idx), newStr, working.AsSpan(idx + oldStr.Length));
            }

            return usesCrLf ? working.Replace("\n", "\r\n") : working;
        }
    }
}
