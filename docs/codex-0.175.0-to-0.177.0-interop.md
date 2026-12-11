# Codex 0.175.0 to 0.177.0 SDK Interop

## Baseline and Scope

- Previous handwritten parity baseline: `0.175.0`.
- Target API and vendored CLI: `0.177.0`, tag `rust-v0.177.0`, commit
  `bc9a4ef2a0554de1e1f8f31733098cf4879efcab`.
- Reviewed both intervening releases and the changed-file list for
  `rust-v0.175.0..rust-v0.177.0`, then inspected changed exec event handling,
  app-server contracts, and corresponding handwritten SDK surfaces.
- This is a same-repository upstream-sync repair for PR #383. Existing local
  tags resolve both baselines; no network git fetch was needed.

## Confirmed Upstream Changes

- Thread start, resume, and fork accept experimental `useSearchMcp`: `true`
  requests MCP search, `false` requests native search, and omission preserves
  routing. Apps availability and managed standalone-search requirements can
  force native routing, including its existing hosted fallback.
- Managed config requirements now report `allowedModelProviders` in addition
  to the exact required provider and provider definitions. An empty allow-list
  permits no inference; it is not equivalent to an absent requirement.
- `codex exec --json` includes optional assistant message phases and emits a
  started/completed spawn-agent pair when a child is first observed. Web-search
  items use `call_id` for the search identifier instead of a second `id` field.
  Exec review rejects output schemas and handles unresolved review targets
  without hanging. The SDK's exec session handles tail persisted rollout JSONL,
  rather than projecting these stdout item envelopes; response-item parsing
  already preserves message phases.
- App-server adds experimental environment attachment during an active turn,
  unique-directory creation, and paginated saved turn metadata. Turns-list
  entries still flatten the turn fields, with optional metadata alongside them.
  Metadata records include steering inputs, inline images, attachments, and
  web searches. Turn history also adds caller-supplied `clientTurnId`.
- MCP status can report the full configured HTTP URL, while elicitation numeric
  limits/defaults preserve JSON numbers instead of forcing floating-point
  conversion. Voice-settings reads accept a spoken-language preference and
  voice options add descriptions, accents, and preview URLs.
- Managed OpenTelemetry exporters can select `gateway`. Approval review now
  defaults to the user. Other changes cover Cloud plugin discovery/mentions,
  conversation switching, Vim bindings, compaction steering, plugin startup,
  instruction-loading timeouts, and inherited sandbox metadata protections.

## SDK Changes

- Add nullable `UseSearchMcp` to thread start/resume/fork options and wire
  parameters, forwarding explicit `false` as well as `true`. Null is omitted.
  Both explicit values require experimental API negotiation, with a
  method-specific error before sending an RPC. No policy checks are weakened;
  the preference does not override server policy or capabilities.
- Project `ConfigRequirements.AllowedModelProviders`, preserving the difference
  between missing/null, an empty list, and a populated list. This reports policy;
  inference enforcement remains the runtime's responsibility.
- Add regression coverage across all three lifecycle methods, both experimental
  negotiation states, and all three search preferences, plus absent, null, empty,
  and populated provider allow-lists.
- Run package synchronization and regenerate from the vendored schemas. The
  bootstrap branch already supplies matching `0.177.0` package and generated
  artifacts, so no additional generated or `Directory.Build.props` edits are
  required. Preserve the API pin and advance integration after validation.

## Validation

- Package synchronization and package version check: `0.177.0`.
- Release upstream generator `generate`: succeeded with no generated changes.
- Focused Release lifecycle, serialization, and config requirements tests:
  59 passed, zero failures.
- `dotnet restore JKToolKit.CodexSDK.sln`: succeeded.
- Release upstream generator `check`: generated output is up to date.
- Release solution build: zero warnings and zero errors.
- `dotnet test JKToolKit.CodexSDK.sln --configuration Release`: 3,919 passed,
  16 skipped, zero failures (.NET 10).
- `git diff --check`: clean.
- No live Cloud, managed gateway, MCP service, or interactive terminal smoke
  tests ran; runtime behavior was reviewed in source, not exercised live.

## Remaining Drift

- Environment attachment, unique-directory creation, metadata pagination, and
  voice-settings additions remain generated/raw protocol interop, not new
  handwritten facades. Use `CallAsync` with the server's actual schema and
  experimental negotiation as applicable. Preserve metadata pagination scope
  and follow continuation cursors even for empty pages.
- Saved metadata and `clientTurnId` remain available through raw turn JSON;
  the flattened turn shape stays compatible with existing handwritten parsing.
  MCP full URLs remain in raw payloads/generated interop; exact elicitation
  numbers remain in raw JSON. Full endpoint URLs may contain sensitive components and should not
  be logged indiscriminately. OpenTelemetry exporter requirements already retain
  raw JSON, including the new `gateway` choice.
- Exec stdout event envelopes are not a new typed SDK stream in this pass.
  Consumers reading stdout directly must handle the new optional phase,
  spawn-agent events, and web-search `call_id`. Rollout and app-server events
  remain the SDK's session/event surfaces.
- Cloud/TUI behavior, login preflight, review lifecycle, MCP compatibility,
  managed exporter authentication, and sandbox protections remain runtime
  responsibilities. No further actionable handwritten drift was confirmed in
  the bounded surfaces reviewed.

## Sources

- [Codex 0.176.0 release notes](https://github.com/openai/codex/releases/tag/rust-v0.176.0).
- [Codex 0.177.0 release notes](https://github.com/openai/codex/releases/tag/rust-v0.177.0).
- Upstream `codex-rs/app-server-protocol/src/protocol/common.rs` and
  `protocol/v2/{account,config,fs,mcp,permissions,thread,turn_metadata}.rs`.
- Upstream `codex-rs/app-server-protocol/src/protocol/thread_history.rs` and
  `codex-rs/app-server/src/request_processors/config_processor.rs`.
- Upstream `codex-rs/exec/src/{exec_events,event_processor_with_jsonl_output,lib}.rs`.
- SDK thread lifecycle wiring/guards, config requirements parsing, raw turn
  parsing, OpenTelemetry requirements parsing, and persisted exec log handling.
