# Codex CLI 0.177.4 to 0.178.0 SDK Interop

## Baseline and Scope

- Previous integration baseline: `0.177.4`; target API and runtime: `0.178.0`.
- The API marker and vendored `rust-v0.178.0` tag both resolve to
  `1009efd55b938f3e7c7e04d2ca19e4e54b2d389d`.
- Reviewed official release notes and the changed-file list for
  `rust-v0.177.4..rust-v0.178.0`, then inspected changed exec argument, event,
  continuation, and app-server protocol/history surfaces and corresponding SDK
  hotspots. Both tags were available locally; no network git fetch was needed.
- This continues same-repository upstream-sync PR #402. Package and generated
  artifacts were already synchronized by its bootstrap commit.

## Confirmed Upstream Changes

- `exec resume` and `exec fork` now append piped input to an explicit prompt as
  a `<stdin>` block. An open pipe must reach EOF before execution begins.
  Resume/fork preserve saved model, provider, reasoning, permissions, and
  workspace roots unless explicitly overridden. Promptless fork remains a
  distinct operation that need not consume stdin.
- Exec follows active goals across automatic continuation turns before exiting,
  except in cases such as Plan mode or schema-constrained output. JSON stdout
  gains generic tool calls, named function outputs, hook prompts, subagent
  activity, more collaboration tools, interrupted collaboration status, and
  optional `severity: "warning"` on error-shaped items.
- History APIs can defer inline images and selected saved outputs. Experimental
  `thread/images/read` retrieves deferred image content. Turn summaries gain
  metadata for tool activity, images, file edits, search, and subagents. Generic
  implementation types preserve the public history-page wire envelopes.
- `thread/resume` and eligible `thread/turns/list` pages expose an opaque nullable
  `itemsRevision`. Reusing item pages across resume requires non-null equal
  revisions read before item retrieval, after retrieval and resume, and from the
  resume response. Summary reuse additionally requires completed turns, matching
  ordered turn IDs/output options, finished metadata continuations, and fresh
  turn headers and cursors. A missing revision is not a cache-validity signal.
- Account-session responses expose account-switching capability and workspace
  availability flags, and adding a login has its own authorization response.
  Hook configuration can request authoritative workspace roots. Error info
  includes `gatewaySpendLimitExceeded`.
- Turn-start Responses API metadata recognizes
  `ws_request_header_oai_client_session` as eligible WebSocket session attribution;
  a supplied patch takes precedence. Ordinary protected identity keys remain
  protected.
- Model defaults, persistent-mode UI, Cloud chat recovery/skills, spending UI,
  sandbox/runtime corrections, MCP shutdown, and concurrent exec-server handling
  are CLI-owned behavior rather than new handwritten SDK implementations.

## SDK Changes

- Stop discarding `StdinPayload` when resuming in `PromptArgument` mode. Reuse the
  standard input payload selection, write bytes unchanged, and close stdin as
  before. Remove the obsolete log that claimed upstream ignores resume stdin.
  Update option and exec documentation to describe the runtime requirement.
- Update the existing process-fixture regression to require exact Unicode
  payload preservation and EOF on resume. Update option, clone-boundary, and
  structured-output retry assertions to preserve the same separate context.
  The SDK does not implement its own prompt/context concatenation.
- Project `itemsRevision` into `ThreadResumeResponse` and `CodexThread` when
  supplied. Preserve the existing public lifecycle
  constructor signature. Test populated, null, and absent resume revisions,
  and wire round trips with unknown extension data. The separate initial-turns
  page does not expose a revision in upstream and remains unchanged.
  No automatic history caching or relaxed cache validation is introduced.
- Clarify turn-start metadata attribution in the existing public option docs;
  existing dictionary forwarding and experimental guards remain unchanged.
- Run package synchronization and generation. Both produce no additional edits:
  `Directory.Build.props` already records package and CLI version `0.178.0` and
  the generated upstream bundle already matches the vendored schemas.
- Advance the integration marker to `0.178.0` after successful parity validation.

## Validation

- `python3 scripts/sync-package-version.py` and `--check`: `0.178.0`.
- Release upstream generator `generate`: succeeded without generated changes.
- Release upstream generator `check`: generated output is up to date.
- `dotnet restore JKToolKit.CodexSDK.sln`: succeeded.
- `dotnet build JKToolKit.CodexSDK.sln --configuration Release --no-restore`:
  succeeded with zero warnings and zero errors.
- Focused Release exec parity, process launch, option boundary, structured retry,
  thread parser, and handwritten wire-contract tests: 151 passed, zero failures.
- `dotnet test JKToolKit.CodexSDK.sln --configuration Release`: 3,928 passed,
  16 skipped, zero failures on .NET 10.
- `git diff --check`: clean. The test runner's unset
  `VSTEST_ARTIFACTS_DIRECTORY` fallback notice is informational.

## Remaining Drift

- History listing/metadata, deferred image/output reads, account-session
  management, and other newly generated experimental contracts remain available
  through raw `CodexAppServerClient.CallAsync` interop rather than new public
  handwritten convenience APIs. Callers must negotiate experimental capability
  where required and handle deferred image shapes explicitly.
- Exec notifications consume persisted rollout JSONL, not `exec --json` stdout;
  the new stdout-only item variants are not a second typed SDK event hierarchy.
  New summary metadata and error details remain accessible as raw JSON where
  they do not have handwritten projections.
- Saved settings, goal scheduling, sandbox enforcement, MCP cleanup, model
  defaults, and Cloud/TUI behavior require the updated CLI runtime. The SDK
  already forwards only explicitly selected model/reasoning overrides and does
  not emulate these runtime policies.
- No live model, interactive UI, or Docker smoke tests run. Runtime behavior is
  checked against upstream source/tests; SDK transport and projection behavior
  is covered by local automated tests. No further confirmed handwritten drift
  remains in this bounded pass.

## Sources

- Release: <https://github.com/openai/codex/releases/tag/rust-v0.178.0>
- Delta: <https://github.com/openai/codex/compare/rust-v0.177.4...rust-v0.178.0>
- Exec changes: `48056df0e4` (stdin), `05e2ff0f8a` (saved settings),
  `3192d64f37` (goals), and `5a580e67d9` (JSON activity).
- Vendored exec source/tests: `codex-rs/exec/src/lib.rs`, `exec_events.rs`,
  `event_processor_with_jsonl_output.rs`, and `codex-rs/exec/tests/suite/resume.rs`.
- Vendored protocol: `codex-rs/app-server-protocol/src/protocol/common.rs` and
  `v2/{thread,thread_list,turn_metadata,account,config,shared,turn}.rs`.
- Vendored history implementation/tests:
  `codex-rs/app-server/src/request_processors/thread_lifecycle.rs`,
  `thread_processor.rs`, and `codex-rs/app-server/tests/suite/v2/`.
