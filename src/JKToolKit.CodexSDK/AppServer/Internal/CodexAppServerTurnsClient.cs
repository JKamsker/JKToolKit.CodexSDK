using System.Text.Json;
using JKToolKit.CodexSDK.Infrastructure.Json;
using JKToolKit.CodexSDK.AppServer.Protocol;
using JKToolKit.CodexSDK.AppServer.Protocol.SandboxPolicy;
using JKToolKit.CodexSDK.AppServer.Protocol.V2;
using JKToolKit.CodexSDK.Infrastructure.Internal;
using JKToolKit.CodexSDK.Infrastructure.JsonRpc;
using JKToolKit.CodexSDK.Models;
using UpstreamV2 = JKToolKit.CodexSDK.Generated.Upstream.AppServer.V2;

namespace JKToolKit.CodexSDK.AppServer.Internal;

internal sealed class CodexAppServerTurnsClient
{
    private readonly CodexAppServerClientOptions _options;
    private readonly Func<string, object?, CancellationToken, Task<JsonElement>> _sendRequestAsync;
    private readonly Func<string, object?, CancellationToken, Action?, Task<JsonElement>> _sendTrackedRequestAsync;
    private readonly Func<AppServerInitializeResult?> _initializeResult;
    private readonly Action<string, CodexTurnHandle> _registerTurnHandle;
    private readonly Action<string> _removeTurnHandle;
    private readonly CodexAppServerReadOnlyAccessOverridesSupport _readOnlyAccessOverridesSupport;
    private readonly Func<bool> _experimentalApiEnabled;
    private readonly Func<string, IDisposable> _trackTurnStart;

    public CodexAppServerTurnsClient(
        CodexAppServerClientOptions options,
        Func<string, object?, CancellationToken, Task<JsonElement>> sendRequestAsync,
        Func<AppServerInitializeResult?> initializeResult,
        Action<string, CodexTurnHandle> registerTurnHandle,
        Action<string> removeTurnHandle,
        CodexAppServerReadOnlyAccessOverridesSupport readOnlyAccessOverridesSupport,
        Func<bool> experimentalApiEnabled,
        Func<string, IDisposable> trackTurnStart,
        Func<string, object?, CancellationToken, Action?, Task<JsonElement>> sendTrackedRequestAsync)
    {
        _options = options ?? throw new ArgumentNullException(nameof(options));
        _sendRequestAsync = sendRequestAsync ?? throw new ArgumentNullException(nameof(sendRequestAsync));
        _initializeResult = initializeResult ?? throw new ArgumentNullException(nameof(initializeResult));
        _registerTurnHandle = registerTurnHandle ?? throw new ArgumentNullException(nameof(registerTurnHandle));
        _removeTurnHandle = removeTurnHandle ?? throw new ArgumentNullException(nameof(removeTurnHandle));
        _readOnlyAccessOverridesSupport = readOnlyAccessOverridesSupport ?? throw new ArgumentNullException(nameof(readOnlyAccessOverridesSupport));
        _experimentalApiEnabled = experimentalApiEnabled ?? throw new ArgumentNullException(nameof(experimentalApiEnabled));
        _trackTurnStart = trackTurnStart ?? throw new ArgumentNullException(nameof(trackTurnStart));
        _sendTrackedRequestAsync = sendTrackedRequestAsync ?? throw new ArgumentNullException(nameof(sendTrackedRequestAsync));
    }

    public Task<CodexTurnHandle> StartTurnAsync(string threadId, TurnStartOptions options, CancellationToken ct = default, Action? onIndeterminateStart = null)
    {
        ArgumentNullException.ThrowIfNull(options);
        return Diagnostics.CodexTelemetry.StartTurnAsync(new Facade.CodexTurnContext(threadId, options),
            token => StartTurnCoreAsync(threadId, options, token, onIndeterminateStart), ct);
    }

