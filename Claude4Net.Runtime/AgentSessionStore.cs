using System;
using System.IO;
using System.Linq;
using System.Security;
using System.Text.Json;
using System.Collections.Generic;
using System.Threading.Tasks;
using Claude4Net.SDK;

namespace Claude4Net.Runtime
{
    /// <summary>
    /// 에이전트 세션의 파일 기반 영속성 저장을 담당하는 클래스입니다.
    /// .claude4net/sessions/{sessionId}/ 구조를 관리합니다.
    /// </summary>
    public class AgentSessionStore
    {
        private static readonly JsonSerializerOptions _jsonOptions = new() { WriteIndented = true };
        private readonly string _workspaceRoot;
        private readonly string _sessionBaseDir;

        public string WorkspaceRoot => _workspaceRoot;
        public string SessionId { get; }
        public string SessionDir { get; }

        public AgentSessionStore(string workspaceRoot, string sessionId)
        {
            if (string.IsNullOrWhiteSpace(workspaceRoot))
                throw new ArgumentException("Workspace root cannot be null or empty.", nameof(workspaceRoot));

            ValidateName(sessionId, nameof(sessionId));

            SessionId = sessionId;
            _workspaceRoot = workspaceRoot;
            _sessionBaseDir = Path.Combine(_workspaceRoot, ".claude4net", "sessions");

            // P1 Blocker Fix: Path Traversal Defense with FullPath check
            string targetDir = Path.Combine(_sessionBaseDir, sessionId);
            string fullTargetDir = Path.GetFullPath(targetDir);
            string fullBaseDir = Path.GetFullPath(_sessionBaseDir);

            if (!fullTargetDir.StartsWith(fullBaseDir, StringComparison.OrdinalIgnoreCase))
                throw new SecurityException("Session directory escape detected.");

            SessionDir = fullTargetDir;
        }

        private static void ValidateName(string name, string paramName)
        {
            if (string.IsNullOrWhiteSpace(name))
                throw new ArgumentException("Name cannot be empty.", paramName);

            // P1 Blocker Fix: Path Traversal Defense (Block dangerous characters)
            if (name.Contains("..") || name.Contains("/") || name.Contains("\\") || name.Contains(":"))
                throw new ArgumentException($"Invalid characters in {paramName}.", paramName);

            if (Path.IsPathRooted(name))
                throw new ArgumentException($"{paramName} cannot be a rooted path.", paramName);
        }

        /// <summary>
        /// 세션 디렉토리를 초기화하고 메타데이터를 저장합니다.
        /// </summary>
        public async Task InitializeAsync(AgentSessionRecord record)
        {
            EnsureSessionDirectory();

            string sessionFilePath = Path.Combine(SessionDir, "session.json");
            string json = JsonSerializer.Serialize(record, _jsonOptions);
            await File.WriteAllTextAsync(sessionFilePath, json);
        }

        /// <summary>
        /// 대화 히스토리(conversation.json)를 세션 디렉토리에 자동 저장합니다.
        /// </summary>
        public async Task SaveConversationHistoryAsync(IEnumerable<object> history)
        {
            EnsureSessionDirectory();
            string filePath = Path.Combine(SessionDir, "conversation.json");
            string json = JsonSerializer.Serialize(history, _jsonOptions);
            await File.WriteAllTextAsync(filePath, json);
        }

        /// <summary>
        /// 저장된 대화 히스토리(conversation.json)를 불러옵니다.
        /// </summary>
        public async Task<List<object>> LoadConversationHistoryAsync()
        {
            string filePath = Path.Combine(SessionDir, "conversation.json");
            if (!File.Exists(filePath)) return new List<object>();

            try
            {
                string json = await File.ReadAllTextAsync(filePath);
                var elements = JsonSerializer.Deserialize<List<JsonElement>>(json);
                if (elements == null) return new List<object>();
                return elements.Cast<object>().ToList();
            }
            catch
            {
                return new List<object>();
            }
        }

        /// <summary>
        /// 워크스페이스 내 가장 최근에 갱신된 세션 ID를 반환합니다 (-c / --continue 지원).
        /// </summary>
        public static string? GetLatestSessionId(string workspaceRoot)
        {
            var sessions = ListSessions(workspaceRoot, limit: 1);
            return sessions.Count > 0 ? sessions[0].SessionId : null;
        }

