# Codex CLI 0.178.0 to 0.179.0 SDK Interop

## Confirmed Upstream Changes

- `configRequirements/read` now exposes managed workspace announcements in display order.
- Each announcement includes a stable `id` and `message`; newer servers also return optional `title` and `buttonLabel` values, which are null when not configured.
- The 0.179.0 release also contains broad CLI, TUI, Cloud, sandbox, and runtime changes that do not alter this SDK's handwritten transport surface.

## SDK Changes

- Project `requirements.workspaceAnnouncements` into the public `ConfigRequirements` model without changing raw payload preservation.
- Preserve announcement order and expose the upstream `id`, `message`, `title`, and `buttonLabel` fields through a typed `WorkspaceAnnouncement` record.
- Regenerate and validate the upstream DTO bundle supplied by the bootstrap pin update.

## Validation

- `python3 scripts/sync-package-version.py --check`
- `dotnet run --project src/JKToolKit.CodexSDK.UpstreamGen --configuration Release -- check`
- Focused `ConfigRequirementsReadWrapperTests`
- `dotnet test JKToolKit.CodexSDK.sln --configuration Release`

## Remaining Drift

- Workspace-announcement display, dismissal persistence, and managed configuration enforcement remain runtime/UI behavior owned by Codex CLI.
- Other 0.179.0 app-server additions remain available through raw JSON-RPC payloads unless they have an existing typed SDK projection; no additional confirmed handwritten drift was found in the bounded audit.
