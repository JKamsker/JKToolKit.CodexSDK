# Codex CLI 0.177.0 to 0.177.1 SDK Interop

## Baseline and Scope

- Previous integration baseline: `0.177.0`; target API and runtime: `0.177.1`.
- The API marker and vendored `rust-v0.177.1` tag both resolve to
  `68bee04c62461278e97c4b88a9b04770aaa8539b`.
- Reviewed the release notes and the complete 10-file upstream delta. No
  app-server schema, exec argument, or persisted event contract changes occur.

## Confirmed Upstream Changes

- Responses SSE recognizes `response.metadata` with metadata type
  `safety_buffering_released`. The runtime emits its existing safety-buffering
  event with `show_buffering_ui: false`, empty use cases and reasons, and no
  faster model, allowing clients to hide buffering UI before turn completion.
- Inline audio already in history uses a separate context-token estimate.
  It can recover duration from a narrowly validated PCM16 WAV whose RIFF length
  omits the four-byte WAVE tag, and caps unknown-duration context estimates at
  the file-audio fallback. Tool admission/truncation and replay retain the
  original probe/encoded-size behavior even after the duration cache is warmed.
- Linux x86-64 musl releases restore baseline CPU compatibility through the
  release build image and generic native-library compiler flags. Upstream adds
  startup checks for CPUs without AVX or BMI2.

## SDK Changes

- The existing typed `ModelSafetyBufferingUpdatedNotification` mapper already
  preserves `showBufferingUi: false`, empty lists, and null `fasterModel`.
  Add regression coverage for buffering followed by release, including a prior
  faster-model hint, and verify that the raw notification retains the false
  value. No production parser changes or relaxed validation are necessary.
- Run package synchronization and regenerate from the vendored schemas. The
  bootstrap branch already supplies the matching `0.177.1` package and generated
  artifacts, so no additional generated or package version edits are needed.
- Advance the integration marker to `0.177.1` only after validation.

## Validation

- Package synchronization and package version check: `0.177.1`.
- Release upstream generator `generate`: succeeded with no generated changes.
- Focused Release notification mapper and buffering-release tests: 36 passed,
  zero failures.
- `dotnet restore JKToolKit.CodexSDK.sln`: succeeded.
- Release upstream generator `check`: generated output is up to date.
- Release solution build: zero warnings and zero errors.
- `dotnet test JKToolKit.CodexSDK.sln --configuration Release`: 3,920 passed,
  16 skipped, zero failures (.NET 10).
- `git diff --check`: clean.
- No live model/audio calls or CPU-emulated runtime checks ran.

## Remaining Drift

- Inline-audio token estimation, Responses SSE handling, and portable native
  compilation remain upstream runtime responsibilities. The SDK does not
  duplicate the model's context estimator or consume Responses SSE directly.
- Buffering release uses the existing typed app-server notification, not a new
  notification type. Consumers should honor `ShowBufferingUi` on every update
  rather than waiting for turn completion to hide the UI.
- No actionable handwritten SDK drift was confirmed in this bounded patch.
  No live model/audio calls or CPU-emulated runtime checks were performed.

## Sources

- [Codex 0.177.1 release notes](https://github.com/openai/codex/releases/tag/rust-v0.177.1).
- `git -C external/codex diff --name-only rust-v0.177.0..rust-v0.177.1`.
- Upstream `codex-rs/codex-api/src/sse/responses.rs` and
  `codex-rs/core/tests/suite/safety_buffering.rs`.
- Upstream `codex-rs/core/src/context_manager/history{,_tests}.rs`,
  `codex-rs/core/src/session/file_audio_tests.rs`, and
  `codex-rs/utils/audio/src/{lib,audio_preparation_tests}.rs`.
- Upstream `.github/scripts/install-musl-build-tools.sh` and
  `.github/workflows/rust-release.yml`.
