# 진단 보고서 — 플러그인 신뢰 앵커 크로스-구성 불일치

**진단 ID:** `DIAG-20260901-001`
**일시:** 2026-09-01 02:39~03:05 (KST)
**진단자:** 테르키르도 (Terukirdo Orchestrator) — Read-Only 점검
**상태:** 진단 완료, 수정 미수행 (주인님 지시: "수정하지 않고 진단 보고서만 남긴다")

---

## 1. 증상

`dotnet test Claude4Net.slnx -c Release` 실행 결과:

```
실패: 1, 통과: 1088, 전체: 1089
실패 테스트: Claude4Net.Tests.PluginRegistryTests.Cli_host_loads_the_built_trusted_plugin_manifest
  (PluginRegistryTests.cs:348 — Assert.Contains() Failure: Filter not matched in collection)
```

테스트는 `orchestrator.ReloadDynamicPlugins(...)` 이후 `weather_search` 도구가 등록되기를 기대하나,
코어 도구 목록만 반환되고 동적 플러그인 도구가 등록되지 않음.

## 2. 영향 범위

- 해당 미커밋 작업 영역: 플러그인 신뢰 체인 시스템
  - 신규 프로젝트: `Claude4Net.PluginWorker`, `Claude4Net.PluginFixture`
  - 신규 파일: `PluginRegistry.cs`, `PluginTrustStore.cs`, `PluginManifest.cs`,
    `PluginRegistrationService.cs`, `PluginLoaderOptions.cs`, `PluginWorkerOptions.cs`,
    `ProcessIsolatedTool.cs`, `ToolExecutionOptions.cs`
  - 변경 파일: `ToolOrchestrator.cs`, `CliServiceRegistration.cs`, `Program.cs`,
    `Interfaces.cs`, `Claude4Net.Cli.csproj`, `Claude4Net.slnx`, `Tests.csproj`
- 작업 생성 시각: 2026-08-31 08:52 ~ 10:18 (복원 커밋 `23feb03` 이후, 세션 외부 에이전트 작업으로 추정)
- 커밋 `23feb03` 자체는 무결함 (이 작업 영역은 전부 미커밋 상태)

## 3. 루트 코즈 분석 (증거 사슬)

### 3.1 검증 체인 구조

`CliServiceRegistration.cs`가 등록하는 `PluginLoaderOptions`:

1. `RequireManifest = true`, `RequireSha256 = true`, `RequireTrustStore = true`
2. `TrustedPluginHashes["claude4net.myplugins"] = GeneratedPluginTrustAnchor.MyPluginsSha256`
   (빌드 시 생성되는 내장 해시 앵커)
3. `AllowTrustStoreOnlyPlugins = true`

`PluginLoader.LoadManifestPlugin()`의 거부 조건 (라인 269~276):
내장 앵커가 존재하고 매니페스트 해시가 내장 앵커와 다르면
`"Rejected plugin: hash does not match the host trust anchor"` → 플러그인 전체 거부.

### 3.2 내장 앵커 생성 메커니즘

`Claude4Net.Cli.csproj`의 `GeneratePluginTrustAnchor` 타깃 (BeforeTargets="CoreCompile"):

```
$(MSBuildProjectDirectory)\..\Claude4Net.MyPlugins\bin\$(Configuration)\net10.0\Claude4Net.MyPlugins.dll
```

→ **호스트 빌드 구성($(Configuration))의 DLL 해시**를 상수로 컴파일.

### 3.3 측정된 해시 대조 (결정적 증거)

| 항목 | 해시 | 구성 |
|---|---|---|
| Release MyPlugins.dll | `38f5078d66b0626a...` | Release |
| 호스트 내장 앵커 (Release 빌드) | `38F5078D66B0626A...` | Release ✅ 일치 |
| 매니페스트 등재 해시 | `386012A550DEC3D6...` | Debug |
| 신뢰 저장소 등재 해시 | `386012A550DEC3D6...` | Debug |
| 실제 배포 DLL (plugins/) | `386012a550dec3d6...` | Debug |

매니페스트 ↔ 신뢰 저장소 ↔ 실제 DLL은 **3자 모두 일치**하나,
테스트 호스트는 **Release 구성으로 컴파일된 내장 앵커**(`38F5...`)를 들고
**Debug 빌드 산출물**(`3860...`)을 검증하려 하므로 신뢰 앵커 단계에서 거부됨.

### 3.4 실패 테스트의 경로 의존성

`Cli_host_loads_the_built_trusted_plugin_manifest` (PluginRegistryTests.cs:325~355):
- `AppContext.BaseDirectory/../../../../Claude4Net.Cli/bin/Debug/net10.0/plugins`를 하드코딩
- 테스트 실행 구성과 무관하게 항상 **Debug 산출물**을 로드
- 테스트가 `dotnet test -c Release`로 실행되면 내장 앵커(Release 해시)와
  로드 대상(Debug DLL)의 구성이 어긋나 반드시 실패

## 4. 결함 분류

- **유형:** 설계 결함 — 신뢰 경계의 크로스-구성(빌드 구성 교차) 시나리오 미처리
- **보안 측면:** 신뢰 앵커 검증 로직 자체는 의도대로 엄격하게 동작 중 (잘못된 것은 구성 연결)
- **중요도:** 테스트 게이트 차단 (1,088/1,089). 릴리스 게이트(100% 통과) 위반 상태

## 5. 수정 방향 (권고안, 미시행)

1. **구성 정합성 보장**: 신뢰 앵커가 참조하는 DLL 구성과 테스트가 로드하는 산출물 구성을 일치시킨다.
   - 예: 테스트가 실행 구성($(Configuration))에 해당하는 출력 경로를 참조하도록 수정
2. 또는 **내장 앵커를 구성 무관**으로 변경 (예: 소스 콘텐츠 해시, 또는 두 구성 해시 모두 허용)
3. 또는 **테스트의 내장 앵커 검증 우회 옵션**을 `PluginLoaderOptions`에 명시적으로 추가하되,
   이는 신뢰 경계를 약화시키므로 권장하지 않음

보안 경계 변경에 해당하므로 수정 시 프로토콜상 **상위 Tier 라우팅 + 사용자 승인** 필요.

## 6. 참고 — 점검 중 통과 항목

- 빌드 (Release): 0 오류 / 0 경고
- `23feb03` 커밋 무결성: `git fsck` 정상, 해시 동일
- 공백/충돌 마커: 없음
- 나머지 테스트 1,088건: 전부 통과
