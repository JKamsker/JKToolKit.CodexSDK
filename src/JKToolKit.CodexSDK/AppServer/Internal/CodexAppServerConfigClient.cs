using System.Text.Json;
using JKToolKit.CodexSDK.AppServer.Protocol;
using JKToolKit.CodexSDK.Infrastructure.Json;
using JKToolKit.CodexSDK.AppServer.Protocol.V2;
using JKToolKit.CodexSDK.Infrastructure.Internal;
using JKToolKit.CodexSDK.Infrastructure.JsonRpc;
using Microsoft.Extensions.Logging;
using UpstreamV2 = JKToolKit.CodexSDK.Generated.Upstream.AppServer.V2;

namespace JKToolKit.CodexSDK.AppServer.Internal;

internal sealed partial class CodexAppServerConfigClient
{
    private readonly Func<string, object?, CancellationToken, Task<JsonElement>> _sendRequestAsync;
    private readonly Func<bool> _experimentalApiEnabled;

    public CodexAppServerConfigClient(
        Func<string, object?, CancellationToken, Task<JsonElement>> sendRequestAsync,
        Func<bool> experimentalApiEnabled,
        ILogger logger)
    {
        _sendRequestAsync = sendRequestAsync ?? throw new ArgumentNullException(nameof(sendRequestAsync));
        _experimentalApiEnabled = experimentalApiEnabled ?? throw new ArgumentNullException(nameof(experimentalApiEnabled));
        _ = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<ConfigRequirementsReadResult> ReadConfigRequirementsAsync(CancellationToken ct = default)
    {
        var result = await _sendRequestAsync(
            "configRequirements/read",
            null,
            ct);

        return new ConfigRequirementsReadResult
        {
            SupportsIndependentSpeedModes = CodexAppServerClientJson.GetBoolOrNull(result, "supportsIndependentSpeedModes"),
            Requirements = CodexAppServerClientConfigRequirementsParser.ParseConfigRequirementsReadRequirements(result, experimentalApiEnabled: _experimentalApiEnabled()),
            Raw = result
        };
    }

    public async Task<ConfigReadResult> ReadConfigAsync(ConfigReadOptions options, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(options);

        var result = await _sendRequestAsync(
            "config/read",
            new ConfigReadParams
            {
                IncludeLayers = options.IncludeLayers,
                ExcludeOrigins = options.ExcludeOrigins,
                Cwd = options.Cwd
            },
            ct);

        return CodexAppServerClientConfigReadParsers.ParseConfigReadResult(result);
    }

    public async Task<AccountReadResult> ReadAccountAsync(AccountReadOptions options, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(options);

        var result = await _sendRequestAsync(
            "account/read",
            new
            {
                refreshToken = options.RefreshToken
            },
            ct);

        var account = CodexAppServerClientJson.TryGetObject(result, JsonFieldNames.Account);
        var workspaceRouting = CodexAppServerClientJson.TryGetObject(result, "workspaceRouting");

        return new AccountReadResult
        {
            UserId = CodexAppServerClientJson.GetStringOrNull(result, "userId"),
            Account = account.HasValue ? account.Value.Clone() : null,
            AccountInfo = CodexAppServerAccountParsers.ParseAccountOrNull(result, JsonFieldNames.Account, "account/read response"),
            RequiresOpenaiAuth = CodexAppServerClientJson.GetRequiredBool(result, JsonFieldNames.RequiresOpenaiAuth, "account/read response"),
            WorkspaceRouting = workspaceRouting is { } routing
                ? new AccountWorkspaceRouting
                {
                    ChatGptAccountId = CodexAppServerClientJson.GetRequiredString(routing, JsonFieldNames.ChatgptAccountId, "account/read workspaceRouting"),
                    BackendOrigin = CodexAppServerClientJson.GetRequiredString(routing, "backendOrigin", "account/read workspaceRouting"),
                    AccountRoutingOverride = CodexAppServerClientJson.GetRequiredString(routing, "accountRoutingOverride", "account/read workspaceRouting"),
                    Raw = routing.Clone()
                }
                : null,
            Raw = result
        };
    }

    public async Task<AccountRateLimitsReadResult> ReadAccountRateLimitsAsync(AccountRateLimitsReadOptions options, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(options);

        var result = await _sendRequestAsync(
            "account/rateLimits/read",
            BuildAccountRateLimitsReadParams(options),
            ct);

        var rateLimits = CodexAppServerClientJson.TryGetObject(result, JsonFieldNames.RateLimits);

        IReadOnlyDictionary<string, JsonElement>? rateLimitsByLimitId = null;
        var byLimitId = CodexAppServerClientJson.TryGetObject(result, "rateLimitsByLimitId");
        if (byLimitId.HasValue)
        {
            var parsed = new Dictionary<string, JsonElement>(StringComparer.Ordinal);
            foreach (var property in byLimitId.Value.EnumerateObject())
            {
                if (property.Value.ValueKind is JsonValueKind.Undefined or JsonValueKind.Null)
                {
                    continue;
                }

                parsed[property.Name] = property.Value.Clone();
            }

            rateLimitsByLimitId = parsed;
        }

        return new AccountRateLimitsReadResult
        {
            AccountId = CodexAppServerClientJson.GetStringOrNull(result, "accountId"),
            RateLimits = rateLimits.HasValue ? rateLimits.Value.Clone() : EmptyObject(),
            RateLimitsByLimitId = rateLimitsByLimitId,
            OrdinaryUsageAllowed = CodexAppServerClientJson.GetBoolOrNull(result, "ordinaryUsageAllowed"),
            RateLimitUpsell = CodexAppServerClientJson.TryGetElement(result, "rateLimitUpsell")?.Clone(),
            RateLimitResetCredits = ParseRateLimitResetCredits(result),
            Raw = result
        };
    }

    private static object? BuildAccountRateLimitsReadParams(AccountRateLimitsReadOptions options)
    {
        if (options.ThreadId is null && options.SupportsLunaReserve is null && options.ExcludeResetCreditDetails is null)
        {
            return null;
        }

        return new UpstreamV2.GetAccountRateLimitsParams
        {
            ThreadId = options.ThreadId,
            SupportsLunaReserve = options.SupportsLunaReserve,
            ExcludeResetCreditDetails = options.ExcludeResetCreditDetails
        };
    }

    public async Task<RemoteSkillsReadResult> ReadRemoteSkillsAsync(CancellationToken ct = default)
    {
        var emptyParams = new { };
        JsonElement result;
        try
        {
            result = await _sendRequestAsync(AppServerMethods.SkillsRemoteList, emptyParams, ct);
        }
        catch (JsonRpcRemoteException ex) when (IsUnknownVariant(ex, AppServerMethods.SkillsRemoteList))
        {
            result = await _sendRequestAsync("skills/remote/read", emptyParams, ct);
        }

        return new RemoteSkillsReadResult
        {
            Skills = CodexAppServerClientSkillsAppsParsers.ParseRemoteSkillsReadSkills(result),
            Raw = result
        };
    }

    public async Task<RemoteSkillWriteResult> WriteRemoteSkillAsync(string hazelnutId, bool isPreload, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(hazelnutId))
            throw new ArgumentException("HazelnutId cannot be empty or whitespace.", nameof(hazelnutId));

        var writeParams = new SkillsRemoteWriteParams
        {
            HazelnutId = hazelnutId,
            IsPreload = isPreload
        };

        JsonElement result;
        try
        {
            result = await _sendRequestAsync(
                AppServerMethods.SkillsRemoteExport,
                writeParams,
                ct);
        }
        catch (JsonRpcRemoteException ex) when (IsUnknownVariant(ex, AppServerMethods.SkillsRemoteExport))
        {
            result = await _sendRequestAsync(
                "skills/remote/write",
                writeParams,
                ct);
        }

        return new RemoteSkillWriteResult
        {
            Id = CodexAppServerClientJson.GetStringOrNull(result, JsonFieldNames.Id),
            Name = CodexAppServerClientJson.GetStringOrNull(result, JsonFieldNames.Name),
            Path = CodexAppServerClientJson.GetStringOrNull(result, JsonFieldNames.Path),
            Raw = result
        };
    }

