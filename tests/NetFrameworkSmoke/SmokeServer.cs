using System.Diagnostics;
using System.Reflection;
using System.Text.Json;

// An offline stdio peer. Emit the second delta only after a successful tool round trip.
internal static class SmokeServer
{
    internal static void Run()
    {
        Console.InputEncoding = new System.Text.UTF8Encoding(false);
        Console.OutputEncoding = new System.Text.UTF8Encoding(false);
        const string threadId = "thread-1", turnId = "turn-1";
        static void Send(object value) => Console.WriteLine(JsonSerializer.Serialize(value));
        static void Delta(string delta) => Send(new
        {
            method = "item/agentMessage/delta",
            @params = new { threadId, turnId, itemId = "msg", delta }
        });

        using var parent = Process.GetCurrentProcess();
        using var child = Process.Start(new ProcessStartInfo(Assembly.GetExecutingAssembly().Location, "--child")
        {
            UseShellExecute = false, CreateNoWindow = true
        })!;
        var active = false;
        while (Console.ReadLine() is string line)
        {
            using var doc = JsonDocument.Parse(line);
            var message = doc.RootElement;
            if (!message.TryGetProperty("id", out var id)) continue;
            if (!message.TryGetProperty("method", out var method))
            {
                var result = message.GetProperty("result");
                if (id.GetInt32() != 98765 || !result.GetProperty("success").GetBoolean() ||
                    result.GetProperty("contentItems")[0].GetProperty("text").GetString() != "test")
                    throw new InvalidOperationException("Invalid dynamic tool result.");
                Delta("second");
                continue;
            }

            void Reply(object result) => Send(new { id, result });
            switch (method.GetString())
            {
                case "initialize":
                    Reply(new { userAgent = "smoke/1.0" });
                    break;
                case "thread/start":
                    var options = message.GetProperty("params");
                    if (options.GetProperty("dynamicTools")[0].GetProperty("name").GetString() != "echo")
                        throw new InvalidOperationException("Expected echo tool.");
                    var cwd = options.GetProperty("cwd").GetString()!;
                    File.WriteAllLines(Path.Combine(cwd, "processes.txt"), new[] { parent.Id.ToString(), child.Id.ToString() });
                    Reply(new { thread = new { id = threadId, cwd, turns = Array.Empty<object>() } });
                    break;
                case "turn/start":
                    active = true;
                    Reply(new { turn = new { id = turnId, status = "inProgress", items = Array.Empty<object>() } });
                    break;
                case "thread/list":
                    Reply(new { data = Array.Empty<object>() });
                    if (!active) break;
                    Delta("first");
                    Send(new
                    {
                        id = 98765, method = "item/tool/call",
                        @params = new { threadId, turnId, callId = "echo-1", tool = "echo", arguments = new { text = "test" } }
                    });
                    break;
                case "turn/interrupt":
                    if (!active || message.GetProperty("params").GetProperty("turnId").GetString() != turnId)
                        throw new InvalidOperationException("Wrong turn interrupted.");
                    active = false;
                    Reply(new { });
                    Send(new
                    {
                        method = "turn/completed",
                        @params = new { threadId, turn = new { id = turnId, status = "interrupted", items = Array.Empty<object>() } }
                    });
                    break;
                default:
                    Send(new { id, error = new { code = -32601, message = "Unknown method" } });
                    break;
            }
        }
        // Ignore EOF to exercise the forced termination path. Bound lifetime on test failure.
        Thread.Sleep(TimeSpan.FromSeconds(60));
    }
}
