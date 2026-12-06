# ⚡ Claude4Net

<p align="center">
  <img src="docs/pic/banner.png" alt="Claude4Net Hero Banner" width="100%"/>
</p>

<p align="center">
  <strong>次世代 .NET 10 自律型AIエージェントランタイム＆マルチブレインオーケストレーション基盤</strong><br>
  <em>決定論的ツール実行 • データ漏洩ゼロの安全ガードレール • 汎用OpenAI APIブリッジ • リアルタイムBlazor観測コントロールプレーン • 動的Roslynスキルフォージ</em>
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

## 🌟 なぜ Claude4Net を使うべきなのか？ (Why Claude4Net?)

数多くのAIツールやフレームワークが存在する中、**Claude4Net** は単なるLLMラッパーではなく、**圧倒的な高速性、堅牢なセキュリティ、動的ツール合成、汎用互換性** を極限まで追求した次世代のエンジニアリング基盤です。

```mermaid
mindmap
  root((⚡ Claude4Net))
    🚀 超高速 .NET 10 Native
      Zero Python Dependency
      SIMDベクトル演算＆ロックフリー並行性
      単一軽量バイナリ配布
    🌐 汎用OpenAI API Hub
      Cursor / OpenCode / Hermes 即時連携
      ポート 7836 インプロセスブリッジ
      外部プロキシ不要
    🧠 マルチブレインエコシステム
      アリババコーディングプラン完全対応
      Gemini 4 Carbon / Claude 5.5 / GLM-5.2
      100% オフライン Ollama
    🛠️ 動的スキルフォージ ＆ Roslyn合成器
      インメモリ C# Roslyn リアルタイムコンパイル
      厳格な 5層パストラバーサル防御
      自己進化 ＆ 軌跡マイニング
    🖥️ デュアルインターフェース革新
      Lumen フレームバッファ TUI (標準)
      サイバーネティック Web ダッシュボード :5000
      90日ヒートマップ＆分散トレース
    👑 テルキルドプロトコル v6.0 ＆ 多者間会議スキル
      リスク適応型 Tier 0~3 ルーティング
      構造化された 5段階円卓会議
      Ralph マルチエージェント自律ループ
      9ロールアクターエンジン ＆ TacticalRadio
    🛡️ エンタープライズセキュリティ
      SourceGuard 秘密情報マスキング
      ハーネス vs ランタイムドメイン完全隔離
      1,268件以上の自動テスト合格
```

### 1. 🚀 Pythonオーバーヘッド皆無の極限 .NET 10 ネイティブ性能
* **Zero Python Overhead**: Python系フレームワーク(LangChain, CrewAI, AutoGen等)特有のGILボトルネック、巨大なメモリリーク、仮想環境依存を完全排除。
* **超低遅延**: C# 13のSIMDベクトル化演算とロックフリー非同期ストリーミングにより、ミリ秒単位の極めて高速な応答を実現。
* **単一バイナリ配布**: 依存関係のない1つの実行ファイル(`Claude4Net.Cli.exe`)だけで即座に動作。

### 2. 🌐 インプロセス OpenAI 互換 API ゲートウェイ (`:7836`)
* **あらゆるIDE・ツールと即時連携**: Cursor, OpenCode, Hermes, VS Code, Roo Code, Aider など既存のOpenAI SDK対応ツールからローカルアドレス(`http://127.0.0.1:7836/v1`)でClaude4Netの推論エンジンを呼び出し可能。
* **組み込み軽量ブリッジ**: 外部プロキシなしでCLI内部から安全に稼働。
* **リクエスト単位のステートレス推論強度隔離 (`reasoning_effort`)**: `/v1/chat/completions` で OpenAI 標準の `reasoning_effort` (`low | medium | high | xhigh | max`) をスレッドセーフな `AsyncLocal` `EffortScope` で隔離処理し、グローバル CLI 状態を汚染せず全 `:7836` HTTP リクエストを完全にステートレスに維持。

