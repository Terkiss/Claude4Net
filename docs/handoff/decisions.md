# Decisions

현재 유효하지만 아직 domain docs로 옮기지 않았거나, 다음 작업에서 바로 참고해야 하는 확정 결정만 기록한다. 이 문서는 영구 결정 로그가 아니라 rolling snapshot이다.

## Active Decisions

### Decision: Terukirdo Protocol v6.0 `<EmbeddedResource>` Binary Bundling & `AppContext.BaseDirectory` Resolution

- Status: active
- Target doc: `docs/V2_Architecture_Spec.md`
- Insert section: Terukirdo Protocol Resolver & Standalone Deployment
- Related doc: `docs/specs/protocol_v6_embedded_resource.spec.md`
- Reason: Guarantee standalone and `PublishSingleFile=true` builds carry the complete 1,912-line `Terukirdo_Protocol_v6.0.md` specification inside `Claude4Net.SDK.dll` without external `.md` files while supporting drop-in protocol and `AGENTS.md` overrides in `AppContext.BaseDirectory`.

#### Content

- `확정 결정:` 선택지 A — `<EmbeddedResource>` 바이너리 내장 + `AppContext.BaseDirectory` 탐색: Embed `..\Terukirdo_Protocol_v6.0.md` into `Claude4Net.SDK.dll` under logical manifest name `Claude4Net.SDK.Terukirdo_Protocol_v6.0.md`, cache UTF-8 manifest loading via `Lazy<string>` (`GetEmbeddedProtocolText()` with graceful fallback to `EmbeddedProtocolV60`), and scan `root -> root/docs -> AppContext.BaseDirectory[/protocols] -> ~/.claude4net[/protocols]` (plus `root/AGENTS.md -> AppContext.BaseDirectory/AGENTS.md -> ~/.claude4net/AGENTS.md`) with `Path.GetFullPath` deduplication.

### Decision: Full-Stack EffortLevel (`low|medium|high|xhigh|max`), `EffortScope` & Extended Thinking

- Status: active
- Target doc: `docs/V2_Architecture_Spec.md`
- Insert section: Provider & Reasoning Control
- Related doc: `docs/specs/claude4net_v3_1_runtime_modernization.spec.md`
- Reason: Connect CLI `--effort`, interactive `/effort`, and concurrent `:7836` HTTP `reasoning_effort` requests end-to-end across Antigravity CLI, Gemini REST, and Anthropic Claude REST without static state races.

#### Content

- `확정 결정:` Standardize reasoning effort on `low`, `medium`, `high`, `xhigh`, and `max` (`auto`/`clear` resets explicit override to `null`), resolve priority via `EffortScope.Current` (`AsyncLocal<string?>`) `??` `AppState.ActiveEffort` `??` model suffix, forward `--effort` to `agy`, scale `GeminiProvider` `thinkingLevel` and `maxOutputTokens` (`8192`–`65536`), enable Anthropic Extended Thinking (`budget_tokens` `2048`–`32000`, `max_tokens = budget_tokens + 8192`, `thinking_delta` + `signature_delta` preservation) on thinking-capable Claude models, and isolate `:7836` `reasoning_effort` strictly within `EffortScope.Begin(request.ReasoningEffort)`.

### Decision: Hybrid AGY `--conversation` Delta Session & Zero-Duplication Handler Facade

- Status: active
- Target doc: `docs/V2_Architecture_Spec.md`
- Insert section: CLI Session & Command Architecture
- Related doc: `docs/specs/claude4net_v3_1_runtime_modernization.spec.md`
- Reason: Eliminate $O(N^2)$ full-history re-serialization in stateful AGY CLI sessions and remove ~2,300 lines of duplicated handler implementations across `Claude4Net.Commands` and `Claude4Net.Runtime`.

#### Content

- `확정 결정:` Keep `:7836` API mode (`EmptyToolRegistry`) 100% stateless in `GeminiCliProvider`, capture `conversation_id` from `stream-json` on Turn 1 in stateful CLI/subagent mode to send compact delta prompts with `--conversation <id>` on Turn 2+ (with automatic cold-bootstrap fallback on non-zero exit or `SetHistory`), and consolidate the 6 shared command handler classes in `Claude4Net.Runtime.Handlers` with 1-line thin forwarding wrappers in `Claude4Net.Commands.Handlers` (`SystemCommands.HandleHelp` retained in `Commands`).

### Decision: Terukirdo v6.0 9-Role Multi-Turn Actor Engine, Slash-Lock & Tactical Radio

- Status: active
- Target doc: `docs/V2_Architecture_Spec.md`
- Insert section: Decentralized Subagent Actor Runtime
- Related doc: `docs/specs/claude4net_v3_1_runtime_modernization.spec.md`
- Reason: Fix singleton provider history contamination and 1-turn termination in `SubagentTool`/`WorkerAgentTask`, and align in-process subagent roles, `/agent-legion` slash locking, and `#seq` Tactical Radio with Terukirdo Protocol `v6.0`.

#### Content

- `확정 결정:` Expand `SubagentRolePresets` to all 9 Terukirdo `v6.0` roles (`IsReadOnly == false` strictly confined to `AGY-Worker` and `Legion-Worker`), enforce `LegionExecutionScope` (`/agent-legion` and `/legion` slash-only lock) on `Legion-Commander`, resolve `inherit` dynamically from `AppState`, allocate child providers via `ProviderRegistry.CreateIsolatedProvider` bound to `SubagentActor.SessionProvider` for multi-turn (`MaxTurns`) tool loops and Rework handle reuse, and coordinate squads via lock-free `#seq` `TacticalRadio` on `SharedContextBlackboard`.

## Rules

- 사용자 발화나 합의로 확정된 결정만 기록한다.
- 추정이나 질문은 이 문서에 쓰지 않는다.
- 순수 제안은 `docs/handoff/next-actions.md` 또는 `docs/handoff/open-questions.md`에 둔다.
- `active`: 다음 작업에서 바로 참고해야 하는 확정 결정.
- `pending-domain-insert`: domain docs로 옮길 후보지만 아직 이동 승인이 없는 확정 결정.
- `approved-to-move`: 사용자가 domain docs 반영을 승인한 확정 결정.
- `moved` 또는 `superseded`: 오래 남기지 않고 정리 대상이다.
- Domain docs로 옮길 후보는 `Target doc`, `Insert section`, `Content`를 포함한다.
- Domain docs로 옮긴 뒤에는 항목을 제거하거나 필요한 경우 짧은 링크만 남긴다.
- High-risk 결정은 작아 보여도 갱신 필요성을 보고하고 사용자 요청 또는 승인 후 기록한다.
