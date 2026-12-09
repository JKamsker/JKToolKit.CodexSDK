using System.Text.Json;
using FluentAssertions;
using JKToolKit.CodexSDK.AppServer;
using JKToolKit.CodexSDK.AppServer.Internal;
using Microsoft.Extensions.Logging.Abstractions;

namespace JKToolKit.CodexSDK.Tests.Unit;

public sealed class ProviderRateLimitsTests
{
    [Theory]
    [InlineData(null)]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ReadAccountRateLimitsAsync_ForwardsThreadProviderAndPreservesSpend(bool? supportsLunaReserve)
    {
        var client = new CodexAppServerConfigClient(
            (method, parameters, _) =>
            {
                method.Should().Be("account/rateLimits/read");
                var json = JsonSerializer.SerializeToElement(parameters, CodexAppServerClient.CreateDefaultSerializerOptions());
                json.GetProperty("threadId").GetString().Should().Be("thread-123");
                if (supportsLunaReserve.HasValue)
                {
                    json.GetProperty("supportsLunaReserve").GetBoolean().Should().Be(supportsLunaReserve.Value);
                }

                return Task.FromResult(JsonSerializer.SerializeToElement(new
                {
                    rateLimits = new
                    {
                        individualLimit = new { unit = "usd", limit = "unlimited", used = "12.34", remainingPercent = 100, resetsAt = 123L }
                    },
                    rateLimitsByLimitId = new
                    {
                        custom = new { individualLimit = new { unit = "credit", limit = "100", used = "2.5", remainingPercent = 97, resetsAt = 123L } }
                    }
                }));
            },
            () => false,
            NullLogger.Instance);

        var result = await client.ReadAccountRateLimitsAsync(new AccountRateLimitsReadOptions
        {
            ThreadId = "thread-123",
            SupportsLunaReserve = supportsLunaReserve
        });

        var individualLimit = result.RateLimits.GetProperty("individualLimit");
        individualLimit.GetProperty("unit").GetString().Should().Be("usd");
        individualLimit.GetProperty("limit").GetString().Should().Be("unlimited");
        individualLimit.GetProperty("used").GetString().Should().Be("12.34");
        result.RateLimitsByLimitId!["custom"].GetProperty("individualLimit").GetProperty("unit").GetString().Should().Be("credit");
    }
}
