using System.Collections.Generic;
using ProLeak.Core.Text;
using Xunit;

namespace ProLeak.Core.Tests;

public class LanePingsTests
{
    private static readonly HashSet<string> Open = new() { "Open" };

    private static string Ping(string apexId, string name) =>
        "{\"apexId\":\"" + apexId + "\",\"customStringDynamicOverrides\":[\"" + name + "\",\"|desc(lane)\",\"3d81ff\"]}";

    [Fact]
    public void APingOnALaneNoOneHoldsSaysItIsAnOpenLane()
    {
        Assert.Equal("|c(ffebad): pinged|r an open lane", LanePings.Rewrite(Ping("ping_something", "Open"), Open));
        Assert.Equal("|c(ffebad): is unsure about|r an open lane", LanePings.Rewrite(Ping("unsure_about_something", "Open"), Open));
    }

    [Fact]
    public void APingOnAPlayersLaneIsLeftAsItIs()
    {
        Assert.Null(LanePings.Rewrite(Ping("ping_something", "ProLeak BOT"), Open));
    }

    [Theory]
    [InlineData("Open")]
    [InlineData("{\"apexId\":\"ping_unit\",\"customStringDynamicOverrides\":[\"Open\",\"|desc(lane)\",\"3d81ff\"]}")]
    [InlineData("{\"apexId\":\"ping_something\",\"customStringDynamicOverrides\":[\"Open\",\"|desc(king)\",\"3d81ff\"]}")]
    [InlineData("{not json")]
    public void OtherChatIsLeftAsItIs(string message)
    {
        Assert.Null(LanePings.Rewrite(message, Open));
    }
}
