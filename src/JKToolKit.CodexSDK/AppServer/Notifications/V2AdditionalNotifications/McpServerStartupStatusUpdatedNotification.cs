using System.Text.Json;
using JKToolKit.CodexSDK.AppServer.Protocol;

namespace JKToolKit.CodexSDK.AppServer.Notifications.V2AdditionalNotifications;

/// <summary>
/// Notification emitted when an MCP server startup status changes.
/// </summary>
public sealed record class McpServerStartupStatusUpdatedNotification : AppServerNotification
{
    /// <summary>
    /// Gets the owning thread id, when the startup status is scoped to a thread.
    /// </summary>
    public string? ThreadId { get; }

    /// <summary>
    /// Gets the MCP server name.
    /// </summary>
    public string Name { get; }

    /// <summary>
    /// Gets the startup status value.
    /// </summary>
    public McpServerStartupState Status { get; }

    /// <summary>
    /// Gets an optional startup error when status indicates failure.
    /// </summary>
    public string? Error { get; }

    /// <summary>
    /// Gets the measured startup duration in milliseconds, or null when unavailable.
    /// </summary>
    public ulong? DurationMs { get; init; }

    /// <summary>
    /// Initializes a new instance of <see cref="McpServerStartupStatusUpdatedNotification"/>.
    /// </summary>
    public McpServerStartupStatusUpdatedNotification(
        string Name,
        McpServerStartupState Status,
        string? Error,
        JsonElement Params,
        string? ThreadId = null)
        : base(AppServerMethods.McpServerStartupStatusUpdated, Params)
    {
        this.ThreadId = ThreadId;
        this.Name = Name;
        this.Status = Status;
        this.Error = Error;
    }
}
