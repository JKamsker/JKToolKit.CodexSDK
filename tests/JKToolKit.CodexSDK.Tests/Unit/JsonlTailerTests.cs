using System.Collections.Concurrent;
using JKToolKit.CodexSDK.Abstractions;
using JKToolKit.CodexSDK.Infrastructure;
using JKToolKit.CodexSDK.Exec;
using JKToolKit.CodexSDK.Tests.TestHelpers;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace JKToolKit.CodexSDK.Tests.Unit;

/// <summary>
/// Unit tests for the JsonlTailer.
/// </summary>
public class JsonlTailerTests : IDisposable
{
    private readonly string _tempDirectory;
    private readonly InMemoryFileSystem _fileSystem;
    private readonly IOptions<CodexClientOptions> _options;

    public JsonlTailerTests()
    {
        // Create a temporary directory for test files
        _tempDirectory = Path.Combine(Path.GetTempPath(), $"JsonlTailerTests_{Guid.NewGuid():N}");
        Directory.CreateDirectory(_tempDirectory);

        _fileSystem = new InMemoryFileSystem();
        _options = Options.Create(new CodexClientOptions
        {
            TailPollInterval = TimeSpan.FromMilliseconds(50)
        });
    }

    public void Dispose()
    {
        // Clean up temporary directory
        if (Directory.Exists(_tempDirectory))
        {
            try
            {
                Directory.Delete(_tempDirectory, recursive: true);
            }
            catch
            {
                // Best effort cleanup
            }
        }
    }

    [Fact]
    public async Task TailAsync_FromBeginning_ReadsAllLines()
    {
        // Arrange
        var filePath = Path.Combine(_tempDirectory, "test.jsonl");
        var content = string.Join(Environment.NewLine, new[]
        {
            "Line 1",
            "Line 2",
            "Line 3"
        }) + Environment.NewLine;
        File.WriteAllText(filePath, content);

        var tailer = new JsonlTailer(new RealFileSystem(), NullLogger<JsonlTailer>.Instance, _options);
        var streamOptions = new EventStreamOptions(FromBeginning: true, Follow: false);

        // Act
        var lines = await tailer.TailAsync(filePath, streamOptions, CancellationToken.None).ToListAsync();

        // Assert
        lines.Should().HaveCount(3);
        lines[0].Should().Be("Line 1");
        lines[1].Should().Be("Line 2");
        lines[2].Should().Be("Line 3");
    }

    [Fact]
    public async Task TailAsync_FromByteOffset_StartsAtCorrectPosition()
    {
        // Arrange
        var filePath = Path.Combine(_tempDirectory, "test-offset.jsonl");
        var lines = new[] { "First line", "Second line", "Third line" };
        var content = string.Join(Environment.NewLine, lines) + Environment.NewLine;
        File.WriteAllText(filePath, content);

        // Calculate offset to start at "Second line"
        var firstLineLength = System.Text.Encoding.UTF8.GetByteCount("First line" + Environment.NewLine);

        var tailer = new JsonlTailer(new RealFileSystem(), NullLogger<JsonlTailer>.Instance, _options);
        var streamOptions = new EventStreamOptions(FromBeginning: false, FromByteOffset: firstLineLength, Follow: false);

        // Act
        var result = await tailer.TailAsync(filePath, streamOptions, CancellationToken.None).ToListAsync();

        // Assert
        result.Should().HaveCount(2);
        result[0].Should().Be("Second line");
        result[1].Should().Be("Third line");
    }

    [Fact]
    public async Task TailAsync_ActiveFile_WaitsForNewContent()
    {
        // Arrange
        var filePath = Path.Combine(_tempDirectory, "active-file.jsonl");
        File.WriteAllText(filePath, "Initial line" + Environment.NewLine);

        var tailer = new JsonlTailer(new RealFileSystem(), NullLogger<JsonlTailer>.Instance, _options);
        var streamOptions = new EventStreamOptions(FromBeginning: true);

        using var cts = new CancellationTokenSource();
        var lines = new ConcurrentQueue<string>();

        // Act - Start tailing in background
        var tailTask = Task.Run(async () =>
        {
            var readCount = 0;
            await foreach (var line in tailer.TailAsync(filePath, streamOptions, cts.Token))
            {
                lines.Enqueue(line);
                readCount++;
                if (readCount >= 3) // Stop after getting 3 lines
                {
                    cts.Cancel();
                    break;
                }
            }
        });

        // Wait for initial line to be read
        await Task.Delay(100);
        lines.Count.Should().Be(1);

        // Append new content
        await File.AppendAllTextAsync(
            filePath,
            "New line 1" + Environment.NewLine + "New line 2" + Environment.NewLine);

        // Wait for new lines to be processed
        await Task.Delay(200);

        // Cancel to stop tailing
        cts.Cancel();

        try
        {
            await tailTask;
        }
        catch (OperationCanceledException)
        {
            // Expected when cancellation is requested
        }

        // Assert
        lines.Count.Should().BeGreaterThanOrEqualTo(1);
        lines.TryPeek(out var first).Should().BeTrue();
        first.Should().Be("Initial line");
    }

