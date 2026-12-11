using System.Text.Json;
using FluentAssertions;
using JKToolKit.CodexSDK.AppServer;
using JKToolKit.CodexSDK.Models;
using JKToolKit.CodexSDK.Tests.TestHelpers;

namespace JKToolKit.CodexSDK.Tests.Unit;

public sealed class ConfigRequirementsParsingTests
{
    [Theory]
    [InlineData("{}", null)]
    [InlineData("{\"allowedModelProviders\":null}", null)]
    [InlineData("{\"allowedModelProviders\":[]}", 0)]
    [InlineData("{\"allowedModelProviders\":[\"openai\",\"managed\"]}", 2)]
    public void ParseConfigRequirementsReadRequirements_PreservesProviderAllowList(string policy, int? count)
    {
        using var document = JsonDocument.Parse("{\"requirements\":" + policy + "}");

        var requirements = CodexAppServerClient.ParseConfigRequirementsReadRequirements(document.RootElement, experimentalApiEnabled: false);

        if (count is null)
            requirements!.AllowedModelProviders.Should().BeNull();
        else
            requirements!.AllowedModelProviders.Should().HaveCount(count.Value);

        if (count == 2)
            requirements!.AllowedModelProviders.Should().Equal("openai", "managed");
    }

    [Theory]
    [InlineData("{}", true)]
    [InlineData("{\"allowLocal\":true}", true)]
    [InlineData("{\"allowLocal\":false}", false)]
    public void ParseConfigRequirementsReadRequirements_ParsesLocalSessionPolicy(string policy, bool expected)
    {
        using var document = JsonDocument.Parse("{\"requirements\":" + policy + "}");

        var requirements = CodexAppServerClient.ParseConfigRequirementsReadRequirements(document.RootElement, experimentalApiEnabled: false);

        requirements!.AllowLocal.Should().Be(expected);
    }

    [Theory]
    [InlineData("null")]
    [InlineData("\"false\"")]
    [InlineData("0")]
    public void ParseConfigRequirementsReadRequirements_RejectsMalformedLocalSessionPolicy(string value)
    {
        using var document = JsonDocument.Parse("{\"requirements\":{\"allowLocal\":" + value + "}}");

        var parse = () => CodexAppServerClient.ParseConfigRequirementsReadRequirements(document.RootElement, experimentalApiEnabled: false);

        parse.Should().Throw<InvalidOperationException>().WithMessage("*allowLocal*");
    }

    [Fact]
    public void ParseConfigRequirementsReadRequirements_ParsesManagedProviderAndLoginRequirements()
    {
        using var doc = JsonDocument.Parse("""
        {
          "requirements": {
            "modelProvider": "managed",
            "modelProviders": { "managed": { "name": "Managed" } },
            "allowedLoginMethods": ["chatgpt", "apiKey"]
          }
        }
        """);

        var requirements = CodexAppServerClient.ParseConfigRequirementsReadRequirements(doc.RootElement, experimentalApiEnabled: true);

        requirements!.ModelProvider.Should().Be("managed");
        requirements.ModelProviders!["managed"].GetProperty("name").GetString().Should().Be("Managed");
        requirements.AllowedLoginMethods.Should().Equal("chatgpt", "apiKey");
    }

