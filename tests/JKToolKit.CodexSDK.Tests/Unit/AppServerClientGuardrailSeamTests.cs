using System.Text.Json;
using FluentAssertions;
using JKToolKit.CodexSDK.AppServer;
using JKToolKit.CodexSDK.Infrastructure.JsonRpc;
using JKToolKit.CodexSDK.Infrastructure.JsonRpc.Messages;
using JKToolKit.CodexSDK.Infrastructure.Stdio;
using JKToolKit.CodexSDK.Tests.TestHelpers;
using Microsoft.Extensions.Logging.Abstractions;
using JKToolKit.CodexSDK.AppServer.Protocol.V2;
using JKToolKit.CodexSDK.Models;

namespace JKToolKit.CodexSDK.Tests.Unit;

public sealed class AppServerClientGuardrailSeamTests
{
    [Fact]
    public async Task StartThread_WithDynamicTools_WhenExperimentalDisabled_ThrowsBeforeSendingRequest()
    {
        var rpc = new FakeRpc();
        await using var client = new CodexAppServerClient(
            new CodexAppServerClientOptions(),
            new FakeProcess(),
            rpc,
            NullLogger.Instance,
            startExitWatcher: false);

        var tool = new DynamicToolSpec
        {
            Name = "echo",
            Description = "Echoes the input.",
            InputSchema = JsonSerializer.SerializeToElement(new { type = "object" })
        };

        var act = async () => await client.StartThreadAsync(new ThreadStartOptions
        {
            DynamicTools = new[] { tool }
        });

        await act.Should().ThrowAsync<CodexExperimentalApiRequiredException>();
        rpc.RequestCount.Should().Be(0);
    }

    [Fact]
    public async Task StartThread_WithRuntimeWorkspaceRoots_WhenExperimentalDisabled_ThrowsBeforeSendingRequest()
    {
        var rpc = new FakeRpc();
        await using var client = new CodexAppServerClient(
            new CodexAppServerClientOptions(),
            new FakeProcess(),
            rpc,
            NullLogger.Instance,
            startExitWatcher: false);

        var act = async () => await client.StartThreadAsync(new ThreadStartOptions
        {
            RuntimeWorkspaceRoots = [XPaths.JsonAbs("repo")]
        });

        await act.Should().ThrowAsync<CodexExperimentalApiRequiredException>();
        rpc.RequestCount.Should().Be(0);
    }

    [Fact]
    public async Task StartThread_WithSandboxAndPermissionProfile_ThrowsBeforeSendingRequest()
    {
        var rpc = new FakeRpc();
        await using var client = new CodexAppServerClient(
            new CodexAppServerClientOptions { ExperimentalApi = true },
            new FakeProcess(),
            rpc,
            NullLogger.Instance,
            startExitWatcher: false);

        var act = async () => await client.StartThreadAsync(new ThreadStartOptions
        {
            Sandbox = CodexSandboxMode.WorkspaceWrite,
            PermissionProfileId = "profile-1"
        });

        await act.Should().ThrowAsync<ArgumentException>()
            .WithMessage("*Sandbox*PermissionProfileId*");
        rpc.RequestCount.Should().Be(0);
    }

    [Fact]
    public async Task ResumeThread_WithExperimentalPath_ThrowsBeforeSendingRequest()
    {
        var rpc = new FakeRpc();
        await using var client = new CodexAppServerClient(
            new CodexAppServerClientOptions(),
            new FakeProcess(),
            rpc,
            NullLogger.Instance,
            startExitWatcher: false);

        var act = async () => await client.ResumeThreadAsync(new ThreadResumeOptions
        {
            Path = "/tmp/rollout"
        });

        await act.Should().ThrowAsync<CodexExperimentalApiRequiredException>();
        rpc.RequestCount.Should().Be(0);
    }

