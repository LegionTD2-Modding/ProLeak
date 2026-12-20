using System;
using System.Collections.Generic;
using System.Linq;
using ProLeak.Core.Lobby;
using Xunit;

namespace ProLeak.Core.Tests;

public class CardStateTests
{
    private const string V = "0.7.0";
    private const ulong Lea = 1, Ann = 2, Bob = 3, Cid = 4;
    private static readonly ModeSeats Solo = new(1, 0, 0, 0);
    private static readonly ModeSeats Classic = new(1, 3, 0, 4);
    private static readonly PluginHeld Revenge = new("kidev.weekly-revenge", "1.1.0", false);
    private static readonly ModePlugin Approved = new("kidev.weekly-revenge", "Weekly Revenge", "1.1.0", false, "1.1.0");

    private static LobbyMember M(ulong id, string name, Team team = Team.None, MemberState state = MemberState.Menu, string version = V,
        IReadOnlyList<PluginHeld>? plugins = null) =>
        new(id, name, name.ToUpperInvariant(), team == Team.West ? 1 : team == Team.East ? 5 : 0, state, plugins ?? new[] { Revenge }, id == Lea, version, version == V);

    private static LobbyView View(LobbyRole role, params LobbyMember[] members) =>
        new(100, role == LobbyRole.Leader ? Lea : Ann, role, InvitePolicy.Leader, members, "", "", false, false, null);

    private static LobbyView Led(params LobbyMember[] others) => View(LobbyRole.Leader, new[] { M(Lea, "Lea") }.Concat(others).ToArray());

    [Fact]
    public void SoloWithoutALobbyPlays()
    {
        var s = CardStates.For(LobbyView.None, "Weekly Revenge", Solo, Approved);
        Assert.True(s.Enabled);
        Assert.Equal("", s.Reason);
    }

    [Fact]
    public void TooManyPlayers()
    {
        Assert.Equal("Weekly Revenge is for 1 player. The lobby has 3.", CardStates.For(Led(M(Ann, "Ann"), M(Bob, "Bob")), "Weekly Revenge", Solo, Approved).Reason);
        Assert.True(CardStates.For(Led(M(Ann, "Ann"), M(Bob, "Bob")), "Classic", Classic, null).Enabled);
    }

    [Fact]
    public void TwoPlayersOnOneAccountAreNamed()
    {
        LobbyMember Claims(ulong id, string name, string account) =>
            new(id, name, account, 0, MemberState.Menu, new[] { Revenge }, false, V, true);
        Assert.Equal("Lea and Ann use the same Legion TD 2 account.", CardStates.For(Led(Claims(Ann, "Ann", "LEA"), M(Bob, "Bob")), "Classic", Classic, null).Reason);
        Assert.Equal("Ann and Bob use the same Legion TD 2 account.", CardStates.For(Led(Claims(Ann, "Ann", "X"), Claims(Bob, "Bob", "X")), "Classic", Classic, null).Reason);
        // Players still signing in have no account yet.
        Assert.True(CardStates.For(Led(Claims(Ann, "Ann", ""), Claims(Bob, "Bob", "")), "Classic", Classic, null).Enabled);
    }

    [Fact]
    public void TooFewPlayers()
    {
        var pair = new ModeSeats(1, 0, 1, 0);
        Assert.Equal("Duel needs 2 players. The lobby has 1.", CardStates.For(Led(), "Duel", pair, null).Reason);
        Assert.True(CardStates.For(Led(M(Ann, "Ann")), "Duel", pair, null).Enabled);
    }

    [Fact]
    public void MorePicksThanATeamsSeats()
    {
        var twoEach = new ModeSeats(1, 1, 0, 2);
        var view = Led(M(Ann, "Ann", Team.East), M(Bob, "Bob", Team.East), M(Cid, "Cid", Team.East));
        Assert.Equal("This mode has 2 seats on the East team. 3 players picked the East team.", CardStates.For(view, "Classic", twoEach, null).Reason);
        Assert.True(CardStates.For(Led(M(Ann, "Ann", Team.East), M(Bob, "Bob", Team.East)), "Classic", twoEach, null).Enabled);
    }

    [Fact]
    public void APickedTeamWithoutSeats()
    {
        var westOnly = new ModeSeats(1, 3, 0, 0);
        Assert.Equal("This mode has no player seats on the East team. Ann picked the East team.", CardStates.For(Led(M(Ann, "Ann", Team.East)), "Coop", westOnly, null).Reason);
        Assert.True(CardStates.For(Led(M(Ann, "Ann", Team.West)), "Coop", westOnly, null).Enabled);
    }

    [Fact]
    public void AHumanLaneNobodyCanTake()
    {
        var versus = new ModeSeats(1, 0, 1, 0);
        var allWest = View(LobbyRole.Leader, M(Lea, "Lea", Team.West), M(Ann, "Ann", Team.West));
        Assert.Equal("This mode has 1 seat on the West team. 2 players picked the West team.", CardStates.For(allWest, "Duel", versus, null).Reason);
        var openWest = new ModeSeats(0, 2, 1, 0);
        Assert.Equal("This mode needs a player on the East team.", CardStates.For(allWest, "Duel", openWest, null).Reason);
        Assert.True(CardStates.For(View(LobbyRole.Leader, M(Lea, "Lea", Team.West), M(Ann, "Ann")), "Duel", openWest, null).Enabled);
    }

