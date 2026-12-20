using ProLeak.Core.Net;
using Xunit;

namespace ProLeak.Core.Tests;

// A game played on a server of this computer (a local game, a replay, a friend's game through the
// relay) never sends the client to a server elsewhere, except to sign in again at the end.
public class ServerHopTests
{
    [Theory]
    [InlineData("127.0.0.1", "20.123.40.61", false)]
    [InlineData("localhost", "evil.example", false)]
    [InlineData("::1", "20.123.40.61", false)]
    public void AServerOfThisComputerCannotSendTheClientElsewhere(string from, string to, bool login) =>
        Assert.False(ServerHop.Allowed(from, to, login));

    [Theory]
    [InlineData("127.0.0.1", "20.234.101.91", true)]       // back to the login server after the game
    [InlineData("127.0.0.1", "127.0.0.1", false)]          // reconnecting to the local server
    [InlineData("20.234.101.91", "20.223.246.117", false)] // official servers, as the game goes
    [InlineData("", "20.234.101.91", false)]
    [InlineData(null, "20.234.101.91", false)]
    public void EveryOtherHopIsTheGamesOwn(string? from, string to, bool login) =>
        Assert.True(ServerHop.Allowed(from, to, login));
}