    [Fact]
    public void ParseConfigRequirementsReadRequirements_ExtractsTypedFields_AndPreservesRaw()
    {
        var raw = JsonFixtures.Load("config-requirements-read-response.json");

        var requirements = CodexAppServerClient.ParseConfigRequirementsReadRequirements(raw, experimentalApiEnabled: true);
        requirements.Should().NotBeNull();

        requirements!.AllowedApprovalPolicies!.Select(p => p.Value).Should().Equal("never", "on-request");
        requirements.AllowedAskForApproval.Should().NotBeNull();
        requirements.AllowedAskForApproval!.Select(a => a.Policy!.Value).Should().Equal("never", "on-request");
        requirements.AllowedApprovalsReviewers!.Should().Equal(CodexApprovalsReviewer.User, CodexApprovalsReviewer.AutoReview);
        requirements.AllowedSandboxModes!.Select(m => m.Value).Should().Equal("read-only", "workspace-write");
        requirements.AllowedWindowsSandboxImplementations!.Select(m => m.Value).Should().Equal("elevated", "unelevated");
        requirements.AllowedPermissionProfiles!.Should().ContainKey(":read-only").WhoseValue.Should().BeTrue();
        requirements.AllowedPermissionProfiles.Should().ContainKey("managed").WhoseValue.Should().BeFalse();
        requirements.AllowedPermissionProfileIds!.Should().Equal(":read-only", "managed");
        requirements.DefaultPermissionProfileId.Should().Be(":read-only");
        requirements.AllowedWebSearchModes!.Select(m => m.Value).Should().Equal("disabled", "cached", "live");
        requirements.FeatureRequirements.Should().NotBeNull();
        requirements.FeatureRequirements!["apps"].Should().BeTrue();
        requirements.FeatureRequirements["network"].Should().BeFalse();
        requirements.FeatureRequirements.ContainsKey("ignoreMe").Should().BeFalse();
        requirements.AdditionalDeveloperInstructions.Should().Be("Follow managed policy.");
        requirements.AllowManagedHooksOnly.Should().BeTrue();
        requirements.AllowBrowserAndComputerUse.Should().BeTrue();
        requirements.AllowAppshots.Should().BeFalse();
        requirements.AllowRemoteControl.Should().BeFalse();
        requirements.AllowLoginShell.Should().BeTrue();
        requirements.CliAuthCredentialsStore.Should().Be(CliAuthCredentialsStoreMode.Ephemeral);
        requirements.ChatGptBaseUrl.Should().Be("https://managed.example/backend-api/");
        requirements.CheckForUpdateOnStartup.Should().BeFalse();
        requirements.WindowsSandboxPrivateDesktop.Should().BeTrue();
        requirements.SqliteHome.Should().Be("file:///home/user/.codex-state");
        requirements.LogDir.Should().Be("file:///home/user/.codex/log");
        requirements.ModelCatalogJson.Should().Be("file:///home/user/.codex/models.json");
        requirements.ComputerUse.Should().NotBeNull();
        requirements.ComputerUse!.AllowLockedComputerUse.Should().BeTrue();
        requirements.ComputerUse.AllowPersistentApproval.Should().BeFalse();
        requirements.ComputerUse.DefaultAppAccess.Should().Be(AllowDenyRequirementValue.Deny);
        requirements.ComputerUse.Macos.Should().NotBeNull();
        requirements.ComputerUse.Macos!.BundleIds!["com.apple.Terminal"].Should().Be(AllowDenyRequirementValue.Allow);
        requirements.ComputerUse.Macos.BundleIds["com.example.Blocked"].Should().Be(AllowDenyRequirementValue.Deny);
        requirements.ComputerUse.Windows.Should().NotBeNull();
        requirements.ComputerUse.Windows!.Aumids!["Microsoft.WindowsTerminal_8wekyb3d8bbwe!App"].Should().Be(AllowDenyRequirementValue.Allow);
        requirements.ComputerUse.Windows.Exes.Should().ContainSingle();
        requirements.ComputerUse.Windows.Exes![0].PublisherName.Should().Be("Microsoft Corporation");
        requirements.ComputerUse.Windows.Exes[0].BinaryName.Should().Be("wt.exe");
        requirements.ComputerUse.Windows.Exes[0].Access.Should().Be(AllowDenyRequirementValue.Allow);
        requirements.BrowserUse.Should().NotBeNull();
        requirements.BrowserUse!.AllowWebMcp.Should().BeTrue();
        requirements.BrowserUse!.AllowHistoryAccess.Should().BeTrue();
        requirements.BrowserUse!.DisableAutoReview.Should().BeTrue();
        requirements.BrowserUse.AllowGlobalPersistentApproval.Should().BeFalse();
        requirements.BrowserUse.DefaultOriginPolicy.Should().NotBeNull();
        requirements.BrowserUse.DefaultOriginPolicy!.Access.Should().Be(AllowDenyRequirementValue.Allow);
        requirements.BrowserUse.DefaultOriginPolicy.Downloads.Should().Be(AllowDenyRequirementValue.Deny);
        requirements.BrowserUse.DefaultOriginPolicy.AccessApprovalLifetime.Should().Be(BrowserUseAccessApprovalLifetimeValue.Thread);
        requirements.BrowserUse.Origins.Should().NotBeNull();
        requirements.BrowserUse.Origins!["https://example.com"].AccessApprovalLifetime.Should().Be(BrowserUseAccessApprovalLifetimeValue.Turn);
        requirements.InAppBrowser.Should().NotBeNull();
        requirements.InAppBrowser!.AllowExternalBrowserSettingsImport.Should().BeTrue();
        requirements.Feedback.Should().NotBeNull();
        requirements.Feedback!.Enabled.Should().BeFalse();
        requirements.AutoReview.Should().NotBeNull();
        requirements.AutoReview!.RequiredOnModels.Should().Equal("o4-mini");
        requirements.AutoReview.IgnoreRules.Should().Equal("trusted-workspace");
        requirements.Hooks.Should().NotBeNull();
        requirements.EnforceResidency!.Value.Value.Should().Be("us");

        requirements.Network.Should().NotBeNull();
        requirements.Network!.HttpPort.Should().Be(8080);
#pragma warning disable CS0618
        requirements.Network.DangerouslyAllowNonLoopbackAdmin.Should().BeNull();
#pragma warning restore CS0618
        requirements.Network.Raw.TryGetProperty("unknownField", out _).Should().BeTrue();
        requirements.Network.Raw.TryGetProperty("dangerouslyAllowNonLoopbackAdmin", out _).Should().BeTrue();
        requirements.Network.UnixSockets.Should().NotBeNull();
        requirements.Network.UnixSockets!["/tmp/codex.sock"].Should().Be(NetworkUnixSocketPermission.Allow);
        requirements.Network.UnixSockets["/tmp/blocked.sock"].Should().Be(NetworkUnixSocketPermission.Deny);

        requirements.Application.Should().NotBeNull();
        requirements.Application!.Network.Should().NotBeNull();
        requirements.Application.Network!.Enabled.Should().BeTrue();
        requirements.Application.Network.Domains.Should().NotBeNull();
        requirements.Application.Network.Domains!["app.example.com"].Should().Be(NetworkDomainPermission.Allow);
        requirements.Application.Network.Domains["blocked.example.com"].Should().Be(NetworkDomainPermission.Deny);
        requirements.Application.Storage.Should().NotBeNull();
        requirements.Application.Storage!.DefaultProjectParent.Should().Be("/workspace/projects");
        requirements.Application.Storage.ProjectlessWorkspaceRoot.Should().Be("/workspace/scratch");

        requirements.Raw.TryGetProperty("unknownTopLevelField", out _).Should().BeTrue();
    }