    [Fact]
    public async Task ResumeThread_WithExcludeTurns_SendsStableParam()
    {
        using var doc = JsonDocument.Parse("""{"threadId":"thr_1"}""");
        var rpc = new RecordingRpc { Result = doc.RootElement };

        await using var client = new CodexAppServerClient(
            new CodexAppServerClientOptions(),
            new FakeProcess(),
            rpc,
            NullLogger.Instance,
            startExitWatcher: false);

        _ = await client.ResumeThreadAsync(new ThreadResumeOptions
        {
            ThreadId = "thr_1",
            ExcludeTurns = true
        });

        rpc.RequestCount.Should().Be(1);
        rpc.LastMethod.Should().Be("thread/resume");
        rpc.LastParams.Should().BeOfType<ThreadResumeParams>()
            .Which.ExcludeTurns.Should().BeTrue();
    }

    [Fact]
    public async Task UnsubscribeThread_WhenExperimentalDisabled_SendsThreadUnsubscribe()
    {
        using var doc = JsonDocument.Parse("""{"status":"unsubscribed"}""");
        var rpc = new RecordingRpc { Result = doc.RootElement };

        await using var client = new CodexAppServerClient(
            new CodexAppServerClientOptions(),
            new FakeProcess(),
            rpc,
            NullLogger.Instance,
            startExitWatcher: false);

        var result = await client.UnsubscribeThreadAsync("thr_1");

        result.Status.Should().Be(ThreadUnsubscribeStatus.Unsubscribed);
        rpc.RequestCount.Should().Be(1);
        rpc.LastMethod.Should().Be("thread/unsubscribe");

        JsonSerializer.Serialize(rpc.LastParams, new JsonSerializerOptions(JsonSerializerDefaults.Web))
            .Should().Contain("\"threadId\":\"thr_1\"");
    }

    [Fact]
    public async Task ResumeThread_WithPathOnly_SendsPlaceholderThreadId_WhenExperimentalEnabled()
    {
        using var doc = JsonDocument.Parse("""{"threadId":"thr_1"}""");
        var rpc = new RecordingRpc { Result = doc.RootElement };

        await using var client = new CodexAppServerClient(
            new CodexAppServerClientOptions { ExperimentalApi = true },
            new FakeProcess(),
            rpc,
            NullLogger.Instance,
            startExitWatcher: false);

        var thread = await client.ResumeThreadAsync(new ThreadResumeOptions
        {
            Path = "/tmp/rollout"
        });

        thread.Id.Should().Be("thr_1");
        rpc.RequestCount.Should().Be(1);
        rpc.LastMethod.Should().Be("thread/resume");
        rpc.LastParams.Should().BeOfType<ThreadResumeParams>();
        ((ThreadResumeParams)rpc.LastParams!).ThreadId.Should().BeEmpty();
    }

    [Fact]
    public async Task ForkThread_WithPathAndThreadId_IgnoresThreadId_WhenExperimentalEnabled()
    {
        using var doc = JsonDocument.Parse("""{"thread":{"id":"thr_1"}}""");
        var rpc = new RecordingRpc { Result = doc.RootElement };

        await using var client = new CodexAppServerClient(
            new CodexAppServerClientOptions { ExperimentalApi = true },
            new FakeProcess(),
            rpc,
            NullLogger.Instance,
            startExitWatcher: false);

        var thread = await client.ForkThreadAsync(new ThreadForkOptions
        {
            ThreadId = "thr_source",
            Path = "/tmp/rollout"
        });

        thread.Id.Should().Be("thr_1");
        rpc.RequestCount.Should().Be(1);
        rpc.LastMethod.Should().Be("thread/fork");
        rpc.LastParams.Should().BeOfType<ThreadForkParams>();
        ((ThreadForkParams)rpc.LastParams!).ThreadId.Should().BeEmpty();
    }

    [Fact]
    public async Task ForkThread_WithPredictionMcpDisabled_SendsExperimentalFlag()
    {
        using var doc = JsonDocument.Parse("""{"thread":{"id":"thr_1"}}""");
        var rpc = new RecordingRpc { Result = doc.RootElement };
        await using var client = new CodexAppServerClient(
            new CodexAppServerClientOptions { ExperimentalApi = true },
            new FakeProcess(),
            rpc,
            NullLogger.Instance,
            startExitWatcher: false);

        await client.ForkThreadAsync(new ThreadForkOptions
        {
            ThreadId = "thr_source",
            Ephemeral = true,
            ExperimentalPredictionMode = true,
            ExperimentalDisablePredictionMcp = true
        });

        var parameters = rpc.LastParams.Should().BeOfType<ThreadForkParams>().Subject;
        parameters.ExperimentalDisablePredictionMcp.Should().BeTrue();
    }

