using System.Linq;
using System.Text.Json;
using FluentAssertions;
using JKToolKit.CodexSDK.AppServer;
using JKToolKit.CodexSDK.AppServer.Protocol.V2;
using JKToolKit.CodexSDK.Infrastructure.JsonRpc;
using JKToolKit.CodexSDK.Infrastructure.JsonRpc.Messages;
using JKToolKit.CodexSDK.Infrastructure.Stdio;
using Microsoft.Extensions.Logging.Abstractions;

namespace JKToolKit.CodexSDK.Tests.Unit;

public sealed class McpServerWrappersTests
{
    [Fact]
    public void McpServerStartupFailureReason_DefaultAndFailedTryParse_AreSafe()
    {
        var defaultReason = default(McpServerStartupFailureReason);

        defaultReason.Value.Should().BeEmpty();
        ((string)defaultReason).Should().BeEmpty();
        defaultReason.ToString().Should().BeEmpty();

        McpServerStartupFailureReason.TryParse(null, out var parsed).Should().BeFalse();
        parsed.Should().Be(defaultReason);
        parsed.Value.Should().BeEmpty();
    }

    [Fact]
    public async Task ReloadMcpServersAsync_CallsExpectedMethod()
    {
        var rpc = new FakeRpc
        {
            AssertMethod = "config/mcpServer/reload",
            AssertParams = p => p.Should().BeNull(),
            Result = JsonSerializer.SerializeToElement(new { })
        };

        await using var client = new CodexAppServerClient(
            new CodexAppServerClientOptions(),
            new FakeProcess(),
            rpc,
            NullLogger.Instance,
            startExitWatcher: false);

        await client.ReloadMcpServersAsync();
    }

    [Fact]
    public async Task ListMcpServerStatusAsync_CallsExpectedMethod_AndParsesServers()
    {
        var rawResult = JsonSerializer.SerializeToElement(new
        {
            data = new object[]
            {
                new
                {
                    name = "docs",
                    environmentId = "env_docs",
                    pluginId = "plug_docs",
                    httpOrigin = "https://mcp.example.com",
                    authStatus = "notLoggedIn",
                    runtimeStatus = "authenticationRequired",
                    status = "failed",
                    error = "reauth required",
                    toolsError = "tool discovery failed",
                    failureReason = "reauthenticationRequired",
                    serverInfo = new
                    {
                        name = "lookup-server",
                        title = "Lookup Server",
                        version = "1.0.0"
                    },
                    serverCapabilities = new { tools = new { listChanged = true } },
                    tools = new
                    {
                        search = new { name = "search", description = "Search", inputSchema = new { type = "object" } }
                    },
                    resources = Array.Empty<object>(),
                    resourceTemplates = Array.Empty<object>()
                }
            },
            nextCursor = (string?)null
        });

        var rpc = new FakeRpc
        {
            AssertMethod = "mcpServerStatus/list",
            AssertParams = p =>
            {
                p.Should().BeOfType<ListMcpServerStatusParams>();
                var typed = (ListMcpServerStatusParams)p!;
                typed.Cursor.Should().Be("0");
                typed.Limit.Should().Be(10);
                typed.Detail.Should().Be("toolsAndAuthOnly");
                typed.ThreadId.Should().Be("thr_1");
                typed.ServerName.Should().Be("docs");
                typed.ConnectorId.Should().Be("connector_docs");
                typed.EnvironmentId.Should().Be("env_docs");
            },
            Result = rawResult
        };

        await using var client = new CodexAppServerClient(
            new CodexAppServerClientOptions(),
            new FakeProcess(),
            rpc,
            NullLogger.Instance,
            startExitWatcher: false);

        var page = await client.ListMcpServerStatusAsync(new McpServerStatusListOptions
        {
            Cursor = "0",
            EnvironmentId = "env_docs",
            Limit = 10,
            ThreadId = "thr_1",
            ServerName = "docs",
            ConnectorId = "connector_docs",
            Detail = McpServerStatusDetail.ToolsAndAuthOnly
        });

        page.Servers.Should().HaveCount(1);
        page.Servers[0].Name.Should().Be("docs");
        page.Servers[0].EnvironmentId.Should().Be("env_docs");
        page.Servers[0].PluginId.Should().Be("plug_docs");
        page.Servers[0].HttpOrigin.Should().Be("https://mcp.example.com");
        page.Servers[0].AuthStatus.Should().Be(McpAuthStatus.NotLoggedIn);
        page.Servers[0].RuntimeStatus.Should().Be(McpServerRuntimeStatus.AuthenticationRequired);
        page.Servers[0].StartupStatus.Should().Be("failed");
        page.Servers[0].Error.Should().Be("reauth required");
        page.Servers[0].ToolsError.Should().Be("tool discovery failed");
        page.Servers[0].FailureReason.Should().Be(McpServerStartupFailureReason.ReauthenticationRequired);
        page.Servers[0].ServerInfo.Should().NotBeNull();
        page.Servers[0].ServerInfo!.Title.Should().Be("Lookup Server");
        page.Servers[0].ServerCapabilities!.Value.GetProperty("tools").GetProperty("listChanged").GetBoolean().Should().BeTrue();
        page.Servers[0].Tools.Should().ContainSingle(t => t.Name == "search");
    }

