# Codex CLI 0.171.0 → 0.173.0 SDK Interop

This bounded pass compares `rust-v0.171.0` to `rust-v0.173.0`, including
0.172.0. The API marker and vendored submodule already match
`fcff6f6317b59220fa4a928b10c8f75cc706960d`. The same-repository upstream-sync
PR already supplies the 0.173.0 schemas, DTOs, runtime lock, and package version.
This pass completes the handwritten integration baseline without changing the
API pin or package version.

## Confirmed Upstream Changes

- Exec resume now restores saved sandbox permissions, cwd, and workspace roots
  unless explicitly overridden. App-server thread cwd, runtime workspace roots,
  and sandbox writable roots preserve paths across client/server operating
  systems. Their published schema representation remains a string.
- Model discovery adds `availableAccessPrograms.daybreakAvailability`, with
  `available`, `enrollmentRequired`, `unavailableForModel`, and `default` values.
  Thread creation and thread payloads add experimental
  `daybreakProgramPropagationEnrolled` state.
- `fs/getMetadata` adds optional nullable `sizeBytes`, an upstream `u64` for
  regular files. `fs/readFile` serializes base64 directly from bytes on the
  server; its response still contains the same `dataBase64` string.
- Bedrock setup and login accept optional `providerId` to choose Mantle or
  Runtime. Gateway OAuth login adds a config-server target restricted to the
  dedicated startup-OAuth connection. The additional schema target causes
  NJsonSchema to name the MCP resource-read placeholder `Target2` instead of
  `Target`, exposing an existing generator fixup's dependence on anonymous names.
- Turn start/steer `additionalContext` replaces the current context map when
  input is delivered; null/omission retains it and an empty map clears it.
  Clearing does not remove previously recorded conversation messages.
- Protocol updates also include scoped API/project/organization spend-limit
  errors, a per-sample model override, realtime `sessionInputSaved` with
  `chunk`/`sessionEnd` reasons, per-app-tool approval reviewers, and synchronous
  command/MCP hook `onFailure` policies. Runtime changes include lazy optional
  MCP startup, shared MCP connections, refreshed approval policies, automatic
  config-server OAuth discovery, and managed daemon-update restrictions.

## SDK Changes

- Project optional file size through `FsGetMetadataResult.SizeBytes` as
  `ulong?`. Omitted/null values remain null for older servers and non-files.
  Reject negative, fractional, overflowing, string, or boolean sizes rather
  than coercing or truncating the upstream contract.
- Project Daybreak availability through `ModelAccessPrograms.DaybreakAvailability`
  while retaining the raw payload. The string projection preserves future wire
  values and returns null for older responses, without inferring enrollment or
  changing server policy.
- Repair the generator's MCP resource-read reference fixup to handle numbered
  anonymous `Target` placeholders, scoped strictly to `McpResourceReadParams`.
  Regenerate the DTO so `Target` remains `McpResourceReadTarget?`, restoring SDK
  compilation and the existing connector/link target serialization contract.
- Clarify context-map replacement and clearing in turn start/steer option docs;
  the existing serializer already preserves empty maps.
- Add regression cases for file-size boundaries and malformed values, missing
  file-size compatibility, all current Daybreak availability values, and an
  unknown future availability value. Existing MCP wrapper and Exec argument
  tests cover unchanged target serialization and explicit cwd forwarding.

## Validation

- `python3 scripts/sync-package-version.py --check` and synchronization: 0.173.0,
  already aligned; no `Directory.Build.props` change required.
- Upstream generator `generate` and `check` in Release configuration.
- Focused Release tests for filesystem/command, account/config/model wrappers,
  MCP wrappers, and process argument construction: 118 passed.
- CI-equivalent solution restore, Release build, and full Release solution tests.
  Build: zero warnings/errors. Tests: 3,873 passed, 16 skipped, zero failures (.NET 10).
- `git diff --check`.
- No live provider, remote cross-platform server, or interactive TUI smoke tests
  were run; those runtime paths were inspected in source rather than exercised.

## Remaining Drift

- Experimental Bedrock provider selection, startup-only config-server OAuth,
  thread Daybreak propagation state, per-sample model override, realtime saved
  input reasons, and hook/tool-reviewer configuration remain generated DTO/raw
  protocol interop rather than new handwritten SDK facades. Raw
  `CodexAppServerClient.CallAsync` payloads must obey upstream connection and
  capability requirements; normal clients cannot use startup-only OAuth targets.
- Spend-limit error information continues to be preserved in raw
  `CodexTurnError.CodexErrorInfo`. No error-union relaxation is needed.
- Exec delegates permission restoration to the CLI. The SDK intentionally sends
  its required `WorkingDirectory` as explicit `--cd` on resume, so that value
  overrides saved cwd; this is not a promise of implicit cwd inheritance.
  App-server response parsers retain server-native paths as strings without
  normalizing them to the client host. No path or permission validation was
  loosened in this pass.
- Hook blocking, MCP connection/startup lifecycle, managed policy refresh,
  OAuth discovery, daemon updates, stream error timing, and terminal rendering
  remain CLI/server responsibilities. The SDK does not reimplement or weaken
  those policies. No additional actionable drift was confirmed in the inspected
  handwritten surfaces; this is not exhaustive typed coverage of experimental APIs.

## Upstream Sources

- [0.172.0 release notes](https://github.com/openai/codex/releases/tag/rust-v0.172.0).
- [0.173.0 release notes](https://github.com/openai/codex/releases/tag/rust-v0.173.0).
- [Exact source comparison](https://github.com/openai/codex/compare/rust-v0.171.0...rust-v0.173.0).
- Vendored `codex-rs/app-server-protocol/src/protocol/v2/{account,bedrock,config,fs,model,permissions,realtime,shared,thread,thread_data,thread_sample,turn}.rs`.
- Vendored `codex-rs/exec/src/{lib,event_processor_with_jsonl_output}.rs`
  and `codex-rs/exec/tests/suite/resume.rs`.