        /// <summary>
        /// 워크스페이스 내 저장된 세션 목록을 최신순으로 반환합니다.
        /// </summary>
        public static List<(string SessionId, DateTime LastModifiedUtc, AgentSessionRecord? Record, int MessageCount)> ListSessions(
            string workspaceRoot,
            int limit = 20)
        {
            var list = new List<(string SessionId, DateTime LastModifiedUtc, AgentSessionRecord? Record, int MessageCount)>();
            if (string.IsNullOrWhiteSpace(workspaceRoot)) return list;

            string sessionBaseDir = Path.Combine(workspaceRoot, ".claude4net", "sessions");
            if (!Directory.Exists(sessionBaseDir)) return list;

            try
            {
                foreach (var dir in Directory.EnumerateDirectories(sessionBaseDir))
                {
                    string sessionId = Path.GetFileName(dir);
                    if (string.IsNullOrWhiteSpace(sessionId)) continue;

                    string sessionJson = Path.Combine(dir, "session.json");
                    string convJson = Path.Combine(dir, "conversation.json");

                    if (!File.Exists(sessionJson) && !File.Exists(convJson)) continue;

                    DateTime lastWrite = File.Exists(convJson)
                        ? File.GetLastWriteTimeUtc(convJson)
                        : File.GetLastWriteTimeUtc(sessionJson);

                    AgentSessionRecord? record = null;
                    if (File.Exists(sessionJson))
                    {
                        try
                        {
                            record = JsonSerializer.Deserialize<AgentSessionRecord>(File.ReadAllText(sessionJson));
                        }
                        catch { }
                    }

                    int msgCount = 0;
                    if (File.Exists(convJson))
                    {
                        try
                        {
                            var arr = JsonSerializer.Deserialize<List<JsonElement>>(File.ReadAllText(convJson));
                            msgCount = arr?.Count ?? 0;
                        }
                        catch { }
                    }

                    list.Add((sessionId, lastWrite, record, msgCount));
                }
            }
            catch { }

            return list
                .OrderByDescending(x => x.LastModifiedUtc)
                .Take(Math.Max(1, limit))
                .ToList();
        }

        /// <summary>
        /// 태스크 보드 상태를 저장합니다.
        /// </summary>
        public async Task SaveTaskBoardAsync(AgentTaskBoardRecord board)
        {
            EnsureSessionDirectory();
            string filePath = Path.Combine(SessionDir, "task-board.json");
            string json = JsonSerializer.Serialize(board, _jsonOptions);
            await File.WriteAllTextAsync(filePath, json);
        }

        /// <summary>
        /// 태스크 보드 상태를 불러옵니다.
        /// </summary>
        public async Task<AgentTaskBoardRecord?> LoadTaskBoardAsync()
        {
            string filePath = Path.Combine(SessionDir, "task-board.json");
            if (!File.Exists(filePath)) return null;

            string json = await File.ReadAllTextAsync(filePath);
            return JsonSerializer.Deserialize<AgentTaskBoardRecord>(json);
        }

        /// <summary>
        /// 에이전트의 진행 상황을 JSONL 파일에 추가합니다.
        /// </summary>
        public async Task AppendProgressAsync(string agentName, AgentProgressEvent progressEvent)
        {
            ValidateName(agentName, nameof(agentName));

            EnsureSessionDirectory();
            string fileName = $"progress-{agentName}.jsonl";
            string filePath = Path.Combine(SessionDir, fileName);

            // JSONL: 한 줄에 하나의 JSON 객체 (Indented=false)
            string jsonLine = JsonSerializer.Serialize(progressEvent) + Environment.NewLine;
            await File.AppendAllTextAsync(filePath, jsonLine);
        }

        /// <summary>
        /// 에이전트의 최종 결과를 마크다운 파일로 저장합니다.
        /// </summary>
        public async Task SaveResultAsync(string agentName, string markdown)
        {
            ValidateName(agentName, nameof(agentName));

            EnsureSessionDirectory();
            string fileName = $"result-{agentName}.md";
            string filePath = Path.Combine(SessionDir, fileName);
            await File.WriteAllTextAsync(filePath, markdown);
        }

        /// <summary>
        /// 세션 메타데이터를 불러옵니다. (resume 용도)
        /// </summary>
        public static async Task<AgentSessionRecord?> LoadSessionRecordAsync(string workspaceRoot, string sessionId)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(workspaceRoot)) return null;
                ValidateName(sessionId, nameof(sessionId));

                string sessionBaseDir = Path.Combine(workspaceRoot, ".claude4net", "sessions");
                string sessionFilePath = Path.Combine(sessionBaseDir, sessionId, "session.json");

                string fullPath = Path.GetFullPath(sessionFilePath);
                string fullBaseDir = Path.GetFullPath(sessionBaseDir);

                if (!fullPath.StartsWith(fullBaseDir, StringComparison.OrdinalIgnoreCase))
                    return null; // Security escape detected

                if (!File.Exists(fullPath)) return null;

                string json = await File.ReadAllTextAsync(fullPath);
                return JsonSerializer.Deserialize<AgentSessionRecord>(json);
            }
            catch
            {
                return null; // Fail-closed
            }
        }

        private void EnsureSessionDirectory()
        {
            if (!Directory.Exists(SessionDir))
            {
                Directory.CreateDirectory(SessionDir);
            }
        }

        /// <summary>
        /// 검증 결과를 세션 디렉토리에 저장합니다.
        /// </summary>
        public async Task SaveVerificationResultAsync(VerificationResult result)
        {
            EnsureSessionDirectory();
            string filePath = Path.Combine(SessionDir, "verification-result.json");
            string json = JsonSerializer.Serialize(result, _jsonOptions);
            await File.WriteAllTextAsync(filePath, json);
        }

        /// <summary>
        /// 세션 디렉토리에서 검증 결과를 로드합니다.
        /// </summary>
        public async Task<VerificationResult?> LoadVerificationResultAsync()
        {
            string filePath = Path.Combine(SessionDir, "verification-result.json");
            if (!File.Exists(filePath)) return null;

            try
            {
                string json = await File.ReadAllTextAsync(filePath);
                return JsonSerializer.Deserialize<VerificationResult>(json);
            }
            catch
            {
                return null; // Fail-closed
            }
        }
    }
}
