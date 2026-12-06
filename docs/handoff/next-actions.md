# Next Actions

다음에 실행 가능한 후보 작업만 기록한다. 이 문서는 backlog가 아니라 rolling snapshot이며, 완료/폐기된 항목은 오래 남기지 않는다.

## Active Actions

### Action: Run Ralph Loop Final Control & Present Commit Checkpoint

- Status: approved
- Skill: `verify-change`
- Priority: P1
- Reason: Complete independent Read-Only verification (`first-reviewer`, `tech-expert`, `universal-final-controller`, `final-approach-control`) for `SPEC-20261206-GEMINI4-CARBON-V6` before requesting Master's commit approval.
- Verification: `dotnet build Claude4Net.slnx -c Release`, `dotnet test Claude4Net.Tests/Claude4Net.Tests.csproj -c Release --no-build --filter "FullyQualifiedName!~OfficialOpenAiSdkBlackBoxIntegrationTests"`, and `git diff --check`.

#### Steps

- Dispatch `first-reviewer` (`Model="pro"`) and `tech-expert` (`Model="pro"`) over the unified diff for Cards 1–4.
- Dispatch `universal-final-controller` (`Model="flash"`) and `final-approach-control` (`Model="flash"`) to verify raw exit codes and Git staging state (`APPROVED FOR COMMIT ONLY`).
- Present consolidated verification report to Master for explicit commit confirmation.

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

- Key spec: `docs/specs/gemini4_carbon_modernization.spec.md` (`SPEC-20261206-GEMINI4-CARBON-V6`).
- Out-of-scope guards: Do not modify `docs/ebook/**`, `Claude4Net.MyPlugins/ImageEngineTool.cs`, `.agents/**`, `AGENTS.md`, or `Terukirdo_Protocol_v6.0.md`.
- Do not duplicate completed decisions from `docs/handoff/decisions.md`.
