using System.Text.Json;
using JKToolKit.CodexSDK.Models;
using JKToolKit.CodexSDK.AppServer.Protocol;
using JKToolKit.CodexSDK.AppServer.Protocol.SandboxPolicy;

namespace JKToolKit.CodexSDK.AppServer;

/// <summary>
/// Options for starting a new turn on an existing thread.
/// </summary>
public sealed class TurnStartOptions
{
    /// <summary>
    /// Gets or sets the thread's disabled plugin identifiers. Omit to preserve the current list; use an empty list to clear it.
    /// </summary>
    public IReadOnlyList<string>? DisabledPluginIds { get; set; }

    /// <summary>
    /// Gets or sets the input items for the turn.
    /// </summary>
    public IReadOnlyList<TurnInputItem> Input { get; set; } = Array.Empty<TurnInputItem>();

    /// <summary>
    /// Gets or sets an optional client-provided id for the user message item created by this turn.
    /// </summary>
    public string? ClientUserMessageId { get; set; }

    /// <summary>
    /// Gets or sets optional source classification for the caller that starts this turn.
    /// </summary>
    /// <remarks>
    /// Upstream ignores this field when the request steers an already-active turn.
    /// </remarks>
    public string? TurnTrigger { get; set; }

    /// <summary>
    /// Gets or sets the identifier of the turn that caused this turn to start.
    /// </summary>
    /// <remarks>
    /// Set this for delegated work started on behalf of another turn. Upstream ignores it when the request
    /// steers an already-active turn.
    /// </remarks>
    public string? ParentTurnId { get; set; }

    /// <summary>
    /// Gets or sets the identifier of the first turn in the attributed chain of work.
    /// </summary>
    /// <remarks>
    /// When <see cref="ParentTurnId"/> is set, use the parent turn's root turn id when known. Upstream ignores
    /// this value when the request steers an already-active turn.
    /// </remarks>
    public string? RootTurnId { get; set; }

    /// <summary>
    /// Gets or sets optional standalone tool output to submit instead of user input.
    /// </summary>
    /// <remarks>
    /// Upstream rejects payloads that combine <see cref="ToolOutput"/> with non-empty <see cref="Input"/>.
    /// </remarks>
    public TurnToolOutput? ToolOutput { get; set; }

    /// <summary>
    /// Gets or sets optional turn-scoped Responses API client metadata.
    /// </summary>
    /// <remarks>
    /// This field is gated behind app-server experimental API capabilities in newer upstream Codex builds.
    /// Reserved identity keys remain protected. At turn start, <c>ws_request_header_oai_client_session</c>
    /// supplies top-level client-session attribution on eligible Responses API WebSocket requests.
    /// If both metadata maps supply that key, the patch value wins.
    /// </remarks>
    public IReadOnlyDictionary<string, string>? ResponsesApiClientMetadata { get; set; }

    /// <summary>
    /// Gets or sets metadata entries to merge into the Responses API client metadata without clearing existing entries.
    /// </summary>
    /// <remarks>
    /// This field is gated behind app-server experimental API capabilities in newer upstream Codex builds.
    /// </remarks>
    public IReadOnlyDictionary<string, string>? ResponsesApiClientMetadataPatch { get; set; }

    /// <summary>
    /// Gets or sets client-provided context fragments keyed by opaque source identifier.
    /// Null preserves the current set; a map replaces it when input is delivered, and an empty map clears it.
    /// Clearing the set does not remove previously recorded messages from conversation history.
    /// </summary>
    /// <remarks>
    /// This field is gated behind app-server experimental API capabilities in newer upstream Codex builds.
    /// </remarks>
    public IReadOnlyDictionary<string, TurnAdditionalContextEntry>? AdditionalContext { get; set; }

    /// <summary>
    /// Gets or sets an optional working directory for the turn.
    /// </summary>
    /// <remarks>
    /// In the v2 app-server protocol, this override applies to this turn and subsequent turns.
    /// </remarks>
    public string? Cwd { get; set; }

    /// <summary>
    /// Gets or sets runtime workspace roots used to materialize <c>:workspace_roots</c> for this and subsequent turns.
    /// </summary>
    /// <remarks>
    /// This field is gated behind app-server experimental API capabilities in newer upstream Codex builds.
    /// Paths must be absolute.
    /// </remarks>
    public IReadOnlyList<string>? RuntimeWorkspaceRoots { get; set; }

    /// <summary>
    /// Gets or sets optional turn-scoped execution environments.
    /// </summary>
    /// <remarks>
    /// This field is gated behind app-server experimental API capabilities in newer upstream Codex builds.
    /// Omit to use the thread sticky environments, pass an empty list to disable environment access for this turn,
    /// or pass explicit environments to select the first one as the current turn environment.
    /// </remarks>
    public IReadOnlyList<TurnEnvironmentOptions>? Environments { get; set; }

    /// <summary>
    /// Gets or sets an optional approval policy.
    /// </summary>
    /// <remarks>
    /// In the v2 app-server protocol, this override applies to this turn and subsequent turns.
    /// Known values include <c>untrusted</c>, <c>on-failure</c>, <c>on-request</c>, and <c>never</c>.
    /// </remarks>
    public CodexApprovalPolicy? ApprovalPolicy { get; set; }

    /// <summary>
    /// Gets or sets advanced approval policy configuration (object form).
    /// </summary>
    /// <remarks>
    /// When set, this takes precedence over <see cref="ApprovalPolicy"/> and enables upstream features such as
    /// selectively rejecting specific approval prompt types.
    /// </remarks>
    public CodexAskForApproval? AskForApproval { get; set; }

