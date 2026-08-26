using ProLeak.Core.Net;
using Xunit;

namespace ProLeak.Core.Tests;

public class LobbyLaunchTests
{
    [Fact]
    public void AGameStartedFromAnInviteNamesTheLobby() =>
        Assert.Equal(109775241234567890UL, LobbyLaunch.InvitedLobby(new[] { "Legion TD 2.exe", "+connect_lobby", "109775241234567890" }));

    [Theory]
    [InlineData("Legion TD 2.exe")]
    [InlineData("Legion TD 2.exe", "+connect_lobby")]
    [InlineData("Legion TD 2.exe", "+connect_lobby", "0")]
    [InlineData("Legion TD 2.exe", "+connect_lobby", "-12")]
    [InlineData("Legion TD 2.exe", "-connect_lobby", "109775241234567890")]
    public void AGameStartedOtherwiseNamesNoLobby(params string[] args) => Assert.Null(LobbyLaunch.InvitedLobby(args));

    // A friend who joins as the game starts, before it signed in, tells the lobby an empty account,
    // and the host sees them unable to play until they tell it again.
    [Fact]
    public void TheAccountIsToldOnceTheGameHasSignedIn()
    {
        Assert.Null(LobbyLaunch.AccountToTell("", ""));
        Assert.Equal("50B21447F80356CB", LobbyLaunch.AccountToTell("", "50B21447F80356CB"));
    }

    [Fact]
    public void AnAccountTheLobbyHoldsIsNotToldAgain() =>
        Assert.Null(LobbyLaunch.AccountToTell("50B21447F80356CB", "50B21447F80356CB"));
}
