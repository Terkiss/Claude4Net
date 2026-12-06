---
name: sandbox-goal-merge
description: Manage isolated subagent sandbox goals (src/goal(n)/, 25-turn budget) and orchestrate safe, verified merge pipelines into main project src/ with zero-defect build and test verification.
---

# Sandbox Goal & Merge Orchestration Protocol

Use this skill when managing autonomous subagent work in isolated sandbox directories (e.g. `src/goal/`, `src/goal2/`, `goals/<name>/`) and merging the finished artifacts into the main project source tree (`src/`, `Claude4Net.*/`).

## Core Invariants

1. **Main Codebase Isolation (Zero Main Pollution)**: Subagents work ONLY inside their designated sandbox directory (`src/goal(n)/`) during autonomous execution. Main production code must not be modified by the subagent directly.
2. **Quality Gatekeeper Rule**: Merges into the main codebase are executed exclusively by the Supreme Orchestrator (Terukirdo) or verified AGY Worker under strict review.
3. **Default-Fail Zero-Defect Rule**: A merge is never considered complete without running `dotnet build` (0 errors, 0 warnings) and full test verification (100% pass).
4. **Clean Handoff & Cleanup**: Once merged and verified, the temporary sandbox directory is cleaned up and recorded in `docs/Terukirdo_Trajectory.txt`.

## 5-Phase Workflow

### Phase 1: Sandbox Goal Initialization
- Define the isolated target directory (e.g. `src/goals/<feature_name>/` or `src/goal(n)/`).
- Activate the goal with default 25-turn budget: `/goal spawn <id> <dir> "<objective>"`.
- Restrict subagent tool calls (`write_to_file`, `replace_file_content`) to the sandbox directory.

### Phase 2: Artifact Audit & Code Review
- Upon completion marker (`[GOAL_COMPLETED]`), inspect all files created in the sandbox directory.
- Review code style, interface contracts, C# 13 idioms, and potential breaking changes.
- Identify duplicate classes, namespace misalignments, or missing dependencies.

### Phase 3: Alignment & Surgical Merge
- Adjust namespaces and folder hierarchy to fit target project structure (e.g. `Claude4Net.Runtime/<Domain>/`).
- Move or copy files into the main project paths.
- Update project files (`.csproj`, DI registrations, command catalogs) as needed.

### Phase 4: Zero-Defect Verification
- Run `dotnet build Claude4Net.slnx -c Release` (Must produce 0 Errors, 0 Warnings).
- Run `dotnet test -c Release` (All unit and integration tests must pass 100%).
- If build/test fails, perform surgical fixes or rollback the merged files immediately.

### Phase 5: Handoff & Cleanup
- Safely remove or archive the temporary sandbox directory (`src/goal(n)/`).
- Append operational record to `docs/Terukirdo_Trajectory.txt` and `MEMORY.md`.
- Report clean evidence and summary to the Master.