    [Fact]
    public async Task StartThread_WithDynamicTools_WhenExperimentalEnabled_SendsThreadStart()
    {
        using var doc = JsonDocument.Parse("""{"threadId":"thr_1"}""");
        var rpc = new RecordingRpc { Result = doc.RootElement };

        await using var client = new CodexAppServerClient(
            new CodexAppServerClientOptions { ExperimentalApi = true },
            new FakeProcess(),
            rpc,
            NullLogger.Instance,
            startExitWatcher: false);

        var tool = new DynamicToolSpec
        {
            Name = "echo",
            Description = "Echoes the input.",
            InputSchema = JsonSerializer.SerializeToElement(new { type = "object" })
        };

        var thread = await client.StartThreadAsync(new ThreadStartOptions
        {
            DynamicTools = new[] { tool },
            PersistExtendedHistory = true,
            SessionStartSource = ThreadSessionStartSource.Clear
        });

        thread.Id.Should().Be("thr_1");
        rpc.RequestCount.Should().Be(1);
        rpc.LastMethod.Should().Be("thread/start");
        rpc.LastParams.Should().BeOfType<ThreadStartParams>();

        var p = (ThreadStartParams)rpc.LastParams!;
        p.DynamicTools.Should().BeEquivalentTo(new[] { tool });
        p.SessionStartSource.Should().Be("clear");
        JsonSerializer.Serialize(p, CodexAppServerClient.CreateDefaultSerializerOptions())
            .Should().NotContain("persistExtendedHistory")
            .And.NotContain("persistFullHistory");
    }

    [Fact]
    public async Task StartThread_WithRuntimeRootsEnvironmentsAndPermissions_WhenExperimentalEnabled_SendsThreadStart()
    {
        using var doc = JsonDocument.Parse("""{"threadId":"thr_1"}""");
        var rpc = new RecordingRpc { Result = doc.RootElement };

        await using var client = new CodexAppServerClient(
            new CodexAppServerClientOptions { ExperimentalApi = true },
            new FakeProcess(),
            rpc,
            NullLogger.Instance,
            startExitWatcher: false);

        var root = XPaths.JsonAbs("repo");
        var subRoot = XPaths.JsonAbs("repo/sub");

        var thread = await client.StartThreadAsync(new ThreadStartOptions
        {
            RuntimeWorkspaceRoots = [root, subRoot],
            Environments =
            [
                new TurnEnvironmentOptions
                {
                    EnvironmentId = "env-1",
                    Cwd = root
                }
            ],
            PermissionProfileId = "profile-1"
        });

        thread.Id.Should().Be("thr_1");
        rpc.RequestCount.Should().Be(1);
        rpc.LastMethod.Should().Be("thread/start");
        var p = rpc.LastParams.Should().BeOfType<ThreadStartParams>().Subject;
        p.RuntimeWorkspaceRoots.Should().Equal(root, subRoot);
        p.Environments.Should().ContainSingle();
        p.Environments![0].EnvironmentId.Should().Be("env-1");
        p.Permissions.Should().Be("profile-1");
    }

    [Fact]
    public async Task StartTurn_WithApprovalsReviewer_SendsTypedReviewerValue()
    {
        using var doc = JsonDocument.Parse("""{"turnId":"turn_1"}""");
        var rpc = new RecordingRpc { Result = doc.RootElement };

        await using var client = new CodexAppServerClient(
            new CodexAppServerClientOptions(),
            new FakeProcess(),
            rpc,
            NullLogger.Instance,
            startExitWatcher: false);

        var turn = await client.StartTurnAsync("thr_1", new TurnStartOptions
        {
            ApprovalsReviewer = CodexApprovalsReviewer.GuardianSubagent
        });

        turn.TurnId.Should().Be("turn_1");
        rpc.RequestCount.Should().Be(1);
        rpc.LastMethod.Should().Be("turn/start");
        rpc.LastParams.Should().BeOfType<TurnStartParams>();
        ((TurnStartParams)rpc.LastParams!).ApprovalsReviewer.Should().Be(CodexApprovalsReviewer.GuardianSubagent);
    }

