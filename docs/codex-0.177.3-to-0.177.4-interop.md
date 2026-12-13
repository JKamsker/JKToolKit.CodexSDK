# Codex CLI 0.177.3 to 0.177.4 SDK Interop

## Baseline and Scope

- Previous integration baseline: `0.177.3`; target API and runtime: `0.177.4`.
- The API marker and vendored `rust-v0.177.4` tag both resolve to
  `50c90d2e9294930c2a5ee77eb106498f1e2a096e`.
- Reviewed the release notes, commit list, and all nine changed files in
  `rust-v0.177.3..rust-v0.177.4`, including composer prediction sampling,
  model request dispatch, continuation access-program state, and upstream tests.
  Both tags were available locally; no network git fetch was needed.

## Confirmed Upstream Changes

- Composer prediction forks created through `thread/sample` no longer inherit
  the source turn's cyber access program. Upstream tests now expect no
  `access_programs` value for predictions after completed turns or during
  in-progress turns over WebSocket, while source turns retain their selection.
- Prediction sampling no longer binds the fork to the source access-program
  selection, matching source metadata, or a shared model catalog. Associated
  prediction-specific admission and HTTP/WebSocket dispatch checks are removed.
  New upstream regression cases cover sampling after model discovery changes
  and with a different prediction model after a completed Standard turn.
- This is a runtime correction, not a new app-server contract. No protocol
  schemas, exec arguments, or persisted event shapes change. Ordinary turn
  access-program selection and continuation handling are not removed.

## SDK Changes

- No production SDK or generator changes are necessary. The SDK does not
  implement prediction access-program inheritance or duplicate the removed
  runtime checks. `thread/sample` remains available through the existing
  `CodexAppServerClient.CallAsync` raw JSON-RPC API rather than a new typed wrapper.
- Preserve existing `TurnStartOptions.CyberAccessProgram` serialization and
  experimental API guards; this runtime patch does not change their contract.
  Existing focused tests cover these boundaries without adding a test that
  would merely emulate CLI-owned sampling behavior.
- Run package synchronization and regenerate from the vendored schemas. The
  bootstrap branch already supplies matching `0.177.4` package and generated
  artifacts, so these steps produce no additional edits.
- Advance the integration marker to `0.177.4` after successful validation.

## Validation

- Package synchronization and package version check: `0.177.4`.
- Release upstream generator `generate`: succeeded with no generated changes.
- `dotnet restore JKToolKit.CodexSDK.sln`: succeeded.
- Release upstream generator `check`: generated output is up to date.
- Release solution build: zero warnings and zero errors.
- Focused Release app-server guardrail, experimental API guard, option wire
  contract, and process argument tests: 90 passed, zero failures.
- `dotnet test JKToolKit.CodexSDK.sln --configuration Release`: 3,925 passed,
  16 skipped, zero failures (.NET 10).
- `git diff --check`: clean.
- The test runner emits an informational fallback notice for the unset
  `VSTEST_ARTIFACTS_DIRECTORY`; it does not fail build or tests.

## Remaining Drift

- Composer prediction selection, model-catalog changes, and dispatch-time
  access-program policy remain CLI runtime responsibilities. Callers need the
  updated CLI runtime to receive this fix; updating the SDK alone does not
  change an older runtime's behavior.
- `thread/sample` remains raw protocol interop without a handwritten typed SDK
  convenience API. No new public contract in this patch requires one.
- No live service or interactive smoke tests run; upstream runtime behavior is
  reviewed from source and upstream tests, not executed through live sampling.
- No actionable handwritten SDK drift remains in this bounded patch delta.

## Sources

- Release: <https://github.com/openai/codex/releases/tag/rust-v0.177.4>
- Delta: <https://github.com/openai/codex/compare/rust-v0.177.3...rust-v0.177.4>
- Upstream implementation commit: `3700437a8c`.
- Vendored runtime: `codex-rs/app-server/src/thread_sample.rs`,
  `codex-rs/core/src/client.rs`, and
  `codex-rs/core/src/session/turn_context/continuation_cyber_access_program.rs`.
- Vendored regression tests:
  `codex-rs/app-server/tests/suite/v2/thread_sample_daybreak.rs`.
