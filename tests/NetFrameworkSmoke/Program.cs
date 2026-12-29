using JKToolKit.CodexSDK;
using JKToolKit.CodexSDK.AgentFramework.Agents;
using JKToolKit.CodexSDK.AppServer;

if (args.Contains("app-server"))
{
    SmokeServer.Run();
    return;
}
if (args.Contains("--child"))
{
    Thread.Sleep(TimeSpan.FromSeconds(60));
    return;
}

StandardChecks.CheckCulture();

if (args.Length != 1 || !File.Exists(args[0]))
    throw new ArgumentException("Pass the path to codex.exe.");

var home = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), $"Codex 測試 {Guid.NewGuid():N}"));
try
{
    using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
    var ct = timeout.Token;
    await StandardChecks.CheckTurnAsync(home.FullName, ct);
    await using var sdk = CodexSdk.Create(builder => builder.ConfigureAppServer(options =>
    {
        options.CodexExecutablePath = Path.GetFullPath(args[0]);
        options.CodexHomeDirectory = home.FullName;
    }));

    var agent = sdk.AsAIAgent(new CodexAIAgentOptions());
    var session = await agent.CreateSessionAsync(ct);
    var data = await agent.SerializeSessionAsync(session, cancellationToken: ct);
    await agent.DeserializeSessionAsync(data, cancellationToken: ct);

    await using var client = await sdk.AppServer.StartAsync(ct);
    var thread = await client.StartThreadAsync(new ThreadStartOptions { Ephemeral = true, Cwd = home.FullName }, ct);
    if (string.IsNullOrEmpty(thread.Id) || thread.Thread.Cwd?.Contains("測試") != true)
        throw new InvalidOperationException("Expected an ephemeral thread with a Unicode working directory.");

    try
    {
        await client.ListThreadsAsync(new ThreadListOptions(), new CancellationToken(canceled: true));
        throw new InvalidOperationException("Expected a cancelled request.");
    }
    catch (OperationCanceledException)
    {
        // The same connection must still accept requests.
    }

    await client.ListThreadsAsync(new ThreadListOptions(), ct);
}
finally
{
    // Windows may briefly retain handles after the server exits.
    for (var attempt = 0; ; attempt++)
    {
        try
        {
            home.Delete(recursive: true);
            break;
        }
        catch (IOException) when (attempt < 50)
        {
            await Task.Delay(200);
        }
    }
}

Console.WriteLine("Framework smoke test passed.");
