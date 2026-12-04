using System.Text.Json;
using FluentAssertions;
using JKToolKit.CodexSDK.AppServer.Notifications;
using JKToolKit.CodexSDK.AppServer.Notifications.V2AdditionalNotifications;

namespace JKToolKit.CodexSDK.Tests.Unit;

public sealed class McpStartupDurationTests
{
    [Theory]
    [InlineData("0")]
    [InlineData("1234")]
    [InlineData("18446744073709551615")]
    public void StartupDuration_PreservesUnsignedInteger(string duration)
    {
        var notification = Map("\"durationMs\":" + duration)
            .Should().BeOfType<McpServerStartupStatusUpdatedNotification>().Subject;

        notification.DurationMs.Should().Be(ulong.Parse(duration, System.Globalization.CultureInfo.InvariantCulture));
    }

    [Theory]
    [InlineData("")]
    [InlineData("\"durationMs\":null")]
    public void StartupDuration_OmittedOrNullRemainsUnavailable(string field)
    {
        Map(field).Should().BeOfType<McpServerStartupStatusUpdatedNotification>()
            .Which.DurationMs.Should().BeNull();
    }

    [Theory]
    [InlineData("-1")]
    [InlineData("1.5")]
    [InlineData("18446744073709551616")]
    [InlineData("\"1234\"")]
    [InlineData("true")]
    [InlineData("{}")]
    [InlineData("[]")]
    public void StartupDuration_InvalidValueFallsBackToRawNotification(string duration)
    {
        var notification = Map("\"durationMs\":" + duration)
            .Should().BeOfType<UnknownNotification>().Subject;

        notification.Params.GetProperty("durationMs").GetRawText().Should().Be(duration);
    }

    private static AppServerNotification Map(string field)
    {
        var suffix = string.IsNullOrEmpty(field) ? "" : "," + field;
        var payload = JsonSerializer.Deserialize<JsonElement>("{\"name\":\"docs\",\"status\":\"ready\"" + suffix + "}");
        return AppServerNotificationMapper.Map("mcpServer/startupStatus/updated", payload);
    }
}
