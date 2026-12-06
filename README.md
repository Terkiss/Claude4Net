# ⚡ Claude4Net

<p align="center">
  <img src="docs/pic/banner.png" alt="Claude4Net Hero Banner" width="100%"/>
</p>

<p align="center">
  <strong>Next-Generation .NET 10 Autonomous AI Agent Runtime & Multi-Brain Orchestration Platform</strong><br>
  <em>Deterministic Tool Execution • Zero Data Egress Safety Guardrails • Universal OpenAI API Hub • Real-Time Blazor Control Plane • Dynamic Roslyn Skill Forge</em>
</p>

<p align="center">
  <a href="https://dotnet.microsoft.com/download"><img src="https://img.shields.io/badge/.NET-10.0-512BD4?style=for-the-badge&logo=dotnet&logoColor=white" alt=".NET 10"></a>
  <a href="https://learn.microsoft.com/en-us/dotnet/csharp/"><img src="https://img.shields.io/badge/C%23-13.0-239120?style=for-the-badge&logo=csharp&logoColor=white" alt="C# 13"></a>
  <a href="LICENSE"><img src="https://img.shields.io/badge/License-MIT-blue.svg?style=for-the-badge" alt="License: MIT"></a>
  <a href="https://github.com/Terkiss/Claude4Net/actions"><img src="https://img.shields.io/badge/Tests-1268%2B%20Passed%20(100%25)-brightgreen?style=for-the-badge&logo=githubactions&logoColor=white" alt="Tests"></a>
  <a href="https://modelcontextprotocol.io/"><img src="https://img.shields.io/badge/MCP-Native%20Stdio-orange?style=for-the-badge" alt="MCP Ready"></a>
  <a href="https://openai.com/"><img src="https://img.shields.io/badge/OpenAI%20API-Compatible%20Hub-412991?style=for-the-badge&logo=openai&logoColor=white" alt="OpenAI API Compatible"></a>
  <a href="https://alibabacloud.com/"><img src="https://img.shields.io/badge/Alibaba%20Coding%20Plan-Ready-FF6A00?style=for-the-badge&logo=alibabacloud&logoColor=white" alt="Alibaba Ready"></a>
</p>

<p align="center">
  <a href="README.md">🇺🇸 <strong>English</strong></a> •
  <a href="README.ko.md">🇰🇷 <strong>한국어</strong></a> •
  <a href="README.ja.md">🇯🇵 <strong>日本語</strong></a>
</p>

---

## 🌟 Why Claude4Net? (The Ultimate Value Proposition)

In a crowded ecosystem of AI tools and agent frameworks, **Claude4Net** is not just another LLM wrapper. It is an engineering powerhouse designed from the ground up for **extreme performance, uncompromising safety, dynamic tool compilation, and universal developer workflow compatibility**.

```mermaid
mindmap
  root((⚡ Claude4Net))
    🚀 Ultra-Fast .NET 10 Native
      Zero Python Dependency
      SIMD Vectorization & Lock-Free Async
      Single Self-Contained Binary
    🌐 Universal OpenAI API Hub
      Direct Cursor / OpenCode / Hermes Bridge
      Port 7836 In-Process Server
      Zero-Config Local Gateway
    🧠 Multi-Brain Ecosystem
      Alibaba Coding Plan Native Support
      Gemini 4 Carbon / Claude 5.5 / GLM-5.2
      100% Offline Air-Gapped Ollama
    🛠️ Dynamic Skill Forge & Roslyn Synthesizer
      In-Memory C# Roslyn Compilation
      Strict 5-Layer Path Traversal Defense
      Self-Evolution & Trajectory Mining
    🖥️ Dual-Surface Interface
      Lumen Split-Pane TUI (Default)
      Cybernetic Web Dashboard :5000
      90-Day Heatmap & Trace Waterfalls
    👑 Terukirdo Protocol v6.0 & Multi-Agent Conference
      Adaptive Risk Tiers (Tier 0~3)
      Structured Multi-Model Roundtable Debate
      Ralph Multi-Agent Autonomous Loop
      9-Role Actor Engine & TacticalRadio
    🛡️ Enterprise Security & Determinism
      SourceGuard Credential Redaction
      Harness vs Runtime Domain Isolation
      1,268+ Automated Tests Passed
```