    [Fact]
    public async Task ReadMcpResourceAsync_CallsExpectedMethod_AndParsesContents()
    {
        var rawResult = JsonSerializer.SerializeToElement(new
        {
            originCallId = "call_1",
            contents = new object[]
            {
                new
                {
                    uri = "resource://docs/readme",
                    mimeType = "text/plain",
                    text = "hello"
                },
                new
                {
                    uri = "resource://docs/blob",
                    mimeType = "application/octet-stream",
                    blob = "AQID"
                }
            }
        });

        var rpc = new FakeRpc
        {
            AssertMethod = "mcpResource/read",
            AssertParams = p =>
            {
                p.Should().NotBeNull();
                JsonSerializer.Serialize(p, new JsonSerializerOptions(JsonSerializerDefaults.Web))
                    .Should().Contain("\"server\":\"docs\"")
                    .And.Contain("\"environmentId\":\"env_docs\"")
                    .And.Contain("\"threadId\":\"thr_1\"")
                    .And.Contain("\"originCallId\":\"call_1\"")
                    .And.Contain("\"connectorId\":\"calendar\"")
                    .And.Contain("\"target\":{\"connectorId\":\"calendar-app\",\"linkId\":\"link_1\"}")
                    .And.Contain("\"uri\":\"resource://docs/readme\"");
            },
            Result = rawResult
        };

        await using var client = new CodexAppServerClient(
            new CodexAppServerClientOptions(),
            new FakeProcess(),
            rpc,
            NullLogger.Instance,
            startExitWatcher: false);

        var result = await client.ReadMcpResourceAsync(new McpResourceReadOptions
        {
            Server = "docs",
            EnvironmentId = "env_docs",
            ThreadId = "thr_1",
            OriginCallId = "call_1",
            ConnectorId = "calendar",
            Target = new McpResourceReadTarget { ConnectorId = "calendar-app", LinkId = "link_1" },
            Uri = "resource://docs/readme"
        });

        result.OriginCallId.Should().Be("call_1");
        result.Contents.Should().HaveCount(2);
        result.Contents[0].Text.Should().Be("hello");
        result.Contents[0].BlobBase64.Should().BeNull();
        result.Contents[1].BlobBase64.Should().Be("AQID");
        result.Contents[1].Text.Should().BeNull();
    }

    [Fact]
    public async Task ReadMcpResourceAsync_AllowsThreadlessRead_ButOriginRequiresThread()
    {
        var rpc = new FakeRpc
        {
            AssertMethod = "mcpResource/read",
            AssertParams = p =>
            {
                JsonSerializer.Serialize(p, CodexAppServerClient.CreateDefaultSerializerOptions())
                    .Should().Contain("\"server\":\"docs\"")
                    .And.NotContain("threadId");
            },
            Result = JsonSerializer.SerializeToElement(new
            {
                contents = new[] { new { uri = "resource://docs/readme", text = "hello" } }
            })
        };

        await using var client = new CodexAppServerClient(
            new CodexAppServerClientOptions(),
            new FakeProcess(),
            rpc,
            NullLogger.Instance,
            startExitWatcher: false);

        await client.ReadMcpResourceAsync(new McpResourceReadOptions
        {
            Server = "docs",
            Uri = "resource://docs/readme"
        });

        var act = async () => await client.ReadMcpResourceAsync(new McpResourceReadOptions
        {
            Server = "docs",
            OriginCallId = "call_1",
            Uri = "resource://docs/readme"
        });

        await act.Should().ThrowAsync<ArgumentException>()
            .WithMessage("*OriginCallId requires ThreadId*");
    }

    [Fact]
    public async Task StartMcpServerOauthLoginAsync_CallsExpectedMethod_AndParsesAuthorizationUrl()
    {
        var rawResult = JsonSerializer.SerializeToElement(new
        {
            authorizationUrl = "https://example.com/oauth"
        });

        var rpc = new FakeRpc
        {
            AssertMethod = "mcpServer/oauth/login",
            AssertParams = p =>
            {
                p.Should().BeOfType<McpServerOauthLoginParams>();
                var typed = (McpServerOauthLoginParams)p!;
                typed.Name.Should().Be("my-server");
                typed.EnvironmentId.Should().Be("env_docs");
                typed.ThreadId.Should().Be("thr_1");
                typed.ClientRegistration.Should().Be("cimd");
                typed.TimeoutSecs.Should().Be(30);
                typed.Scopes.Should().BeNull();
            },
            Result = rawResult
        };

        await using var client = new CodexAppServerClient(
            new CodexAppServerClientOptions(),
            new FakeProcess(),
            rpc,
            NullLogger.Instance,
            startExitWatcher: false);

        var result = await client.StartMcpServerOauthLoginAsync(new McpServerOauthLoginOptions
        {
            Name = "my-server",
            EnvironmentId = "env_docs",
            ThreadId = "thr_1",
            ClientRegistration = McpServerOauthClientRegistration.Cimd,
            TimeoutSeconds = 30
        });

        result.AuthorizationUrl.Should().Be("https://example.com/oauth");
    }

