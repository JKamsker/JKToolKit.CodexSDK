using System.Diagnostics;
using System.Globalization;
using System.Reflection;
using System.Runtime.Versioning;
using System.Text.Json;
using System.Text.RegularExpressions;
using JKToolKit.CodexSDK;
using JKToolKit.CodexSDK.Exec.Internal;
using JKToolKit.CodexSDK.Infrastructure.Internal;
using JKToolKit.CodexSDK.AgentFramework.Agents;
using JKToolKit.CodexSDK.AppServer;
using JKToolKit.CodexSDK.AppServer.Notifications;
using JKToolKit.CodexSDK.AppServer.Protocol.V2;

internal static class StandardChecks
{
    internal static void CheckCulture()
    {
        var original = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("tr-TR");
            foreach (var assembly in new[] { typeof(CodexSdk).Assembly, typeof(CodexAIAgentOptions).Assembly })
                if (assembly.GetCustomAttribute<TargetFrameworkAttribute>()?.FrameworkName != ".NETStandard,Version=v2.0")
                    throw new InvalidOperationException($"Wrong framework for {assembly.FullName}");

            const string secret = "secretvalue123";
            if (CodexDiagnosticsSanitizer.Sanitize("API_KEY=" + secret, 256) != "API_KEY=[REDACTED]" ||
                CodexDiagnosticsSanitizer.Sanitize("AUTHORIZATION: Bearer " + secret, 256) != "AUTHORIZATION: Bearer [REDACTED]" ||
                CodexClientRegexes.SessionIdRegex().Match("Session ID=opaque-session-123").Groups[1].Value != "opaque-session-123" ||
                !CodexSessionFilePattern.Create().Options.HasFlag(RegexOptions.CultureInvariant) ||
                !CodexSessionFilePattern.Create().IsMatch("ROLLOUT-test.JSONL"))
                throw new InvalidOperationException("Turkish culture regression.");
        }
        finally
        {
            CultureInfo.CurrentCulture = original;
        }
    }

    internal static async Task CheckTurnAsync(string home, CancellationToken ct)
    {
        await using var sdk = CodexSdk.Create(builder => builder.ConfigureAppServer(options =>
        {
            options.CodexExecutablePath = Assembly.GetExecutingAssembly().Location;
            options.CodexHomeDirectory = home;
            options.ExperimentalApi = true;
            options.ApprovalHandler = new ToolHandler();
            options.ShutdownTimeout = TimeSpan.FromSeconds(1);
        }));
        await using var client = await sdk.AppServer.StartAsync(ct);
        var thread = await client.StartThreadAsync(new ThreadStartOptions
        {
            Cwd = home,
            DynamicTools = new[]
            {
                new DynamicToolSpec
                {
                    Name = "echo",
                    Description = "Return the input",
                    InputSchema = JsonSerializer.SerializeToElement(new { type = "object", properties = new { text = new { type = "string" } } })
                }
            }
        }, ct);
        await using var turn = await client.StartTurnAsync(thread.Id, new TurnStartOptions
        {
            Input = new[] { TurnInputItem.Text("test") }
        }, ct);

        // The fixture reports both PIDs before starting the turn. Keep handles open through disposal.
        var ids = File.ReadAllLines(Path.Combine(home, "processes.txt"));
        using var parent = Process.GetProcessById(int.Parse(ids[0]));
        using var child = Process.GetProcessById(int.Parse(ids[1]));
        try
        {
            if (parent.HasExited || child.HasExited) throw new InvalidOperationException("Fixture exited early.");
            // Synchronization point after the SDK has registered the turn handle.
            await client.ListThreadsAsync(new ThreadListOptions(), ct);
            var chunks = new List<string>();
            await foreach (var notification in turn.Events(ct))
            {
                if (notification is not AgentMessageDeltaNotification delta) continue;
                chunks.Add(delta.Delta);
                if (chunks.Count != 2) continue;
                using var cancel = CancellationTokenSource.CreateLinkedTokenSource(ct);
                var pending = turn.RunAsync(cancel.Token);
                cancel.Cancel();
                try
                {
                    await pending;
                    throw new InvalidOperationException("Expected cancellation during an active turn.");
                }
                catch (OperationCanceledException) when (!ct.IsCancellationRequested) { }
                await turn.InterruptAsync(ct);
            }
            if (!chunks.SequenceEqual(new[] { "first", "second" }) || (await turn.Completion).Status != "interrupted")
                throw new InvalidOperationException("Expected ordered deltas followed by interruption.");
            await client.ListThreadsAsync(new ThreadListOptions(), ct);
            await client.DisposeAsync();
            if (!parent.WaitForExit(5000) || !child.WaitForExit(5000))
                throw new InvalidOperationException("Server or descendant survived shutdown.");
        }
        finally
        {
            if (!child.HasExited) child.Kill();
            if (!parent.HasExited) parent.Kill();
        }
    }

    private sealed class ToolHandler : IAppServerApprovalHandler
    {
        public ValueTask<JsonElement> HandleAsync(string method, JsonElement? parameters, CancellationToken ct)
        {
            if (method != "item/tool/call" || parameters?.GetProperty("tool").GetString() != "echo")
                throw new InvalidOperationException("Unexpected request " + method);
            var text = parameters.Value.GetProperty("arguments").GetProperty("text").GetString();
            return new ValueTask<JsonElement>(JsonSerializer.SerializeToElement(new
            {
                success = true, contentItems = new[] { new { type = "inputText", text } }
            }));
        }
    }
}
