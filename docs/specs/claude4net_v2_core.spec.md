# SPECIFICATION: Claude4Net V2 Core Upgrades (SPEC-LOCKED)
**Spec ID:** `SPEC-20260825-CLAUDE4NET-V2`
**Target Module:** `Claude4Net.Runtime`, `Claude4Net.Cli`, `Claude4Net.Tools`
**Status:** `SPEC-LOCKED`
**Related ADR:** `docs/architecture/ADR-20260825-Claude4Net-V2-Core.md`

---

## 1. Problem Definition
Claude4Net requires enterprise-grade architectural enhancements to match frontier AI coding capabilities:
1. **Unrecoverable File Modifications:** Without atomic rollback, incorrect multi-file edits cause code degradation and developer friction.
2. **Context Window Exhaustion:** Exploratory grep/file reads consume tens of thousands of tokens without providing structural architectural context.
3. **Reasoning Stream Interference:** Mixing thinking tokens with final responses clutters user interaction and complicates API proxying.
4. **Single-Agent Bottleneck:** A single agent loop cannot perform concurrent research, verification, and code generation simultaneously.

---

## 2. Research & Global Benchmark
Based on deep web sweep findings in `docs/research/claude4net_gap_intelligence.md`:
- **Claude Code:** Uses `/rewind` checkpoints to revert file modifications and conversation history.
- **Aider:** Uses Git-native atomic commits and Personalized PageRank on Tree-sitter symbol graphs to generate compact repo maps.
- **OpenAI/Anthropic/Gemini:** Emits reasoning tokens via fragmented SSE fields (`thinking_delta`, `reasoning_content`).
- **Citations:**
  - https://docs.anthropic.com/en/docs/agents-and-tools/claude-code/overview
  - https://github.com/paul-gauthier/aider
  - https://arxiv.org/abs/2305.16338

---

## 3. Architecture & Conference Decisions
Formally synthesized and approved in 5-agent conference ADR (`ADR-20260825-002`):
1. **FileTransactionManager (`Claude4Net.Runtime/Transactions`):** Dual-Safety rollback using pre-edit shadow snapshots in `.claude4net/transactions/` combined with Git index verification.
2. **RoslynCodeGraphEngine (`Claude4Net.Runtime/CodeGraph`):** Tiered 2-stage Roslyn indexing (fast SyntaxTree parsing + background compilation) with SQLite symbol caching and PageRank centrality.
3. **ThinkingStreamSplitter (`Claude4Net.Runtime/Telemetry`):** Zero-copy `System.IO.Pipelines` normalizer that routes reasoning tokens to Lumen TUI collapsible thought cells.
4. **SubagentActorEngine (`Claude4Net.Runtime/Actors`):** In-process actor runtime supporting isolated channels-based concurrent subagent execution.

---

## 4. Boundaries (Scope)
- **In-Scope:**
  - FileTransactionManager implementation with `!undo` CLI command.
  - RoslynCodeGraphEngine symbol extraction for C# solutions.
  - ThinkingStreamSplitter integration with Lumen TUI and TeruTeruPandas telemetry.
  - In-process subagent invocation interface.
- **Out-of-Scope:**
  - Replacing Git version control entirely.
  - Non-.NET language AST parsing in Phase 1 (C# first, Python/JS later).
  - External distributed actor clustering across separate machines.

---

## 5. Data & Deterministic State Machine

### Deterministic State Machine Table

| From State | Event | Guard | To State | Action |
| :--- | :--- | :--- | :--- | :--- |
| `IDLE` | `!make <name>` | Valid name parameter | `SPEC_SOCRATIC` | Generate 5 Socratic questions |
| `SPEC_SOCRATIC` | User response received | All answers validated | `SPEC_RESEARCHING` | Launch deep web intelligence sweep |
| `SPEC_RESEARCHING` | Research bundle complete | Size >= 1000B, URLs >= 3 | `SPEC_CONFERENCE` | Execute 5-agent debate |
| `SPEC_CONFERENCE` | Conference finished | ADRs synthesized | `SPEC_VALIDATING` | Run validate_spec_lock.py |
| `SPEC_VALIDATING` | Validation passed | Exit Code == 0 | `AWAITING_APPROVAL` | Present summary to Master |
| `AWAITING_APPROVAL` | Master approval | Command == "승인" | `SPEC_LOCKED` | Dispatch to Ralph Loop Worker |
| `EXECUTING` | Error detected | Snapshot exists | `TRANSACTION_ROLLBACK` | Execute atomic undo to previous state |

---

## 6. Machine-Verifiable Acceptance Criteria

### AC-1: In-Process Subagent Actor Isolation
Given a primary agent executing a complex refactoring task,
When the primary agent invokes SubagentActorEngine to inspect dependencies in a background worker,
Then the subagent executes within an isolated memory context and returns a consolidated summary without polluting the primary context.

### AC-2: Atomic File Transaction Rollback
Given an agent modifying 3 files in the workspace,
When the build fails and the user triggers the undo command,
Then all modified files are reverted to their exact pre-edit byte content with zero uncommitted artifacts.

### AC-3: Roslyn AST Symbol Code Navigation
Given a solution containing over 500 C# source files,
When the agent queries the RoslynCodeGraphEngine for symbol references of an interface,
Then the engine returns exact file, line, and column coordinates within 50 milliseconds without performing a raw text grep.

### AC-4: Thinking Stream Normalization
Given an LLM streaming response containing vendor-specific reasoning tokens,
When the ThinkingStreamSplitter processes the SSE chunks,
Then reasoning tokens are routed to the Lumen TUI collapsible thought cell while clean response content is displayed in the main output pane.

---

## 7. Execution Cards

```yaml
Card_1:
  title: "Implement FileTransactionManager and Undo Command"
  skill: "implement-feature"
  allowed_files:
    - "Claude4Net.Runtime/Transactions/*"
    - "Claude4Net.Commands/Handlers/UndoCommandHandler.cs"
  acceptance_criteria: "AC-2"

Card_2:
  title: "Implement ThinkingStreamSplitter and Lumen TUI Accordion"
  skill: "design-ui"
  allowed_files:
    - "Claude4Net.Runtime/Telemetry/ThinkingStreamSplitter.cs"
    - "Claude4Net.Cli/Ui/LumenTuiEngine.cs"
  acceptance_criteria: "AC-4"

Card_3:
  title: "Implement RoslynCodeGraphEngine AST Symbol Indexer"
  skill: "implement-feature"
  allowed_files:
    - "Claude4Net.Runtime/CodeGraph/*"
    - "Claude4Net.Tools/CodeGraphTool.cs"
  acceptance_criteria: "AC-3"
```