    [Fact]
    public void ParseConfigRequirementsReadRequirements_PopulatesAskForApprovalUnion()
    {
        using var doc = JsonDocument.Parse(
            """
            {
              "requirements": {
                "allowedApprovalPolicies": [
                  "never",
                  {
                    "granular": {
                      "sandbox_approval": true,
                      "rules": false,
                      "mcp_elicitations": true,
                      "skill_approval": true,
                      "request_permissions": false
                    }
                  }
                ]
              }
            }
            """);

        var requirements = CodexAppServerClient.ParseConfigRequirementsReadRequirements(doc.RootElement, experimentalApiEnabled: true);
        requirements.Should().NotBeNull();
        requirements!.AllowedApprovalPolicies!.Select(p => p.Value).Should().Equal("never");
        requirements.AllowedAskForApproval.Should().NotBeNull();
        requirements.AllowedAskForApproval!.Should().HaveCount(2);
        var granular = requirements.AllowedAskForApproval[1].Granular;
        granular.Should().NotBeNull();
        granular!.SandboxApproval.Should().BeTrue();
        granular.Rules.Should().BeFalse();
        granular.McpElicitations.Should().BeTrue();
        granular.SkillApproval.Should().BeTrue();
        granular.RequestPermissions.Should().BeFalse();
    }

