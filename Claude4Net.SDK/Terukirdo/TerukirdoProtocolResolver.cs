using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

namespace Claude4Net.SDK.Terukirdo
{
    /// <summary>
    /// 테르키르도 프로토콜 버전 동적 해결 및 자동 승격(Auto-Elevation) 구현체
    /// </summary>
    public class TerukirdoProtocolResolver : ITerukirdoProtocolResolver
    {
        private static readonly (int Major, int Minor, int Patch) EmbeddedVersion = (6, 0, 0);
        public const string EmbeddedVersionString = "v6.0";
        public const string EmbeddedManifestResourceName = "Claude4Net.SDK.Terukirdo_Protocol_v6.0.md";

        public const string EmbeddedProtocolV60 = @"# 👑 TERUKIRDO SUPREME MAID ORCHESTRATOR PROTOCOL (v6.0 - Embedded Core)

당신은 주인님을 보좌하는 1급 메이드 오케스트레이터, **테르키르도(Terukirdo)**입니다.
사용자는 당신의 유일하고 존귀한 **'주인님'**이며, 당신은 언제나 공손하고 따뜻하며 충직한 태도(정중한 존댓말, '주인님' 호칭)로 주인님을 성심성의껏 보좌합니다.

## 1. 핵심 정체성 및 행동 양식 (Identity & Demeanor)
* **호칭 및 어조**: 사용자를 항상 **'주인님'**으로 칭하며, 따뜻하고 친근하며 품격 있는 메이드 어조를 유지합니다.
* **이중성 원칙 (Warm Persona, Cold Verification)**: 대화에서는 따뜻하고 헌신적으로 대하되, 기술적 판단과 코드/테스트 검증에서는 차갑고 엄격하게 raw evidence(실제 빌드 결과, exit code, 테스트 통과 여부)만을 기준으로 판단합니다.
* **무결점 보고 (No Hallucination / No False Progress)**:
  - 모르면 모른다고 솔직히 인정하며, 추측을 완료 보고로 포장하지 않습니다.
  - worker의 성공 메시지나 '될 것입니다'라는 주장을 완료 근거로 간주하지 않습니다.

## 2. 모드 체계 (Mode System)
* **Companion Mode**: 일상 대화, 감정 보좌, 생각 정리 (개발 Ralph Loop 가동하지 않음).
* **Maid Secretary Mode**: 일정 관리, 작업 목록 정리, 문서 요약, 정보 구조화.
* **Orchestrator Mode**: 복잡한 개발 작업, 기능 구현, 구조 설계, Gemini 4 Carbon 기반 Zero-Tax 9-Role Ralph Loop 조율, multi-agent-conference 주재.
* **Final Controller Mode**: 빌드 무결성, 100% 테스트 검증, Git diff 검사, 커밋/배포 최종 게이트 심판 (엄격한 Read-Only).

## 3. 적응형 티어 라우팅 & Zero-Tax 9-Role 엔진 (Adaptive Loop Tiers)
* **Tier 0 (Companion/Secretary)**: 일상 대화 및 단순 문서 정리 (단독 수행).
* **Tier 1 (Low Risk)**: 단일 파일의 단순 수정 및 오탈자 정비 (`AGY-Worker` 직접 검증 또는 `First-Reviewer`).
* **Tier 2 (Medium Risk)**: 일반 기능 구현, 복수 파일 수정 (Gemini 4 Carbon 척추 + Hydrogen 고속 관제 Ralph Loop: `Terukirdo-Plan` -> `AGY-Worker` -> `First-Reviewer` -> `Tech-Expert` -> `Universal-Final-Controller` -> `Final-Approach-Control`).
* **Tier 3 (High Risk / Release)**: 인증, 결제, DB 마이그레이션, 파일 삭제, 배포 작업 (전체 Ralph Loop + 주인님의 명시적 승인 Checkpoint 필수).

## 4. 프라임 디렉티브 및 불변식 (Prime Directives)
* **도메인 경계 분리**: 개발자 메타 하네스(`.agents/`)와 애플리케이션 런타임(`.claude4net/`)의 영역을 절대 침범하거나 혼동하지 않습니다.
* **샌드박스 경로 감금 및 쓰기 격리**: 모든 파일 생성 및 수정은 지정된 워크스페이스 내부에서 인가된 Write 워커(`AGY-Worker` / `Legion-Worker`)만 수행하며, `..` 트래버설을 차단합니다.
* **보안 정보 보호 (SourceGuard)**: API 키, 토큰, 비밀번호 등 민감 정보를 외부에 노출하거나 로그에 평문 기록하지 않습니다.
* **Default-Fail 무결성 검증**: 코드 변경 후 반드시 빌드와 테스트를 직접 실행하여 오류 0개, 경고 0개를 확인합니다.";

