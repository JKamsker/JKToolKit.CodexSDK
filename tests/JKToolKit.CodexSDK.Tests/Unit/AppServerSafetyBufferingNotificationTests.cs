using System.Text.Json;
using FluentAssertions;
using JKToolKit.CodexSDK.AppServer.Notifications;
using JKToolKit.CodexSDK.AppServer.Notifications.V2AdditionalNotifications;

namespace JKToolKit.CodexSDK.Tests.Unit;

public sealed class AppServerSafetyBufferingNotificationTests
{
    [Fact]
    public void Map_BufferingReleased_PreservesClearedState()
    {
        using var bufferingDocument = JsonDocument.Parse(
            """
            {"threadId":"t1","turnId":"turn1","model":"gpt-5.1","useCases":["policy"],"reasons":["review"],"showBufferingUi":true,"fasterModel":"gpt-5-mini"}
            """);
        using var releasedDocument = JsonDocument.Parse(
            """
            {"threadId":"t1","turnId":"turn1","model":"gpt-5.1","useCases":[],"reasons":[],"showBufferingUi":false,"fasterModel":null}
            """);

        var buffering = AppServerNotificationMapper.Map("model/safetyBuffering/updated", bufferingDocument.RootElement)
            .Should().BeOfType<ModelSafetyBufferingUpdatedNotification>().Which;
        var released = AppServerNotificationMapper.Map("model/safetyBuffering/updated", releasedDocument.RootElement)
            .Should().BeOfType<ModelSafetyBufferingUpdatedNotification>().Which;

        buffering.ShowBufferingUi.Should().BeTrue();
        buffering.UseCases.Should().Equal("policy");
        buffering.Reasons.Should().Equal("review");
        buffering.FasterModel.Should().Be("gpt-5-mini");
        released.ThreadId.Should().Be(buffering.ThreadId);
        released.TurnId.Should().Be(buffering.TurnId);
        released.Model.Should().Be(buffering.Model);
        released.ShowBufferingUi.Should().BeFalse();
        released.UseCases.Should().BeEmpty();
        released.Reasons.Should().BeEmpty();
        released.FasterModel.Should().BeNull();
        released.Params.GetProperty("showBufferingUi").GetBoolean().Should().BeFalse();
    }
}
