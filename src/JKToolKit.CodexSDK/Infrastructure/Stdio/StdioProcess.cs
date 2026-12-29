using System.Diagnostics;
using Microsoft.Extensions.Logging;

namespace JKToolKit.CodexSDK.Infrastructure.Stdio;

internal sealed class StdioProcess : IStdioProcess
{
    private static readonly TimeSpan StartupPollInterval = TimeSpan.FromMilliseconds(10);
    private static readonly TimeSpan StderrDrainTimeout = TimeSpan.FromSeconds(1);

    private readonly ILogger _logger;
    private readonly TimeSpan _shutdownTimeout;
    private readonly CancellationTokenSource _shutdownCts = new();
    private readonly Task _stderrDrainTask;
    private readonly object _stderrTailSync = new();
    private readonly Queue<string> _stderrTail = new();
    private const int StderrTailCapacity = 200;
    private const int MaxStderrLineLength = 4096;
    private int _disposed;

    public Process Process { get; }
    public StreamWriter Stdin { get; }
    public StreamReader Stdout { get; }
    public StreamReader Stderr { get; }

    public Task Completion { get; }

    public int? ProcessId
    {
        get
        {
            try
            {
                return Process.Id;
            }
            catch
            {
                return null;
            }
        }
    }

    public int? ExitCode
    {
        get
        {
            try
            {
                return Process.HasExited ? Process.ExitCode : null;
            }
            catch
            {
                return null;
            }
        }
    }

    public IReadOnlyList<string> StderrTail
    {
        get
        {
            lock (_stderrTailSync)
            {
                return _stderrTail.ToArray();
            }
        }
    }

    private StdioProcess(Process process, TimeSpan shutdownTimeout, ILogger logger)
    {
        Process = process;
        _shutdownTimeout = shutdownTimeout;
        _logger = logger;

#if NETSTANDARD2_0
        // Framework defaults to the console code page for redirected stdin.
        Stdin = new StreamWriter(process.StandardInput.BaseStream, new System.Text.UTF8Encoding(false)) { AutoFlush = true };
#else
        Stdin = process.StandardInput;
#endif
        Stdout = process.StandardOutput;
        Stderr = process.StandardError;

        Completion = process.WaitForExitAsync();

        _stderrDrainTask = Task.Run(() => DrainStderrAsync(_shutdownCts.Token));
    }

    public static async Task<StdioProcess> StartAsync(
        ProcessLaunchOptions launchOptions,
        ILogger logger,
        CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(launchOptions);
        ArgumentNullException.ThrowIfNull(logger);
        ct.ThrowIfCancellationRequested();

        using var startupCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        if (launchOptions.StartupTimeout == TimeSpan.Zero)
        {
            // CancelAfter(0) fires from a timer, which can lose the race with the startup delay below.
            startupCts.Cancel();
        }
        else
        {
            startupCts.CancelAfter(launchOptions.StartupTimeout);
        }

        var startInfo = StdioProcessStartInfoBuilder.Create(launchOptions);
        var process = new Process { StartInfo = startInfo, EnableRaisingEvents = true };

        try
        {
            if (!process.Start())
            {
                throw new InvalidOperationException("Failed to start process.");
            }
        }
        catch (Exception ex)
        {
            process.Dispose();
            throw new InvalidOperationException(
                $"Failed to start process '{startInfo.FileName}'.",
                ex);
        }

        var stdio = new StdioProcess(process, launchOptions.ShutdownTimeout, logger);

        // Best-effort: ensure the process hasn't immediately exited.
        // (The protocol handshake will provide stronger readiness guarantees.)
        try
        {
            await Task.Delay(StartupPollInterval, startupCts.Token);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            await stdio.DisposeAsync();
            throw;
        }
        catch (OperationCanceledException)
        {
            await stdio.DisposeAsync();
            throw new TimeoutException($"Process start timed out after {launchOptions.StartupTimeout}.");
        }

        if (process.HasExited)
        {
            var code = process.ExitCode;
            await stdio.DisposeAsync();
            throw new InvalidOperationException($"Process exited prematurely with code {code}.");
        }

        return stdio;
    }

    public async ValueTask DisposeAsync()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
        {
            return;
        }

        try
        {
            _shutdownCts.Cancel();
        }
        catch
        {
            // ignore
        }

        try
        {
            // Closing stdin is the clean shutdown signal for many stdio servers.
            await Stdin.FlushAsync();
            Stdin.Close();
        }
        catch
        {
            // ignore
        }

        try
        {
            using var cts = new CancellationTokenSource(_shutdownTimeout);
            await Completion.WaitAsync(cts.Token);
        }
        catch
        {
            try
            {
                if (!Process.HasExited)
                {
                    Process.Kill(entireProcessTree: true);
#if NETSTANDARD2_0
                    // Keep the Exited handler alive until the Framework wait task observes termination.
                    await Completion.WaitAsync(StderrDrainTimeout).ConfigureAwait(false);
#endif
                }
            }
            catch
            {
                // ignore
            }
        }

        try
        {
            await _stderrDrainTask.WaitAsync(StderrDrainTimeout);
        }
        catch
        {
            // ignore
        }

        Process.Dispose();
        _shutdownCts.Dispose();
    }

    private async Task DrainStderrAsync(CancellationToken ct)
    {
        try
        {
            while (!ct.IsCancellationRequested)
            {
                var line = await Stderr.ReadLineAsync(ct);
                if (line is null) break;
                if (line.Length == 0) continue;

                lock (_stderrTailSync)
                {
                    if (line.Length > MaxStderrLineLength)
                    {
                        line = line[..MaxStderrLineLength] + "…";
                    }

                    _stderrTail.Enqueue(line);
                    while (_stderrTail.Count > StderrTailCapacity)
                    {
                        _stderrTail.Dequeue();
                    }
                }

                _logger.LogDebug("codex stderr: {Line}", line);
            }
        }
        catch (OperationCanceledException)
        {
            // ignore
        }
        catch (Exception ex)
        {
            _logger.LogTrace(ex, "Error draining stderr.");
        }
    }
}