### 1. 🚀 Blazing Fast .NET 10 Native Performance (Zero Python Overhead)
* **Zero Python Bottlenecks**: Eliminates GIL deadlocks, slow interpreter cold starts, multi-hundred MB memory bloat, and fragile virtualenv setup common in Python frameworks (LangChain, CrewAI, AutoGen).
* **Ultra-Low Latency**: Leverages C# 13 SIMD vectorized operations, lock-free memory mapping, and async streaming pipelines for sub-millisecond dispatch overhead.
* **Single Self-Contained Executable**: Ships as a lightweight, zero-dependency binary (`Claude4Net.Cli.exe`) ready to run anywhere.

### 2. 🌐 In-Process OpenAI-Compatible API Hub (`:7836`)
* **Instant Compatibility with Any IDE & Tool**: Connect Cursor, OpenCode, Hermes, VS Code, Roo Code, or Aider directly to your local endpoint (`http://127.0.0.1:7836/v1`) without modifying client code.
* **Embedded Zero-Proxy Architecture**: Runs in-process alongside your CLI/daemon with automated request validation, streaming chunk parsers, and zero external proxy dependencies.
* **Stateless Per-Request Reasoning Effort (`reasoning_effort`)**: Accepts OpenAI `reasoning_effort` (`low | medium | high | xhigh | max`) on `/v1/chat/completions` via thread-safe `AsyncLocal` `EffortScope` isolation, keeping every `:7836` HTTP request strictly stateless without mutating global CLI state.

### 3. 🧠 Alibaba Coding Plan & Global Multi-Brain Matrix
* **Official Alibaba Coding Plan Integration**: Full native support for Alibaba Cloud Token Plan models (`qwen3.8-max`, `qwen3.7-plus`, `qwen3.6-flash`, `wan2.7-image`, `happyhorse-1.1`, `deepseek-v4-pro`, `glm-5.2`).
* **Zero Vendor Lock-In**: Seamlessly hot-swap across Google Gemini 4 Carbon / Neon / Hydrogen, Anthropic Claude Opus/Sonnet 5.5, Zhipu GLM-5.2, and local offline Ollama models with a single `/model` command.
* **Full-Stack Reasoning Effort (`--effort` / `/effort`) & Extended Thinking**: Thread-safe `EffortScope` (`low | medium | high | xhigh | max`) drives native `agy --effort`, Gemini `thinkingLevel` + scaled `maxOutputTokens` (up to `65,536`), and Anthropic Extended Thinking (`budget_tokens` + `thinking_delta` & `signature_delta` preservation across `tool_use` turns).
* **Hybrid Antigravity `--conversation <id>` Delta Session**: Stateful CLI & subagent turns automatically capture `conversation_id` and resume via `agy --conversation <id>` with lightweight delta prompts (plus cold-bootstrap fallback), while `:7836` HTTP requests stay strictly stateless.

### 4. 🛠️ Dynamic Roslyn Skill Forge & Self-Evolution (`/skills`)
* **In-Memory C# Roslyn Compilation**: Synthesize, test, and hot-reload dynamic C# tools and Markdown agent skills directly at runtime with zero restart.
* **5-Layer Path Traversal Sanitization**: Whitelist regex `^[a-zA-Z0-9_-]+$`, OS-agnostic Tilde (`~`) expansion to `UserProfile`, `Path.GetFullPath` canonicalization, base path containment verification (`StartsWith`), and dangerous executable extension blocking (`.exe`, `.dll`, `.bat`, `.cmd`, `.sh`).
* **Harness vs Runtime Domain Boundary Isolation**: Absolute separation between the developer meta-harness (`.agents/`) and the application runtime data directory (`.claude4net/skills/`).

### 5. 🖥️ Dual-Surface Interface: Lumen TUI + Web Telemetry Dashboard (`:5000`)
* **Lumen Interactive TUI (Default)**: Frame-buffered split-pane view separating live chat history and multi-line prompt editing, real-time AI Thought cells, and inline approval dialogs.
* **TeruTeruPandas Real-Time Web Control Plane**: 90-day GitHub-style token activity heatmaps, 24-hour hourly token drill-downs, distributed trace waterfalls, and live two-way web approval queues.