    [Fact]
    public async Task StartTurn_WithCyberAccessProgram_SendsWireValue()
    {
        using var doc = JsonDocument.Parse("""{"turnId":"turn_1"}""");
        var rpc = new RecordingRpc { Result = doc.RootElement };

        await using var client = new CodexAppServerClient(
            new CodexAppServerClientOptions { ExperimentalApi = true },
            new FakeProcess(),
            rpc,
            NullLogger.Instance,
            startExitWatcher: false);

        _ = await client.StartTurnAsync("thr_1", new TurnStartOptions
        {
            CyberAccessProgram = CodexCyberAccessProgram.DaybreakBlue
        });

        var parameters = rpc.LastParams.Should().BeOfType<TurnStartParams>().Subject;
        parameters.CyberAccessProgram.Should().Be("daybreak_blue");
    }

    [Fact]
    public async Task StartTurn_WithStandaloneToolOutput_SendsStableTurnFields()
    {
        using var doc = JsonDocument.Parse("""{"turnId":"turn_1"}""");
        var rpc = new RecordingRpc { Result = doc.RootElement };

        await using var client = new CodexAppServerClient(
            new CodexAppServerClientOptions(),
            new FakeProcess(),
            rpc,
            NullLogger.Instance,
            startExitWatcher: false);

        _ = await client.StartTurnAsync("thr_1", new TurnStartOptions
        {
            TurnTrigger = "toolResult",
            ParentTurnId = "turn-parent",
            RootTurnId = "turn-root",
            ToolOutput = TurnToolOutput.Text("memory_lookup", "Alice mentioned you.", "memories"),
            ServiceTierForTurn = CodexServiceTier.Parse("default")
        });

        rpc.RequestCount.Should().Be(1);
        rpc.LastMethod.Should().Be("turn/start");
        var p = rpc.LastParams.Should().BeOfType<TurnStartParams>().Subject;
        p.Input.Should().BeEmpty();
        p.TurnTrigger.Should().Be("toolResult");
        p.ParentTurnId.Should().Be("turn-parent");
        p.RootTurnId.Should().Be("turn-root");
        p.ServiceTierForTurn.Should().Be("default");
        p.ToolOutput.Should().NotBeNull();
        p.ToolOutput!.Name.Should().Be("memory_lookup");
        p.ToolOutput.Namespace.Should().Be("memories");
        p.ToolOutput.Output.GetString().Should().Be("Alice mentioned you.");
    }

    [Fact]
    public async Task StartTurn_WithStandaloneToolOutputAndInput_ThrowsBeforeSendingRequest()
    {
        var rpc = new FakeRpc();
        await using var client = new CodexAppServerClient(
            new CodexAppServerClientOptions(),
            new FakeProcess(),
            rpc,
            NullLogger.Instance,
            startExitWatcher: false);

        var act = async () => await client.StartTurnAsync("thr_1", new TurnStartOptions
        {
            Input = [TurnInputItem.Text("hello")],
            ToolOutput = TurnToolOutput.Text("memory_lookup", "result")
        });

        await act.Should().ThrowAsync<ArgumentException>()
            .WithMessage("*ToolOutput*Input*");
        rpc.RequestCount.Should().Be(0);
    }

    [Theory]
    [InlineData(FunctionCallOutputKind.Delegation)]
    [InlineData(FunctionCallOutputKind.Automation)]
    public async Task StartTurn_WithPromptClassificationAndArrayOutput_ThrowsBeforeSendingRequest(FunctionCallOutputKind kind)
    {
        var rpc = new FakeRpc();
        await using var client = new CodexAppServerClient(
            new CodexAppServerClientOptions(), new FakeProcess(), rpc,
            NullLogger.Instance, startExitWatcher: false);

        var action = () => client.StartTurnAsync("thr_1", new TurnStartOptions
        {
            ToolOutput = new TurnToolOutput
            {
                Name = "tool",
                Kind = kind,
                Output = JsonSerializer.SerializeToElement(Array.Empty<object>())
            }
        });

        await action.Should().ThrowAsync<ArgumentException>().WithMessage("*must be a string*");
        rpc.RequestCount.Should().Be(0);
    }

