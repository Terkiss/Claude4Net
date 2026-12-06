# SPECIFICATION: Claude4Net In-Process Subagent Orchestration & Ralph Loop Presets (SPEC-LOCKED)
**Spec ID:** `SPEC-20260904-SUBAGENTS-V2`
**Target Module:** `Claude4Net.Runtime`, `Claude4Net.SDK`, `Claude4Net.Cli`
**Status:** `SPEC-LOCKED`
**Related Research:** `docs/research/subagent_orchestration_intelligence.md`

---

## 1. Problem Definition
Based on the architectural findings and user requirements:
1. **Simulated Subagent Dispatch:** `SubagentTool.cs` contains an in-memory simulation stub (`Task.Delay(10)`), preventing the built-in Terukirdo orchestrator from delegating tasks to real LLM child agents.
2. **Missing Canonical Role Presets:** Subagent creation currently accepts arbitrary strings without preconfigured system instructions, tool whitelists, or permission boundaries for the 6 Terukirdo Protocol v5.5 Ralph Loop roles.
3. **Visual Stream Collisions:** Without dedicated TUI rendering for child agents, subagent operations lack visible progress indicators and risk polluting the primary terminal conversation transcript.

---

## 2. Research & Global Benchmark
Based on `docs/research/subagent_orchestration_intelligence.md`:
- **Context Isolation:** Frontier agent frameworks (Anthropic Claude Code, OpenAI Swarm) mandate that subagents operate with isolated context windows, passing only final consolidated summaries to parent orchestrators.
- **Hierarchical Supervision:** LangGraph and Microsoft AutoGen 0.4 enforce strict parent-child supervision boundaries where child agents are prohibited from unbounded recursive subagent creation.
- **Citations:**
  - https://docs.anthropic.com/en/docs/agents-and-tools/claude-code/overview
  - https://github.com/microsoft/autogen
  - https://github.com/openai/swarm
  - https://arxiv.org/abs/2305.16338
  - https://www.rfc-editor.org/rfc/rfc7807

---

## 3. Architecture & Conference Decisions
Formally synthesized via 5-Expert Adversarial Conference:
1. **Isolated ChildAgentLoop Engine:** `SubagentActorEngine` instantiates an isolated `AgentLoop` for each dispatched task, equipped with a dedicated conversation history, scoped tool registry, and inherited provider configuration.
2. **Deterministic Role Presets:** Pre-register 6 immutable Ralph Loop role descriptors (`Terukirdo-Plan`, `AGY-Worker`, `First-Reviewer`, `Tech-Expert`, `Universal-Final-Controller`, `Final-Approach-Control`). Enforce Write permissions exclusively for `AGY-Worker`; all other roles operate strictly in Read-Only mode.
3. **Recursion & Budget Circuit Breaker:** Hardcode `MaxRecursionDepth = 1` so child agents cannot spawn further subagents. Impose a maximum turn budget of 25 turns and 30,000 token limit per dispatch.
4. **Lumen TUI SubagentRunCell:** Implement `SubagentRunCell` in Spectre.Console rendering pipeline, providing an expandable accordion cell with live spinner ticking and final outcome display.

---

## 4. Boundaries (Scope)
- **In-Scope:**
  - `SubagentActorEngine.DispatchAsync` connection to a real `ChildAgentLoop` instance.
  - 6 Ralph Loop role preset definitions and role-based tool filter enforcement.
  - `SubagentRunCell` UI rendering and `SubagentRunEvent` integration in Lumen TUI.
  - Unit tests verifying context isolation, role permission gates, and recursion blocks.
- **Out-of-Scope:**
  - Distributed multi-process or network RPC actor communication (remains 100% In-Process .NET 10).
  - Unstructured peer-to-peer agent chat without parent orchestrator control.

---

## 5. Data & Deterministic State Machine

### Deterministic State Machine Table

| From State | Event | Guard | To State | Action |
| :--- | :--- | :--- | :--- | :--- |
| `Idle` | `spawn` action received | Valid role name and non-empty ID | `Created` | Instantiate SubagentActor with preset configuration |
| `Created` | `dispatch` action received | Task prompt non-empty and recursion depth == 0 | `Running` | Launch ChildAgentLoop with isolated context |
| `Running` | Subagent tool execution requested | Tool in role whitelist and permission allowed | `ToolExecuting` | Execute tool within child workspace |
| `ToolExecuting` | Tool returns result | Execution complete without cancellation | `Running` | Append tool result to child conversation history |
| `Running` | Child loop emits completion | Final response generated successfully | `Completed` | Consolidate SubagentTaskResult and return to parent |
| `Running` | Budget or turn limit reached | Turn count >= 25 or tokens >= 30000 | `Terminated` | Return budget exceeded outcome to parent |
| `Running` | Exception thrown during run | Unhandled execution failure | `Failed` | Record error message in SubagentTaskResult |
| `Running` | `kill` action received | Cancel token triggered | `Cancelled` | Cancel child loop and release actor resources |

---

## 6. Machine-Verifiable Acceptance Criteria

### AC-1: In-Process Real Child Agent Loop Execution & Context Partitioning
Given a primary agent invoking the subagents tool with action dispatch,
When the child agent executes multi-turn tool calling in the background,
Then the child agent runs an isolated AgentLoop and returns a consolidated summary to the parent without leaking intermediate conversation history into the primary transcript.

### AC-2: Ralph Loop 6-Role Preset Confinement & Permission Boundary
Given the SubagentActorEngine initialized with the 6 canonical Ralph Loop presets,
When a non-worker subagent such as First-Reviewer or Final-Approach-Control attempts to execute a file write tool,
Then the execution engine rejects the write action with a security policy violation and maintains read-only integrity.

### AC-3: Terminal UI Subagent Stream Multiplexing & Accordion Rendering
Given an interactive Lumen TUI session with a running subagent,
When the child agent performs background execution,
Then the renderer displays a dedicated collapsible SubagentRunCell with an active spinner and role badge without desynchronizing cursor coordinates or blocking the main user input.

---

## 7. Execution Cards

```yaml
Card_1:
  title: "Implement Real ChildAgentLoop Runner in SubagentActorEngine"
  skill: "implement-feature"
  allowed_files:
    - "Claude4Net.Runtime/Actors/SubagentActorEngine.cs"
    - "Claude4Net.Runtime/Actors/SubagentTool.cs"
    - "Claude4Net.Tests/ActorEngineTests.cs"
  acceptance_criteria: "AC-1"

Card_2:
  title: "Implement Ralph Loop 6-Role Presets & Tool Permission Confinement"
  skill: "implement-feature"
  allowed_files:
    - "Claude4Net.SDK/Actors/SubagentModels.cs"
    - "Claude4Net.Runtime/Actors/SubagentRolePresets.cs"
    - "Claude4Net.Tests/SubagentRolePresetTests.cs"
  acceptance_criteria: "AC-2"

Card_3:
  title: "Implement Lumen TUI SubagentRunCell and Stream Multiplexing"
  skill: "design-ui"
  allowed_files:
    - "Claude4Net.Cli/Ui/Rendering/HistoryCells/SubagentRunCell.cs"
    - "Claude4Net.Cli/Ui/Events/LumenEvent.cs"
    - "Claude4Net.Cli/Ui/LumenReducer.cs"
  acceptance_criteria: "AC-3"
```
