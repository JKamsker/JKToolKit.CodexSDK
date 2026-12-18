using System.Text.Json;
using JKToolKit.CodexSDK.Models;

namespace JKToolKit.CodexSDK.AppServer;

/// <summary>
/// Represents policy/requirements constraints loaded by Codex (for example from <c>requirements.toml</c> or MDM).
/// </summary>
public sealed record class ConfigRequirements
{
    /// <summary>
    /// Gets managed workspace announcements in display order, when present.
    /// </summary>
    public IReadOnlyList<WorkspaceAnnouncement>? WorkspaceAnnouncements { get; init; }

    /// <summary>
    /// Gets the exact model provider required by managed policy, when present.
    /// </summary>
    public string? ModelProvider { get; init; }

    /// <summary>
    /// Gets permitted inference provider ids. Null means unspecified; an empty list permits no inference.
    /// </summary>
    public IReadOnlyList<string>? AllowedModelProviders { get; init; }

    /// <summary>
    /// Gets required model-provider definitions keyed by provider id, when present.
    /// </summary>
    public IReadOnlyDictionary<string, JsonElement>? ModelProviders { get; init; }

    /// <summary>
    /// Gets the effective allowed login methods. An empty list means login is disallowed.
    /// </summary>
    public IReadOnlyList<string>? AllowedLoginMethods { get; init; }

    /// <summary>
    /// Gets the allow-list of approval policies, when present.
    /// </summary>
    public IReadOnlyList<CodexApprovalPolicy>? AllowedApprovalPolicies { get; init; }

    /// <summary>
    /// Gets the allow-list of approval policies expressed as <c>AskForApproval</c> union values, when present.
    /// </summary>
    public IReadOnlyList<CodexAskForApproval>? AllowedAskForApproval { get; init; }

    /// <summary>
    /// Gets the allow-list of approval reviewers, when present.
    /// </summary>
    public IReadOnlyList<CodexApprovalsReviewer>? AllowedApprovalsReviewers { get; init; }

    /// <summary>
    /// Gets the allow-list of sandbox modes, when present.
    /// </summary>
    public IReadOnlyList<CodexSandboxMode>? AllowedSandboxModes { get; init; }

    /// <summary>
    /// Gets the allow-list of Windows sandbox setup implementations, when present.
    /// </summary>
    public IReadOnlyList<WindowsSandboxSetupMode>? AllowedWindowsSandboxImplementations { get; init; }

    /// <summary>
    /// Gets the named permission-profile allow-list keyed by profile id, when present.
    /// </summary>
    public IReadOnlyDictionary<string, bool>? AllowedPermissionProfiles { get; init; }

    /// <summary>
    /// Gets the allow-list of named permission profile ids, when present.
    /// </summary>
    public IReadOnlyList<string>? AllowedPermissionProfileIds { get; init; }

    /// <summary>
    /// Gets the default permission profile id, when present.
    /// </summary>
    public string? DefaultPermissionProfileId { get; init; }

    /// <summary>
    /// Gets the allow-list of web search modes, when present.
    /// </summary>
    public IReadOnlyList<CodexWebSearchMode>? AllowedWebSearchModes { get; init; }

    /// <summary>
    /// Gets feature-gating requirements by feature name, when present.
    /// </summary>
    public IReadOnlyDictionary<string, bool>? FeatureRequirements { get; init; }

    /// <summary>
    /// Gets managed developer instructions appended by policy, when present.
    /// </summary>
    public string? AdditionalDeveloperInstructions { get; init; }

    /// <summary>
    /// Gets whether unmanaged hooks are disabled while managed hook requirements are active.
    /// </summary>
    public bool? AllowManagedHooksOnly { get; init; }

    /// <summary>
    /// Gets whether browser and computer-use features are allowed by policy.
    /// </summary>
    public bool? AllowBrowserAndComputerUse { get; init; }

    /// <summary>
    /// Gets whether app snapshots are allowed by policy.
    /// </summary>
    public bool? AllowAppshots { get; init; }

    /// <summary>
    /// Gets whether remote control is allowed by policy.
    /// </summary>
    public bool? AllowRemoteControl { get; init; }