    private async Task<CodexTurnHandle> StartTurnCoreAsync(string threadId, TurnStartOptions options, CancellationToken ct, Action? onIndeterminateStart)
    {
        if (string.IsNullOrWhiteSpace(threadId))
            throw new ArgumentException("ThreadId cannot be empty or whitespace.", nameof(threadId));

        ArgumentNullException.ThrowIfNull(options);

        ValidateTurnToolOutput(options);

        ExperimentalApiGuards.ValidateTurnStart(options, experimentalApiEnabled: _experimentalApiEnabled());

        if (ContainsReadOnlyAccessOverrides(options.SandboxPolicy) &&
            Volatile.Read(ref _readOnlyAccessOverridesSupport.Value) == -1)
        {
            var ua = _initializeResult()?.UserAgent ?? "<unknown userAgent>";
            throw new InvalidOperationException(
                $"turn/start sandboxPolicy ReadOnlyAccess overrides were previously rejected by this app-server build. userAgent='{ua}'. Do not send ReadOnlyAccess fields unless your Codex app-server supports them.");
        }

        var turnStartParams = new TurnStartParams
        {
            ThreadId = threadId,
            DisabledPluginIds = options.DisabledPluginIds,
            ClientUserMessageId = options.ClientUserMessageId,
            TurnTrigger = options.TurnTrigger,
            ParentTurnId = options.ParentTurnId,
            RootTurnId = options.RootTurnId,
            Input = options.Input.Select(i => i.Wire).ToArray(),
            ToolOutput = options.ToolOutput,
            ResponsesApiClientMetadata = options.ResponsesApiClientMetadata,
            ResponsesApiClientMetadataPatch = options.ResponsesApiClientMetadataPatch,
            AdditionalContext = CodexAppServerWireBuilders.BuildAdditionalContext(
                options.AdditionalContext,
                nameof(TurnStartOptions.AdditionalContext)),
            Cwd = options.Cwd,
            RuntimeWorkspaceRoots = CodexAppServerWireBuilders.BuildRuntimeWorkspaceRoots(
                options.RuntimeWorkspaceRoots,
                nameof(TurnStartOptions.RuntimeWorkspaceRoots)),
            Environments = CodexAppServerWireBuilders.BuildEnvironments(
                options.Environments,
                nameof(TurnStartOptions.Environments)),
            ApprovalPolicy = CodexAppServerAskForApprovalWiring.BuildAskForApproval(options.AskForApproval, options.ApprovalPolicy),
            ApprovalsReviewer = options.ApprovalsReviewer,
            SandboxPolicy = options.SandboxPolicy,
            Permissions = options.PermissionProfileId,
            Model = options.Model?.Value,
            ServiceTier = CodexAppServerWireBuilders.BuildServiceTier(
                options.ServiceTier,
                options.ClearServiceTier,
                nameof(TurnStartOptions.ClearServiceTier)),
            ServiceTierForTurn = options.ServiceTierForTurn?.Value,
            Effort = options.Effort?.Value,
            Summary = options.Summary,
            Personality = options.Personality,
            OutputSchema = options.OutputSchema,
            CollaborationMode = options.CollaborationMode,
            CyberAccessProgram = options.CyberAccessProgram?.Value
        };

        using var pendingStart = _trackTurnStart(threadId);
        var dispatched = false;
        JsonElement result;
        try
        {
            result = await _sendTrackedRequestAsync("turn/start", turnStartParams, ct, () => dispatched = true);
        }
        catch (JsonRpcRemoteException ex) when (ex.Error.Code == JsonRpcErrorCodes.InvalidParams && ContainsReadOnlyAccessOverrides(options.SandboxPolicy))
        {
            if (CodexAppServerReadOnlyAccessOverridesSupport.ShouldMarkRejected(ex))
            {
                Interlocked.Exchange(ref _readOnlyAccessOverridesSupport.Value, -1);
            }

            var ua = _initializeResult()?.UserAgent ?? "<unknown userAgent>";
            var sandboxJson = JsonSerializer.Serialize(options.SandboxPolicy, CodexAppServerClient.CreateDefaultSerializerOptions());
            sandboxJson = CodexDiagnosticsSanitizer.Sanitize(sandboxJson, maxChars: DiagnosticLimits.JsonSnippetChars);

            var dataJson = ex.Error.Data is { ValueKind: not JsonValueKind.Null and not JsonValueKind.Undefined }
                ? ex.Error.Data.Value.GetRawText()
                : null;

            if (!string.IsNullOrWhiteSpace(dataJson))
            {
                dataJson = CodexDiagnosticsSanitizer.Sanitize(dataJson, maxChars: DiagnosticLimits.JsonSnippetChars);
            }

            var data = string.IsNullOrWhiteSpace(dataJson) ? string.Empty : $" Data: {dataJson}";

            throw new InvalidOperationException(
                $"turn/start rejected sandboxPolicy parameters. userAgent='{ua}'. sandboxPolicy={sandboxJson}. Error: {ex.Error.Code}: {ex.Error.Message}.{data}",
                ex);
        }
        catch (Exception ex) when (IsDefiniteRejection(ex))
        {
            // Explicit protocol/parameter rejection establishes that this request did not start a turn.
            throw;
        }
        catch
        {
            // Transport, response transformation, and server execution errors can follow acceptance.
            if (dispatched) onIndeterminateStart?.Invoke();
            throw;
        }

        if (ContainsReadOnlyAccessOverrides(options.SandboxPolicy))
        {
            Interlocked.Exchange(ref _readOnlyAccessOverridesSupport.Value, 1);
        }

        try
        {
            var turnId = CodexAppServerClientJson.ExtractTurnId(result);
            if (string.IsNullOrWhiteSpace(turnId))
                throw new InvalidOperationException($"turn/start returned no turn id. Raw result: {result}");
            return CreateTurnHandle(threadId, turnId, rawStartResponse: result);
        }
        catch
        {
            onIndeterminateStart?.Invoke();
            throw;
        }
    }

