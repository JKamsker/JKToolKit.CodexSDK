using System.Text.Json;
using JKToolKit.CodexSDK.AppServer.Protocol;
using JKToolKit.CodexSDK.Infrastructure.Json;
using JKToolKit.CodexSDK.AppServer;
using JKToolKit.CodexSDK.AppServer.Internal;
using JKToolKit.CodexSDK.AppServer.Notifications.V2AdditionalNotifications;

namespace JKToolKit.CodexSDK.AppServer.Notifications;

internal static partial class AppServerNotificationMapper
{
    private static AccountUpdatedNotification? TryMapAccountUpdated(JsonElement p)
    {
        try
        {
            return new AccountUpdatedNotification(
                AuthMode: CodexAppServerAccountParsers.ParseAuthModeOrNull(p, "authMode", AppServerMethods.AccountUpdated),
                PlanType: CodexAppServerAccountParsers.ParsePlanTypeOrNull(p, JsonFieldNames.PlanType, AppServerMethods.AccountUpdated),
                Params: p);
        }
        catch (InvalidOperationException)
        {
            return null;
        }
    }

    private static FsChangedNotification? TryMapFsChanged(JsonElement p)
    {
        var watchId = GetString(p, "watchId");
        if (string.IsNullOrWhiteSpace(watchId) ||
            !p.TryGetProperty("changedPaths", out var changedPathsElement) ||
            changedPathsElement.ValueKind != JsonValueKind.Array)
        {
            return null;
        }

        var changedPaths = new List<string>();
        foreach (var item in changedPathsElement.EnumerateArray())
        {
            if (item.ValueKind != JsonValueKind.String)
            {
                return null;
            }

            try
            {
                changedPaths.Add(CodexAppServerPathValidation.RequireAbsolutePayloadPath(
                    item.GetString(),
                    "changedPaths",
                    AppServerMethods.FsChanged));
            }
            catch (InvalidOperationException)
            {
                return null;
            }
        }

        return new FsChangedNotification(
            WatchId: watchId,
            ChangedPaths: changedPaths,
            Params: p);
    }

    private static McpServerStartupStatusUpdatedNotification? TryMapMcpServerStartupStatusUpdated(JsonElement p)
    {
        var name = GetString(p, JsonFieldNames.Name);
        var status = GetString(p, JsonFieldNames.Status);
        if (string.IsNullOrWhiteSpace(name) ||
            !TryParseMcpServerStartupState(status, out var parsedStatus))
        {
            return null;
        }

        ulong? durationMs = null;
        if (p.TryGetProperty("durationMs", out var duration) && duration.ValueKind != JsonValueKind.Null)
        {
            if (duration.ValueKind != JsonValueKind.Number || !duration.TryGetUInt64(out var parsedDuration))
                return null;
            durationMs = parsedDuration;
        }

        return new McpServerStartupStatusUpdatedNotification(
            Name: name,
            Status: parsedStatus,
            Error: GetStringOrNull(p, JsonFieldNames.Error),
            Params: p,
            ThreadId: GetStringOrNull(p, JsonFieldNames.ThreadId))
        {
            DurationMs = durationMs
        };
    }

    private static ServerRequestResolvedNotification? TryMapServerRequestResolved(JsonElement p)
    {
        var threadId = GetString(p, JsonFieldNames.ThreadId);
        if (string.IsNullOrWhiteSpace(threadId) ||
            !p.TryGetProperty("requestId", out var requestIdElement) ||
            !CodexRequestId.TryParse(requestIdElement, out var requestId))
        {
            return null;
        }

        return new ServerRequestResolvedNotification(threadId, requestId!, p);
    }

    private static ModelProviderAuthRecoveryNotification? TryMapModelProviderAuthRecovery(string method, JsonElement p)
    {
        if (!TryGetRequiredString(p, JsonFieldNames.ThreadId, out var threadId) ||
            !TryGetRequiredString(p, JsonFieldNames.TurnId, out var turnId) ||
            !TryGetRequiredString(p, "provider", out var provider) ||
            !TryGetRequiredString(p, JsonFieldNames.Message, out var message))
        {
            return null;
        }

        return new ModelProviderAuthRecoveryNotification(method, threadId, turnId, provider, message, p);
    }

    private static bool TryParseMcpServerStartupState(string? value, out McpServerStartupState status)
    {
        switch (value)
        {
            case "starting":
                status = McpServerStartupState.Starting;
                return true;
            case "ready":
                status = McpServerStartupState.Ready;
                return true;
            case "failed":
                status = McpServerStartupState.Failed;
                return true;
            case "cancelled":
                status = McpServerStartupState.Cancelled;
                return true;
            default:
                status = default;
                return false;
        }
    }
}
