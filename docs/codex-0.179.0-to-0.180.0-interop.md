# Codex CLI 0.179.0 to 0.180.0 SDK Interop

## Confirmed Upstream Changes

- `config/read` accepts optional `excludeOrigins`. When true, the server returns an empty origins map without changing the effective configuration values or the independent layer-stack option.
- `experimentalFeature/list` accepts `names` filtering before pagination and a `compact` response mode. Compact pages leave `data` empty and return ordered `states`: either `[name, stage, enabled, defaultEnabled]` tuples or full feature objects when display text is present. Unknown names are ignored, and empty pages omit `states`.
- Standalone `turn/start` tool output accepts a sender-provided `kind`: `toolResult`, `delegation`, or `automation`. Delegation and automation require string output. History items preserve that classification and whether delivery steered an active turn through `isSteer`.
- Local exec/review gain reasoning effort, verbosity, and reasoning-summary flags; local exec also gains service-tier, approval-reviewer, web-search, and memory-read controls. The runtime follows long-running MCP tasks and reports progress through the existing `item/mcpToolCall/progress` notification.
- Other protocol additions include organization-message requests, assistant-message file environments, and managed OpenTelemetry resource attributes. CLI/TUI changes include context-compaction accounting, concurrent session navigation, and rendering fixes.

## SDK Changes

- Add nullable `ConfigReadOptions.ExcludeOrigins` and forward it through the public wire DTO. Omit an unset value so older callers retain their existing request shape.
- Add feature-list `Names`, `Compact`, and loaded `ThreadId` options. Deduplicate names according to upstream set semantics and forward the pagination cursor unchanged.
- Expose compact results separately as `ExperimentalFeatureListResult.States`, projecting both tuple and full-object rows into existing feature entries while preserving their original raw shape. Keep regular `Data` semantics unchanged and reject malformed tuple shapes or non-boolean enablement values.
- Add the typed `FunctionCallOutputKind` enum and optional `TurnToolOutput.Kind`, preserving omission for legacy detection. Match the upstream pre-send string-output restriction for delegation/automation prompts. Expose history-item classification and steering without changing the existing positional record constructor.
- Regenerate the upstream schema/DTO bundle; generation produces no additional changes beyond the bootstrap PR artifacts. The API pin, submodule tag, and package version already match `0.180.0`.

## Validation

- `python3 scripts/sync-package-version.py` and `--check` verify package `0.180.0`.
- UpstreamGen Release `generate` and `check` verify the vendored schema bundle.
- Focused configuration, feature-catalog, history-item, turn-serialization, and turn-guardrail tests: 197 passed.
- Solution restore and Release build pass with zero warnings/errors. The complete solution test run passes with 3,941 passed and 16 skipped tests.
- The CI test command with `tests/coverage.runsettings`, XPlat coverage collection, and TRX output also passes; the platform coverage report succeeds.
- The first full run hit an unrelated socket-connection timeout in `MessageTransportCoverageTests.WebSocketTransport_ConnectTimeoutIsDistinctFromCallerCancellation`. That test passed in isolation and the unchanged full suite passed on retry; no transport code or timeout thresholds were changed.
- No live authenticated Codex sessions or platform-specific manual UI tests are required for these request/response contract changes.

## Remaining Drift

- Organization-message requests, assistant `fileEnvironment`, and managed OpenTelemetry `resource_attributes` remain available through raw protocol/configuration payloads rather than new handwritten convenience models in this pass.
- New CLI launch controls remain accessible through existing exec additional options or config overrides. Existing model-reasoning overrides continue to use supported `-c model_reasoning_effort=...` configuration; the new `--effort` spelling does not require changing their semantics.
- MCP task execution and polling, automatic approval-review defaults, policy enforcement, compaction, and UI navigation remain runtime-owned behavior. Existing typed MCP progress notifications continue to deliver task status; applications own presentation and clearing progress at item/turn completion.
- No additional actionable drift was identified in the bounded review of changed protocol/exec sources and their corresponding SDK surfaces. This is not a claim that every experimental upstream API has a handwritten SDK wrapper.

## Sources

- [Codex 0.180.0 release notes](https://github.com/openai/codex/releases/tag/rust-v0.180.0) and local `rust-v0.179.0..rust-v0.180.0` changed-file comparison.
- Vendored `codex-rs/app-server-protocol/src/protocol/v2/{config,experimental_feature,item,turn}.rs` and exported TypeScript contracts.
- Vendored `codex-rs/app-server/src/request_processors/turn_processor.rs`, `codex-rs/exec/src/{cli,launch_flags}.rs`, and MCP progress documentation in `codex-rs/app-server/README.md`.