    private static bool IsDefiniteRejection(Exception error)
    {
        var remote = error as JsonRpcRemoteException ??
            (error is CodexExperimentalApiRequiredException ? error.InnerException as JsonRpcRemoteException : null);
        return remote?.Error.Code is -32700 or -32600 or -32601 or -32602;
    }

    public async Task<string> SteerTurnAsync(TurnSteerOptions options, CancellationToken ct = default)
    {
        var result = await SteerTurnRawAsync(options, ct);
        return result.TurnId;
    }

    public async Task<TurnSteerResult> SteerTurnRawAsync(TurnSteerOptions options, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(options);
        if (string.IsNullOrWhiteSpace(options.ThreadId))
            throw new ArgumentException("ThreadId cannot be empty or whitespace.", nameof(options.ThreadId));
        if (string.IsNullOrWhiteSpace(options.ExpectedTurnId))
            throw new ArgumentException("ExpectedTurnId cannot be empty or whitespace.", nameof(options.ExpectedTurnId));

        ExperimentalApiGuards.ValidateTurnSteer(options, experimentalApiEnabled: _experimentalApiEnabled());

        try
        {
            var raw = await _sendRequestAsync(
                AppServerMethods.TurnSteer,
                CodexAppServerClient.BuildTurnSteerParams(options),
                ct);

            var turnId = CodexAppServerClientJson.ExtractTurnId(raw);
            if (string.IsNullOrWhiteSpace(turnId))
            {
                throw new InvalidOperationException(
                    $"turn/steer returned no turn id. Raw result: {raw}");
            }

            return new TurnSteerResult
            {
                TurnId = turnId,
                Raw = raw
            };
        }
        catch (JsonRpcRemoteException ex)
        {
            var ua = _initializeResult()?.UserAgent;
            throw new CodexAppServerRequestFailedException(
                method: AppServerMethods.TurnSteer,
                errorCode: ex.Error.Code,
                errorMessage: $"{ex.Error.Message} (expectedTurnId='{options.ExpectedTurnId}')",
                errorData: ex.Error.Data,
                userAgent: ua,
                innerException: ex);
        }
    }