### 3. 🧠 アリババコーディングプラン (Alibaba Coding Plan) ＆ 6大LLMネイティブ対応
* **2026年最新 Alibaba Coding Plan 公式対応**: `qwen3.8-max`, `qwen3.7-plus`, `qwen3.6-flash`, `wan2.7-image`, `happyhorse-1.1`, `deepseek-v4-pro`, `glm-5.2` を標準搭載。
* **ベンダーロックイン排除**: Google Gemini 4 Carbon / Neon / Hydrogen, Anthropic Claude Opus/Sonnet 5.5, Zhipu GLM-5.2, ローカル Ollama をコマンド1つ(`/model`)で自由自在に切り替え可能。
* **フルスタック推論強度制御 (`--effort` / `/effort`) ＆ Extended Thinking**: スレッドセーフな `EffortScope` (`low | medium | high | xhigh | max`) により、ネイティブ `agy --effort`、Gemini `thinkingLevel` と拡張 `maxOutputTokens` (最大 `65,536`)、Anthropic Extended Thinking (`budget_tokens` および `tool_use` ターン間の `thinking_delta`・`signature_delta` 完全保持) を統合制御。
* **ハイブリッド Antigravity `--conversation <id>` デルタセッション**: ステートフルな CLI およびサブエージェントターンでは `conversation_id` を自動捕捉し `agy --conversation <id>` による軽量デルタプロンプトで再開 (コールドブートストラップ自動フォールバック付き) する一方、`:7836` HTTP リクエストは厳格なステートレス動作を維持。

### 4. 🛠️ 動的 Roslyn スキルフォージ ＆ 自己進化 (`/skills`)
* **インメモリ C# Roslyn リアルタイムコンパイル**: サーバー再起動なしで C# ツールコードと Markdown エージェントスキルを実行時に動的合成・コンパイル・ホットリロード。
* **5層深層パストラバーサル防御**: ホワイトリスト正規表現 `^[a-zA-Z0-9_-]+$`, OS非依存のチルダ(`~`)展開, `Path.GetFullPath` 正規化, ベースパス逸脱検証(`StartsWith`), 危険拡張子遮断(`.exe`, `.dll`, `.bat`, `.cmd`, `.sh`)。
* **ハーネス vs ランタイムドメイン隔離**: 開発者メタハーネス(`.agents/`)とアプリケーション実行時ストレージ(`.claude4net/skills/`)を厳格に分離。

### 5. 🖥️ デュアルインターフェース: Lumen TUI + Webテレメトリ管理画面 (`:5000`)
* **Lumen Interactive TUI (標準モード)**: 会話履歴とプロンプト入力欄を分離したフレームバッファ分割ビュー、リアルタイム思考(Thought)ストリーム、インラインセキュリティ承認ダイアログ。
* **TeruTeruPandas リアルタイム管理画面**: 90日GitHub風トークン活動ヒートマップ、時間帯別トークン消費分析、分散トレース(Distributed Tracing)ウォーターフォール、双方向リアルタイム承認キュー。

### 6. 👑 テルキルドプロトコル v6.0 ＆ 多者間会議スキル (`multi-agent-conference`)
* **多者間エージェント円卓会議スキル**: 複数モデル(Claude Opus 5.5 巨視的設計 ➔ Claude Sonnet 5.5 精密実装 ➔ Gemini 4 Carbon / Hydrogen XHigh 敵対的レッドチーム監査 ➔ Gemini 4 Hydrogen 最終管制)間の 5段階討議により、欠陥のない合意書(ADR)を自動導出。
* **9ロール・マルチターンアクターエンジン ＆ `TacticalRadio` (`/agent-legion`)**: インプロセス 9ロール Zero-Tax サブエージェントエンジン (`Legion-Commander` は `/agent-legion`・`/legion` スラッシュ限定、書き込みツールは `AGY-Worker`・`Legion-Worker` のみに厳格制限)、アクター別独立 `ILLMProvider` (`model="inherit"`)、`MaxTurns` マルチターンツールループ、Rework ハンドル再利用 (`SessionProvider`)、および `SharedContextBlackboard` 上のロックフリー `#seq` `TacticalRadio` を搭載。
* **バイナリ内蔵プロトコル v6.0 マニフェスト (`<EmbeddedResource>`)**: 全 1,912 行の `Terukirdo_Protocol_v6.0.md` 仕様書を `Claude4Net.SDK.dll` に直接コンパイル (`AppContext.BaseDirectory` オーバーライド探索対応) し、外部 `.md` ファイル不要の単体・単一ファイル配布を実現。
* **Adaptive Risk Tiers (Tier 0~3)**: 作業リスクに応じて Companion から First Reviewer, Tech Expert, Final Controller までの検証フローを動的に統制。
* **Default-Fail 自動検証ゲート (`!verify`)**: コード修正時に `dotnet build` と `dotnet test` を読み取り専用サンドボックスで自動実行。