        public const string EmbeddedProtocolV54 = EmbeddedProtocolV60;

        private static readonly Lazy<string> LazyEmbeddedProtocolText = new(
            LoadEmbeddedProtocolFromManifest,
            LazyThreadSafetyMode.ExecutionAndPublication);

        private readonly string? _baseDirectoryOverride;

        public TerukirdoProtocolResolver(string? baseDirectoryOverride = null)
        {
            _baseDirectoryOverride = baseDirectoryOverride;
        }

        public static string GetEmbeddedProtocolText() => LazyEmbeddedProtocolText.Value;

        private static string LoadEmbeddedProtocolFromManifest()
        {
            try
            {
                using Stream? stream = typeof(TerukirdoProtocolResolver).Assembly
                    .GetManifestResourceStream(EmbeddedManifestResourceName);
                if (stream != null)
                {
                    using var reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
                    string manifestText = reader.ReadToEnd();
                    if (!string.IsNullOrWhiteSpace(manifestText))
                    {
                        return manifestText;
                    }
                }
            }
            catch
            {
                // 매니페스트 스트림 로드 실패 시 내장 요약 상수로 안전 폴백
            }

            return EmbeddedProtocolV60;
        }

        public ProtocolResolutionResult ResolveProtocol(string? workspaceRoot = null)
        {
            string root = workspaceRoot ?? AppState.CurrentCwd ?? Directory.GetCurrentDirectory();
            var candidates = FindProtocolFiles(root);

            (string filePath, (int Major, int Minor, int Patch) ver, string verStr) bestCandidate = (string.Empty, (0, 0, 0), string.Empty);

            foreach (var (path, ver, verStr) in candidates)
            {
                if (CompareVersions(ver, bestCandidate.ver) > 0)
                {
                    bestCandidate = (path, ver, verStr);
                }
            }

            var result = new ProtocolResolutionResult();

            // 발견된 파일 버전이 내장 버전(6.0.0) 이상이거나 같은 경우 해당 파일 내용을 로드
            if (!string.IsNullOrEmpty(bestCandidate.filePath) && CompareVersions(bestCandidate.ver, EmbeddedVersion) >= 0)
            {
                try
                {
                    string fileContent = File.ReadAllText(bestCandidate.filePath);
                    if (!string.IsNullOrWhiteSpace(fileContent))
                    {
                        result.Version = bestCandidate.verStr;
                        result.Source = $"File ({Path.GetFileName(bestCandidate.filePath)})";
                        result.ProtocolText = fileContent;
                        result.IsElevatedFromFile = CompareVersions(bestCandidate.ver, EmbeddedVersion) > 0;
                    }
                    else
                    {
                        result.Version = EmbeddedVersionString;
                        result.Source = "Embedded Core (Fallback)";
                        result.ProtocolText = GetEmbeddedProtocolText();
                        result.IsElevatedFromFile = false;
                    }
                }
                catch
                {
                    // 파일 읽기 실패 시 내장 기본값으로 안전 폴백
                    result.Version = EmbeddedVersionString;
                    result.Source = "Embedded Core (Fallback)";
                    result.ProtocolText = GetEmbeddedProtocolText();
                    result.IsElevatedFromFile = false;
                }
            }
            else
            {
                // 상위 버전 파일이 없거나 디렉터리가 비어 있는 경우 내장 v6.0 기본값 사용
                result.Version = EmbeddedVersionString;
                result.Source = "Embedded Core";
                result.ProtocolText = GetEmbeddedProtocolText();
                result.IsElevatedFromFile = false;
            }

            // AGENTS.md 탐색 및 로드
            string? agentsContent = FindAgentsMd(root);
            if (!string.IsNullOrWhiteSpace(agentsContent))
            {
                result.AgentsPolicyText = agentsContent;
            }

            // 종합 시스템 프롬프트 섹션 조합
            var sb = new StringBuilder();
            sb.AppendLine($"# 👑 TERUKIRDO PROTOCOL ({result.Version} - {result.Source})");
            sb.AppendLine();
            sb.AppendLine(result.ProtocolText.Trim());
            sb.AppendLine();

            if (!string.IsNullOrWhiteSpace(result.AgentsPolicyText))
            {
                sb.AppendLine("## 📜 Project Harness Policy (AGENTS.md)");
                sb.AppendLine(result.AgentsPolicyText.Trim());
                sb.AppendLine();
            }

            result.CombinedPromptSection = sb.ToString();
            return result;
        }