    [Fact]
    public async Task StartTurn_WithRuntimeWorkspaceRoots_WhenExperimentalDisabled_ThrowsBeforeSendingRequest()
    {
        var rpc = new FakeRpc();
        await using var client = new CodexAppServerClient(
            new CodexAppServerClientOptions(),
            new FakeProcess(),
            rpc,
            NullLogger.Instance,
            startExitWatcher: false);

        var act = async () => await client.StartTurnAsync("thr_1", new TurnStartOptions
        {
            RuntimeWorkspaceRoots = [XPaths.JsonAbs("repo")]
        });

        await act.Should().ThrowAsync<CodexExperimentalApiRequiredException>();
        rpc.RequestCount.Should().Be(0);
    }

    [Fact]
    public async Task StartTurn_WithRuntimeRootsEnvironmentsAndPermissions_WhenExperimentalEnabled_SendsTurnStart()
    {
        using var doc = JsonDocument.Parse("""{"turnId":"turn_1"}""");
        var rpc = new RecordingRpc { Result = doc.RootElement };

        await using var client = new CodexAppServerClient(
            new CodexAppServerClientOptions { ExperimentalApi = true },
            new FakeProcess(),
            rpc,
            NullLogger.Instance,
            startExitWatcher: false);

        var root = XPaths.JsonAbs("repo");

        await client.StartTurnAsync("thr_1", new TurnStartOptions
        {
            RuntimeWorkspaceRoots = [root],
            Environments =
            [
                new TurnEnvironmentOptions
                {
                    EnvironmentId = "env-1",
                    Cwd = root
                }
            ],
            PermissionProfileId = "profile-1"
        });

        rpc.RequestCount.Should().Be(1);
        rpc.LastMethod.Should().Be("turn/start");
        var p = rpc.LastParams.Should().BeOfType<TurnStartParams>().Subject;
        p.RuntimeWorkspaceRoots.Should().Equal(root);
        p.Environments.Should().ContainSingle();
        p.Permissions.Should().Be("profile-1");
    }

    [Fact]
    public async Task StartThreadRealtime_WhenExperimentalDisabled_ThrowsBeforeSendingRequest()
    {
        var rpc = new FakeRpc();
        await using var client = new CodexAppServerClient(
            new CodexAppServerClientOptions(),
            new FakeProcess(),
            rpc,
            NullLogger.Instance,
            startExitWatcher: false);

        var act = async () => await client.StartThreadRealtimeAsync("thr_1", "hello", sessionId: "sess_1");

        await act.Should().ThrowAsync<CodexExperimentalApiRequiredException>();
        rpc.RequestCount.Should().Be(0);
    }

    [Fact]
    public async Task AppendThreadRealtimeAudio_WhenExperimentalDisabled_ThrowsBeforeSendingRequest()
    {
        var rpc = new FakeRpc();
        await using var client = new CodexAppServerClient(
            new CodexAppServerClientOptions(),
            new FakeProcess(),
            rpc,
            NullLogger.Instance,
            startExitWatcher: false);

        var audio = new ThreadRealtimeAudioChunk
        {
            Data = "AA==",
            NumChannels = 1,
            SampleRate = 16000,
            SamplesPerChannel = 160
        };

        var act = async () => await client.AppendThreadRealtimeAudioAsync("thr_1", audio);

        await act.Should().ThrowAsync<CodexExperimentalApiRequiredException>();
        rpc.RequestCount.Should().Be(0);
    }

    [Fact]
    public async Task AppendThreadRealtimeText_WhenExperimentalDisabled_ThrowsBeforeSendingRequest()
    {
        var rpc = new FakeRpc();
        await using var client = new CodexAppServerClient(
            new CodexAppServerClientOptions(),
            new FakeProcess(),
            rpc,
            NullLogger.Instance,
            startExitWatcher: false);

        var act = async () => await client.AppendThreadRealtimeTextAsync("thr_1", "hello");

        await act.Should().ThrowAsync<CodexExperimentalApiRequiredException>();
        rpc.RequestCount.Should().Be(0);
    }

