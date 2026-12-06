# SPECIFICATION: Claude4Net Benchmark Insights & Core Run Contract (SPEC-LOCKED)
**Spec ID:** `SPEC-20260825-BENCHMARK-V2`  
**Target Module:** `Claude4Net.SDK`, `Claude4Net.Runtime`, `Claude4Net.Commands`  
**Status:** `SPEC-LOCKED`  
**Related ADR:** `docs/architecture/ADR-20260825-003-Benchmark-Refactoring.md`  

---

## 1. Problem Definition
Based on the benchmark insights in `D:/Project/CKP/Test/openclaude/20260816-인사이트.md`:
1. **Ambiguous Run Lifecycle:** Without a standardized execution state contract, components (CLI, Dashboard, Discord) maintain divergent execution interpretations.
2. **Duplicate Command Handlers:** Duplicate handlers across `Claude4Net.Commands` and `Claude4Net.Runtime` create split-brain maintenance risks.
3. **Unverified Terminal Outcomes:** Tasks risk being flagged as completed prematurely without formal verification evidence.

---

## 2. Research & Global Benchmark
Based on `docs/research/benchmark_insights_20260816_intelligence.md`:
- **State Machine Lifecycles:** LangGraph and Temporal mandate deterministic states (`Planning`, `AwaitingApproval`, `Executing`, `Verifying`, `Completed`).
- **Command SSOT:** Strict CQRS architecture enforces a single canonical handler per command.
- **Citations:**
  - https://docs.anthropic.com/en/docs/agents-and-tools/claude-code/overview
  - https://github.com/paul-gauthier/aider
  - https://arxiv.org/abs/2305.16338

---

## 3. Architecture & Conference Decisions
Formally synthesized in `ADR-20260825-003`:
1. **AgentRun Contract (`Claude4Net.SDK/Run`):** Pure contracts for `RunStatus`, `AgentRunDescriptor`, and `RunOutcome`.
2. **Command SSOT Consolidation (`Claude4Net.Commands`):** Consolidate all command handlers under `Claude4Net.Commands.Handlers` as the single canonical source of truth.
3. **Terminal Verification Gate:** Every execution must transition through `Verifying` before reaching `Completed`.

---

## 4. Boundaries (Scope)
- **In-Scope:**
  - `AgentRun` and `RunStatus` contract definitions in SDK.
  - Command handler SSOT verification and duplicate cleanup.
  - Unit tests verifying Run lifecycle state transitions and command registry completeness.
- **Out-of-Scope:**
  - Rewriting existing providers or tools.
  - Cross-provider automatic silent switching.

---

## 5. Data & Deterministic State Machine

### Deterministic State Machine Table

| From State | Event | Guard | To State | Action |
| :--- | :--- | :--- | :--- | :--- |
| `Created` | User request submitted | Valid workspace and model | `Planning` | Initialize run context |
| `Planning` | Plan generated | Policy requires approval | `AwaitingApproval` | Present diff preview |
| `Planning` | Read-only plan | No approval required | `Executing` | Execute read-only tools |
| `AwaitingApproval` | User approves | Approval token valid | `Executing` | Execute modification tools |
| `AwaitingApproval` | User rejects | Decision is reject | `Rejected` | Terminate without execution |
| `Executing` | Tools finish | Verification required | `Verifying` | Run default-fail tests |
| `Verifying` | Verification passes | Exit code == 0 | `Completed` | Record success outcome |
| `Verifying` | Verification fails | Exit code != 0 | `Failed` | Prompt undo or self-healing |

---

## 6. Machine-Verifiable Acceptance Criteria

### AC-1: AgentRun State Machine Transition Integrity
Given an initialized AgentRun instance in the Created state,
When the run progresses through Planning, AwaitingApproval, Executing, and Verifying,
Then each state transition emits a corresponding event with a strictly monotonically increasing sequence number and identical RunId.

### AC-2: Command Registry SSOT Completeness
Given the global CommandRegistry containing all registered commands,
When the test suite queries every registered command by name,
Then each command resolves to an executable handler without throwing NullReferenceException or pointing to orphaned runtime handlers.

### AC-3: Terminal Outcome Determinism
Given a run where tool execution succeeds but the subsequent test verification fails,
When the run evaluator assesses the final state,
Then the run status transitions to Failed instead of Completed, and records the exact failure reason in the RunOutcome.

---

## 7. Execution Cards

```yaml
Card_1:
  title: "Implement AgentRun Contract and Lifecycle Models in SDK"
  skill: "implement-feature"
  allowed_files:
    - "Claude4Net.SDK/Run/*"
    - "Claude4Net.Tests/RunContractTests.cs"
  acceptance_criteria: "AC-1, AC-3"

Card_2:
  title: "Consolidate Command Handlers to Single Source of Truth"
  skill: "implement-feature"
  allowed_files:
    - "Claude4Net.Commands/Handlers/*"
    - "Claude4Net.Commands/CommandRegistry.cs"
    - "Claude4Net.Tests/CommandRegistryTests.cs"
  acceptance_criteria: "AC-2"
```
