# RESEARCH BUNDLE: Decoupled AgentLoop & Observer Multi-Agent Architecture
**Document ID:** `RES-20260904-AGENTLOOP-DECOUPLING`
**Target Capability:** Background Task/Thread Worker AgentLoop with Reactive Observer Context Sharing
**Author:** Terukirdo (1st Class Maid Orchestrator)
**Status:** VALIDATED

---

## 1. Executive Summary & Benchmark Matrix

The current monolith `AgentLoop.cs` (~850 lines) bears the dual burden of being both the interactive consumer coordinator and the turn-by-turn LLM reasoning executor. By transitioning to a **Decoupled Worker Task + Observer Pattern** architecture, Claude4Net aligns with frontier agent runtime benchmarks (Microsoft AutoGen 0.4, LangGraph Supervisor-Observer, and Actor Model principles).

| Feature Dimension | Monolithic AgentLoop | AutoGen 0.4 Actor Runtime | LangGraph Supervisor-Observer | Claude4Net Decoupled Target |
| :--- | :--- | :--- | :--- | :--- |
| **Execution Boundary** | Single synchronous consumer loop | Encapsulated Actor in-process tasks | Graph nodes with supervisor conditional edges | `Task.Run` Worker AgentLoop instances |
| **State Observation** | Direct event store writing | OpenTelemetry tracing & event streams | Decoupled observer nodes with checkpointing | `IAgentRunObserver` + Reactive Event Channel |
| **Context Sharing** | Shared mutable provider history | Asynchronous message passing | Shared TypedDict state with checkpoint rollback | Immutable Context Snapshot Blackboard |
| **Fault Confinement** | Unhandled loop error breaks session | Per-actor supervisor restart | Per-node state rewind | Per-worker `CancellationToken` cancellation |
| **Latency / P99 UI Blocking** | High (UI freeze risk during heavy LLM turns) | Zero (Async actor queue) | Zero (Streaming edge yields) | Zero (Non-blocking background worker dispatch) |

---

## 2. Global Citations & Architectural Standards

1. **Microsoft AutoGen 0.4 Core Architecture:**
   - https://github.com/microsoft/autogen
   - *Key finding:* AutoGen 0.4 discarded monolithic conversation managers in favor of an asynchronous Actor runtime. Each agent operates with an independent inbox and execution lifecycle without direct memory sharing.
2. **LangGraph Multi-Agent Supervisor-Observer Pattern:**
   - https://docs.langchain.com/oss/langgraph/concepts/multi-agent
   - *Key finding:* Best-in-class multi-agent supervision requires isolating worker chain-of-thought from the supervisor. The supervisor acts as a router/observer observing milestone outputs, while workers execute domain-specific tools in isolation.
3. **Reactive Extensions for .NET (System.Reactive & Channels):**
   - https://github.com/dotnet/reactive
   - *Key finding:* C# `System.Threading.Channels` combined with `IObservable<T>`/`IObserver<T>` provides zero-allocation asynchronous event streaming without thread starvation.
4. **RFC 7807 (Problem Details for HTTP APIs):**
   - https://www.rfc-editor.org/rfc/rfc7807
   - *Key finding:* Standardized structured error schemas prevent unhandled exceptions from propagating across actor boundaries.
5. **OpenTelemetry Agentic Tracing Specifications:**
   - https://opentelemetry.io/docs/specs/semconv/gen-ai/
   - *Key finding:* Hierarchical span tracing distinguishes parent orchestrator spans from child worker sub-spans, guaranteeing clear lineage and diagnostic clarity.

---

## 3. Failure Mode & Post-Mortem Analysis

1. **Failure Mode 1: Raw Stream Inundation (Context Explosion)**
   - *Scenario:* A worker agent streams 4,000 raw text tokens and 20 tool call deltas. If the parent observer directly appends all raw events into its prompt context, the parent hits context limits within 3 turns.
   - *Mitigation:* Event partitioning. The observer receives granular UI events (`TokenDelta`, `ThinkingDelta`) solely for TUI rendering, but commits ONLY consolidated milestone summaries (`SubagentTaskResult`) to the shared context blackboard.
2. **Failure Mode 2: Multi-Threaded Memory Mutation Race Condition**
   - *Scenario:* Two worker tasks modify the same session dictionary concurrently, causing `ConcurrentModificationException` or state desynchronization.
   - *Mitigation:* Immutable context snapshots. Worker loops receive read-only snapshots (`IReadOnlyList<T>`, frozen records). Writes are performed strictly via thread-safe channel messages and event store appends.
3. **Failure Mode 3: Zombie Task Starvation**
   - *Scenario:* A worker loop hangs during a slow external network call without responding to parent cancellation.
   - *Mitigation:* Linked cancellation tokens (`CancellationTokenSource.CreateLinkedTokenSource`) with hard turn budgets (timeout per turn: 60s, maximum 25 turns).
