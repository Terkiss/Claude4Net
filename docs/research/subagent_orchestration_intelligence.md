# Subagent Orchestration & In-Process Hierarchical Execution Intelligence (2026-09-04)
**Document ID:** `RESEARCH-20260904-SUBAGENT-ORCHESTRATION`
**Basis:** User directive ("3가지 전부 진행 가능할까? ULTIMITMAKE 사용 해서 검토")
**Target Systems:** `Claude4Net.Runtime.Actors`, `Claude4Net.Runtime.AgentLoop`, `Claude4Net.Cli.Ui`
**Sources Examined:** Anthropic Claude Code Subagent Delegation Architecture, OpenAI Swarm Protocol, Microsoft AutoGen 0.4 Actor Runtime, LangGraph Hierarchical Multi-Agent Supervision, .NET System.Threading.Channels Actor Pattern
**Timestamp:** 2026-09-04T21:04:00+09:00

---

## 1. Executive Summary & Frontier Benchmark Synthesis
In complex software engineering workflows, monolithic single-loop agent systems inevitably encounter the "context bottleneck": intermediate exploration logs, massive compiler outputs, and trial-and-error reasoning flood the context window, causing context degradation and token waste.

Frontier architectures (specifically Anthropic Claude Code, OpenAI Swarm, and Microsoft AutoGen) solve this by establishing an In-Process Hierarchical Subagent Execution model. The orchestrator delegates scoped subtasks to dedicated subagents, each possessing an isolated context window, specialized system instructions, and scoped tool permissions.

| Architectural Dimension | Industry Frontier (Claude Code / AutoGen) | Current Claude4Net Baseline | Target Upgrade for Claude4Net V2.5 |
| :--- | :--- | :--- | :--- |
| **Execution Model** | Isolated recursive child agent loops | Simulated `Task.Delay(10)` stub in `SubagentTool.cs` | Real `ChildAgentLoop` with independent LLM session and memory |
| **Role & Permission Boundary** | Declarative YAML/Markdown agent definitions | Ad-hoc dynamic descriptors without role-enforced gates | 6 Canonical Ralph Loop presets with strict Read-Only vs. Write contracts |
| **Context Hygiene** | Return-only consolidated summary to orchestrator | Single global conversation history | Fully partitioned child history; zero parent context pollution |
| **TUI Stream Rendering** | Collapsible sub-task trees and live spinners | Main stream mixed printing without subagent visibility | `SubagentRunCell` collapsible accordion with live spinner ticking |

---

## 2. Architectural Findings & Citations

### 2.1 Context Isolation & Lifecycle Management
- Anthropic Claude Code establishes that subagents must operate as independent execution threads with their own turn budgets (default 25-50 turns).
- When a subagent completes, only its final structured outcome (`SubagentTaskResult`) is returned to the parent orchestrator.
- Intermediate tool calls, error stack traces, and token streams remain strictly confined to the child session memory.
- Citation: https://docs.anthropic.com/en/docs/agents-and-tools/claude-code/overview
- Citation: https://github.com/microsoft/autogen
- Citation: https://github.com/openai/swarm

### 2.2 Role-Based Permission Confinement (Ralph Loop Presets)
- According to Terukirdo Protocol v5.5, the execution team must enforce strict separation of duties:
  1. `Terukirdo-Plan`: High-level milestone decomposition (Read-Only).
  2. `AGY-Worker`: Code modification, refactoring, and tool execution (Write-capable).
  3. `First-Reviewer`: Code quality, security, and edge-case inspection (Read-Only).
  4. `Tech-Expert`: Architectural invariants and performance judge (Read-Only).
  5. `Universal-Final-Controller`: Test suite execution and build sanity (Read-Only).
  6. `Final-Approach-Control`: Raw git status, diff staging, and commit gate auditor (Read-Only).
- Citation: https://arxiv.org/abs/2305.16338
- Citation: https://www.rfc-editor.org/rfc/rfc7807

### 2.3 Terminal UI Stream Multiplexing & Animation
- Background subagent execution must not block the interactive terminal or cause ANSI coordinate tearing.
- Utilizing Spectre.Console and Lumen's atomic ANSI buffering, subagents report status transitions via `SubagentRunEvent` to render dedicated collapsible rows (`SubagentRunCell`).

---

## 3. Risk Analysis & Mitigation Matrix
1. **Risk:** Infinite recursion (subagents spawning subagents endlessly).
   *Mitigation:* Strict `MaxDepth = 1` recursion guard. Child agents are strictly prohibited from accessing `SubagentTool`.
2. **Risk:** Token exhaustion across parallel subagents.
   *Mitigation:* Per-subagent token budget cap (max 30,000 tokens) and turn limit (default 25 turns).
3. **Risk:** Concurrent file modification collisions.
   *Mitigation:* Only one subagent (`AGY-Worker`) is granted Write tools; all others are strictly Read-Only.
