using ProLeak.Game.LocalServer;
using Xunit;

namespace ProLeak.Game.Tests;

public class GuestBotsTests
{
    [Fact]
    public void ABotOfTheLeadersGameGoesByTheNameItsServerSent()
    {
        Assert.Equal("Kraken Lord", GuestBots.NameOf("_bot", "Kraken Lord"));
    }

    [Fact]
    public void ABotNotNamedYetGoesByProLeaksBotName()
    {
        Assert.Equal("ProLeak BOT", GuestBots.NameOf("_bot", ""));
        Assert.Equal("ProLeak BOT", GuestBots.NameOf("_bot", null));
    }

    [Fact]
    public void PlayersAndEmptyLanesAreNoBots()
    {
        Assert.Null(GuestBots.NameOf("AAAAAAAAAAAAAAAA", "Lea"));
        Assert.Null(GuestBots.NameOf("_open", ""));
        Assert.Null(GuestBots.NameOf(null, null));
    }
}