    [Fact]
    public void CodexConfigOverridesBuilder_SetsMcpServerKeys_AsDottedPaths()
    {
        var overrides = new CodexConfigOverridesBuilder()
            .SetMcpServerStdio(
                name: "shell-tool",
                command: "npx",
                args: ["-y", "@openai/codex-shell-tool-mcp"],
                enabled: true,
                required: false)
            .SetMcpServerStreamableHttp(
                name: "remote-tool",
                url: "https://mcp.example.test",
                oauthClientId: "registered-client",
                oauthClientSecret: "opaque-credential")
            .SetMcpServerTool(
                serverName: "shell-tool",
                toolName: "search",
                approvalMode: "prompt",
                outputTokenLimit: 30_000);

        var element = overrides.Build();

        element.ValueKind.Should().Be(JsonValueKind.Object);
        element.TryGetProperty("mcp_servers.shell-tool.command", out var cmd).Should().BeTrue();
        cmd.GetString().Should().Be("npx");

        element.TryGetProperty("mcp_servers.shell-tool.args", out var args).Should().BeTrue();
        args.ValueKind.Should().Be(JsonValueKind.Array);
        args.EnumerateArray().Select(a => a.GetString()).Should().Equal("-y", "@openai/codex-shell-tool-mcp");

        element.TryGetProperty("mcp_servers.shell-tool.tools.search.approval_mode", out var approvalMode).Should().BeTrue();
        approvalMode.GetString().Should().Be("prompt");

        element.TryGetProperty("mcp_servers.shell-tool.tools.search.output_token_limit", out var outputTokenLimit).Should().BeTrue();
        outputTokenLimit.GetInt64().Should().Be(30_000);
        element.GetProperty("mcp_servers.remote-tool.oauth.client_id").GetString().Should().Be("registered-client");
        element.GetProperty("mcp_servers.remote-tool.oauth.client_secret").GetString().Should().Be("opaque-credential");
    }

    [Fact]
    public void CodexConfigOverridesBuilder_RequiresClientIdForMcpOauthClientSecret()
    {
        var act = () => new CodexConfigOverridesBuilder().SetMcpServerStreamableHttp(
            "remote-tool",
            "https://mcp.example.test",
            oauthClientSecret: "opaque-credential");

        act.Should().Throw<ArgumentException>().WithParameterName("oauthClientId");
    }

    [Fact]
    public void CodexConfigOverridesBuilder_RejectsNonPositiveMcpToolOutputLimit()
    {
        var act = () => new CodexConfigOverridesBuilder()
            .SetMcpServerTool("shell-tool", "search", outputTokenLimit: 0);

        act.Should().Throw<ArgumentOutOfRangeException>()
            .WithMessage("*output token limit must be positive*");
    }

    private sealed class FakeProcess : IStdioProcess
    {
        private readonly TaskCompletionSource _tcs = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public Task Completion => _tcs.Task;
        public int? ProcessId => 1;
        public int? ExitCode => null;
        public IReadOnlyList<string> StderrTail => Array.Empty<string>();

        public ValueTask DisposeAsync()
        {
            _tcs.TrySetCanceled();
            return ValueTask.CompletedTask;
        }
    }

    private sealed class FakeRpc : IJsonRpcConnection
    {
        public string AssertMethod { get; init; } = string.Empty;
        public Action<object?>? AssertParams { get; init; }
        public JsonElement Result { get; init; }

#pragma warning disable CS0067 // Event is part of the IJsonRpcConnection contract; tests don't need to raise it.
        public event Func<JsonRpcNotification, ValueTask>? OnNotification;
#pragma warning restore CS0067

        public Func<JsonRpcRequest, ValueTask<JsonRpcResponse>>? OnServerRequest { get; set; }

        public Task<JsonElement> SendRequestAsync(string method, object? @params, CancellationToken ct)
        {
            method.Should().Be(AssertMethod);
            AssertParams?.Invoke(@params);
            return Task.FromResult(Result);
        }

        public Task SendNotificationAsync(string method, object? @params, CancellationToken ct) =>
            Task.CompletedTask;

        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }
}
