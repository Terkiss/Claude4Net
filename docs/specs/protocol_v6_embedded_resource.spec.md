# SPECIFICATION: Terukirdo Protocol v6.0 Binary-Embedded Manifest Resource & AppContext.BaseDirectory Resolution (SPEC-LOCKED)

**Spec ID:** `SPEC-20261207-PROTOCOL-EMBED-V6`
**Target Module:** `Claude4Net.SDK`, `Claude4Net.Tests`
**Tier & Verification Level:** `Tier 2 (Medium Risk — Shared SDK Protocol Surface)` / `L2–L3 (Assembly Manifest & Precedence Verification)`
**Baseline Checkpoint:** `SPEC-20261206-RUNTIME-V31` (`experiment` branch — `1,265 / 1,265` tests passing)
**Status:** `COMPLETED (SPEC-LOCKED — Verified 1,268/1,268 All-Pass on 2026-12-07)`

---

## 1. Problem Definition

`Claude4Net`을 단독 실행 파일(`dotnet publish`, `PublishSingleFile=true` 포함) 또는 빌드 산출물 디렉터리 형태로 외부 경로에 배포할 때, `TerukirdoProtocolResolver`의 프로토콜 로딩 경로에 다음 3가지 구조적 한계가 존재한다:

1. **내장 기본값(`EmbeddedProtocolV60`) 축약본 한계**:
   - 저장소 루트의 공식 `Terukirdo_Protocol_v6.0.md`는 1,912줄(약 93,000자 이상, 섹션 1~20 전체 불변식·Approval Binding·Solo-Operator 원칙·보고 규격 수록)인 반면, `TerukirdoProtocolResolver.EmbeddedProtocolV60` 상수는 29줄 분량의 핵심 요약본만 담고 있다.
   - 따라서 외부 `.md` 파일이 없는 배포 환경에서 실행될 경우 전체 20개 헌법 섹션이 시스템 프롬프트에 주입되지 못한다.
2. **실행 바이너리 기준 디렉터리(`AppContext.BaseDirectory`) 탐색 누락**:
   - 현행 `FindProtocolFiles`와 `FindAgentsMd`는 작업 워크스페이스(`root`, `root/docs`)와 사용자 홈(`~/.claude4net`, `~/.claude4net/protocols`)만 탐색하며, 배포된 실행 파일이 위치한 `AppContext.BaseDirectory`(및 `AppContext.BaseDirectory/protocols`)는 탐색하지 않는다.
   - 운영자가 배포 폴더에 상위 버전(`Terukirdo_Protocol_v6.1.md`) 또는 배포 전용 `AGENTS.md`를 동봉하더라도 빈 사용자 워크스페이스에서 이를 인식하지 못한다.
3. **단일 파일 배포(`PublishSingleFile=true`) 무결성 요구**:
   - 단순 `CopyToOutputDirectory` 방식은 바이너리 외 별도 `.md` 파일 동반 배포가 강제되어 단일 실행 파일 배포 시 파일 누락 위험이 발생하므로, PE 어셈블리 매니페스트 리소스(`<EmbeddedResource>`)로 `Claude4Net.SDK.dll` 내부에 직접 컴파일되어야 한다.

---

## 2. Research & Global Benchmark

.NET 10 SDK MSBuild 리소스 임베딩 규격 및 단일 파일 호스트 런타임 명세를 기준으로 설계 계약을 확립하였다:

- **MSBuild `<EmbeddedResource>` & `LogicalName` 결정론적 매니페스트 바인딩**:
  - SDK 스타일 `.csproj`에서 `<EmbeddedResource Include="..\Terukirdo_Protocol_v6.0.md" LogicalName="Claude4Net.SDK.Terukirdo_Protocol_v6.0.md" Condition="Exists('..\Terukirdo_Protocol_v6.0.md')" />`를 선언하면 루트 네임스페이스나 상대 디렉터리 구조에 영향받지 않고 고정된 매니페스트 이름(`Claude4Net.SDK.Terukirdo_Protocol_v6.0.md`)으로 어셈블리 바이너리에 내장된다.
  - `Assembly.GetManifestResourceStream(string)`은 일반 `dotnet build`, `dotnet publish`, 및 `PublishSingleFile=true` 번들 내부에서도 동일하게 동작한다.
- **단일 파일 배포 환경에서의 `AppContext.BaseDirectory` 표준**:
  - .NET 단일 파일 앱에서 `Assembly.Location`은 빈 문자열을 반환할 수 있으나, `AppContext.BaseDirectory`는 호스트 실행 파일이 위치한 실제 디렉터리 경로를 일관되게 반환한다(IL3000 단일 파일 호환 규격).