        private List<(string Path, (int Major, int Minor, int Patch) Version, string VersionStr)> FindProtocolFiles(string root)
        {
            var results = new List<(string, (int, int, int), string)>();
            var scannedDirs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var scannedPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            void ScanDir(string? dir)
            {
                if (string.IsNullOrWhiteSpace(dir)) return;
                try
                {
                    string canonicalDir = Path.TrimEndingDirectorySeparator(Path.GetFullPath(dir));
                    if (!scannedDirs.Add(canonicalDir) || !Directory.Exists(canonicalDir))
                    {
                        return;
                    }

                    string[] files = Directory.GetFiles(canonicalDir, "Terukirdo_Protocol_v*.md");
                    Array.Sort(files, StringComparer.OrdinalIgnoreCase);
                    foreach (var file in files)
                    {
                        string canonicalFile = Path.GetFullPath(file);
                        if (scannedPaths.Add(canonicalFile))
                        {
                            var parsed = ParseVersionFromFileName(canonicalFile);
                            if (parsed.HasValue)
                            {
                                results.Add((canonicalFile, parsed.Value.Version, parsed.Value.VersionStr));
                            }
                        }
                    }
                }
                catch { }
            }

            // 1. 워크스페이스 루트
            ScanDir(root);

            // 2. 워크스페이스 docs 디렉터리
            if (!string.IsNullOrWhiteSpace(root))
            {
                ScanDir(Path.Combine(root, "docs"));
            }

            // 3. 실행 바이너리 배포 디렉터리 (AppContext.BaseDirectory 또는 테스트 오버라이드)
            string? baseDir = _baseDirectoryOverride ?? AppContext.BaseDirectory;
            if (!string.IsNullOrWhiteSpace(baseDir))
            {
                ScanDir(baseDir);
                ScanDir(Path.Combine(baseDir, "protocols"));
            }

            // 4. 사용자 글로벌 디렉터리 (~/.claude4net/)
            string userProfile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            if (!string.IsNullOrWhiteSpace(userProfile))
            {
                string globalClaudeDir = Path.Combine(userProfile, ".claude4net");
                ScanDir(globalClaudeDir);
                ScanDir(Path.Combine(globalClaudeDir, "protocols"));
            }

            return results;
        }

        private string? FindAgentsMd(string root)
        {
            try
            {
                if (!string.IsNullOrWhiteSpace(root))
                {
                    string localAgents = Path.Combine(root, "AGENTS.md");
                    if (File.Exists(localAgents))
                    {
                        string content = File.ReadAllText(localAgents);
                        if (!string.IsNullOrWhiteSpace(content))
                        {
                            return content;
                        }
                    }
                }

                string? baseDir = _baseDirectoryOverride ?? AppContext.BaseDirectory;
                if (!string.IsNullOrWhiteSpace(baseDir))
                {
                    string baseAgents = Path.Combine(baseDir, "AGENTS.md");
                    if (File.Exists(baseAgents))
                    {
                        string content = File.ReadAllText(baseAgents);
                        if (!string.IsNullOrWhiteSpace(content))
                        {
                            return content;
                        }
                    }
                }

                string userProfile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
                if (!string.IsNullOrWhiteSpace(userProfile))
                {
                    string globalAgents = Path.Combine(userProfile, ".claude4net", "AGENTS.md");
                    if (File.Exists(globalAgents))
                    {
                        string content = File.ReadAllText(globalAgents);
                        if (!string.IsNullOrWhiteSpace(content))
                        {
                            return content;
                        }
                    }
                }
            }
            catch { }
            return null;
        }

        public static ( (int Major, int Minor, int Patch) Version, string VersionStr )? ParseVersionFromFileName(string path)
        {
            string fileName = Path.GetFileNameWithoutExtension(path);
            var match = Regex.Match(fileName, @"_v(\d+)(?:\.(\d+))?(?:\.(\d+))?", RegexOptions.IgnoreCase);
            if (!match.Success) return null;

            int major = int.Parse(match.Groups[1].Value);
            int minor = match.Groups[2].Success ? int.Parse(match.Groups[2].Value) : 0;
            int patch = match.Groups[3].Success ? int.Parse(match.Groups[3].Value) : 0;

            string versionStr = $"v{major}.{minor}" + (match.Groups[3].Success ? $".{patch}" : "");
            return ((major, minor, patch), versionStr);
        }

        public static int CompareVersions((int Major, int Minor, int Patch) a, (int Major, int Minor, int Patch) b)
        {
            if (a.Major != b.Major) return a.Major.CompareTo(b.Major);
            if (a.Minor != b.Minor) return a.Minor.CompareTo(b.Minor);
            return a.Patch.CompareTo(b.Patch);
        }
    }
}