### 6. 👑 Terukirdo Protocol v6.0 & Multi-Agent Conference Skill
* **Multi-Agent Conference & Roundtable (`multi-agent-conference`)**: Structured 5-stage collaborative meetings (Claude Opus 5.5 Macro Architecture ➔ Claude Sonnet 5.5 Surgical Implementation ➔ Gemini 4 Carbon / Hydrogen XHigh Adversarial Red Teaming ➔ Gemini 4 Hydrogen Universal Gatekeeper) to resolve complex architectural trade-offs into formal ADRs.
* **9-Role Multi-Turn Actor Engine & `TacticalRadio` (`/agent-legion`)**: In-process 9-role Zero-Tax subagent engine (`Legion-Commander` slash-locked to `/agent-legion` & `/legion`, write tools restricted strictly to `AGY-Worker` & `Legion-Worker`), isolated per-actor `ILLMProvider` instances (`model="inherit"`), `MaxTurns` multi-turn tool loops, Rework handle reuse (`SessionProvider`), and lock-free `#seq` `TacticalRadio` on `SharedContextBlackboard`.
* **Binary-Embedded Protocol v6.0 Manifest (`<EmbeddedResource>`)**: Compiles the full 1,912-line `Terukirdo_Protocol_v6.0.md` specification directly into `Claude4Net.SDK.dll` (`AppContext.BaseDirectory` override-aware) for zero-external-file standalone and single-file deployment.
* **Adaptive Risk Tiers (Tier 0 ~ Tier 3)**: Dynamically routes tasks through Companion (Tier 0), First Reviewer, Tech Expert, and Final Approach Control (Tier 2~3) based on risk factors.
* **Default-Fail Automated Test Verification (`!verify`)**: Automatically runs non-destructive builds and unit test suites before any code change is accepted.