- **스레드 안전 지연 초기화 (`Lazy<string>`)**:
  - 매니페스트 스트림 UTF-8 디코딩을 `Lazy<string>`(`LazyThreadSafetyMode.ExecutionAndPublication`)으로 1회 캐싱하면 반복적인 `ResolveProtocol` 및 멀티에이전트 `SystemPromptBuilder.Build` 호출 시 디스크/스트림 I/O 오버헤드가 `0`에 수렴한다.
- **레퍼런스**:
  - `Terukirdo_Protocol_v6.0.md`
  - https://learn.microsoft.com/en-us/dotnet/core/deploying/single-file/overview
  - https://learn.microsoft.com/en-us/dotnet/api/system.reflection.assembly.getmanifestresourcestream
  - https://learn.microsoft.com/en-us/dotnet/api/system.appcontext.basedirectory
  - https://learn.microsoft.com/en-us/visualstudio/msbuild/common-msbuild-project-items#embeddedresource

---

## 3. Architecture & Conference Decisions

주인님께서 최종 승인하신 아키텍처 결정은 다음과 같다:

1. **확정 결정: 선택지 A — `<EmbeddedResource>` 바이너리 내장 + `AppContext.BaseDirectory` 탐색**:
   - `Claude4Net.SDK/Claude4Net.SDK.csproj`에 `..\Terukirdo_Protocol_v6.0.md`를 `LogicalName="Claude4Net.SDK.Terukirdo_Protocol_v6.0.md"` 조건부(`<EmbeddedResource ... Condition="Exists('..\Terukirdo_Protocol_v6.0.md')" />`)로 임베딩하여 `Claude4Net.SDK.dll` 단독으로 1,912줄 전문을 보유하게 한다.
   - 기존 공개 상수(`EmbeddedVersionString = "v6.0"`, `EmbeddedProtocolV60`, `EmbeddedProtocolV54`)는 하위 호환성 및 비상 폴백용으로 그대로 보존하고, `EmbeddedManifestResourceName = "Claude4Net.SDK.Terukirdo_Protocol_v6.0.md"` 및 스레드 안전 `GetEmbeddedProtocolText()`를 추가한다.
   - `GetEmbeddedProtocolText()`는 매니페스트 스트림이 존재하고 공백이 아닌 문자열을 반환하면 1,912줄 전문을 반환하며, 스트림 부재 또는 공백일 경우에만 `EmbeddedProtocolV60` 상수로 폴백한다.
   - `ResolveProtocol`에서 `"Embedded Core"` 기본 경로와 `"Embedded Core (Fallback)"` 예외/빈 파일 폴백 경로 모두 `GetEmbeddedProtocolText()`를 사용한다.
2. **확정 결정: 4단계 결정론적 프로토콜 및 `AGENTS.md` 탐색 우선순위**:
   - 테스트 격리 및 배포 경로 검증을 위해 `public TerukirdoProtocolResolver(string? baseDirectoryOverride = null)` 생성자를 제공한다(`null`일 때 `AppContext.BaseDirectory` 사용).
   - `FindProtocolFiles(string root)`는 다음 순서로 스캔하며, `Path.GetFullPath` 정규화 기반 중복 방지 집합을 통해 `root`와 `baseDir`가 동일한 디렉터리일 때 중복 스캔을 원천 차단한다:
     1. `root` (사용자 워크스페이스 루트)
     2. `Path.Combine(root, "docs")` (워크스페이스 문서 디렉터리)
     3. `baseDir` (`_baseDirectoryOverride ?? AppContext.BaseDirectory`) 및 `Path.Combine(baseDir, "protocols")` (배포 바이너리 디렉터리)
     4. `~/.claude4net` 및 `~/.claude4net/protocols` (사용자 글로벌 설정 디렉터리)
   - 버전 비교 시 엄격 초과 비교(`CompareVersions(ver, bestCandidate.ver) > 0`)를 유지함으로써, 동일 버전(예: `v6.0`) 파일이 여러 계층에 존재할 때 상위 우선순위 계층(`root` > `root/docs` > `baseDir` > `~/.claude4net`)이 항상 승리하고, 하위 계층이라도 더 높은 버전(예: `baseDir/protocols/Terukirdo_Protocol_v6.1.md`)이 존재하면 자동 승격(`IsElevatedFromFile = true`)되도록 보장한다.
   - `FindAgentsMd(string root)`는 (1) `Path.Combine(root, "AGENTS.md")` -> (2) `Path.Combine(baseDir, "AGENTS.md")` -> (3) `~/.claude4net/AGENTS.md` 순서로 조회한다.

---

## 4. Boundaries (Scope)