    [Fact]
    public async Task StopThreadRealtime_WhenExperimentalDisabled_ThrowsBeforeSendingRequest()
    {
        var rpc = new FakeRpc();
        await using var client = new CodexAppServerClient(
            new CodexAppServerClientOptions(),
            new FakeProcess(),
            rpc,
            NullLogger.Instance,
            startExitWatcher: false);

        var act = async () => await client.StopThreadRealtimeAsync("thr_1");

        await act.Should().ThrowAsync<CodexExperimentalApiRequiredException>();
        rpc.RequestCount.Should().Be(0);
    }

    [Fact]
    public async Task StartThreadRealtime_WhenExperimentalEnabled_SendsThreadRealtimeStart()
    {
        using var doc = JsonDocument.Parse("""{}""");
        var rpc = new RecordingRpc { Result = doc.RootElement };

        await using var client = new CodexAppServerClient(
            new CodexAppServerClientOptions { ExperimentalApi = true },
            new FakeProcess(),
            rpc,
            NullLogger.Instance,
            startExitWatcher: false);

        await client.StartThreadRealtimeAsync("thr_1", "hello", sessionId: "sess_1");

        rpc.RequestCount.Should().Be(1);
        rpc.LastMethod.Should().Be("thread/realtime/start");
        rpc.LastParams.Should().BeOfType<ThreadRealtimeStartParams>();

        var p = (ThreadRealtimeStartParams)rpc.LastParams!;
        p.ThreadId.Should().Be("thr_1");
        p.SessionId.Should().Be("sess_1");
        JsonSerializer.Serialize(p, CodexAppServerClient.CreateDefaultSerializerOptions())
            .Should().Contain("\"prompt\":\"hello\"");
    }

    [Fact]
    public async Task StartThreadRealtime_WhenPromptIsWhitespace_PreservesWireValue()
    {
        using var doc = JsonDocument.Parse("""{}""");
        var rpc = new RecordingRpc { Result = doc.RootElement };

        await using var client = new CodexAppServerClient(
            new CodexAppServerClientOptions { ExperimentalApi = true },
            new FakeProcess(),
            rpc,
            NullLogger.Instance,
            startExitWatcher: false);

        await client.StartThreadRealtimeAsync("thr_1", "   ", sessionId: null);

        rpc.LastMethod.Should().Be("thread/realtime/start");
        JsonSerializer.Serialize(rpc.LastParams, CodexAppServerClient.CreateDefaultSerializerOptions())
            .Should().Contain("\"prompt\":\"   \"");
    }

    [Fact]
    public async Task StartThreadRealtime_WithOptions_DefaultPrompt_OmitsPrompt_AndSendsTransportAndVoice()
    {
        using var doc = JsonDocument.Parse("""{}""");
        var rpc = new RecordingRpc { Result = doc.RootElement };

        await using var client = new CodexAppServerClient(
            new CodexAppServerClientOptions { ExperimentalApi = true },
            new FakeProcess(),
            rpc,
            NullLogger.Instance,
            startExitWatcher: false);

        await client.StartThreadRealtimeAsync(new ThreadRealtimeStartOptions
        {
            ThreadId = "thr_1",
            PromptMode = ThreadRealtimePromptMode.Default,
            SessionId = "sess_1",
            VoiceSessionId = "voice_1",
            Voice = "marin",
            Transport = ThreadRealtimeTransport.WebRtc("v=0\r\no=-")
        });

        var json = JsonSerializer.Serialize(rpc.LastParams, CodexAppServerClient.CreateDefaultSerializerOptions());
        json.Should().Contain("\"threadId\":\"thr_1\"")
            .And.Contain("\"sessionId\":\"sess_1\"")
            .And.Contain("\"voiceSessionId\":\"voice_1\"")
            .And.Contain("\"voice\":\"marin\"")
            .And.Contain("\"transport\":{\"type\":\"webrtc\",\"sdp\":\"v=0\\r\\no=-\"}");
        json.Should().NotContain("\"prompt\"");
    }

