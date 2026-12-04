# Codex CLI 0.173.0 → 0.174.0 SDK Interop

This bounded pass compares `rust-v0.173.0` to `rust-v0.174.0`.
The API pin and vendored submodule already match
`2d42293d1d32079068f1e4ed8aa70fdbf146ec01`. Upstream-sync PR #369
supplies the generated schema/DTO changes, runtime lock, and package version.
This pass completes the integration baseline without changing the API pin.

## Confirmed Upstream Changes

- `mcpServerStatus/list` accepts optional `connectorId`. The server matches
  tool metadata `_meta.connector_id` or `_meta.connectorId`, filtering tools
  rather than servers: selected servers with no matching tools remain in the
  page. Unlike `environmentId`, this filter does not require `threadId` or
  `serverName`.
- `mcpServer/startupStatus/updated` adds optional nullable `durationMs`, an
  unsigned 64-bit measurement of startup time. Older servers omit it.
- Agent-message moderation adds `promptWellbeingResults`, containing an input
  item ID, labels, and scores. Image generation history retains per-image
  metadata. Hook metadata clarifies that only command hooks may disable
  additional-context spilling with zero or exceed the 10,000-token MCP ceiling.
- Exec honors configured approvals for new sessions and inherits saved approval
  policy and reviewer on resume/fork unless explicitly overridden. Requests
  requiring interactive human approval are declined with a warning rather
  than silently changing the policy. Remote exec documents that explicit model
  and reasoning-effort overrides persist on the remote thread.
- Additional upstream protocol work includes account voice settings,
  structured-content/error dynamic-tool replies, saved-side-chat deletion,
  and supplied-call Guardian reviews. Multi-agent V3 is still exposed as V2
  in the app-server model-discovery union. Cloud launch/resume, reasoning-summary
  selection, command-center changes, and terminal rendering are CLI features.

## SDK Changes

- Add `McpServerStatusListOptions.ConnectorId` and the matching handwritten wire
  parameter, forwarding the value unchanged through `ListMcpServerStatusAsync`.
  Filtering stays server-side; the SDK preserves entries with empty tool lists
  and does not impose registration-scope prerequisites on the connector filter.
- Add `McpServerStartupStatusUpdatedNotification.DurationMs` as `ulong?`,
  preserving zero and the full upstream unsigned range without changing the
  existing notification constructor. Missing/null measurements remain null.
  Invalid numeric ranges, fractions, and non-number values fall back to
  `UnknownNotification`, preserving the raw payload rather than coercing it.
- Add regression coverage for wrapper forwarding, `connectorId` wire spelling,
  filter use without thread/server scope, empty tool lists, duration boundaries,
  older-server compatibility, and malformed duration payloads.
- Regenerate against the vendored schemas; output already matches the bootstrap
  PR. Package synchronization preserves the existing `0.174.0` package version;
  no `Directory.Build.props` repair is necessary. Advance `integration` to
  `0.174.0` after the validated handwritten pass.

## Validation

- `python3 scripts/sync-package-version.py --check` and synchronization: 0.174.0.
- Release upstream generator `generate` and `check`: generated output up to date.
- Focused Release MCP, notification-contract, and process-argument tests:
  116 passed, zero failures.
- `dotnet restore JKToolKit.CodexSDK.sln` and Release solution build:
  zero warnings and zero errors.
- `dotnet test JKToolKit.CodexSDK.sln --configuration Release`:
  3,887 passed, 16 skipped, zero failures (.NET 10).
- `git diff --check`.
- No live provider, interactive approval, Cloud, or TUI smoke tests were run.
  Runtime behavior was reviewed in source, not exercised against live services.

## Remaining Drift

- Wellbeing results remain available through generated moderation DTOs and raw
  thread-item JSON, rather than a new handwritten moderation projection.
  Per-image generation metadata similarly remains raw thread-item interop.
- Voice settings, extended dynamic-tool results, side-chat deletion, realtime
  voice-selection changes, and Guardian review extensions do not gain new
  handwritten facades in this pass. Raw `CallAsync` interop must follow the
  actual server's schema, capability negotiation, and experimental API gates;
  not every source-level experimental contract is in the published schema.
- Exec delegates approval inheritance, enforcement, and noninteractive declines
  to the CLI. Existing SDK argument construction does not force an approval
  policy. Its explicit working directory still overrides saved cwd as documented
  in the prior pass. No approval or permission validation was relaxed.
- Hook spilling, MCP connection/startup lifecycle, read-only resume enforcement,
  Cloud environment selection, multi-agent runtime changes, and terminal UI
  behavior remain server/CLI responsibilities. No further actionable drift was
  confirmed in the inspected handwritten surfaces; this is not exhaustive typed
  coverage of experimental upstream features.

## Upstream Sources

- [0.174.0 release notes](https://github.com/openai/codex/releases/tag/rust-v0.174.0).
- [Exact source comparison](https://github.com/openai/codex/compare/rust-v0.173.0...rust-v0.174.0),
  starting with its changed-path list before inspecting relevant SDK surfaces.
- Vendored `codex-rs/app-server-protocol/src/protocol/v2/{account,config,item,mcp,model,plugin,realtime,thread}.rs`
  and `codex-rs/app-server-protocol/src/protocol/{common,thread_history,thread_history_projection}.rs`.
- Vendored `codex-rs/app-server/tests/suite/v2/mcp_server_status.rs`,
  `codex-rs/exec/src/{cli,lib}.rs`, and
  `codex-rs/protocol/src/{items,legacy_events}.rs`.