    /// <summary>
    /// Gets whether managed policy allows local Codex sessions. Defaults to true for older servers.
    /// </summary>
    public bool AllowLocal { get; init; } = true;

    /// <summary>
    /// Gets whether login shells are allowed by policy.
    /// </summary>
    public bool? AllowLoginShell { get; init; }

    /// <summary>
    /// Gets the managed CLI auth credentials store mode, when present.
    /// </summary>
    public CliAuthCredentialsStoreMode? CliAuthCredentialsStore { get; init; }

    /// <summary>
    /// Gets the managed ChatGPT base URL, when present.
    /// </summary>
    public string? ChatGptBaseUrl { get; init; }

    /// <summary>
    /// Gets whether update checks should run on startup.
    /// </summary>
    public bool? CheckForUpdateOnStartup { get; init; }

    /// <summary>
    /// Gets whether the Windows sandbox should use a private desktop.
    /// </summary>
    public bool? WindowsSandboxPrivateDesktop { get; init; }

    /// <summary>
    /// Gets computer-use requirements, when present.
    /// </summary>
    public ComputerUseRequirements? ComputerUse { get; init; }

    /// <summary>
    /// Gets browser-use requirements, when present.
    /// </summary>
    public BrowserUseRequirements? BrowserUse { get; init; }

    /// <summary>
    /// Gets in-app browser requirements, when present.
    /// </summary>
    public InAppBrowserRequirements? InAppBrowser { get; init; }

    /// <summary>
    /// Gets feedback requirements, when present.
    /// </summary>
    public FeedbackRequirements? Feedback { get; init; }

    /// <summary>
    /// Gets managed OpenTelemetry requirements, when present.
    /// </summary>
    public OpenTelemetryRequirements? OpenTelemetry { get; init; }

    /// <summary>
    /// Gets the SQLite home path URI, when enforced by policy.
    /// </summary>
    public string? SqliteHome { get; init; }

    /// <summary>
    /// Gets the log directory path URI, when enforced by policy.
    /// </summary>
    public string? LogDir { get; init; }

    /// <summary>
    /// Gets the model catalog JSON path URI, when enforced by policy.
    /// </summary>
    public string? ModelCatalogJson { get; init; }

    /// <summary>
    /// Gets managed hook requirements as raw JSON, when present.
    /// </summary>
    public JsonElement? Hooks { get; init; }

    /// <summary>
    /// Gets the enforced residency requirement, when present.
    /// </summary>
    public CodexResidencyRequirement? EnforceResidency { get; init; }

    /// <summary>
    /// Gets network requirements/proxy details, when present.
    /// </summary>
    /// <remarks>
    /// Upstream may gate this field behind experimental API capabilities.
    /// </remarks>
    public NetworkRequirements? Network { get; init; }

    /// <summary>
    /// Gets managed application requirements, when present.
    /// </summary>
    /// <remarks>
    /// Upstream may gate this field behind experimental API capabilities.
    /// </remarks>
    public ApplicationRequirements? Application { get; init; }

    /// <summary>
    /// Gets automatic review requirements, when present.
    /// </summary>
    public AutoReviewRequirements? AutoReview { get; init; }

    /// <summary>
    /// Gets the raw JSON requirements payload.
    /// </summary>
    public required JsonElement Raw { get; init; }
}

/// <summary>
/// Represents a managed announcement shown in a workspace.
/// </summary>
public sealed record class WorkspaceAnnouncement
{
    /// <summary>
    /// Gets the stable announcement identifier.
    /// </summary>
    public required string Id { get; init; }

    /// <summary>
    /// Gets the announcement message.
    /// </summary>
    public required string Message { get; init; }

    /// <summary>
    /// Gets the optional announcement title.
    /// </summary>
    public string? Title { get; init; }

    /// <summary>
    /// Gets the optional dismiss button label.
    /// </summary>
    public string? ButtonLabel { get; init; }
}

/// <summary>
/// Represents automatic review policy requirements.
/// </summary>
public sealed record class AutoReviewRequirements
{
    /// <summary>
    /// Gets model ids that require automatic review, when present.
    /// </summary>
    public IReadOnlyList<string>? RequiredOnModels { get; init; }