    [Fact]
    public async Task TailAsync_Cancellation_StopsReading()
    {
        // Arrange
        var filePath = Path.Combine(_tempDirectory, "cancel-test.jsonl");
        File.WriteAllText(filePath, "Line 1" + Environment.NewLine);

        var tailer = new JsonlTailer(new RealFileSystem(), NullLogger<JsonlTailer>.Instance, _options);
        var streamOptions = new EventStreamOptions(FromBeginning: true);

        using var cts = new CancellationTokenSource();
        var lines = new ConcurrentQueue<string>();

        // Act - Start tailing
        var tailTask = Task.Run(async () =>
        {
            await foreach (var line in tailer.TailAsync(filePath, streamOptions, cts.Token))
            {
                lines.Enqueue(line);
            }
        });

        // Wait until the first line is observed before cancelling.
        SpinWait.SpinUntil(() => lines.Count == 1, TimeSpan.FromSeconds(2)).Should().BeTrue();

        // Cancel the operation
        cts.Cancel();

        // Wait for the task to complete
        try
        {
            await tailTask.WaitAsync(TimeSpan.FromSeconds(2));
        }
        catch (OperationCanceledException)
        {
            // Expected
        }

        // Assert
        lines.Count.Should().Be(1);
        lines.TryPeek(out var first).Should().BeTrue();
        first.Should().Be("Line 1");
    }