    [Fact]
    public void ABusyMember()
    {
        Assert.Equal("Bob is in another game.", CardStates.For(Led(M(Bob, "Bob", state: MemberState.Busy)), "Classic", Classic, null).Reason);
        Assert.Equal("Ann and Bob are in another game.",
            CardStates.For(Led(M(Ann, "Ann", state: MemberState.Busy), M(Bob, "Bob", state: MemberState.Busy)), "Classic", Classic, null).Reason);
        Assert.True(CardStates.For(Led(M(Bob, "Bob", state: MemberState.Installing)), "Classic", Classic, null).Enabled is false);
        Assert.True(CardStates.For(Led(M(Bob, "Bob")), "Classic", Classic, null).Enabled);
    }

    [Fact]
    public void AnInstallingMemberWaits() =>
        Assert.Equal("Bob is installing a plugin.", CardStates.For(Led(M(Bob, "Bob", state: MemberState.Installing)), "Classic", Classic, null).Reason);

    [Fact]
    public void AMemberOnAnotherProLeak()
    {
        Assert.Equal("Ann needs ProLeak 0.7.0.", CardStates.For(Led(M(Ann, "Ann", version: "0.6.9")), "Classic", Classic, null).Reason);
    }

    [Fact]
    public void MembersWithoutThePluginCanBeAskedToInstallIt()
    {
        var s = CardStates.For(Led(M(Ann, "Ann", plugins: Array.Empty<PluginHeld>()), M(Bob, "Bob")), "Weekly Revenge", new ModeSeats(1, 2, 0, 0), Approved);
        Assert.False(s.Enabled);
        Assert.Equal("Ann doesn't have Weekly Revenge.", s.Reason);
        Assert.Equal(new[] { Ann }, s.AskInstall);
        Assert.False(s.LeaderUpdates);
        Assert.True(CardStates.For(Led(M(Ann, "Ann"), M(Bob, "Bob")), "Weekly Revenge", new ModeSeats(1, 2, 0, 0), Approved).Enabled);
    }

    [Fact]
    public void AMemberOnAnOlderApprovedVersionIsAskedToo()
    {
        var older = M(Ann, "Ann", plugins: new[] { new PluginHeld("kidev.weekly-revenge", "1.0.0", false) });
        var s = CardStates.For(Led(older), "Weekly Revenge", new ModeSeats(1, 1, 0, 0), Approved);
        Assert.Equal("Ann doesn't have Weekly Revenge 1.1.0.", s.Reason);
        Assert.Equal(new[] { Ann }, s.AskInstall);
    }

    [Fact]
    public void ADeveloperCopyIsNeverReplaced()
    {
        var dev = M(Ann, "Ann", plugins: new[] { new PluginHeld("kidev.weekly-revenge", "1.2.0", true) });
        var s = CardStates.For(Led(dev, M(Bob, "Bob", plugins: Array.Empty<PluginHeld>())), "Weekly Revenge", new ModeSeats(1, 2, 0, 0), Approved);
        Assert.Equal("Ann and Bob don't have Weekly Revenge. Ann has a developer copy of Weekly Revenge.", s.Reason);
        Assert.Equal(new[] { Bob }, s.AskInstall);
    }

    [Fact]
    public void AMemberAheadOfTheLeaderMakesTheLeaderUpdate()
    {
        var newer = M(Ann, "Ann", plugins: new[] { new PluginHeld("kidev.weekly-revenge", "1.2.0", false) });
        var s = CardStates.For(Led(newer), "Weekly Revenge", new ModeSeats(1, 1, 0, 0), Approved);
        Assert.Equal("Update Weekly Revenge to 1.2.0 to play with Ann.", s.Reason);
        Assert.True(s.LeaderUpdates);
        Assert.Empty(s.AskInstall);
    }

    [Fact]
    public void ALeaderNotOnTheApprovedVersionCannotAsk()
    {
        var mine = new ModePlugin("kidev.weekly-revenge", "Weekly Revenge", "1.3.0", true, "1.1.0");
        var s = CardStates.For(Led(M(Ann, "Ann", plugins: Array.Empty<PluginHeld>())), "Weekly Revenge", new ModeSeats(1, 1, 0, 0), mine);
        Assert.Equal("Ann doesn't have Weekly Revenge. Your Weekly Revenge is not the approved version.", s.Reason);
        Assert.Empty(s.AskInstall);
        var unlisted = new ModePlugin("kidev.weekly-revenge", "Weekly Revenge", "1.1.0", false, null);
        Assert.Empty(CardStates.For(Led(M(Ann, "Ann", plugins: Array.Empty<PluginHeld>())), "Weekly Revenge", new ModeSeats(1, 1, 0, 0), unlisted).AskInstall);
    }

    [Fact]
    public void MembersSeeOnlyTheLeaderStarts()
    {
        var view = View(LobbyRole.Member, M(Lea, "Lea"), M(Ann, "Ann"));
        Assert.Equal("Only the leader starts a game.", CardStates.For(view, "Classic", Classic, null).Reason);
        var tooMany = View(LobbyRole.Member, M(Lea, "Lea"), M(Ann, "Ann"));
        Assert.Equal("Weekly Revenge is for 1 player. The lobby has 2.", CardStates.For(tooMany, "Weekly Revenge", Solo, Approved).Reason);
    }

    [Fact]
    public void NamesJoinInPlainEnglish()
    {
        var three = Led(M(Ann, "Ann", state: MemberState.Busy), M(Bob, "Bob", state: MemberState.Busy), M(Cid, "Cid", state: MemberState.Busy));
        Assert.Equal("Ann, Bob and Cid are in another game.", CardStates.For(three, "Classic", Classic, null).Reason);
    }

    [Fact]
    public void SeatsCountTheirLanes()
    {
        Assert.Equal((1, 8), (Classic.Min, Classic.Max));
        Assert.Equal(4, Classic.Seats(Team.East));
        Assert.Equal(1, Classic.Humans(Team.West));
    }
}