- **In-Scope:**
  - `docs/specs/protocol_v6_embedded_resource.spec.md` 작성 및 `validate_spec_lock.py` 검증 통과.
  - `Claude4Net.SDK/Claude4Net.SDK.csproj` `<EmbeddedResource>` 선언 추가.
  - `Claude4Net.SDK/Terukirdo/TerukirdoProtocolResolver.cs` 매니페스트 로더, `baseDirectoryOverride` 생성자, `AppContext.BaseDirectory` 프로토콜/`AGENTS.md` 탐색 및 정규화 중복 제거 구현.
  - `Claude4Net.Tests/ProtocolEmbeddedBundleTests.cs` 신규 결정론적 검증 테스트 3종 추가.
  - `README.md`, `README.ko.md`, `README.ja.md`, `MEMORY.md`, `docs/handoff/*`, `docs/Terukirdo_Trajectory.txt` 동기화.
- **Out-of-Scope (Forbidden):**
  - `Terukirdo_Protocol_v6.0.md`, `AGENTS.md`, `.agents/**` 하네스 SSOT 파일 수정 금지.
  - `Claude4Net.Tests/*` 내 기존 베이스라인 테스트 파일 수정 금지.
  - `docs/ebook/**` 및 `Claude4Net.MyPlugins/ImageEngineTool.cs` 수정 금지.
  - `ITerukirdoProtocolResolver` 인터페이스 시그니처 파괴 금지.

---

## 5. Data & Deterministic State Machine

### 5.1 Protocol Resolution & Elevation State Table

| From State | Event | Guard | To State | Action |
| :--- | :--- | :--- | :--- | :--- |
| `ResolverInit` | `GetEmbeddedProtocolText()` | Manifest `Claude4Net.SDK.Terukirdo_Protocol_v6.0.md` non-whitespace | `ManifestCached` | Cache full UTF-8 `Terukirdo_Protocol_v6.0.md` text in thread-safe `Lazy<string>` |
| `ResolverInit` | `GetEmbeddedProtocolText()` | Manifest stream null or whitespace | `ConstFallbackCached` | Return `EmbeddedProtocolV60` constant without throwing |
| `CandidateScan` | `FindProtocolFiles(root)` | Ordered dirs `root -> root/docs -> baseDir -> baseDir/protocols -> ~/.claude4net` | `BestCandidateSelected` | Canonicalize via `Path.GetFullPath`, deduplicate paths, retain first candidate on version ties and strictly higher `CompareVersions > 0` on upgrades |
| `BestCandidateSelected` | `ResolveProtocol(root)` | No candidate or `bestCandidate.ver < (6,0,0)` | `ResolvedEmbeddedCore` | Set `Version = "v6.0"`, `Source = "Embedded Core"`, `IsElevatedFromFile = false`, `ProtocolText = GetEmbeddedProtocolText()` |
| `BestCandidateSelected` | `ResolveProtocol(root)` | `bestCandidate.ver >= (6,0,0)` and file content non-whitespace | `ResolvedFromFile` | Set `Version = bestCandidate.verStr`, `Source = "File (<name>)"`, `IsElevatedFromFile = (ver > 6.0.0)`, `ProtocolText = fileContent` |
| `BestCandidateSelected` | `ResolveProtocol(root)` | `bestCandidate.ver >= (6,0,0)` and file read throws or content whitespace | `ResolvedEmbeddedFallback` | Set `Version = "v6.0"`, `Source = "Embedded Core (Fallback)"`, `IsElevatedFromFile = false`, `ProtocolText = GetEmbeddedProtocolText()` |

---

## 6. Machine-Verifiable Acceptance Criteria

### AC-1: Full `Terukirdo_Protocol_v6.0.md` Manifest Resource Embedded in `Claude4Net.SDK.dll`
Given the compiled `Claude4Net.SDK` assembly produced by `dotnet build Claude4Net.slnx -c Release`,
When opening `typeof(TerukirdoProtocolResolver).Assembly.GetManifestResourceStream("Claude4Net.SDK.Terukirdo_Protocol_v6.0.md")` and invoking `TerukirdoProtocolResolver.GetEmbeddedProtocolText()`,
Then the manifest stream is non-null, its decoded UTF-8 length exceeds `50,000` characters, and the text contains `# SYSTEM_PROMPT: Terukirdo Protocol v6.0`, `# 1. 핵심 정체성`, `# 14. Approval Binding`, and `# 16. Solo-Operator 원칙`.