    public async Task<SkillsConfigWriteResult> WriteSkillsConfigAsync(SkillsConfigWriteOptions options, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(options);

        var hasPath = !string.IsNullOrWhiteSpace(options.Path);
        var hasName = !string.IsNullOrWhiteSpace(options.Name);
        if (hasPath == hasName)
        {
            throw new ArgumentException("Exactly one of Path or Name must be provided.", nameof(options));
        }

        if (hasPath)
        {
            CodexAppServerPathValidation.ValidateRequiredAbsolutePath(options.Path, nameof(options), "Path");
        }

        var result = await _sendRequestAsync(
            "skills/config/write",
            new SkillsConfigWriteParams
            {
                Enabled = options.Enabled,
                Path = hasPath ? options.Path : null,
                Name = hasName ? options.Name : null
            },
            ct);

        return new SkillsConfigWriteResult
        {
            EffectiveEnabled = CodexAppServerClientJson.GetBoolOrNull(result, JsonFieldNames.EffectiveEnabled),
            Raw = result
        };
    }

    public async Task<AccountLoginStartResult> StartAccountLoginAsync(AccountLoginStartOptions options, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(options);
        if (options is AccountLoginStartOptions.ChatGptAuthTokens && !_experimentalApiEnabled())
        {
            throw new CodexExperimentalApiRequiredException("account/login/start.chatgptAuthTokens");
        }

        var result = await _sendRequestAsync(
            AppServerMethods.AccountLoginStart,
            CodexAppServerAccountLoginParsers.BuildStartParams(options),
            ct);

        return CodexAppServerAccountLoginParsers.ParseStartResult(result);
    }

    public async Task<AccountLoginCancelResult> CancelAccountLoginAsync(string loginId, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(loginId))
            throw new ArgumentException("LoginId cannot be empty or whitespace.", nameof(loginId));

        var result = await _sendRequestAsync(
            "account/login/cancel",
            new UpstreamV2.CancelLoginAccountParams
            {
                LoginId = loginId
            },
            ct);

