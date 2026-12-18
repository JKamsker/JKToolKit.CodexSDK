using System.Text.Json;
using FluentAssertions;
using JKToolKit.CodexSDK.AppServer;
using JKToolKit.CodexSDK.Infrastructure.JsonRpc;
using JKToolKit.CodexSDK.Infrastructure.JsonRpc.Messages;
using JKToolKit.CodexSDK.Infrastructure.Stdio;
using Microsoft.Extensions.Logging.Abstractions;

namespace JKToolKit.CodexSDK.Tests.Unit;

public sealed class ConfigRequirementsReadWrapperTests
{
    [Fact]
    public async Task ReadConfigRequirementsAsync_CallsExpectedMethod_AndParsesRequirements()
    {
        var rawResult = JsonSerializer.SerializeToElement(new
        {
            supportsIndependentSpeedModes = true,
            requirements = new
            {
                allowedApprovalPolicies = new[] { "never" },
                workspaceAnnouncements = new[]
                {
                    new { id = "first", message = "Read this", title = (string?)"Notice", buttonLabel = (string?)"Dismiss" },
                    new { id = "second", message = "Then this", title = (string?)null, buttonLabel = (string?)null }
                },
                browserUse = new
                {
                    extension = new
                    {
                        requestHeaders = new[] { new { name = "x-browser-agent", value = "Codex/{{session_id}}" } }
                    }
                }
            }
        });

        var rpc = new FakeRpc
        {
            AssertMethod = "configRequirements/read",
            Result = rawResult
        };

        await using var client = new CodexAppServerClient(
            new CodexAppServerClientOptions(),
            new FakeProcess(),
            rpc,
            NullLogger.Instance,
            startExitWatcher: false);

        var result = await client.ReadConfigRequirementsAsync();

        result.Raw.ValueKind.Should().Be(JsonValueKind.Object);
        result.SupportsIndependentSpeedModes.Should().BeTrue();
        result.Requirements.Should().NotBeNull();
        result.Requirements!.AllowedApprovalPolicies!.Select(p => p.Value).Should().Equal("never");
        result.Requirements.AllowedAskForApproval.Should().NotBeNull();
        result.Requirements.AllowedAskForApproval!.Should().HaveCount(1);
        result.Requirements.BrowserUse!.Extension!.RequestHeaders.Should().ContainSingle();
        result.Requirements.BrowserUse.Extension.RequestHeaders![0].Name.Should().Be("x-browser-agent");
        result.Requirements.BrowserUse.Extension.RequestHeaders[0].Value.Should().Be("Codex/{{session_id}}");
        result.Requirements.WorkspaceAnnouncements.Should().HaveCount(2);
        result.Requirements.WorkspaceAnnouncements![0].Id.Should().Be("first");
        result.Requirements.WorkspaceAnnouncements[0].Title.Should().Be("Notice");
        result.Requirements.WorkspaceAnnouncements[0].ButtonLabel.Should().Be("Dismiss");
        result.Requirements.WorkspaceAnnouncements[1].Id.Should().Be("second");
        result.Requirements.WorkspaceAnnouncements[1].Title.Should().BeNull();
    }

    [Fact]
    public async Task ReadConfigRequirementsAsync_DoesNotPopulateNetwork_WhenExperimentalApiIsDisabled()
    {
        var rawResult = JsonSerializer.SerializeToElement(new
        {
            requirements = new
            {
                network = new { enabled = true }
            }
        });

        await using var client = new CodexAppServerClient(
            new CodexAppServerClientOptions { ExperimentalApi = false },
            new FakeProcess(),
            new FakeRpc { AssertMethod = "configRequirements/read", Result = rawResult },
            NullLogger.Instance,
            startExitWatcher: false);

        var result = await client.ReadConfigRequirementsAsync();
        result.Requirements.Should().NotBeNull();
        result.Requirements!.Network.Should().BeNull();
    }

    [Fact]
    public async Task ReadConfigRequirementsAsync_PopulatesNetwork_WhenExperimentalApiIsEnabled()
    {
        var rawResult = JsonSerializer.SerializeToElement(new
        {
            requirements = new
            {
                network = new
                {
                    enabled = true,
                    httpPort = 8080,
                    dangerouslyAllowAllUnixSockets = true,
                    managedAllowedDomainsOnly = true,
                    reviewDomains = new[] { "review.example.com", "*.managed.example.com" },
                    domains = new Dictionary<string, string>
                    {
                        ["api.openai.com"] = "allow",
                        ["example.com"] = "deny"
                    },
                    unixSockets = new Dictionary<string, string>
                    {
                        ["/tmp/codex.sock"] = "allow",
                        ["/tmp/blocked.sock"] = "deny"
                    }
                }
            }
        });

        await using var client = new CodexAppServerClient(
            new CodexAppServerClientOptions { ExperimentalApi = true },
            new FakeProcess(),
            new FakeRpc { AssertMethod = "configRequirements/read", Result = rawResult },
            NullLogger.Instance,
            startExitWatcher: false);

        var result = await client.ReadConfigRequirementsAsync();
        result.Requirements.Should().NotBeNull();
        result.Requirements!.Network.Should().NotBeNull();
        result.Requirements.Network!.HttpPort.Should().Be(8080);
        result.Requirements.Network.DangerouslyAllowAllUnixSockets.Should().BeTrue();
        result.Requirements.Network.ManagedAllowedDomainsOnly.Should().BeTrue();
        result.Requirements.Network.ReviewDomains.Should().Equal("review.example.com", "*.managed.example.com");
        result.Requirements.Network.Domains.Should().NotBeNull();
        result.Requirements.Network.Domains!["api.openai.com"].Should().Be(NetworkDomainPermission.Allow);
        result.Requirements.Network.Domains["example.com"].Should().Be(NetworkDomainPermission.Deny);
        result.Requirements.Network.UnixSockets.Should().NotBeNull();
        result.Requirements.Network.UnixSockets!["/tmp/codex.sock"].Should().Be(NetworkUnixSocketPermission.Allow);
        result.Requirements.Network.UnixSockets["/tmp/blocked.sock"].Should().Be(NetworkUnixSocketPermission.Deny);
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
        public JsonElement Result { get; init; }

#pragma warning disable CS0067 // Event is part of the IJsonRpcConnection contract; tests don't need to raise it.
        public event Func<JsonRpcNotification, ValueTask>? OnNotification;
#pragma warning restore CS0067

        public Func<JsonRpcRequest, ValueTask<JsonRpcResponse>>? OnServerRequest { get; set; }

        public Task<JsonElement> SendRequestAsync(string method, object? @params, CancellationToken ct)
        {
            method.Should().Be(AssertMethod);
            @params.Should().BeNull();
            return Task.FromResult(Result);
        }

        public Task SendNotificationAsync(string method, object? @params, CancellationToken ct) =>
            Task.CompletedTask;

        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }
}