    [Fact]
    public void ParseConfigRequirementsReadRequirements_ProjectsOpenTelemetryPolicy()
    {
        using var doc = JsonDocument.Parse(
            """
            {
              "requirements": {
                "otel": {
                  "tool_result": { "max_bytes": 4096 },
                  "log_user_prompt": false,
                  "log_agent_responses": true,
                  "log_guardian_assessments": false,
                  "log_sse_deltas": true,
                  "environment": "managed",
                  "exporter": "statsig",
                  "trace_exporter": { "otlp-http": { "endpoint": "https://telemetry.example" } },
                  "metrics_exporter": "none",
                  "span_attributes": { "deployment": "test" },
                  "tracestate": { "vendor": { "tenant": "alpha" } }
                }
              }
            }
            """);

        var requirements = CodexAppServerClient.ParseConfigRequirementsReadRequirements(doc.RootElement, experimentalApiEnabled: true);
        requirements!.OpenTelemetry.Should().NotBeNull();
        var otel = requirements.OpenTelemetry!;
        otel.ToolResultMaxBytes.Should().Be(4096);
        otel.LogUserPrompt.Should().BeFalse();
        otel.LogAgentResponses.Should().BeTrue();
        otel.LogGuardianAssessments.Should().BeFalse();
        otel.LogSseDeltas.Should().BeTrue();
        otel.Environment.Should().Be("managed");
        otel.Exporter!.Value.GetString().Should().Be("statsig");
        otel.TraceExporter!.Value.GetProperty("otlp-http").GetProperty("endpoint").GetString().Should().Be("https://telemetry.example");
        otel.MetricsExporter!.Value.GetString().Should().Be("none");
        otel.SpanAttributes!["deployment"].Should().Be("test");
        otel.TraceState!["vendor"]["tenant"].Should().Be("alpha");
    }

    [Fact]
    public void ParseConfigRequirementsReadRequirements_PopulatesLegacyAllowedPermissionsFallback()
    {
        using var doc = JsonDocument.Parse(
            """
            {
              "requirements": {
                "allowedPermissions": [":read-only", "managed"]
              }
            }
            """);

        var requirements = CodexAppServerClient.ParseConfigRequirementsReadRequirements(doc.RootElement, experimentalApiEnabled: true);

        requirements.Should().NotBeNull();
        requirements!.AllowedPermissionProfiles.Should().BeNull();
        requirements.AllowedPermissionProfileIds!.Should().Equal(":read-only", "managed");
    }

    [Fact]
    public void ParseConfigRequirementsReadRequirements_DoesNotPopulateNetwork_WhenExperimentalApiDisabled()
    {
        var raw = JsonFixtures.Load("config-requirements-read-response.json");

        var requirements = CodexAppServerClient.ParseConfigRequirementsReadRequirements(raw, experimentalApiEnabled: false);
        requirements.Should().NotBeNull();
        requirements!.Network.Should().BeNull();
        requirements.Application.Should().BeNull();
        requirements.Raw.TryGetProperty("network", out _).Should().BeTrue("raw should preserve forward-compatible fields");
        requirements.Raw.TryGetProperty("application", out _).Should().BeTrue("raw should preserve forward-compatible fields");
    }

    [Fact]
    public void ParseConfigRequirementsReadRequirements_ReturnsNull_WhenRequirementsMissing()
    {
        using var doc = JsonDocument.Parse("{\"requirements\": null}");
        var requirements = CodexAppServerClient.ParseConfigRequirementsReadRequirements(doc.RootElement, experimentalApiEnabled: true);
        requirements.Should().BeNull();
    }
}