### 7. 🛡️ 堅牢なセキュリティガードレール ＆ 1,268件以上のテスト合格
* **SourceGuard ＆ パス隔離**: APIキーやパスワードの自動マスキング、ワークスペース外アクセスの完全防止。
* **シミュレーションモード (`/plan`)**: 変更を適用する前にドライランで事前シミュレーション。
* **完全な検証済み品質**: **1,268 件以上のユニット・統合テスト合格** (`1,268` 件の検証済み自動テスト全合格、C# および Node テスト失敗 `0`件、コンパイラ警告 `0`件)。

---

## 📖 概要 (Overview)

**Claude4Net** は、**.NET 10** と **C# 13** をベースに構築されたエンタープライズグレードの高性能自律型AIエージェントランタイムおよび**汎用マルチLLMオーケストレーター**です。

イベントソーシングCQRSアーキテクチャ、厳格なサンドボックスセキュリティ、ネイティブ Stdio MCP、TeruTeruPandas リアルタイムダッシュボード、そして **OpenCode / Hermes / Cursor / Roo Code** のための組み込み **OpenAI互換APIサーバー** を一体型で提供します。

> [!TIP]
> **完全オフライン＆データ漏洩ゼロ**: Claude4Netはローカルの **Ollama** モデルと即座に連携し、外部ネットワーク接続のない環境でも完全なペアプログラミングと自律コーディングを実現します。

---

## ✨ 主な機能 (Key Highlights)

| 機能 | 説明 | コアバリュー |
| :--- | :--- | :--- |
| 🌐 **汎用 OpenAI API ブリッジ** | ステートレスなリクエスト単位 `reasoning_effort` (`low..max`) 対応の標準 REST エンドポイント (`:7836`) | OpenCode, Hermes, Cursor, Roo Code から深層推論モデルを即時利用 |
| 🧠 **アリババ ＆ マルチプロバイダー** | アリババコーディングプラン (Qwen 3.8/Wan/HappyHorse), Claude, Gemini, GLM, Ollama | `/model`・`/effort`・`/login` による 1秒ホットスワップ |
| ⚡ **フルスタック推論強度 ＆ デルタセッション** | `EffortScope` (`low..max`), Gemini `thinkingLevel` (`65,536` トークン), Claude Extended Thinking ＆ `agy --conversation <id>` デルタ再開 | 署名欠損ゼロの深層推論制御と低トークンでのセッション継続 |
| 🎭 **9ロールアクターエンジン ＆ TacticalRadio** | テルキルド v6.0 9ロールサブエージェント (`/agent-legion` スラッシュ限定)、独立 `model="inherit"` プロバイダー、`SessionProvider` 再利用 ＆ `#seq` 無線網 | 厳格な書き込み隔離を備えた Zero-Tax 並列マルチターン統制 |
| 🛠️ **動的スキルフォージ ＆ Roslyn** | インメモリ C# ツール合成、5層パスセキュリティ、Web管理 (`:5000/skills`) | サーバー再起動不要の無限拡張性 |
| 🏛️ **多者間エージェント円卓会議** | 5段階多者間討議プロトコル (Claude 5.5, Gemini 4 Carbon, Hydrogen) | 欠陥ゼロのアーキテクチャ合意 ＆ ADR自動生成 |
| 🎯 **自律目標達成ループ** | 自己修復エンジンを備えた目標駆動型自律開発ループ (`!goal`, `!coordinate`) | 無人多段階ソフトウェア開発 ＆ 自動検証 |
| 🛡️ **堅牢なセキュリティガードレール** | 厳格なパス閉じ込め、破壊的コマンドの事前遮断、SourceGuard マスキング | 完璧なエンタープライズデータ保護 |
| 🔌 **ネイティブプロトコル対応** | Stdio MCP (Model Context Protocol) および LSP (Language Server Protocol) | 標準化されたツールエコシステム ＆ コードインテリジェンス |
| 📊 **リアルタイム Blazor 監視画面** | SignalR ストリーミング対応の ASP.NET Core ＆ Blazor WebAssembly ダッシュボード | 90日活動ヒートマップ、リアルタイムトークン指標、分散トレース |
| 🩺 **自己修復ループ (Self-Healing)** | エラー自動分類器、意味論的自己反省、テスト駆動型自動パッチ | 自律診断 ＆ TDDベースの自動欠陥修正 |
| 💾 **イベントソーシング永続化** | 全実行軌跡の保存、スナップショット巻き戻し ＆ 再生機能 | 100% 決定論的再現性 ＆ 監査証跡 |

---

## 🏛️ システムアーキテクチャ

<p align="center">
  <img src="docs/pic/api_hub.png" alt="Claude4Net AI Architecture & Hub" width="100%"/>
</p>

```mermaid
flowchart TB
    subgraph Client_Layer ["🌐 クライアント ＆ 開発者インターフェース"]
        CLI_TUI["💻 Lumen 対話型ターミナル (Frame-Buffer TUI)"]
        BLAZOR_DASH["📊 Blazor WebAssembly 監視画面 (:5000)"]
        OPENCODE["⚡ OpenCode CLI / IDE"]
        HERMES["🤖 Hermes AI Agent"]
        CURSOR["📝 Cursor / VS Code / Roo Code"]
    end

    subgraph Server_Layer ["🚀 Claude4Net API ブリッジ ＆ ランタイムコア (:7836)"]
        API_ROUTER["🔀 Minimal API ルートディスパッチャー (/v1/*)"]
        AUTH_GATE["🔐 Bearer ＆ API Key セキュリティゲートウェイ"]
        STREAM_ENG["⚡ Chunked SSE ＆ Stdin ストリームパイプライン"]
        AGENT_LOOP["🔄 AgentLoop (自律実行エンジン)"]
        ACTOR_ENG["🎭 9ロール SubagentActorEngine ＆ 戦術無線網 (TacticalRadio)"]
        SKILL_FORGE["🛠️ SkillForgeEngine ＆ Roslyn コンパイラ"]
        APPROVAL["🛡️ サンドボックスパス閉じ込め ＆ 承認ガードレール"]
        EVENT_STORE["💾 CQRS EventStore ＆ リアルタイムテレメトリ"]
    end

    subgraph Provider_Layer ["🧠 マルチブレインプロバイダーハブ (LLM Providers)"]
        PROV_REG["ProviderRegistry & Factory"]
        ALIBABA_PLAN["Alibaba Coding Plan (Qwen 3.8 Max / Wan 2.7 / HappyHorse / DeepSeek-V4)"]
        AGY_THINK["Google Antigravity Thinking Engine (Gemini 4 Carbon / Neon / Hydrogen / Claude 5.5)"]
        GEMINI_NATIVE["Google Gemini Official API (Gemini 4 Carbon / Neon / Hydrogen)"]
        ANTHROPIC_NATIVE["Anthropic Official API (Claude Opus 5.5 / Sonnet 5.5)"]
        GLM_NATIVE["Zhipu GLM-5.2 / GLM-4 Official API"]
        OLLAMA_LOCAL["Local Ollama Engine (Qwen2.5-Coder / Llama 3.3 / DeepSeek-R1)"]
    end

    subgraph Tool_Layer ["🛠️ ツールオーケストレーション ＆ プロトコル層"]
        TOOL_ORCH["⚙️ ToolOrchestrator"]
        FILES["📁 安全なファイル I/O (Read / Write / Edit)"]
        SHELL["⚡ シェルコマンド実行 (Bash / PowerShell)"]
        MCP_STDIO["🔌 Stdio MCP クライアント"]
        LSP_CLIENT["🔎 Language Server LSP クライアント"]
        SKILL_STORAGE["📂 .claude4net/skills/ (ローカル ＆ グローバルストレージ)"]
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

## 🛠️ 動的 Roslyn スキルフォージ ＆ ドメイン隔離アーキテクチャ

Claude4Netは開発者メタハーネスと実行時データ領域の間で**厳格なドメイン境界分離**を徹底しています。

```text
├── [開発者メタハーネス] (Antigravity CLI / Terukirdo 専用)
│   ├── .agents/skills/              <-- オーケストレーター メタスキル
│   └── .agents/rules/               <-- 安全規約 ＆ プロトコル規定
│
└── [Claude4Net 実行時ストレージ] (アプリケーション実行時専用)
    ├── <Workspace>/.claude4net/skills/   <-- ローカルプロジェクト動的スキル
    ├── ~/.claude4net/skills/             <-- ユーザー全体動的スキル
    └── <Workspace>/.claude4net/state/    <-- セッションDB ＆ テレメトリ
```

### 5層深層パストラバーサル防御 (`Claude4NetPathValidator`)
1. **識別子正規表現ホワイトリスト**: `^[a-zA-Z0-9_-]+$` (空白、記号、`../` の流入を完全遮断)。
2. **OS非依存のチルダ展開**: `~` を `Environment.SpecialFolder.UserProfile` に明示的変換。
3. **パス標準正規化**: `Path.GetFullPath` による標準化とシンボリックリンク解決。
4. **ベースパス包含検証**: `combinedPath.StartsWith(basePathWithSeparator)`.
5. **危険実行ファイル遮断**: `.exe`, `.dll`, `.bat`, `.cmd`, `.sh` の保存を禁止。

---

## 🏛️ 多者間エージェント円卓会議プロトコル (`multi-agent-conference`)

複雑なシステムトレードオフが生じた場合、Claude4Netは専門モデル間の 5段階円卓会議を自動始動します。

```text
[Stage 1: 議題 ＆ 制約事項フレーミング]
       │
       ▼
[Stage 2: 専門領域別独立提案の発題 (Round 1)]
       │ (Claude Opus 5.5 首席アーキテクト + Claude Sonnet 5.5 実装エンジニア)
       ▼
[Stage 3: 敵対的交差批判 ＆ 欠陥攻撃 (Round 2)]
       │ (Gemini 4 Carbon / Hydrogen XHigh 敵対的レッドチーム侵入監査)
       ▼
[Stage 4: 葛藤調停 ＆ 統合合意書(ADR)作成 (Round 3)]
       │ (テルキルド主宰官が統合アーキテクチャ決定書を策定)
       ▼
[Stage 5: ご主人様への決裁上程 ＆ 実行委任]
       │ (Gemini 4 Hydrogen 最終検証ゲート審査 -> ご主人様承認)
       ▼
[implement-feature による即時実装着手]
```

---

## 🖥️ UI ＆ ダッシュボード観測性

<p align="center">
  <img src="docs/pic/dashboard_tui.png" alt="Claude4Net Split-View TUI & Dashboard" width="100%"/>
</p>

* **Lumen Interactive TUI (標準モード)**: 会話領域と入力欄が分離された上下分割ビュー、リアルタイム思考セル、キーボードナビゲーション (`ESC`, `Ctrl+L`, `Ctrl+C`, `PgUp/PgDn`)。
* **Blazor Web Dashboard (`:5000`)**: 動的スキルフォージ(`/skills`), 90日活動ヒートマップ、24時間トークン消費分析、分散トレース(Distributed Tracing)ウォーターフォール、双方向リアルタイムセキュリティ承認キュー(`/approvals`)。

---

## 🤖 対応 LLM モデルラインナップ

| プロバイダー接頭辞 | 対応モデル (2026年最新) | プロトコル / 転送方式 | 主な特徴 |
| :--- | :--- | :--- | :--- |
| **`qwen/*`**, **`alibaba/*`** | `qwen3.8-max`, `qwen3.7-plus`, `qwen3.6-flash`, `deepseek-v4-pro`, `glm-5.2` | Alibaba Coding Plan API (SSE) | アリババクラウド公式コーディングプラン、マルチモーダル＆深層推論 |
| **`antigravity/*`** | `gemini-4-carbon-high`, `gemini-4-neon-high`, `gemini-4-hydrogen-high`, `gemini-pro-orchestrator`, `claude-opus-5-5-high`, `claude-sonnet-5-5-high` | サブプロセス Stdin IPC ストリーム | Antigravity CLI v1.5.23 公式20スラッグ、`--effort` ＆ `--conversation <id>` デルタセッション |
| **`google/*`** | `gemini-4-carbon-high`, `gemini-4-neon-high`, `gemini-4-hydrogen-high`, `gemini-3.5-flash-lite`, `gemini-2.5-pro` | Google 公式 REST API (SSE) | 2M Carbon コンテキスト、`thinkingLevel` + 拡張 `maxOutputTokens` (`65,536`)、超高速マルチモーダル推論 |
| **`anthropic/*`** | `claude-opus-5-5-high`, `claude-sonnet-5-5-high`, `claude-3-5-sonnet-20241022`, `claude-3-5-haiku-20241022` | Anthropic 公式 REST API | Claude 5.5 Extended Thinking (`budget_tokens` + `signature_delta` 保持)、堅牢なツール呼び出し |
| **`glm/*`** | `glm-5.2`, `glm-4-plus`, `glm-4-flash`, `glm-4-air` | Zhipu Open REST API | 高並行処理、多段階エージェント推論、堅牢なツール実行 |
| **`ollama/*`** | `qwen2.5-coder`, `llama3.3`, `deepseek-r1` | Local Ollama REST API | 100% オフライン、ローカル GPU 加速、データ漏洩ゼロ |
| **`openai/*`** | 任意の互換エンドポイント (DeepSeek, Groq, vLLM, LocalAI) | OpenAI Chat Completions REST | 汎用互換性、カスタム Base URL 対応 |

---

## 🚀 クイックスタート (Quick Start)

### 1. 前提条件
* [.NET 10 SDK](https://dotnet.microsoft.com/download) (10.0 以上)
* (任意) オフラインローカル実行用の [Ollama](https://ollama.ai/)

### 2. ビルドおよびテスト
```bash
# 1. リポジトリのクローン
git clone https://github.com/Terkiss/Claude4Net.git
cd Claude4Net

# 2. Releaseビルド
dotnet build Claude4Net.slnx -c Release

# 3. 全テストの実行 (1,268+ 合格)
dotnet test
```

---

## 💻 実行モード

### モード A: Lumen 対話型 TUI モード (標準)
```bash
dotnet run --project Claude4Net.Cli

# 任意: 推論強度ティアを明示指定して起動 (low|medium|high|xhigh|max)
dotnet run --project Claude4Net.Cli -- --effort xhigh
```

### モード B: Web 監視ダッシュボードの起動
```bash
dotnet run --project Claude4Net.Dashboard
```
> ブラウザで [http://localhost:5000](http://localhost:5000) にアクセス

### モード C: OpenAI 互換 API サーバーの起動
```bash
dotnet run --project Claude4Net.Cli -- --api on --api-port 7836 --api-key-env OPENAI_API_KEY
```
> または対話型ターミナル内で: `/api on 7836`

---

## 🔌 外部ツール連携ガイド (OpenCode ＆ Hermes)

Claude4Netは標準 OpenAI REST API エンドポイント(`http://127.0.0.1:7836/v1`)を提供します。

### 1. OpenCode (`opencode.json`) 設定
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

### 2. Hermes ＆ Cursor / Roo Code 設定
* **API Base URL**: `http://127.0.0.1:7836/v1`
* **API Key**: 任意の文字列または設定済み環境変数
* **Model ID**: `antigravity/gemini-4-carbon-high`, `antigravity/claude-sonnet-5-5-high` または `qwen/qwen3.8-max`
* **Reasoning Effort (`reasoning_effort`)**: `/v1/chat/completions` リクエストで `"reasoning_effort": "xhigh"` (`low | medium | high | xhigh | max`) 指定に対応 (リクエスト単位のステートレス `EffortScope` 隔離)

### 3. OpenAI 互換画像生成＆編集 API (`/v1/images/*`)
* **画像生成 (Text-to-Image / Img2Img)**: `POST http://127.0.0.1:7836/v1/images/generations`
  * JSON ペイロード: `{"prompt": "...", "model": "antigravity/generate_image", "response_format": "url", "image": "data:image/png;base64,..."}`
* **画像編集＆複数参照画像合成 (Multipart Reference Upload)**: `POST http://127.0.0.1:7836/v1/images/edits`
  * 添付画像（最大3枚）を Antigravity CLI のネイティブ `generate_image(ImagePaths)` ツールへ転送し、参照生成/編集を実行。
* **ローカル静的ファイル配信**: `GET http://127.0.0.1:7836/v1/files/images/{id}.png` (5層パス監禁検証済み)

---

## ⌨️ コマンド一覧表 (Command Cheat Sheet)

| コマンド | 説明 | 例 |
| :--- | :--- | :--- |
| `/help` | コマンドの使い方とヘルプを表示 | `/help` |
| `/login` | プロバイダー API キーの登録・保存 (`qwen`, `alibaba`, `gemini`, `claude`, `glm`, `ollama`) | `/login qwen sk-...` |
| `/model` | アクティブな LLM モデルの参照・変更 | `/model qwen3.8-max` |
| `/effort` | アクティブな推論強度ティアの設定・確認 (`low\|medium\|high\|xhigh\|max`) | `/effort xhigh` |
| `/usage` | トークン消費量、費用、コンテキスト容量のリアルタイム確認 | `/usage` |
| `/api` | インプロセス OpenAI API サーバーの制御 | `/api on 7836` |
| `/doctor` | システムおよびプロバイダーの総合診断を実行 | `/doctor` |
| `/audit` | 直近のセキュリティ監査ログを表示 | `/audit` |
| `/plan` | Plan/Dry-Run シミュレーションモードの切り替え | `/plan` |
| `/setworkspace` | 作業ディレクトリのパスを設定 | `/setworkspace D:\Projects\App` |
| `/goal` | 自律目標達成ループの設定 (最大150ターン完遂推進, `goal <目標> [--max=150] \| show \| clear`) | `/goal 認証APIの実装` |
| `/coordinate` | タスク分解および企画・実行・検証の調整 | `/coordinate list` |
| `/verify` | コードおよびテストの自動検証を実行 | `/verify` |
| `/spec` | SeedSpec 仕様書および受入基準の管理 | `/spec show` |
| `/skill` | 動的スキルフォージおよび Roslyn ツールの管理 | `/skill analyze` |
| `/maid`, `/terukirdo` | 1級メイドオーケストレーター テルキルドの制御 | `/maid status` |
| `/agent-legion`, `/legion` | スラッシュ限定のテルキルド v6.0 Octa-Ralph 並列マルチエージェントウェーブ＆`TacticalRadio`を起動 | `/agent-legion Implement telemetry exporter` |
| `/yolo` | ROOT YOLO 権限モードの切り替え | `/yolo` |
| `/clear` | ターミナルコンソール画面のクリア | `/clear` |
| `/exit` | CLI の安全な終了 | `/exit` |

---

## 🧪 品質保証 ＆ ベンチマーク

* **ビルド品質**: .NET 10 Release ビルド `0 Errors, 0 Warnings`.
* **ユニット・統合テスト**: **1,268 件以上の自動テスト合格** (`1,268` 件の検証済み自動テスト全合格、C# および Node テスト失敗 `0`件、コンパイラ警告 `0`件).
* **ブラックボックス SDK 検証**: 公式 OpenAI .NET, Python, Node.js SDK 100% 互換性確認済み.
* **セキュリティガードレール**: パストラバーサル防止、SSRF 遮断、平文流出防止 100% 実装.

---

## 📄 ライセンス (License)

本プロジェクトは [MIT ライセンス](LICENSE) に基づいて配布されます。