    [Fact]
    public async Task StartThreadRealtime_WithOptions_NonePrompt_SendsNullPrompt()
    {
        using var doc = JsonDocument.Parse("""{}""");
        var rpc = new RecordingRpc { Result = doc.RootElement };

        await using var client = new CodexAppServerClient(
            new CodexAppServerClientOptions { ExperimentalApi = true },
            new FakeProcess(),
            rpc,
            NullLogger.Instance,
            startExitWatcher: false);

        await client.StartThreadRealtimeAsync(new ThreadRealtimeStartOptions
        {
            ThreadId = "thr_1",
            PromptMode = ThreadRealtimePromptMode.None
        });

        JsonSerializer.Serialize(rpc.LastParams, CodexAppServerClient.CreateDefaultSerializerOptions())
            .Should().Contain("\"prompt\":null");
    }

    [Fact]
    public async Task ListCollaborationModes_WhenExperimentalDisabled_ThrowsBeforeSendingRequest()
    {
        var rpc = new FakeRpc();
        await using var client = new CodexAppServerClient(
            new CodexAppServerClientOptions(),
            new FakeProcess(),
            rpc,
            NullLogger.Instance,
            startExitWatcher: false);

        var act = async () => await client.ListCollaborationModesAsync();

        await act.Should().ThrowAsync<CodexExperimentalApiRequiredException>();
        rpc.RequestCount.Should().Be(0);
    }

    [Fact]
    public async Task ListCollaborationModes_WhenExperimentalEnabled_SendsCollaborationModeList()
    {
        using var doc = JsonDocument.Parse("""{"data":[{"name":"default","mode":"plan","model":"gpt","reasoning_effort":"low"}]}""");
        var rpc = new RecordingRpc { Result = doc.RootElement };

        await using var client = new CodexAppServerClient(
            new CodexAppServerClientOptions { ExperimentalApi = true },
            new FakeProcess(),
            rpc,
            NullLogger.Instance,
            startExitWatcher: false);

        var result = await client.ListCollaborationModesAsync();

        rpc.RequestCount.Should().Be(1);
        rpc.LastMethod.Should().Be("collaborationMode/list");

        result.Data.Should().ContainSingle();
        result.Data[0].Name.Should().Be("default");
        result.Data[0].Mode.Should().Be("plan");
        result.Data[0].Model.Should().Be("gpt");
        result.Data[0].ReasoningEffort.Should().Be("low");
    }

    [Fact]
    public async Task AppendThreadRealtimeAudio_WhenExperimentalEnabled_SendsThreadRealtimeAppendAudio()
    {
        using var doc = JsonDocument.Parse("""{}""");
        var rpc = new RecordingRpc { Result = doc.RootElement };

        await using var client = new CodexAppServerClient(
            new CodexAppServerClientOptions { ExperimentalApi = true },
            new FakeProcess(),
            rpc,
            NullLogger.Instance,
            startExitWatcher: false);

        var audio = new ThreadRealtimeAudioChunk
        {
            Data = "AA==",
            ItemId = "item_1",
            NumChannels = 1,
            SampleRate = 16000,
            SamplesPerChannel = 160
        };

        await client.AppendThreadRealtimeAudioAsync("thr_1", audio);

        rpc.RequestCount.Should().Be(1);
        rpc.LastMethod.Should().Be("thread/realtime/appendAudio");
        rpc.LastParams.Should().BeOfType<ThreadRealtimeAppendAudioParams>();

        var p = (ThreadRealtimeAppendAudioParams)rpc.LastParams!;
        p.ThreadId.Should().Be("thr_1");
        p.Audio.Should().BeEquivalentTo(audio);
    }

    [Fact]
    public async Task AppendThreadRealtimeText_WhenExperimentalEnabled_SendsThreadRealtimeAppendText()
    {
        using var doc = JsonDocument.Parse("""{}""");
        var rpc = new RecordingRpc { Result = doc.RootElement };

        await using var client = new CodexAppServerClient(
            new CodexAppServerClientOptions { ExperimentalApi = true },
            new FakeProcess(),
            rpc,
            NullLogger.Instance,
            startExitWatcher: false);

        await client.AppendThreadRealtimeTextAsync("thr_1", "hello");

        rpc.RequestCount.Should().Be(1);
        rpc.LastMethod.Should().Be("thread/realtime/appendText");
        rpc.LastParams.Should().BeOfType<ThreadRealtimeAppendTextParams>();

        var p = (ThreadRealtimeAppendTextParams)rpc.LastParams!;
        p.ThreadId.Should().Be("thr_1");
        p.Text.Should().Be("hello");
    }