### AC-2: Zero-External-File Standalone Resolution Into `SystemPromptBuilder`
Given an empty workspace directory and an empty `baseDirectoryOverride` directory with no external `Terukirdo_Protocol_v*.md` override files,
When `TerukirdoProtocolResolver.ResolveProtocol(workspaceDir)` and `new SystemPromptBuilder(resolver).Build("gemini")` are executed,
Then `Version` equals `"v6.0"`, `Source` equals `"Embedded Core"`, `IsElevatedFromFile` is `false`, and both `ProtocolText` and the built system prompt contain `# SYSTEM_PROMPT: Terukirdo Protocol v6.0` and `# 14. Approval Binding`.

### AC-3: `AppContext.BaseDirectory` Discovery, Workspace Tie-Breaking Precedence & `AGENTS.md` Fallback
Given a `TerukirdoProtocolResolver` configured with `baseDirectoryOverride` containing `Terukirdo_Protocol_v6.0.md`, `protocols/Terukirdo_Protocol_v6.1.md`, or `AGENTS.md`,
When resolving against an empty workspace versus a workspace containing its own `Terukirdo_Protocol_v6.0.md` or `AGENTS.md`,
Then `baseDirectoryOverride/Terukirdo_Protocol_v6.0.md` loads as `Source == "File (Terukirdo_Protocol_v6.0.md)"` (`IsElevatedFromFile == false`) when workspace has no protocol file, workspace `root/Terukirdo_Protocol_v6.0.md` wins over `baseDirectoryOverride/Terukirdo_Protocol_v6.0.md` on equal `v6.0` version, `baseDirectoryOverride/protocols/Terukirdo_Protocol_v6.1.md` elevates to `v6.1` (`IsElevatedFromFile == true`), and `baseDirectoryOverride/AGENTS.md` populates `AgentsPolicyText` when `root/AGENTS.md` is absent while yielding to `root/AGENTS.md` when present.

---

## 7. Execution Cards

```yaml
Card_1:
  title: "Embed Terukirdo_Protocol_v6.0.md in Claude4Net.SDK & Upgrade TerukirdoProtocolResolver BaseDirectory Resolution"
  target_skill: "implement-feature"
  verification_level: "L3"
  why: "Standalone and single-file builds must carry the complete 1,912-line Terukirdo Protocol v6.0 constitution inside Claude4Net.SDK.dll while supporting drop-in protocol and AGENTS.md overrides next to the deployed executable."
  operational_definition: "Claude4Net.SDK.dll embeds Terukirdo_Protocol_v6.0.md as a deterministic manifest resource, caches UTF-8 loading via Lazy<string>, and scans workspace -> workspace/docs -> AppContext.BaseDirectory -> ~/.claude4net in strict precedence order."
  primary_failure_cost: "Deployed binaries running with a truncated 29-line prompt summary instead of the full v6.0 constitution, or failing to detect protocol upgrades placed in the application deployment directory."
  unacceptable_failures:
    - "Breaking existing TerukirdoProtocolResolver() parameterless call sites or public constants"
    - "Modifying Terukirdo_Protocol_v6.0.md, AGENTS.md, .agents/**, or existing baseline test files"
    - "Duplicate file scanning when workspace root equals AppContext.BaseDirectory"
  runtime_scenarios:
    - "Standalone execution in an empty user directory with zero external markdown files"
    - "Deployment directory override via AppContext.BaseDirectory/Terukirdo_Protocol_v6.0.md and AppContext.BaseDirectory/protocols/Terukirdo_Protocol_v6.1.md"
    - "Equal-version tie-breaking between workspace root and AppContext.BaseDirectory"
  recovery_expectations: "If the manifest stream or external candidate file is missing, unreadable, or whitespace-only, resolution falls back cleanly to EmbeddedProtocolV60 without throwing."
  observability_requirements: "ProtocolResolutionResult.Version, Source, and IsElevatedFromFile accurately distinguish Embedded Core, Embedded Core (Fallback), and File (<name>)."
  allowed_files:
    - "docs/specs/protocol_v6_embedded_resource.spec.md"
    - "Claude4Net.SDK/Claude4Net.SDK.csproj"
    - "Claude4Net.SDK/Terukirdo/TerukirdoProtocolResolver.cs"
    - "Claude4Net.Tests/ProtocolEmbeddedBundleTests.cs"
    - "README.md"
    - "README.ko.md"
    - "README.ja.md"
    - "MEMORY.md"
    - "docs/handoff/current-state.md"
    - "docs/handoff/decisions.md"
    - "docs/handoff/next-actions.md"
    - "docs/Terukirdo_Trajectory.txt"
  forbidden_files:
    - ".agents/**"
    - "AGENTS.md"
    - "Terukirdo_Protocol_v6.0.md"
    - "docs/ebook/**"
    - "Claude4Net.MyPlugins/ImageEngineTool.cs"
```