    /// <summary>
    /// Gets automatic-review ignore rules, when present.
    /// </summary>
    public IReadOnlyList<string>? IgnoreRules { get; init; }

    /// <summary>
    /// Gets the raw JSON requirements payload.
    /// </summary>
    public required JsonElement Raw { get; init; }
}

/// <summary>
/// Represents policy gates for computer-use flows.
/// </summary>
public sealed record class ComputerUseRequirements
{
    /// <summary>
    /// Gets whether locked-computer use is allowed.
    /// </summary>
    public bool? AllowLockedComputerUse { get; init; }

    /// <summary>
    /// Gets whether persistent app-access approval is allowed.
    /// </summary>
    public bool? AllowPersistentApproval { get; init; }

    /// <summary>
    /// Gets the default app-access requirement, when present.
    /// </summary>
    public AllowDenyRequirementValue? DefaultAppAccess { get; init; }

    /// <summary>
    /// Gets macOS app-access requirements, when present.
    /// </summary>
    public ComputerUseMacosRequirements? Macos { get; init; }

    /// <summary>
    /// Gets Windows app-access requirements, when present.
    /// </summary>
    public ComputerUseWindowsRequirements? Windows { get; init; }

    /// <summary>
    /// Gets the raw JSON requirements payload.
    /// </summary>
    public required JsonElement Raw { get; init; }
}

/// <summary>
/// Represents policy gates for browser-use flows.
/// </summary>
public sealed record class BrowserUseRequirements
{
    /// <summary>
    /// Gets managed browser-extension requirements, when present.
    /// </summary>
    public BrowserUseExtensionRequirements? Extension { get; init; }

    /// <summary>
    /// Gets whether WebMCP browser use is allowed.
    /// </summary>
    public bool? AllowWebMcp { get; init; }

    /// <summary>
    /// Gets whether browser history access is allowed.
    /// </summary>
    public bool? AllowHistoryAccess { get; init; }

    /// <summary>
    /// Gets whether browser-use auto review should be disabled.
    /// </summary>
    public bool? DisableAutoReview { get; init; }

    /// <summary>
    /// Gets whether persistent browser approval can be granted globally.
    /// </summary>
    public bool? AllowGlobalPersistentApproval { get; init; }

    /// <summary>
    /// Gets the default browser-origin policy, when present.
    /// </summary>
    public BrowserUseOriginPolicy? DefaultOriginPolicy { get; init; }

    /// <summary>
    /// Gets per-origin browser policies keyed by origin, when present.
    /// </summary>
    public IReadOnlyDictionary<string, BrowserUseOriginPolicy>? Origins { get; init; }

    /// <summary>
    /// Gets the raw JSON requirements payload.
    /// </summary>
    public required JsonElement Raw { get; init; }
}

/// <summary>
/// Represents managed requirements for the browser extension.
/// </summary>
public sealed record class BrowserUseExtensionRequirements
{
    /// <summary>
    /// Gets request headers the extension must attach, when present.
    /// </summary>
    public IReadOnlyList<BrowserUseRequestHeader>? RequestHeaders { get; init; }

    /// <summary>
    /// Gets the raw extension requirements payload.
    /// </summary>
    public required JsonElement Raw { get; init; }
}

/// <summary>
/// Represents a managed browser-extension request header.
/// </summary>
public sealed record class BrowserUseRequestHeader
{
    /// <summary>
    /// Gets the request header name.
    /// </summary>
    public required string Name { get; init; }

    /// <summary>
    /// Gets the request header value or value template.
    /// </summary>
    public required string Value { get; init; }
}

/// <summary>
/// Represents policy gates for feedback upload flows.
/// </summary>
public sealed record class FeedbackRequirements
{
    /// <summary>
    /// Gets whether feedback uploads are enabled.
    /// </summary>
    public bool? Enabled { get; init; }

    /// <summary>
    /// Gets the raw JSON requirements payload.
    /// </summary>
    public required JsonElement Raw { get; init; }
}
