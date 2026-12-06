# Next Actions

다음에 실행 가능한 후보 작업만 기록한다. 이 문서는 backlog가 아니라 rolling snapshot이며, 완료/폐기된 항목은 오래 남기지 않는다.

## Active Actions

### Action: Final Approach Control Inspection & Present Commit Checkpoint

- Status: approved
- Skill: `verify-change`
- Priority: P1
- Reason: `SPEC-20261206-RUNTIME-V31` (`Cards 1–4`) and `SPEC-20261207-PROTOCOL-EMBED-V6` passed Release build (`0 Errors, 0 Warnings`) and full `1,268 / 1,268` test verification; execute Final Approach Control raw Git checks before requesting Master's commit approval.
- Verification: `dotnet build Claude4Net.slnx -c Release` (`0 Errors, 0 Warnings`), `1,268 / 1,268` tests passing, and `git diff --check` (`exit_code == 0`).

#### Steps

- Dispatch `final-approach-control` (`Model="flash"`) to verify raw Git working tree/index hygiene (`APPROVED FOR COMMIT ONLY`).
- Present consolidated verification report to Master for explicit commit confirmation on branch `experiment`.

### Action: Optional Host Python `openai` SDK Environment Provisioning

- Status: proposed
- Skill: `verify-change`
- Priority: P3
- Reason: `OfficialOpenAiSdkBlackBoxIntegrationTests` probes host Python for the `openai` package and hits the Windows Store `WindowsApps\python.exe` stub (`exit code 9009`) when `PyManager\python.exe` does not have `openai` installed.
- Verification: Set `CLAUDE4NET_TEST_PYTHON` to a Python interpreter with `openai` installed and run `dotnet test Claude4Net.Tests/Claude4Net.Tests.csproj -c Release --no-build --filter "FullyQualifiedName~OfficialOpenAiSdkBlackBoxIntegrationTests"`.

#### Steps

- Provision an isolated virtual environment containing `openai` (with explicit Master confirmation before any `pip install`).
- Export `CLAUDE4NET_TEST_PYTHON` pointing to that interpreter when running the Python SDK black-box test.

## Handoff Notes

- Key specs: `docs/specs/claude4net_v3_1_runtime_modernization.spec.md` (`SPEC-20261206-RUNTIME-V31`) and `docs/specs/protocol_v6_embedded_resource.spec.md` (`SPEC-20261207-PROTOCOL-EMBED-V6`).
- Out-of-scope guards: Do not modify `docs/ebook/**`, `Claude4Net.MyPlugins/ImageEngineTool.cs`, `.agents/**`, `AGENTS.md`, or `Terukirdo_Protocol_v6.0.md`.
- Do not duplicate completed decisions from `docs/handoff/decisions.md`.
