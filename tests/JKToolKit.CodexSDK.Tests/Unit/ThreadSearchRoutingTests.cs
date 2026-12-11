using System.Text.Json;
using FluentAssertions;
using JKToolKit.CodexSDK.AppServer;
using JKToolKit.CodexSDK.AppServer.Internal;
using JKToolKit.CodexSDK.Tests.TestHelpers;

namespace JKToolKit.CodexSDK.Tests.Unit;

public sealed class ThreadSearchRoutingTests
{
    [Theory]
    [InlineData("start", null, false)]
    [InlineData("resume", null, false)]
    [InlineData("fork", null, false)]
    [InlineData("start", null, true)]
    [InlineData("resume", null, true)]
    [InlineData("fork", null, true)]
    [InlineData("start", false, true)]
    [InlineData("resume", false, true)]
    [InlineData("fork", false, true)]
    [InlineData("start", true, true)]
    [InlineData("resume", true, true)]
    [InlineData("fork", true, true)]
    [InlineData("start", false, false)]
    [InlineData("resume", false, false)]
    [InlineData("fork", false, false)]
    [InlineData("start", true, false)]
    [InlineData("resume", true, false)]
    [InlineData("fork", true, false)]
    public async Task Lifecycle_PreservesSearchPreferenceAndRequiresExperimentalApi(
        string operation, bool? preference, bool experimentalApiEnabled)
    {
        string? sentMethod = null;
        object? sentParameters = null;
        var client = new CodexAppServerThreadsClient(
            (method, parameters, _) =>
            {
                sentMethod = method;
                sentParameters = parameters;
                return Task.FromResult(JsonFixtures.Load($"thread-{operation}-response.json"));
            },
            () => experimentalApiEnabled);

        Func<Task<CodexThread>> send = operation switch
        {
            "start" => () => client.StartThreadAsync(new ThreadStartOptions { UseSearchMcp = preference }),
            "resume" => () => client.ResumeThreadAsync(new ThreadResumeOptions { ThreadId = "t", UseSearchMcp = preference }),
            "fork" => () => client.ForkThreadAsync(new ThreadForkOptions { ThreadId = "t", UseSearchMcp = preference }),
            _ => throw new ArgumentOutOfRangeException(nameof(operation))
        };

        if (!experimentalApiEnabled && preference is not null)
        {
            await send.Should().ThrowAsync<CodexExperimentalApiRequiredException>()
                .WithMessage($"*thread/{operation}.useSearchMcp*");
            sentMethod.Should().BeNull();
            return;
        }

        await send();

        sentMethod.Should().Be($"thread/{operation}");
        sentParameters.Should().NotBeNull();
        using var document = JsonDocument.Parse(JsonSerializer.Serialize(
            sentParameters, sentParameters!.GetType(), CodexAppServerClient.CreateDefaultSerializerOptions()));
        var hasPreference = document.RootElement.TryGetProperty("useSearchMcp", out var value);
        hasPreference.Should().Be(preference.HasValue);
        if (preference is { } expected)
            value.GetBoolean().Should().Be(expected);
    }
}