    public async Task<ReviewStartResult> StartReviewAsync(ReviewStartOptions options, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(options);
        if (string.IsNullOrWhiteSpace(options.ThreadId))
            throw new ArgumentException("ThreadId cannot be empty or whitespace.", nameof(options.ThreadId));
        ArgumentNullException.ThrowIfNull(options.Target);

        // Detached reviews receive a server-chosen thread ID in the startup response.
        using var pendingStart = _trackTurnStart(string.Empty);
        JsonElement result;
        try
        {
            result = await _sendRequestAsync(
                AppServerMethods.ReviewStart,
                CodexAppServerClient.BuildReviewStartParams(options),
                ct);
        }
        catch (JsonRpcRemoteException ex)
        {
            var ua = _initializeResult()?.UserAgent;
            throw new CodexAppServerRequestFailedException(
                method: AppServerMethods.ReviewStart,
                errorCode: ex.Error.Code,
                errorMessage: ex.Error.Message,
                errorData: ex.Error.Data,
                userAgent: ua,
                innerException: ex);
        }

        var turnObj = CodexAppServerClientJson.TryGetObject(result, JsonFieldNames.Turn) ?? result;
        var reviewThreadId = CodexAppServerClientJson.GetStringOrNull(result, "reviewThreadId");
        if (string.IsNullOrWhiteSpace(reviewThreadId))
        {
            throw new InvalidOperationException(
                $"review/start returned no review thread id. Raw result: {result}");
        }

        var turnId = CodexAppServerClientJson.ExtractTurnId(turnObj);
        if (string.IsNullOrWhiteSpace(turnId))
        {
            throw new InvalidOperationException(
                $"review/start returned no turn id. Raw result: {result}");
        }

        return new ReviewStartResult
        {
            Turn = CreateTurnHandle(reviewThreadId, turnId, supportsSteer: false),
            ReviewThreadId = reviewThreadId,
            Raw = result
        };
    }

    private CodexTurnHandle CreateTurnHandle(string threadId, string turnId, bool supportsSteer = true, JsonElement? rawStartResponse = null)
    {
        var handle = new CodexTurnHandle(
            threadId,
            turnId,
            interrupt: c => InterruptAsync(threadId, turnId, c),
            steer: supportsSteer ? (Func<IReadOnlyList<TurnInputItem>, CancellationToken, Task<string>>)((input, c) => SteerTurnAsync(new TurnSteerOptions { ThreadId = threadId, ExpectedTurnId = turnId, Input = input }, c)) : null,
            steerRaw: supportsSteer ? (Func<IReadOnlyList<TurnInputItem>, CancellationToken, Task<TurnSteerResult>>)((input, c) => SteerTurnRawAsync(new TurnSteerOptions { ThreadId = threadId, ExpectedTurnId = turnId, Input = input }, c)) : null,
            onDispose: () =>
            {
                _removeTurnHandle(turnId);
            },
            bufferCapacity: _options.NotificationBufferCapacity,
            rawStartResponse: rawStartResponse);

        _registerTurnHandle(turnId, handle);

        return handle;
    }

    private Task InterruptAsync(string threadId, string turnId, CancellationToken ct) =>
        _sendRequestAsync(
            "turn/interrupt",
            new UpstreamV2.TurnInterruptParams { ThreadId = threadId, TurnId = turnId },
            ct);

    private static void ValidateTurnToolOutput(TurnStartOptions options)
    {
        if (options.ToolOutput is null)
        {
            return;
        }

        if (options.Input.Count > 0)
        {
            throw new ArgumentException("ToolOutput cannot be combined with non-empty Input.", nameof(options));
        }

        if (string.IsNullOrWhiteSpace(options.ToolOutput.Name))
        {
            throw new ArgumentException("ToolOutput.Name cannot be empty or whitespace.", nameof(options));
        }

        if (options.ToolOutput.Output.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined)
        {
            throw new ArgumentException("ToolOutput.Output cannot be null or undefined.", nameof(options));
        }

        if (options.ToolOutput.Output.ValueKind is not JsonValueKind.String and not JsonValueKind.Array)
        {
            throw new ArgumentException("ToolOutput.Output must be a string or an array of content items.", nameof(options));
        }

        if (options.ToolOutput.Kind is FunctionCallOutputKind.Delegation or FunctionCallOutputKind.Automation &&
            options.ToolOutput.Output.ValueKind != JsonValueKind.String)
        {
            throw new ArgumentException("Delegation and automation tool output must be a string.", nameof(options));
        }
    }

    private static bool ContainsReadOnlyAccessOverrides(SandboxPolicy? policy) =>
        policy switch
        {
            SandboxPolicy.ReadOnly r => r.Access is not null,
            SandboxPolicy.WorkspaceWrite w => w.ReadOnlyAccess is not null,
            _ => false
        };

}