    [Fact]
    public async Task TailAsync_FileNotFound_ThrowsFileNotFoundException()
    {
        // Arrange
        var filePath = Path.Combine(_tempDirectory, "nonexistent.jsonl");
        var tailer = new JsonlTailer(_fileSystem, NullLogger<JsonlTailer>.Instance, _options);
        var streamOptions = new EventStreamOptions(FromBeginning: true);

        // Act
        var act = async () => await tailer.TailAsync(filePath, streamOptions, CancellationToken.None).ToListAsync();

        // Assert
        await act.Should().ThrowAsync<FileNotFoundException>()
            .WithMessage("*does not exist*");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task TailAsync_InvalidFilePath_ThrowsArgumentNullException(string? invalidPath)
    {
        // Arrange
        var tailer = new JsonlTailer(_fileSystem, NullLogger<JsonlTailer>.Instance, _options);
        var streamOptions = new EventStreamOptions(FromBeginning: true);

        // Act
        var act = async () => await tailer.TailAsync(invalidPath!, streamOptions, CancellationToken.None).ToListAsync();

        // Assert
        await act.Should().ThrowAsync<ArgumentNullException>();
    }

    [Fact]
    public async Task TailAsync_NullOptions_ThrowsArgumentNullException()
    {
        // Arrange
        var filePath = Path.Combine(_tempDirectory, "test.jsonl");
        File.WriteAllText(filePath, "Test content");
        var tailer = new JsonlTailer(new RealFileSystem(), NullLogger<JsonlTailer>.Instance, _options);

        // Act
        var act = async () => await tailer.TailAsync(filePath, null!, CancellationToken.None).ToListAsync();

        // Assert
        await act.Should().ThrowAsync<ArgumentNullException>()
            .WithParameterName("options");
    }

    [Fact]
    public async Task TailAsync_EmptyFile_ReturnsNoLines()
    {
        // Arrange
        var filePath = Path.Combine(_tempDirectory, "empty.jsonl");
        File.WriteAllText(filePath, "");

        var tailer = new JsonlTailer(new RealFileSystem(), NullLogger<JsonlTailer>.Instance, _options);
        var streamOptions = new EventStreamOptions(FromBeginning: true);

        using var cts = new CancellationTokenSource(TimeSpan.FromMilliseconds(200));

        // Act
        var lines = new List<string>();
        try
        {
            await foreach (var line in tailer.TailAsync(filePath, streamOptions, cts.Token))
            {
                lines.Add(line);
            }
        }
        catch (OperationCanceledException)
        {
            // Expected - timeout while waiting for content
        }

        // Assert
        lines.Should().BeEmpty();
    }

    [Fact]
    public async Task TailAsync_FromBeginningFalse_StartsAtEnd()
    {
        // Arrange
        var filePath = Path.Combine(_tempDirectory, "test-end.jsonl");
        File.WriteAllText(filePath, "Existing line 1" + Environment.NewLine + "Existing line 2");

        var tailer = new JsonlTailer(new RealFileSystem(), NullLogger<JsonlTailer>.Instance, _options);
        var streamOptions = new EventStreamOptions(FromBeginning: false);

        using var cts = new CancellationTokenSource(TimeSpan.FromMilliseconds(200));

        // Act
        var lines = new List<string>();
        try
        {
            await foreach (var line in tailer.TailAsync(filePath, streamOptions, cts.Token))
            {
                lines.Add(line);
            }
        }
        catch (OperationCanceledException)
        {
            // Expected - timeout while waiting for new content
        }

        // Assert
        // Should not read existing lines when FromBeginning is false and no offset specified
        lines.Should().BeEmpty();
    }

    [Fact]
    public async Task TailAsync_MultipleChunks_ReadsAllContent()
    {
        // Arrange
        var filePath = Path.Combine(_tempDirectory, "multi-chunk.jsonl");
        var lines = Enumerable.Range(1, 100).Select(i => $"Line {i}").ToArray();
        var content = string.Join(Environment.NewLine, lines) + Environment.NewLine;
        File.WriteAllText(filePath, content);

        var tailer = new JsonlTailer(new RealFileSystem(), NullLogger<JsonlTailer>.Instance, _options);
        var streamOptions = new EventStreamOptions(FromBeginning: true, Follow: false);

        // Act
        var result = await tailer.TailAsync(filePath, streamOptions, CancellationToken.None).ToListAsync();

        // Assert
        result.Should().HaveCount(100);
        result.First().Should().Be("Line 1");
        result.Last().Should().Be("Line 100");
    }

    [Fact]
    public async Task TailAsync_DoesNotYieldPartialLine_WhenAppendedInTwoWrites()
    {
        // Arrange
        var filePath = Path.Combine(_tempDirectory, "partial-line.jsonl");
        File.WriteAllText(filePath, string.Empty);

        var tailer = new JsonlTailer(new RealFileSystem(), NullLogger<JsonlTailer>.Instance, _options);
        var streamOptions = new EventStreamOptions(FromBeginning: true);

        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        var lines = new ConcurrentQueue<string>();

        var readTask = Task.Run(async () =>
        {
            try
            {
                var readCount = 0;
                await foreach (var line in tailer.TailAsync(filePath, streamOptions, cts.Token))
                {
                    lines.Enqueue(line);
                    readCount++;
                    if (readCount >= 1)
                    {
                        cts.Cancel();
                        break;
                    }
                }
            }
            catch (OperationCanceledException)
            {
                // Expected
            }
        }, cts.Token);

        // Act
        await File.AppendAllTextAsync(filePath, "{\"a\":", System.Text.Encoding.UTF8, cts.Token);
        await Task.Delay(200, cts.Token);

        lines.IsEmpty.Should().BeTrue();

        await File.AppendAllTextAsync(filePath, "1}" + Environment.NewLine, System.Text.Encoding.UTF8, cts.Token);
        await readTask.WaitAsync(TimeSpan.FromSeconds(3), CancellationToken.None);

        // Assert
        lines.ToArray().Should().Equal("{\"a\":1}");
    }

    [Fact]
    public async Task TailAsync_TruncateAndRewriteWithBom_StripsBom()
    {
        // Arrange
        var filePath = Path.Combine(_tempDirectory, "truncate-bom.jsonl");
        var initialContent = new string('x', 1024) + Environment.NewLine;
        File.WriteAllText(filePath, initialContent, new System.Text.UTF8Encoding(encoderShouldEmitUTF8Identifier: false));

        var fileSystem = new TailReadyFileSystem();
        var tailer = new JsonlTailer(fileSystem, NullLogger<JsonlTailer>.Instance, _options);
        var streamOptions = new EventStreamOptions(FromBeginning: false);

        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        var lines = new ConcurrentQueue<string>();

        var readTask = Task.Run(async () =>
        {
            try
            {
                var readCount = 0;
                await foreach (var line in tailer.TailAsync(filePath, streamOptions, cts.Token))
                {
                    lines.Enqueue(line);
                    readCount++;
                    if (readCount >= 1)
                    {
                        cts.Cancel();
                        break;
                    }
                }
            }
            catch (OperationCanceledException)
            {
                // Expected
            }
        }, cts.Token);

        // Starting at the end only skips the old content if the tailer opened the file first.
        await fileSystem.ReachedEndOfFile.WaitAsync(cts.Token);

        var rewrittenJson = "{\"after\":1}" + Environment.NewLine;
        var rewrittenBytes = new List<byte> { 0xEF, 0xBB, 0xBF };
        rewrittenBytes.AddRange(System.Text.Encoding.UTF8.GetBytes(rewrittenJson));
        File.WriteAllBytes(filePath, rewrittenBytes.ToArray());

        await readTask.WaitAsync(TimeSpan.FromSeconds(3), CancellationToken.None);

        // Assert
        lines.Count.Should().Be(1);
        lines.TryPeek(out var first).Should().BeTrue();
        first.Should().Be("{\"after\":1}");
    }

    [Fact]
    public async Task TailAsync_FileRotated_RenamesOldFile_AndContinuesOnNewFile()
    {
        // Arrange
        var filePath = Path.Combine(_tempDirectory, "rotate.jsonl");
        File.WriteAllText(filePath, "Line 1" + Environment.NewLine);

        var fileSystem = new TailReadyFileSystem();
        var tailer = new JsonlTailer(fileSystem, NullLogger<JsonlTailer>.Instance, _options);
        var streamOptions = new EventStreamOptions(FromBeginning: false);

        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        var lines = new ConcurrentQueue<string>();

        var readTask = Task.Run(async () =>
        {
            try
            {
                var readCount = 0;
                await foreach (var line in tailer.TailAsync(filePath, streamOptions, cts.Token))
                {
                    lines.Enqueue(line);
                    readCount++;
                    if (readCount >= 1)
                    {
                        cts.Cancel();
                        break;
                    }
                }
            }
            catch (OperationCanceledException)
            {
                // Expected
            }
        }, cts.Token);

        // Starting at the end only skips the old content if the tailer opened the file first.
        await fileSystem.ReachedEndOfFile.WaitAsync(cts.Token);

        var rotatedPath = filePath + ".1";
        File.Move(filePath, rotatedPath);
        File.WriteAllText(filePath, "New file line" + Environment.NewLine);

        await readTask.WaitAsync(TimeSpan.FromSeconds(3), CancellationToken.None);

        // Assert
        lines.ToArray().Should().Equal("New file line");
    }

    [Fact]
    public async Task TailAsync_FromByteOffset_MidLine_ResyncsToNextLine()
    {
        // Arrange
        var filePath = Path.Combine(_tempDirectory, "midline-offset.jsonl");
        var content = "{\"a\":1}" + Environment.NewLine + "{\"b\":2}" + Environment.NewLine;
        File.WriteAllText(filePath, content, new System.Text.UTF8Encoding(encoderShouldEmitUTF8Identifier: false));

        // Offset that lands in the middle of the first line.
        var offset = System.Text.Encoding.UTF8.GetByteCount("{\"a\":");

        var tailer = new JsonlTailer(new RealFileSystem(), NullLogger<JsonlTailer>.Instance, _options);
        var streamOptions = new EventStreamOptions(FromBeginning: false, FromByteOffset: offset, Follow: false);

        // Act
        var result = await tailer.TailAsync(filePath, streamOptions, CancellationToken.None).ToListAsync();

        // Assert
        result.Should().Equal("{\"b\":2}");
    }

    /// <summary>Signals once the tailer has opened the file and polled it at end of file.</summary>
    private sealed class TailReadyFileSystem : IFileSystem
    {
        private readonly RealFileSystem _inner = new();
        private readonly TaskCompletionSource _reachedEnd = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private volatile bool _sizePolled;

        public Task ReachedEndOfFile => _reachedEnd.Task;

        public bool FileExists(string path) => _inner.FileExists(path);

        public bool DirectoryExists(string path) => _inner.DirectoryExists(path);

        public IEnumerable<string> GetFiles(string directory, string searchPattern) => _inner.GetFiles(directory, searchPattern);

        public Stream OpenRead(string path) => _inner.OpenRead(path);

        public long GetFileSize(string path)
        {
            var size = _inner.GetFileSize(path);
            _sizePolled = true;
            return size;
        }

        public DateTime GetFileCreationTimeUtc(string path)
        {
            // The tailer reads the creation time on open and again after each size poll.
            // Signal after the latter so the test never changes the file mid-poll.
            var creationTime = _inner.GetFileCreationTimeUtc(path);
            if (_sizePolled) _reachedEnd.TrySetResult();
            return creationTime;
        }
    }
}