    /// <summary>
    /// Optional approval reviewer routing override.
    /// </summary>
    /// <remarks>
    /// In the v2 app-server protocol, this override applies to this turn and subsequent turns.
    /// Known values currently include <c>user</c> and <c>guardian_subagent</c>.
    /// </remarks>
    public CodexApprovalsReviewer? ApprovalsReviewer { get; set; }

    /// <summary>
    /// Optional sandbox policy override for this turn and subsequent turns.
    /// </summary>
    public SandboxPolicy? SandboxPolicy { get; set; }

    /// <summary>
    /// Gets or sets an optional named permission profile id for this and subsequent turns.
    /// </summary>
    /// <remarks>
    /// This field is gated behind app-server experimental API capabilities in newer upstream Codex builds and
    /// cannot be combined with <see cref="SandboxPolicy"/>.
    /// </remarks>
    public string? PermissionProfileId { get; set; }

    /// <summary>
    /// Gets or sets an optional model identifier.
    /// </summary>
    /// <remarks>
    /// In the v2 app-server protocol, this override applies to this turn and subsequent turns.
    /// </remarks>
    public CodexModel? Model { get; set; }

    /// <summary>
    /// Gets or sets an optional service tier override.
    /// </summary>
    /// <remarks>
    /// In the v2 app-server protocol, this override applies to this turn and subsequent turns.
    /// Set <see cref="ClearServiceTier"/> to <see langword="true"/> to explicitly clear any inherited service tier
    /// override (serialize <c>"serviceTier": null</c>) instead of inheriting.
    /// </remarks>
    public CodexServiceTier? ServiceTier { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether to explicitly clear the service tier override for this turn and
    /// subsequent turns.
    /// </summary>
    /// <remarks>
    /// When <see langword="true"/>, the SDK serializes <c>"serviceTier": null</c>.
    /// This is distinct from leaving both <see cref="ServiceTier"/> and <see cref="ClearServiceTier"/> unset,
    /// which omits the field and inherits existing behavior.
    /// </remarks>
    public bool ClearServiceTier { get; set; }

    /// <summary>
    /// Gets or sets an optional service tier override that applies only to the turn started by this request.
    /// </summary>
    /// <remarks>
    /// This does not change the thread's sticky service tier. Omit to inherit the current thread tier.
    /// </remarks>
    public CodexServiceTier? ServiceTierForTurn { get; set; }

    /// <summary>
    /// Gets or sets an optional reasoning effort.
    /// </summary>
    /// <remarks>
    /// In the v2 app-server protocol, this override applies to this turn and subsequent turns.
    /// </remarks>
    public CodexReasoningEffort? Effort { get; set; }

    /// <summary>
    /// Optional reasoning summary setting (e.g. "auto", "concise", "detailed", "none").
    /// </summary>
    /// <remarks>
    /// In the v2 app-server protocol, this override applies to this turn and subsequent turns.
    /// </remarks>
    public string? Summary { get; set; }

    /// <summary>
    /// Optional personality identifier (e.g. "friendly", "pragmatic").
    /// </summary>
    /// <remarks>
    /// In the v2 app-server protocol, this override applies to this turn and subsequent turns.
    /// </remarks>
    public string? Personality { get; set; }

    /// <summary>
    /// Optional JSON Schema used to constrain the final assistant message for this turn.
    /// </summary>
    public JsonElement? OutputSchema { get; set; }

    /// <summary>
    /// Optional collaboration mode object (experimental).
    /// </summary>
    /// <remarks>
    /// When set, Codex treats this as taking precedence over some other overrides (such as model, reasoning effort,
    /// and developer instructions).
    /// This field is gated behind app-server experimental API capabilities in newer upstream Codex builds.
    /// </remarks>
    public JsonElement? CollaborationMode { get; set; }

    /// <summary>
    /// Gets or sets an experimental Cyber access program for this turn.
    /// </summary>
    /// <remarks>
    /// Omit to preserve upstream automatic behavior. This selection does not grant access.
    /// </remarks>
    public CodexCyberAccessProgram? CyberAccessProgram { get; set; }

    /// <summary>
    /// Creates a copy of the current options.
    /// </summary>
    /// <returns>A new <see cref="TurnStartOptions"/> instance with the same values.</returns>
    public TurnStartOptions Clone()
    {
        return new TurnStartOptions
        {
            DisabledPluginIds = DisabledPluginIds,
            Input = Input,
            ClientUserMessageId = ClientUserMessageId,
            TurnTrigger = TurnTrigger,
            ParentTurnId = ParentTurnId,
            RootTurnId = RootTurnId,
            ToolOutput = ToolOutput,
            ResponsesApiClientMetadata = ResponsesApiClientMetadata,
            ResponsesApiClientMetadataPatch = ResponsesApiClientMetadataPatch,
            AdditionalContext = AdditionalContext,
            Cwd = Cwd,
            RuntimeWorkspaceRoots = RuntimeWorkspaceRoots,
            Environments = Environments,
            ApprovalPolicy = ApprovalPolicy,
            AskForApproval = AskForApproval,
            ApprovalsReviewer = ApprovalsReviewer,
            SandboxPolicy = SandboxPolicy,
            PermissionProfileId = PermissionProfileId,
            Model = Model,
            ServiceTier = ServiceTier,
            ClearServiceTier = ClearServiceTier,
            ServiceTierForTurn = ServiceTierForTurn,
            Effort = Effort,
            Summary = Summary,
            Personality = Personality,
            OutputSchema = OutputSchema,
            CollaborationMode = CollaborationMode,
            CyberAccessProgram = CyberAccessProgram
        };
    }
}
