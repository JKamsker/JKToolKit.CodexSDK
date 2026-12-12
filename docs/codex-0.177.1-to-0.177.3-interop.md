# Codex CLI 0.177.1 to 0.177.3 SDK Interop

## Baseline and Scope

- Previous integration baseline: `0.177.1`; target API and runtime: `0.177.3`.
- The API marker and vendored `rust-v0.177.3` tag both resolve to
  `58a34cdec07973026e933ce8ee6d436df11d22b9`.
- Reviewed the release notes, commit list, and changed-file list for
  `rust-v0.177.1..rust-v0.177.3`, then inspected provider catalog normalization
  and corresponding SDK model-list parsing. No app-server schema, exec argument,
  or persisted event contract changes occur. Existing local tags resolve both
  baselines; no network git fetch was needed.

## Confirmed Upstream Changes

- GPT-6.3 Astra becomes the bundled default and is added to the Vertex AI and
  Amazon Bedrock catalogs. Bedrock supports base, global, and US-routed model
  identifiers and prefers global cross-region routing when available.
- The bundled Astra model advertises text, image, and audio input and reasoning
  levels from low through Persistent, with low as the default. Bedrock and
  Vertex remove audio input for this model at launch.
- Bedrock and Vertex remove unsupported Persistent reasoning from their model
  catalogs and clear a Persistent default if configured. Vertex also removes
  Fast service tiers (both `fast` and `priority` aliases), clearing a Fast default;
  it continues to disable the standalone apply-patch tool. Bedrock retains
  provider-specific service-tier definitions, subject to wire normalization.
- Upstream updates catalog-dependent runtime/TUI tests and snapshots and installs
  `just` with PowerShell on Windows CI. These do not change SDK wire contracts.

## SDK Changes

- Existing model-list parsing preserves server-supplied model identifiers,
  default flags, reasoning options, and input modalities without a static model
  allow-list. Add five regression cases for OpenAI, Vertex, Bedrock Mantle, and
  Bedrock global/US runtime identifiers, ensuring provider-filtered options are
  not restored by the SDK and the raw entry is retained.
- No production parser changes or relaxed validation are necessary. Arbitrary
  model identifiers remain supported through `CodexModel.Parse`. Implicit exec
  model selection remains owned by the CLI; the SDK does not pass its legacy
  `CodexModel.Default` convenience value unless explicitly selected.
- Run package synchronization and regenerate from the vendored schemas. The
  bootstrap branch already supplies matching `0.177.3` package and generated
  artifacts, so no additional generated or package version edits are needed.
- Advance integration to `0.177.3` only after validation.

## Validation

- Package synchronization and package version check: `0.177.3`.
- Release upstream generator `generate`: succeeded with no generated changes.
- Focused Release catalog, model value-object, and process argument tests:
  59 passed, zero failures.
- `dotnet restore JKToolKit.CodexSDK.sln`: succeeded.
- Release upstream generator `check`: generated output is up to date.
- Release solution build: zero warnings and zero errors.
- `dotnet test JKToolKit.CodexSDK.sln --configuration Release`: 3,925 passed,
  16 skipped, zero failures (.NET 10).
- `git diff --check`: clean.
- The test runner emits an informational fallback notice for the unset
  `VSTEST_ARTIFACTS_DIRECTORY`; it does not fail build or tests.

## Remaining Drift

- Provider routing, audio admission, reasoning support, and Fast-tier filtering
  remain CLI runtime responsibilities. The SDK reports the supplied catalog;
  it does not duplicate provider policy or prevent explicit unsupported choices.
- Fast/priority catalog normalization does not introduce new `model/list`
  fields. Service-tier requests continue through existing SDK options and
  runtime validation; this patch does not introduce a separate SDK capability
  catalog or change existing convenience model constants.
- No live OpenAI, Bedrock, Vertex, or interactive terminal smoke tests run.
  Runtime changes are reviewed from source rather than exercised against services.
- No actionable handwritten SDK drift remains in this bounded upstream delta.

## Sources

- [Upstream release notes](https://github.com/openai/codex/releases/tag/rust-v0.177.3)
  and `git diff --name-only rust-v0.177.1..rust-v0.177.3`.
- `codex-rs/models-manager/models.json`,
  `codex-rs/model-provider/src/{capabilities.rs,gcp/mod.rs}`,
  `codex-rs/model-provider/src/amazon_bedrock/{catalog,runtime_catalog}.rs`,
  and corresponding upstream provider and app-server thread-start tests.
