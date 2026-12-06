using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Claude4Net.SDK;

namespace Claude4Net.Runtime.Services
{
    /// <summary>
    /// Expands @path/to/file mentions in user prompts by safely reading matching workspace files
    /// and appending <attached_file> context blocks.
    /// </summary>
    public static class PromptMentionExpander
    {
        private static readonly Regex MentionRegex = new(
            @"(?:^|(?<=\s))@([^\s,;""'`<>|?*]+)",
            RegexOptions.Compiled);

        private const int MaxAttachedFileChars = 32000;

        public static string ExpandFileMentions(string prompt, string? workspaceRoot = null)
        {
            if (string.IsNullOrWhiteSpace(prompt) || !prompt.Contains('@'))
            {
                return prompt;
            }

            string baseDir = workspaceRoot ?? AppState.CurrentCwd ?? Directory.GetCurrentDirectory();
            var matches = MentionRegex.Matches(prompt);
            if (matches.Count == 0)
            {
                return prompt;
            }

            var attachedPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var attachmentsBuilder = new StringBuilder();

            foreach (Match match in matches)
            {
                string rawCandidate = match.Groups[1].Value.TrimEnd('.', ':', ')');
                if (string.IsNullOrWhiteSpace(rawCandidate)) continue;

                try
                {
                    string fullPath = Path.IsPathRooted(rawCandidate)
                        ? Path.GetFullPath(rawCandidate)
                        : Path.GetFullPath(Path.Combine(baseDir, rawCandidate));

                    if (!IsAllowedWorkspaceOrExtraPath(fullPath, baseDir))
                    {
                        continue;
                    }

                    if (!File.Exists(fullPath) || !attachedPaths.Add(fullPath))
                    {
                        continue;
                    }

                    string content = File.ReadAllText(fullPath);
                    if (content.Length > MaxAttachedFileChars)
                    {
                        content = content.Substring(0, MaxAttachedFileChars) + "\n...[truncated]";
                    }

                    string displayPath = Path.GetRelativePath(baseDir, fullPath).Replace('\\', '/');
                    if (displayPath.StartsWith(".."))
                    {
                        displayPath = fullPath.Replace('\\', '/');
                    }

                    attachmentsBuilder.AppendLine();
                    attachmentsBuilder.AppendLine($"<attached_file path=\"{displayPath}\">");
                    attachmentsBuilder.AppendLine(content);
                    attachmentsBuilder.AppendLine("</attached_file>");
                }
                catch
                {
                    // Ignore invalid paths or unreadable files
                }
            }

            if (attachmentsBuilder.Length == 0)
            {
                return prompt;
            }

            return prompt + "\n" + attachmentsBuilder.ToString().TrimEnd();
        }

        private static bool IsAllowedWorkspaceOrExtraPath(string fullPath, string workspaceRoot)
        {
            if (PermissionEnforcer.IsPathInsideFolder(fullPath, workspaceRoot))
            {
                return true;
            }

            var profile = PermissionEnforcer.ActiveProfile;
            return profile.AllowedFolders.Any(folder => PermissionEnforcer.IsPathInsideFolder(fullPath, folder));
        }
    }
}
