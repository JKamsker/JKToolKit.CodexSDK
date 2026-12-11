using System.Text.Json;
using JKToolKit.CodexSDK.Models;

namespace JKToolKit.CodexSDK.AppServer;

/// <summary>
/// Options for forking an existing thread via the app-server.
/// </summary>
/// <remarks>
/// When <see cref="Path"/> is set, the server forks from that rollout path and ignores <see cref="ThreadId"/>.
/// </remarks>
public sealed class ThreadForkOptions
{
    /// <summary>
    /// Gets or sets experimental search routing: true requests MCP, false requests native search,
    /// and null preserves existing routing. Server capabilities and managed policy take precedence.
    /// </summary>
    public bool? UseSearchMcp { get; set; }

    /// <summary>
    /// Gets or sets the thread identifier to fork.
    /// </summary>
    /// <remarks>
    /// Ignored when <see cref="Path"/> is set.
    /// </remarks>
    public string? ThreadId { get; set; }

    /// <summary>
    /// Gets or sets an optional last turn id to fork through, inclusive.
    /// </summary>
    /// <remarks>
    /// When set, upstream omits turns after this id from the fork. The referenced turn cannot be in progress.
    /// </remarks>
    public string? LastTurnId { get; set; }

    /// <summary>
    /// [UNSTABLE] Gets or sets a value indicating whether the fork should inherit the loaded parent's
    /// effective configuration, tools, environments, and persisted history for prediction.
    /// </summary>
    /// <remarks>
    /// Upstream requires a loaded persisted parent and <see cref="Ephemeral"/> set to <see langword="true"/>.
    /// </remarks>
    public bool ExperimentalPredictionMode { get; set; }

    /// <summary>
    /// [UNSTABLE] Gets or sets whether prediction mode should disable inherited MCP servers.
    /// </summary>
    /// <remarks>
    /// Upstream requires <see cref="ExperimentalPredictionMode"/> set to <see langword="true"/>.
    /// </remarks>
    public bool ExperimentalDisablePredictionMcp { get; set; }

    /// <summary>
    /// [UNSTABLE] Gets or sets a rollout path to fork from (experimental-gated in newer upstream Codex builds).
    /// </summary>
    public string? Path { get; set; }

    /// <summary>
    /// Gets or sets an optional service tier override for the forked thread.
    /// </summary>
    /// <remarks>
    /// Set <see cref="ClearServiceTier"/> to <see langword="true"/> to explicitly clear any inherited service tier
    /// override instead of inheriting the current value.
    /// </remarks>
    public CodexServiceTier? ServiceTier { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether to explicitly clear the service tier override.
    /// </summary>
    public bool ClearServiceTier { get; set; }

    /// <summary>
    /// Gets or sets an optional model identifier.
    /// </summary>
    public CodexModel? Model { get; set; }

    /// <summary>
    /// Gets or sets an optional model provider identifier.
    /// </summary>
    public string? ModelProvider { get; set; }

    /// <summary>
    /// Gets or sets an optional working directory override.
    /// </summary>
    public string? Cwd { get; set; }

    /// <summary>
    /// Gets or sets thread-scoped runtime workspace roots used to materialize <c>:workspace_roots</c>.
    /// </summary>
    /// <remarks>
    /// This field is gated behind app-server experimental API capabilities in newer upstream Codex builds.
    /// Paths must be absolute.
    /// </remarks>
    public IReadOnlyList<string>? RuntimeWorkspaceRoots { get; set; }

    /// <summary>
    /// Gets or sets an optional approval policy.
    /// </summary>
    public CodexApprovalPolicy? ApprovalPolicy { get; set; }

    /// <summary>
    /// Gets or sets advanced approval policy configuration (object form).
    /// </summary>
    public CodexAskForApproval? AskForApproval { get; set; }

    /// <summary>
    /// Gets or sets an optional approval reviewer routing override.
    /// </summary>
    public CodexApprovalsReviewer? ApprovalsReviewer { get; set; }

    /// <summary>
    /// Gets or sets an optional sandbox mode override for the forked thread.
    /// </summary>
    /// <remarks>
    /// Known values include <c>read-only</c>, <c>workspace-write</c>, and <c>danger-full-access</c>.
    /// </remarks>
    public CodexSandboxMode? Sandbox { get; set; }

    /// <summary>
    /// Gets or sets an optional named permission profile id for the forked thread.
    /// </summary>
    /// <remarks>
    /// This field is gated behind app-server experimental API capabilities in newer upstream Codex builds and
    /// cannot be combined with <see cref="Sandbox"/>.
    /// </remarks>
    public string? PermissionProfileId { get; set; }

    /// <summary>
    /// Gets or sets optional config overrides (arbitrary JSON object).
    /// </summary>
    public JsonElement? Config { get; set; }

    /// <summary>
    /// Gets or sets optional base instructions.
    /// </summary>
    public string? BaseInstructions { get; set; }

    /// <summary>
    /// Gets or sets optional developer instructions.
    /// </summary>
    public string? DeveloperInstructions { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the response should omit hydrated turns.
    /// </summary>
    /// <remarks>
    /// Full-history hydration is deprecated for paginated threads. Set this when the client plans to page turns/items separately.
    /// </remarks>
    public bool ExcludeTurns { get; set; }

    /// <summary>
    /// Gets or sets an optional value indicating whether the forked thread should be ephemeral.
    /// </summary>
    public bool? Ephemeral { get; set; }

    /// <summary>
    /// [UNSTABLE] Gets or sets whether the persistent fork should be attached to its source thread.
    /// </summary>
    /// <remarks>
    /// Attached threads are hidden from ordinary listings and require local storage. This option cannot be
    /// combined with <see cref="Ephemeral"/> set to <see langword="true"/>.
    /// </remarks>
    public bool AttachToSource { get; set; }

    /// <summary>
    /// Gets or sets a legacy compatibility switch that is ignored by current upstream app-server builds.
    /// </summary>
    public bool PersistExtendedHistory { get; set; }
}