### 7. 🛡️ Enterprise-Grade Security & 1,268+ Automated Tests Pass
* **SourceGuard & Sandboxed Path Confinement**: Automatic API key and token masking in logs, strict workspace boundary enforcement, and destructive command interception.
* **Dry-Run Simulation Mode (`/plan`)**: Previews and simulates file modifications before applying them to disk.
* **Proven Production Reliability**: Verified with **1,268+ passing automated test cases** (`1,268` verified passing automated tests, `0` C# & Node test failures, `0` warnings).

---

## 📖 Overview

**Claude4Net** is an enterprise-grade, high-performance open-source AI agent runtime and **Universal Multi-Brain Orchestrator** built on **.NET 10** and **C# 13**.

From 100% offline local LLMs to top-tier cloud reasoning models (Gemini 4 Carbon / Neon / Hydrogen, Claude Opus/Sonnet 5.5, Alibaba Qwen 3.8 Max), Claude4Net bridges intelligence with local execution environments through an event-sourced CQRS architecture, defensive path-confinement sandboxes, native Stdio Model Context Protocol (MCP), a real-time Blazor dashboard, and a built-in **OpenAI-Compatible API Server** for **OpenCode, Hermes, Cursor, and Roo Code**.

> [!TIP]
> **100% Air-Gapped & Zero Data Egress**: Claude4Net pairs seamlessly with local **Ollama** models out of the box, providing a private, secure developer experience in completely disconnected environments.

---

## ✨ Key Highlights

| Highlight | Description | Core Value |
| :--- | :--- | :--- |
| 🌐 **Universal OpenAI API Bridge** | Standard OpenAI REST endpoints (`:7836`) with stateless per-request `reasoning_effort` (`low..max`) | Harness Thinking models in OpenCode, Hermes, Cursor & Roo Code instantly |
| 🧠 **Alibaba & Multi-Provider Matrix** | Alibaba Coding Plan (Qwen 3.8/Wan/HappyHorse), Claude, Gemini, GLM, Ollama | Instant hot-swapping via `/model`, `/effort`, and `/login` |
| ⚡ **Full-Stack Effort & Delta Session** | `EffortScope` (`low..max`), Gemini `thinkingLevel` (`65,536` tokens), Claude Extended Thinking & `agy --conversation <id>` delta resume | Deep reasoning control with zero signature loss & low-token session continuity |
| 🎭 **9-Role Actor Engine & TacticalRadio** | Terukirdo v6.0 9-role subagents (`/agent-legion` slash-lock), isolated `model="inherit"` providers, `SessionProvider` Rework reuse & `#seq` `TacticalRadio` | Zero-Tax parallel multi-turn orchestration with strict write confinement |
| 🛠️ **Dynamic Skill Forge & Roslyn** | In-memory C# tool synthesis, 5-layer path sanitization, and web management (`:5000/skills`) | Extensible dynamic capabilities with zero server restart |
| 🏛️ **Multi-Agent Conference** | 5-stage multi-model debate roundtable (Claude 5.5, Gemini 4 Carbon, Hydrogen) | Zero-defect architectural synthesis & formal ADR generation |
| 🎯 **Autonomous Goal Loop** | Goal-driven autonomous execution loop (`!goal`, `!coordinate`) with adaptive remediation | Unattended multi-step development & automated verification |
| 🛡️ **Defensive Guardrails** | Strict path confinement, destructive command interceptors, SourceGuard masking | Enterprise data integrity & zero accidental data loss |
| 🔌 **Native Protocols** | Stdio MCP (Model Context Protocol) & LSP (Language Server Protocol) | Standardized tool ecosystem & rich code intelligence |
| 📊 **Real-Time Blazor Control Plane** | ASP.NET Core & Blazor WebAssembly dashboard with live SignalR streaming | 90-day activity heatmap, real-time token telemetry & trace waterfalls |
| 🩺 **Self-Healing Loop** | Error classifier, semantic reflection capture, and test-driven auto-patching | Autonomous diagnostic & automated test-driven fix loop |
| 💾 **Event Sourcing Persistence** | Full trajectory persistence, snapshot rewind, and replay capabilities | 100% deterministic reproducibility & security audit trails |

---

## 🏛️ System Architecture

<p align="center">
  <img src="docs/pic/api_hub.png" alt="Claude4Net AI Architecture & Hub" width="100%"/>
</p>

```mermaid
flowchart TB
    subgraph Client_Layer ["🌐 Clients & Developer Surfaces"]
        CLI_TUI["💻 Lumen Interactive Terminal (Frame-Buffer TUI)"]
        BLAZOR_DASH["📊 Blazor WebAssembly Control Plane (:5000)"]
        OPENCODE["⚡ OpenCode CLI / IDE"]
        HERMES["🤖 Hermes AI Agent"]
        CURSOR["📝 Cursor / VS Code / Roo Code"]
    end

    subgraph Server_Layer ["🚀 Claude4Net API Bridge & Runtime Core (:7836)"]
        API_ROUTER["🔀 Minimal API Route Dispatcher (/v1/*)"]
        AUTH_GATE["🔐 Bearer & API Key Security Gateway"]
        STREAM_ENG["⚡ Chunked SSE & Stdin Stream Pipeline"]
        AGENT_LOOP["🔄 AgentLoop (Autonomous Engine)"]
        ACTOR_ENG["🎭 9-Role SubagentActorEngine & TacticalRadio"]
        SKILL_FORGE["🛠️ SkillForgeEngine & Roslyn Compiler"]
        APPROVAL["🛡️ Path Confinement & Approval Guardrail"]
        EVENT_STORE["💾 CQRS EventStore & Telemetry"]
    end

    subgraph Provider_Layer ["🧠 Multi-Brain Provider Hub (LLM Providers)"]
        PROV_REG["ProviderRegistry & Factory"]
        ALIBABA_PLAN["Alibaba Coding Plan (Qwen 3.8 Max / Wan 2.7 / HappyHorse / DeepSeek-V4)"]
        AGY_THINK["Google Antigravity Thinking Engine (Gemini 4 Carbon / Neon / Hydrogen / Claude 5.5)"]
        GEMINI_NATIVE["Google Gemini Official API (Gemini 4 Carbon / Neon / Hydrogen)"]
        ANTHROPIC_NATIVE["Anthropic Official API (Claude Opus 5.5 / Sonnet 5.5)"]
        GLM_NATIVE["Zhipu GLM-5.2 / GLM-4 Official API"]
        OLLAMA_LOCAL["Local Ollama Engine (Qwen2.5-Coder / Llama 3.3 / DeepSeek-R1)"]
    end

    subgraph Tool_Layer ["🛠️ Tool Orchestration & Protocol Layer"]
        TOOL_ORCH["⚙️ ToolOrchestrator"]
        FILES["📁 Secure File I/O (Read / Write / Edit)"]
        SHELL["⚡ Shell Execution (Bash / PowerShell)"]
        MCP_STDIO["🔌 Stdio MCP Client"]
        LSP_CLIENT["🔎 Language Server LSP Client"]
        SKILL_STORAGE["📂 .claude4net/skills/ (Local & Global)"]
    end

    Client_Layer --> API_ROUTER
    Client_Layer --> CLI_TUI
    API_ROUTER --> AUTH_GATE
    AUTH_GATE --> STREAM_ENG
    STREAM_ENG --> PROV_REG
    CLI_TUI --> AGENT_LOOP
    BLAZOR_DASH --> SKILL_FORGE
    AGENT_LOOP --> APPROVAL
    AGENT_LOOP --> ACTOR_ENG
    ACTOR_ENG --> PROV_REG
    AGENT_LOOP --> PROV_REG
    AGENT_LOOP --> TOOL_ORCH
    AGENT_LOOP --> SKILL_FORGE
    AGENT_LOOP --> EVENT_STORE

    PROV_REG --> ALIBABA_PLAN
    PROV_REG --> AGY_THINK
    PROV_REG --> GEMINI_NATIVE
    PROV_REG --> ANTHROPIC_NATIVE
    PROV_REG --> GLM_NATIVE
    PROV_REG --> OLLAMA_LOCAL

    TOOL_ORCH --> FILES
    TOOL_ORCH --> SHELL
    TOOL_ORCH --> MCP_STDIO
    TOOL_ORCH --> LSP_CLIENT
    SKILL_FORGE --> SKILL_STORAGE
```

---

## 🛠️ Dynamic Roslyn Skill Forge & Domain Isolation Architecture

Claude4Net enforces **strict domain boundary isolation** between the meta-developer harness and the actual application runtime storage:

```text
├── [Developer Meta-Harness] (Antigravity CLI / Terukirdo Only)
│   ├── .agents/skills/              <-- Orchestrator Harness Meta-Skills
│   └── .agents/rules/               <-- Safety & Protocol Rules
│
└── [Claude4Net Runtime Storage] (Application Runtime Only)
    ├── <Workspace>/.claude4net/skills/   <-- Local Workspace Dynamic Skills
    ├── ~/.claude4net/skills/             <-- Machine Global Dynamic Skills
    └── <Workspace>/.claude4net/state/    <-- Session Database & Telemetry
```

### 5-Layer Defensive Path Validation (`Claude4NetPathValidator`)
1. **Strict Regex Whitelist**: `^[a-zA-Z0-9_-]+$` (Blocks whitespace, punctuation, and `../` sequences).
2. **OS-Agnostic Tilde Expansion**: Resolves `~` to `Environment.SpecialFolder.UserProfile`.
3. **Canonicalization**: Full path resolution via `Path.GetFullPath`.
4. **Base Boundary Containment**: Enforces `combinedPath.StartsWith(basePathWithSeparator)`.
5. **Dangerous Extension Blacklist**: Blocks `.exe`, `.dll`, `.bat`, `.cmd`, `.sh`.

---

## 🏛️ Multi-Agent Conference Protocol (`multi-agent-conference`)

When solving complex design trade-offs, Claude4Net orchestrates a structured 5-stage roundtable conference across specialized model personas:

```text
[Stage 1: Agenda Framing]
       │
       ▼
[Stage 2: Independent Proposals (Round 1)]
       │ (Claude Opus 5.5 Macro Architect + Claude Sonnet 5.5 Implementer)
       ▼
[Stage 3: Cross-Critique & Red Teaming (Round 2)]
       │ (Gemini 4 Carbon / Hydrogen XHigh Adversarial Penetration Audit)
       ▼
[Stage 4: Consensus Synthesis & ADR (Round 3)]
       │ (Terukirdo Moderator drafts unified Architecture Decision Record)
       ▼
[Stage 5: Master Review & Actionable Handoff]
       │ (Gemini 4 Hydrogen Universal Gatekeeper verification -> Master approval)
       ▼
[Execution via implement-feature]
```

---

## 🖥️ UI & Dashboard Observability

<p align="center">
  <img src="docs/pic/dashboard_tui.png" alt="Claude4Net Split-View TUI & Dashboard" width="100%"/>
</p>

Claude4Net delivers both a modern terminal user interface and an interactive web control plane:
* **Lumen Interactive TUI (Default Mode)**: Split-screen chat surface, multiline prompt composer, keyboard navigation (`ESC`, `Ctrl+L`, `Ctrl+C`, `PgUp/PgDn`), and real-time reasoning Thought cells.
* **Blazor Web Dashboard (`:5000`)**: Dynamic Skill Forge (`/skills`), 90-day contribution heatmap, 24-hour hourly token drill-down, distributed trace waterfalls, and live two-way security approval queues (`/approvals`).

---

## 🤖 Supported LLM Providers

| Provider Identifier | Lineup (2026 Releases) | Protocol / Transport | Highlights |
| :--- | :--- | :--- | :--- |
| **`qwen/*`**, **`alibaba/*`** | `qwen3.8-max`, `qwen3.7-plus`, `qwen3.6-flash`, `deepseek-v4-pro`, `glm-5.2` | Alibaba Coding Plan API (SSE) | Alibaba Cloud official coding plan, multimodal & deep reasoning |
| **`antigravity/*`** | `gemini-4-carbon-high`, `gemini-4-neon-high`, `gemini-4-hydrogen-high`, `gemini-pro-orchestrator`, `claude-opus-5-5-high`, `claude-sonnet-5-5-high` | Subprocess Stdin IPC Stream | Antigravity CLI v1.5.23 20-slug catalog, `--effort` & `--conversation <id>` delta session |
| **`google/*`** | `gemini-4-carbon-high`, `gemini-4-neon-high`, `gemini-4-hydrogen-high`, `gemini-3.5-flash-lite`, `gemini-2.5-pro` | Direct Google REST API (SSE) | 2M Carbon context, `thinkingLevel` + scaled `maxOutputTokens` (`65,536`), multimodal inference |
| **`anthropic/*`** | `claude-opus-5-5-high`, `claude-sonnet-5-5-high`, `claude-3-5-sonnet-20241022`, `claude-3-5-haiku-20241022` | Direct Anthropic REST API | Claude 5.5 Extended Thinking (`budget_tokens` + `signature_delta`), robust tool calling |
| **`glm/*`** | `glm-5.2`, `glm-4-plus`, `glm-4-flash`, `glm-4-air` | Zhipu Open REST API | High concurrency, multi-step reasoning, tool execution |
| **`ollama/*`** | `qwen2.5-coder`, `llama3.3`, `deepseek-r1` | Local Ollama REST API | 100% offline, local GPU acceleration, zero data egress |
| **`openai/*`** | Any compatible endpoint (DeepSeek, Groq, vLLM, LocalAI) | OpenAI Chat Completions REST | Universal compatibility, custom Base URLs |

---

## 🚀 Quick Start

### 1. Prerequisites
* [.NET 10 SDK](https://dotnet.microsoft.com/download) (Version 10.0 or later)
* (Optional) [Ollama](https://ollama.ai/) for offline local execution

### 2. Build & Test
```bash
# 1. Clone the repository
git clone https://github.com/Terkiss/Claude4Net.git
cd Claude4Net

# 2. Build solution
dotnet build Claude4Net.slnx -c Release

# 3. Run full test suite (1,268+ automated tests)
dotnet test
```

---

## 💻 Running Modes

### Mode A: Lumen Interactive TUI (Default)
```bash
dotnet run --project Claude4Net.Cli

# Optional: launch with an explicit reasoning effort tier (low|medium|high|xhigh|max)
dotnet run --project Claude4Net.Cli -- --effort xhigh
```

### Mode B: Launch Web Control Plane Dashboard
```bash
dotnet run --project Claude4Net.Dashboard
```
> Open [http://localhost:5000](http://localhost:5000) in your browser.

### Mode C: Launch OpenAI-Compatible API Server
```bash
dotnet run --project Claude4Net.Cli -- --api on --api-port 7836 --api-key-env OPENAI_API_KEY
```
> Or interactively inside CLI REPL: `/api on 7836`

---

## 🔌 External Client Integration (OpenCode & Hermes)

Claude4Net serves standard OpenAI REST API endpoints (`http://127.0.0.1:7836/v1`) ready for external AI agent integration.

### 1. OpenCode (`opencode.json`) Configuration
```json
{
  "$schema": "https://opencode.ai/config.json",
  "provider": {
    "claude4net": {
      "npm": "@ai-sdk/openai-compatible",
      "name": "Claude4Net AI Hub",
      "options": {
        "baseURL": "http://127.0.0.1:7836/v1",
        "apiKey": "c4n-sk-mykey"
      },
      "models": {
        "qwen/qwen3.8-max": {
          "name": "Alibaba Qwen 3.8 Max (Coding Plan)"
        },
        "antigravity/gemini-4-carbon-high": {
          "name": "Gemini 4 Carbon (High)"
        },
        "antigravity/gemini-4-neon-high": {
          "name": "Gemini 4 Neon (High)"
        },
        "antigravity/claude-sonnet-5-5-high": {
          "name": "Claude Sonnet 5.5 (High)"
        }
      }
    }
  }
}
```

### 2. Hermes & Cursor / Roo Code Settings
* **API Base URL**: `http://127.0.0.1:7836/v1`
* **API Key**: Any placeholder string or environment variable
* **Model ID**: `antigravity/gemini-4-carbon-high`, `antigravity/claude-sonnet-5-5-high`, or `qwen/qwen3.8-max`
* **Reasoning Effort (`reasoning_effort`)**: Supports `"reasoning_effort": "xhigh"` (`low | medium | high | xhigh | max`) on `/v1/chat/completions` with stateless per-request `EffortScope` isolation

### 3. OpenAI-Compatible Image Generation & Editing API (`/v1/images/*`)
* **Text-to-Image / Img2Img**: `POST http://127.0.0.1:7836/v1/images/generations`
  * JSON payload: `{"prompt": "...", "model": "antigravity/generate_image", "response_format": "url", "image": "data:image/png;base64,..."}`
* **Image Editing & Multi-Reference Synthesis**: `POST http://127.0.0.1:7836/v1/images/edits`
  * Accepts multipart/form-data with attached reference images (up to 3 images) routed directly to Antigravity CLI's native `generate_image(ImagePaths)` tool.
* **Local Static File Serving**: `GET http://127.0.0.1:7836/v1/files/images/{id}.png` (Protected by 5-layer path confinement)

---

## ⌨️ Command Cheat Sheet

Claude4Net provides intuitive Slash (`/`) and Bang (`!`) commands:

| Command | Description | Example |
| :--- | :--- | :--- |
| `/help` | Display command reference and usage guide | `/help` |
| `/login` | Log in and store provider API keys (`qwen`, `alibaba`, `gemini`, `claude`, `glm`, `ollama`) | `/login qwen sk-...` |
| `/model` | Browse and change active LLM model | `/model qwen3.8-max` |
| `/effort` | Set or inspect active reasoning effort tier (`low\|medium\|high\|xhigh\|max`) | `/effort xhigh` |
| `/usage` | Show API token usage, costs, and context capacity | `/usage` |
| `/api` | Control in-process OpenAI API server | `/api on 7836` |
| `/doctor` | Run comprehensive system and provider diagnostics | `/doctor` |
| `/audit` | Show recent security audit logs | `/audit` |
| `/plan` | Toggle Plan/Dry-Run simulation mode | `/plan` |
| `/setworkspace` | Set working directory workspace path | `/setworkspace D:\Projects\App` |
| `/goal` | Set autonomous goal loop (pushes model up to 150 turns, `goal <objective> [--max=150] \| show \| clear`) | `/goal Implement authentication API` |
| `/coordinate` | Orchestrate tasks through Planning -> Execution -> Verification | `/coordinate list` |
| `/verify` | Run default-fail verification check on code & tests | `/verify` |
| `/spec` | Manage SeedSpec requirements and acceptance criteria | `/spec show` |
| `/skill` | Manage skills, Roslyn tool synthesis, and proposals | `/skill analyze` |
| `/maid`, `/terukirdo` | 1st Class Maid Orchestrator Terukirdo control | `/maid status` |
| `/agent-legion`, `/legion` | Launch slash-locked Terukirdo v6.0 Octa-Ralph parallel multi-agent wave with `TacticalRadio` | `/agent-legion Implement telemetry exporter` |
| `/yolo` | Toggle ROOT YOLO permission mode | `/yolo` |
| `/clear` | Clear terminal console screen | `/clear` |
| `/exit` | Exit CLI application safely | `/exit` |

---

## 🧪 Quality Assurance & Benchmarks

Claude4Net is built under strict enterprise quality verification:

* **Build Integrity**: .NET 10 Release build with `0 Errors, 0 Warnings`.
* **Unit & Integration Suite**: **1,268+ Automated Tests Passing** (`1,268` verified passing automated tests, `0` C# & Node test failures, `0` compiler warnings).
* **Black-Box SDK Verification**: Full compliance verified with official OpenAI .NET, Python, and Node.js SDKs.
* **Security Guardrails**: Strict path-traversal prevention, SSRF filtering, and plaintext egress blocks.

---

## 📄 License

This project is licensed under the [MIT License](LICENSE).