        return CodexAppServerAccountLoginParsers.ParseCancelResult(result);
    }

    public async Task<ExternalAgentConfigDetectResult> DetectExternalAgentConfigAsync(ExternalAgentConfigDetectOptions options, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(options);

        var result = await _sendRequestAsync(
            "externalAgentConfig/detect",
            options,
            ct);

        var itemsArray = CodexAppServerClientJson.TryGetArray(result, JsonFieldNames.Items)
            ?? throw new InvalidOperationException("Missing required property 'items' on externalAgentConfig/detect response.");

        var items = new List<ExternalAgentConfigMigrationItem>();
        var i = 0;
        foreach (var item in itemsArray.EnumerateArray())
        {
            if (item.ValueKind != JsonValueKind.Object)
            {
                throw new InvalidOperationException(
                    $"externalAgentConfig/detect items[{i}] must be an object. valueKind={item.ValueKind}");
            }

            var description = CodexAppServerClientJson.GetStringOrNull(item, JsonFieldNames.Description);
            if (string.IsNullOrWhiteSpace(description))
            {
                throw new InvalidOperationException(
                    $"externalAgentConfig/detect items[{i}] missing required string property 'description'.");
            }

            var itemTypeRaw = CodexAppServerClientJson.GetStringOrNull(item, JsonFieldNames.ItemType);
            if (!ExternalAgentConfigMigrationItemTypeExtensions.TryParseWireValue(itemTypeRaw, out var itemType))
            {
                throw new InvalidOperationException(
                    $"externalAgentConfig/detect items[{i}] has unknown required itemType '{itemTypeRaw ?? "<null>"}'.");
            }

            items.Add(new ExternalAgentConfigMigrationItem
            {
                Cwd = ParseOptionalStringProperty(item, JsonFieldNames.Cwd, $"externalAgentConfig/detect items[{i}]"),
                Description = description,
                ItemType = itemType
            });

            i++;
        }

        return new ExternalAgentConfigDetectResult
        {
            Items = items,
            Raw = result
        };
    }

    public async Task ImportExternalAgentConfigAsync(IReadOnlyList<ExternalAgentConfigMigrationItem> migrationItems, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(migrationItems);

        for (var i = 0; i < migrationItems.Count; i++)
        {
            var item = migrationItems[i];
            if (item is null)
                throw new ArgumentException($"Migration item at index {i} cannot be null.", nameof(migrationItems));
        }

        _ = await _sendRequestAsync(
            "externalAgentConfig/import",
            new ExternalAgentConfigImportParams { MigrationItems = migrationItems },
            ct);
    }

    public Task<bool> StartWindowsSandboxSetupAsync(string mode, CancellationToken ct = default) =>
        StartWindowsSandboxSetupAsync(
            new WindowsSandboxSetupStartOptions(WindowsSandboxSetupMode.Parse(mode)),
            ct);

    public async Task<bool> StartWindowsSandboxSetupAsync(WindowsSandboxSetupStartOptions options, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(options);
        if (string.IsNullOrWhiteSpace(options.Mode.Value))
            throw new ArgumentException("Mode cannot be empty or whitespace.", nameof(options));

        var result = await _sendRequestAsync(
            "windowsSandbox/setupStart",
            new
            {
                mode = options.Mode.Value,
                cwd = options.Cwd
            },
            ct);

        var started = CodexAppServerClientJson.GetBoolOrNull(result, "started");
        if (started is null)
        {
            var raw = CodexDiagnosticsSanitizer.Sanitize(result.GetRawText(), maxChars: DiagnosticLimits.JsonSnippetChars);
            throw new InvalidOperationException($"windowsSandbox/setupStart response missing boolean 'started'. result={raw}");
        }

        return started.Value;
    }

    private static JsonElement EmptyObject()
    {
        using var emptyDoc = JsonDocument.Parse("{}");
        return emptyDoc.RootElement.Clone();
    }

    private static string? ParseOptionalStringProperty(JsonElement obj, string propertyName, string context)
    {
        var value = CodexAppServerClientJson.TryGetElement(obj, propertyName);
        if (value is null || value.Value.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined)
        {
            return null;
        }

        if (value.Value.ValueKind != JsonValueKind.String)
        {
            throw new InvalidOperationException($"{context} property '{propertyName}' must be a string or null.");
        }

        return value.Value.GetString();
    }

    private static bool IsUnknownVariant(JsonRpcRemoteException ex, string method)
    {
        var error = ex.Error;
        if (error is null)
        {
            return false;
        }

        if (error.Code == JsonRpcErrorCodes.MethodNotFound)
        {
            return true;
        }

        if (error.Code != JsonRpcErrorCodes.InvalidRequest)
        {
            return false;
        }

        var msg = error.Message;
        if (string.IsNullOrWhiteSpace(msg))
        {
            return false;
        }

        if (!msg.Contains("unknown variant", StringComparison.OrdinalIgnoreCase) &&
            !msg.Contains("unhandled server request", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        return string.IsNullOrWhiteSpace(method) || msg.Contains(method, StringComparison.OrdinalIgnoreCase);
    }
}
