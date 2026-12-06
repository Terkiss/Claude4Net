# SPECIFICATION: Decoupled Worker AgentLoop & Observer Context Architecture (SPEC-LOCKED)
**Spec ID:** `SPEC-20260904-AGENTLOOP-DECOUPLING-V1`
**Target Module:** `Claude4Net.Runtime`, `Claude4Net.SDK`, `Claude4Net.Cli`
**Status:** `SPEC-LOCKED`
**Related Research:** `docs/research/agent_loop_decoupling_intelligence.md`

---

## 1. Problem Definition
The current `AgentLoop.cs` implementation centralizes all responsibilities within a single loop:
1. **Cognitive & Context Bottleneck:** The main loop processes raw LLM token streaming, tool call execution, session persistence, reflection, and user input simultaneously.
2. **Synchronous Turn Coupling:** Delegating subagent tasks synchronously blocks the primary consumer thread, causing potential UI frame latency and input buffer delays.
3. **Unpartitioned Context Risk:** Operating multiple agent turns on a shared state without strict observer boundaries risks polluting the primary conversation history with transient intermediate subagent outputs.

---

## 2. Research & Global Benchmark
Based on `docs/research/agent_loop_decoupling_intelligence.md`:
- **Actor Runtime Isolation (AutoGen 0.4):** Agents operate as asynchronous encapsulated actors executing on background tasks without shared mutable memory.
- **Supervisor-Observer Decoupling (LangGraph):** The supervisor orchestrator observes milestone transitions via decoupled observer nodes rather than tracking low-level tool calls directly.
- **Reactive Stream Processing (System.Reactive & Channels):** Non-blocking C# `System.Threading.Channels` decouple background worker loops from terminal TUI rendering loops.
- **Citations:**
  - https://github.com/microsoft/autogen
  - https://docs.langchain.com/oss/langgraph/concepts/multi-agent
  - https://github.com/dotnet/reactive
  - https://www.rfc-editor.org/rfc/rfc7807
  - https://opentelemetry.io/docs/specs/semconv/gen-ai/

---

## 3. Architecture & Conference Decisions
Formally synthesized via 5-Expert Adversarial Conference:
1. **WorkerAgentTask (Background Task Loop):** Extract execution loop logic from `AgentLoop.cs` into an independent `WorkerAgentTask` executed via `Task.Run`. Each worker maintains its own `ILLMProvider`, turn counter, and cancellation token.
2. **AgentRunObserverHub (Reactive Observer):** Introduce a decoupled observer hub implementing `IAgentRunObserver`. Workers push fine-grained streaming events to the hub. The hub broadcasts rendering events to Lumen TUI and consolidates milestone events for the parent orchestrator.
3. **SharedContextBlackboard (Immutable Snapshots):** Implement a thread-safe blackboard that provides read-only state snapshots to workers and serializes completed task summaries without concurrency collisions.
4. **Orchestrator Coordination Loop:** The main `AgentLoop` is streamlined to handle user interaction, routing, approval dialogs, and supervisor-level milestone decisions.

---

## 4. Boundaries (Scope)
- **In-Scope:**
  - `WorkerAgentTask` class for background task execution of agent reasoning turns.
  - `AgentRunObserverHub` for multiplexed event routing between background workers and UI/orchestrator.
  - `SharedContextBlackboard` for thread-safe immutable context snapshot distribution.
  - Integration with `SubagentActorEngine` and `SubagentTool`.
  - Machine-verifiable unit tests covering concurrent background execution, observer routing, and clean cancellation.
- **Out-of-Scope:**
  - Distributed multi-machine clustering (remains 100% In-Process .NET 10).
  - Modification of external LLM network protocols or provider APIs.

---

## 5. Data & Deterministic State Machine

### Deterministic State Machine Table

| From State | Event | Guard | To State | Action |
| :--- | :--- | :--- | :--- | :--- |
| `Uninitialized` | WorkerTask instantiated | Valid descriptor and non-null provider | `Ready` | Initialize worker context and event channel |
| `Ready` | Execution scheduled | Task prompt non-empty | `Running` | Launch Task.Run worker execution loop |
| `Running` | Token or delta generated | Active subscriber exists | `Running` | Publish delta event to ObserverHub |
| `Running` | Tool execution requested | Tool whitelisted for role | `ExecutingTool` | Dispatch tool via worker scoped orchestrator |
| `ExecutingTool` | Tool execution completed | Success or handled error | `Running` | Append tool result to worker context |
| `Running` | Final answer synthesized | Complete response received | `Completed` | Post milestone summary to SharedBlackboard |
| `Running` | Cancellation triggered | CancellationTokenSource cancelled | `Cancelled` | Terminate Task and clean up worker resources |
| `Running` | Unhandled exception occurred | Exception caught | `Faulted` | Log error details and notify ObserverHub |

---

## 6. Machine-Verifiable Acceptance Criteria

### AC-1: Concurrency and Non-Blocking Worker Dispatch
Given a primary orchestrator dispatching a complex task to a background WorkerAgentTask,
When the worker executes multi-turn LLM reasoning on an independent background Task,
Then the worker executes concurrently without blocking the main orchestrator input loop and emits milestone events to the observer hub.

### AC-2: Selective Milestone Observation and Blackboard Context Commit
Given an active observer hub subscribed to multiple worker tasks,
When a worker emits fine-grained streaming tokens and a final milestone result,
Then the observer streams fine-grained tokens to the TUI renderer while committing only the consolidated milestone summary to the shared context blackboard.

### AC-3: Deterministic Worker Cancellation and Isolation
Given a running background worker task encountering a cancellation or timeout,
When the parent triggers the worker's CancellationToken,
Then the worker task terminates within 500ms and transitions to Cancelled state without corrupting the parent orchestrator state or terminating peer workers.

---

## 7. Execution Cards

```yaml
Card_1:
  title: "Implement WorkerAgentTask Execution Engine and ObserverHub"
  skill: "implement-feature"
  allowed_files:
    - "Claude4Net.Runtime/Actors/WorkerAgentTask.cs"
    - "Claude4Net.Runtime/Actors/AgentRunObserverHub.cs"
    - "Claude4Net.SDK/Actors/SubagentModels.cs"
    - "Claude4Net.Tests/WorkerAgentTaskTests.cs"
  acceptance_criteria: "AC-1"

Card_2:
  title: "Implement SharedContextBlackboard and Milestone Context Pipeline"
  skill: "implement-feature"
  allowed_files:
    - "Claude4Net.Runtime/Actors/SharedContextBlackboard.cs"
    - "Claude4Net.Runtime/Actors/SubagentActorEngine.cs"
    - "Claude4Net.Runtime/Actors/SubagentTool.cs"
    - "Claude4Net.Tests/SharedContextBlackboardTests.cs"
  acceptance_criteria: "AC-2"

Card_3:
  title: "Wire Observer Stream to Lumen TUI and Implement Cancellation Confinement"
  skill: "design-ui"
  allowed_files:
    - "Claude4Net.Cli/Ui/LumenRunObserver.cs"
    - "Claude4Net.Cli/Ui/Rendering/HistoryCells/SubagentRunCell.cs"
    - "Claude4Net.Tests/WorkerCancellationTests.cs"
  acceptance_criteria: "AC-3"
```
