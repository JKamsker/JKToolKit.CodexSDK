# Codex CLI 0.174.0 → 0.175.0 SDK Interop

This bounded pass compares `rust-v0.174.0` to `rust-v0.175.0` using the
upstream release notes, changed-file list, and touched protocol, account,
configuration, and exec sources. The API pin and submodule match
`e238de1bcd1053af0d24da373a37391f5dd4df63`. Same-repository upstream-sync
PR #378 already supplies the package, runtime lock, and generated artifacts.

## Confirmed Upstream Changes

- `account/rateLimits/read` accepts optional nullable `threadId` to select a
  loaded thread's provider for an account-wide usage read. Without it the
  default provider is used. Provider usage can report USD spending, including
  an `unlimited` cap; `SpendControlLimitSnapshot.unit` is `credit` or `usd`,
  with older servers implicitly using credits. For unlimited caps,
  `remainingPercent` is a compatibility value and should not drive warnings.
  Unsupported provider usage is reported by the server, not inferred locally.
- Managed config requirements add `allowLocal`, a Boolean defaulting to true
  when absent on older servers. Explicit false disallows local Codex sessions.
- Experimental sampling adds provisional `thread/sample/textDelta` events,
  correlated by the sampling RPC's `requestId`. Only the final RPC response
  determines whether the sample is usable. New experimental turn-metadata
  records describe web-search occurrences and result links.
- `codex exec --cloud` launches or resumes Cloud tasks with JSON output;
  legacy `codex cloud` and `codex apply` commands are removed. Exec recovers
  a missing final assistant item from completed-turn history before emitting
  completion, and Unix output handling remains interruptible under backpressure.
- CLI `-c`/`--config` is deprecated and limited to a frozen legacy-key set.
  `model_reasoning_effort`, which the SDK explicitly emits, remains supported.
  Eligible OpenAI sessions now default to `auto_review`; the SDK continues
  leaving reviewer selection to the runtime unless explicitly configured.
- Other changes cover TUI worktree-wide diffs, conversation width, keyboard
  shortcuts, provider usage display, image responsiveness, workspace retention,
  and plugin-manifest hooks. These are CLI/server behavior rather than new
  SDK-side algorithms.

## SDK Changes

- Add `AccountRateLimitsReadOptions.ThreadId` and forward it unchanged through
  the generated wire DTO, including when it is the only supplied option.
  Preserve the existing null-params request when no options are specified.
  Provider selection, loaded-thread validation, and provider errors stay
  server-side; this is not a per-thread spending total.
- Add `ConfigRequirements.AllowLocal` with the upstream true default, including
  for older-server responses. Preserve explicit false independently of the
  experimental API gate. Reject null and non-Boolean values rather than
  silently treating malformed managed policy as permission to run locally.
- Cover thread-only reads over resilient transport, provider selection with
  omitted/false/true capability flags, raw USD/unlimited and credit spending,
  and local-session policy defaults, explicit values, and malformed payloads.
- Run package synchronization and regenerate from the vendored schemas; both
  already match the bootstrap PR, so no additional generated files or
  `Directory.Build.props` changes are necessary. Advance `integration` to
  `0.175.0` after the validated pass, without changing `api`.

## Validation

- Package synchronization and `python3 scripts/sync-package-version.py --check`:
  `0.175.0`.
- Release upstream generator `generate` and `check`: output up to date.
- Focused Release provider/account, config-requirements, resilient-transport,
  and process-argument tests: 531 passed, zero failures.
- `dotnet restore JKToolKit.CodexSDK.sln` and Release solution build:
  zero warnings and zero errors.
- `dotnet test JKToolKit.CodexSDK.sln --configuration Release`:
  3,897 passed, 16 skipped, zero failures (.NET 10).
- `git diff --check`.
- No live Cloud, provider usage, sampling, or interactive TUI smoke tests ran.
  These behaviors were reviewed in upstream source, not live services.

## Remaining Drift

- Spending snapshots remain lossless raw JSON in the handwritten rate-limit
  result and account notifications, plus generated interop DTOs, rather than a
  new handwritten currency model. Consumers must interpret `unit`, account for
  older-server credit defaults, and avoid treating `unlimited` as a decimal.
- Sampling requests, provisional text, and turn-metadata additions remain raw
  protocol interop without new handwritten facades. Unknown sampling events
  retain their raw notification payload. Callers must honor experimental API
  negotiation and the actual server schema, and correlate provisional deltas
  by request ID rather than treating them as completed assistant messages.
- Cloud task lifecycle, terminal UI, plugin hook execution, managed local-session
  enforcement, default reviewer selection, and blocked-output handling remain
  runtime responsibilities. The local-session SDK does not acquire a Cloud
  facade in this pass. Config override restrictions are enforced by the CLI;
  arbitrary additional arguments may require dedicated flags or config-file
  migration. No approval or permission validation is weakened.
- No further actionable drift was confirmed in the bounded surfaces reviewed.

## Sources

- [Codex 0.175.0 release notes](https://github.com/openai/codex/releases/tag/rust-v0.175.0)
- `external/codex`: `git diff --name-only rust-v0.174.0..rust-v0.175.0`.
- Upstream `codex-rs/app-server-protocol/src/protocol/v2/{account,config,shared,thread_sample,turn_metadata}.rs`.
- Upstream `codex-rs/app-server/src/request_processors/account_processor.rs`
  and `account_processor/usage.rs`.
- Upstream `codex-rs/exec/src/{cli,lib,event_processor_with_jsonl_output}.rs`
  and `codex-rs/utils/cli/src/{config_override,legacy_fields}.rs`.