    [Fact]
    public async Task AppendThreadRealtimeText_WhenTextIsWhitespace_PreservesWireValue()
    {
        using var doc = JsonDocument.Parse("""{}""");
        var rpc = new RecordingRpc { Result = doc.RootElement };

        await using var client = new CodexAppServerClient(
            new CodexAppServerClientOptions { ExperimentalApi = true },
            new FakeProcess(),
            rpc,
            NullLogger.Instance,
            startExitWatcher: false);

        await client.AppendThreadRealtimeTextAsync("thr_1", "   ");

        rpc.LastMethod.Should().Be("thread/realtime/appendText");
        ((ThreadRealtimeAppendTextParams)rpc.LastParams!).Text.Should().Be("   ");
    }

    [Fact]
    public async Task StopThreadRealtime_WhenExperimentalEnabled_SendsThreadRealtimeStop()
    {
        using var doc = JsonDocument.Parse("""{}""");
        var rpc = new RecordingRpc { Result = doc.RootElement };

        await using var client = new CodexAppServerClient(
            new CodexAppServerClientOptions { ExperimentalApi = true },
            new FakeProcess(),
            rpc,
            NullLogger.Instance,
            startExitWatcher: false);

        await client.StopThreadRealtimeAsync("thr_1");

        rpc.RequestCount.Should().Be(1);
        rpc.LastMethod.Should().Be("thread/realtime/stop");
        rpc.LastParams.Should().BeOfType<ThreadRealtimeStopParams>();

        var p = (ThreadRealtimeStopParams)rpc.LastParams!;
        p.ThreadId.Should().Be("thr_1");
    }

    private sealed class FakeProcess : IStdioProcess
    {
        private readonly TaskCompletionSource _tcs = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public Task Completion => _tcs.Task;

        public int? ProcessId => 1;

        public int? ExitCode => null;

        public IReadOnlyList<string> StderrTail => Array.Empty<string>();

        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }

    private sealed class FakeRpc : IJsonRpcConnection
    {
        public int RequestCount { get; private set; }

#pragma warning disable CS0067 // Event is part of the IJsonRpcConnection contract; tests don't need to raise it.
        public event Func<JsonRpcNotification, ValueTask>? OnNotification;
#pragma warning restore CS0067

        public Func<JsonRpcRequest, ValueTask<JsonRpcResponse>>? OnServerRequest { get; set; }

        public Task<JsonElement> SendRequestAsync(string method, object? @params, CancellationToken ct)
        {
            RequestCount++;
            throw new InvalidOperationException("SendRequestAsync should not be called for guardrail failures.");
        }

        public Task SendNotificationAsync(string method, object? @params, CancellationToken ct) =>
            Task.CompletedTask;

        public ValueTask DisposeAsync() => ValueTask.CompletedTask;

        // ReSharper disable once UnusedMember.Local
        public ValueTask RaiseAsync(JsonRpcNotification notification) =>
            OnNotification?.Invoke(notification) ?? ValueTask.CompletedTask;
    }

    private sealed class RecordingRpc : IJsonRpcConnection
    {
        public int RequestCount { get; private set; }
        public string? LastMethod { get; private set; }
        public object? LastParams { get; private set; }

#pragma warning disable CS0067 // Event is part of the IJsonRpcConnection contract; tests don't need to raise it.
        public event Func<JsonRpcNotification, ValueTask>? OnNotification;
#pragma warning restore CS0067

        public Func<JsonRpcRequest, ValueTask<JsonRpcResponse>>? OnServerRequest { get; set; }

        public required JsonElement Result { get; init; }

        public Task<JsonElement> SendRequestAsync(string method, object? @params, CancellationToken ct)
        {
            RequestCount++;
            LastMethod = method;
            LastParams = @params;
            return Task.FromResult(Result);
        }

        public Task SendNotificationAsync(string method, object? @params, CancellationToken ct) => Task.CompletedTask;

        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }
}
