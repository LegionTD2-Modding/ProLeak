using System;
using System.Linq;
using ProLeak.Core.Lobby;
using ProLeak.Game.LocalServer;
using ProLeak.Server;
using Xunit;

namespace ProLeak.Game.Tests;

public class LobbySeatsTests
{
    private static LobbyMember M(ulong id, string name, string playFab, Team team, bool leader = false) =>
        new(id, name, playFab, team == Team.West ? 1 : team == Team.East ? 5 : 0, MemberState.Menu, Array.Empty<PluginHeld>(), leader, "0.7.0", true);

    [Fact]
    public void PicksBecomeSidesAndTheLeaderIsTheHost()
    {
        var view = new LobbyView(9000, 2, LobbyRole.Leader, InvitePolicy.Leader, new[]
        {
            M(1, "Ann", "AAAAAAAAAAAAAAAA", Team.West), M(2, "Lea", "LLLLLLLLLLLLLLLL", Team.East, leader: true), M(3, "Bob", "BBBBBBBBBBBBBBBB", Team.None),
        }, "", "", false, false, null);
        var (players, host, problem) = LobbySeats.Players(view, "LLLLLLLLLLLLLLLL");
        Assert.Null(problem);
        Assert.Equal(1, host);
        Assert.Equal(new[] { ("AAAAAAAAAAAAAAAA", SeatTeam.West), ("LLLLLLLLLLLLLLLL", SeatTeam.East), ("BBBBBBBBBBBBBBBB", SeatTeam.None) },
            players.Select(p => (p.PlayFabId, p.Team)));
        Assert.Equal(new[] { "Ann", "Lea", "Bob" }, players.Select(p => p.Name));
    }

    [Fact]
    public void AMemberNotSignedInCannotBeSeated()
    {
        var view = new LobbyView(9000, 2, LobbyRole.Leader, InvitePolicy.Leader, new[]
        {
            M(2, "Lea", "LLLLLLLLLLLLLLLL", Team.None, leader: true), M(3, "Bob", "", Team.None),
        }, "", "", false, false, null);
        Assert.Equal("Bob is not signed in to Legion TD 2 yet.", LobbySeats.Players(view, "LLLLLLLLLLLLLLLL").Problem);
    }

    [Fact]
    public void TheLeadersOwnAccountIsTheOneSignedInHere()
    {
        var view = new LobbyView(9000, 2, LobbyRole.Leader, InvitePolicy.Leader, new[] { M(2, "Lea", "", Team.None, leader: true) }, "", "", false, false, null);
        var (players, host, problem) = LobbySeats.Players(view, "LLLLLLLLLLLLLLLL");
        Assert.Null(problem);
        Assert.Equal(("LLLLLLLLLLLLLLLL", 0), (players[host].PlayFabId, host));
    }
}
