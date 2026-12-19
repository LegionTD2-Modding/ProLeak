using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ProLeak.Core.Lobby;
using ProLeak.Core.Net;
using Xunit;

namespace ProLeak.Core.Tests;

// Several players, each with their own ProLeak lobby over one simulated Steam.
public sealed class LobbyTests : IDisposable
{
    private const string Version = "0.7.0";
    private readonly FakeSteamWorld _world = new();
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "proleak-lobbies-" + Guid.NewGuid().ToString("N"));
    private readonly List<Player> _players = new();
    private long _now = 1_000_000;

    public void Dispose()
    {
        foreach (var p in _players) { p.Lobby.Dispose(); }
        if (Directory.Exists(_dir)) { Directory.Delete(_dir, recursive: true); }
    }

    private sealed class Player
    {
        public Player(FakeSteam steam, LobbySession lobby, SavedLobby saved)
        {
            Steam = steam;
            Lobby = lobby;
            Saved = saved;
        }

        public FakeSteam Steam { get; }
        public LobbySession Lobby { get; set; }
        public SavedLobby Saved { get; }
        public ulong Id => Steam.Me;
        public LobbyView View => Lobby.View;
        public List<LobbyView> Changes { get; } = new();
        public List<string> Told { get; } = new();
        public List<InstallRequest> Asked { get; } = new();
        public int Joins { get; set; }
        public List<PluginHeld> Plugins { get; set; } = new();
        public MemberState State { get; set; } = MemberState.Menu;
        public string Account { get; set; } = "";
    }

    private Player Add(string name, string version = Version, IReadOnlyList<string>? args = null, ulong? id = null)
    {
        var steamId = id ?? 76561198000000001UL + Convert.ToUInt64(_players.Count);
        var steam = _world.Player(steamId, name);
        var saved = new SavedLobby(Path.Combine(_dir, name + ".txt"));
        Player? p = null;
        var lobby = NewLobby(steam, version, saved, args, () => p!);
        p = new Player(steam, lobby, saved) { Account = (name.ToUpperInvariant() + "0000000000000000").Substring(0, 16) };
        Wire(p);
        _players.Add(p);
        return p;
    }

    private LobbySession NewLobby(FakeSteam steam, string version, SavedLobby saved, IReadOnlyList<string>? args, Func<Player> me) =>
        new(steam, version, () => me().Account, () => me().Plugins, () => me().State, saved, () => _now, args ?? Array.Empty<string>())
        {
            Approved = id => id == "kidev.weekly-revenge",
        };

    private static void Wire(Player p)
    {
        p.Lobby.Changed += v => p.Changes.Add(v);
        p.Lobby.Told += t => p.Told.Add(t);
        p.Lobby.InstallAsked += r => p.Asked.Add(r);
        p.Lobby.Joined += () => p.Joins++;
    }

    // One frame for everyone: Steam's callbacks, then each lobby's tick, a few times over.
    private void Settle()
    {
        for (var i = 0; i < 4; i++)
        {
            _world.Pump();
            foreach (var p in _players.Where(p => !p.Steam.Closed)) { p.Lobby.Tick(); }
        }
        _world.Pump();
    }

    private (Player Leader, Player Ann) Pair()
    {
        var leader = Add("Lea");
        var ann = Add("Ann");
        Assert.Null(leader.Lobby.Open());
        Settle();
        Assert.Null(leader.Lobby.Invite(ann.Id));
        Settle();
        ann.Steam.AcceptInvite(leader.View.Lobby);
        Settle();
        return (leader, ann);
    }

    private static IReadOnlyList<ulong> Shown(Player p) => p.View.Members.Select(m => m.Steam).ToList();

    [Fact]
    public void OpenWritesTheLobbyFormatAndVersionButNeverTheOldKey()
    {
        var lea = Add("Lea");
        Assert.Null(lea.Lobby.Open());
        Settle();
        var l = _world.Lobby(lea.View.Lobby)!;
        Assert.Equal("1", l.Data[LobbyKeys.Protocol]);
        Assert.Equal(Version, l.Data[LobbyKeys.Version]);
        Assert.Equal("leader", l.Data[LobbyKeys.Invite]);
        Assert.False(l.Data.ContainsKey("proleak"));
        Assert.Equal(LobbyRole.Leader, lea.View.Role);
        Assert.Equal(new[] { lea.Id }, Shown(lea));
    }

    [Fact]
    public void TheLeadersInviteIsWrittenDownAndTheFriendCountsOnceIn()
    {
        var (lea, ann) = Pair();
        var l = _world.Lobby(lea.View.Lobby)!;
        Assert.Contains(ann.Id, MemberData.ReadIds(l.Data[LobbyKeys.Invited]));
        Assert.Contains((lea.Id, ann.Id), l.Invites);
        Assert.Equal(new[] { lea.Id, ann.Id }, Shown(lea));
        Assert.Equal(new[] { lea.Id, ann.Id }, Shown(ann));
        Assert.Equal(LobbyRole.Member, ann.View.Role);
        Assert.Equal(1, ann.Joins);
    }

    [Fact]
    public void AnAccountSignedInLaterIsToldThen()
    {
        var lea = Add("Lea");
        var ann = Add("Ann");
        var account = ann.Account;
        ann.Account = "";
        Assert.Null(lea.Lobby.Open());
        Settle();
        lea.Lobby.Invite(ann.Id);
        Settle();
        ann.Steam.AcceptInvite(lea.View.Lobby);
        Settle();
        Assert.Equal("", lea.View.Members.Single(m => m.Steam == ann.Id).PlayFabId);
        ann.Account = account;
        Settle();
        Assert.Equal(account, lea.View.Members.Single(m => m.Steam == ann.Id).PlayFabId);
    }

    [Fact]
    public void UnderEveryoneAMembersInviteReachesTheLeadersList()
    {
        var (lea, ann) = Pair();
        Assert.Null(lea.Lobby.SetPolicy(InvitePolicy.All));
        Settle();
        var bob = Add("Bob");
        Assert.Null(ann.Lobby.Invite(bob.Id));
        Settle();
        Assert.Contains(bob.Id, MemberData.ReadIds(_world.Lobby(lea.View.Lobby)!.Data[LobbyKeys.Invited]));
        bob.Steam.AcceptInvite(lea.View.Lobby);
        Settle();
        Assert.Contains(bob.Id, Shown(lea));
    }

    [Fact]
    public void UnderLeaderOnlyAMemberCannotInvite()
    {
        var (_, ann) = Pair();
        Assert.Equal("only the leader can invite", ann.Lobby.Invite(Add("Bob").Id));
    }

    [Fact]
    public void AMemberCannotInviteSomeoneTheLeaderRemoved()
    {
        var (lea, ann) = Pair();
        lea.Lobby.SetPolicy(InvitePolicy.All);
        var bob = Add("Bob");
        lea.Lobby.Invite(bob.Id);
        Settle();
        bob.Steam.AcceptInvite(lea.View.Lobby);
        Settle();
        Assert.Null(lea.Lobby.Remove(bob.Id));
        Settle();
        Assert.Equal("Removed by the leader", ann.Lobby.Invite(bob.Id));
        Assert.Null(lea.Lobby.Invite(bob.Id));
        Settle();
        Assert.DoesNotContain(bob.Id, MemberData.ReadIds(_world.Lobby(lea.View.Lobby)!.Data[LobbyKeys.Removed]));
    }

    [Fact]
    public void AnUninvitedJoinerIsNeverShownAndIsSentAway()
    {
        var (lea, ann) = Pair();
        var eve = Add("Eve");
        // "Join game" on a member in the Steam friends list.
        eve.Steam.AcceptInvite(lea.View.Lobby);
        Settle();
        Assert.DoesNotContain(eve.Id, Shown(lea));
        Assert.DoesNotContain(eve.Id, Shown(ann));
        _now += LobbyKeys.ProtocolGraceMs;
        Settle();
        Assert.Equal(LobbyView.None.Lobby, eve.View.Lobby);
        Assert.Contains("You were removed from the lobby.", eve.Told);
        Assert.DoesNotContain(eve.Id, _world.Lobby(lea.View.Lobby)!.Members);
    }

    [Fact]
    public void AJoinerWithoutProLeakIsSentAwayAfterTheGracePeriodOnly()
    {
        var (lea, _) = Pair();
        // Another client that joins the Steam lobby but never writes the lobby format.
        var stranger = _world.Player(76561198999999999UL, "Stranger");
        stranger.Join(lea.View.Lobby);
        Settle();
        _now += LobbyKeys.ProtocolGraceMs - 1000;
        Settle();
        Assert.DoesNotContain(stranger.Me, Shown(lea));
        Assert.Contains(stranger.Me, _world.Lobby(lea.View.Lobby)!.Members);
        _now += 1000;
        var lines = new List<string>();
        stranger.Line += (_, _, text) => lines.Add(text);
        Settle();
        Assert.Contains(lines, l => LobbyLine.Parse(l) is { Op: LobbyLine.Leave } line && line.For(stranger.Me) && line.Args[0] == "protocol");
    }

    [Fact]
    public void ANinthPlayerIsSentAwayAsTheLobbyIsFull()
    {
        var lea = Add("Lea");
        lea.Lobby.Open();
        Settle();
        lea.Lobby.SetPolicy(InvitePolicy.Leader);
        var others = Enumerable.Range(0, 8).Select(i => Add("P" + i)).ToList();
        foreach (var p in others)
        {
            lea.Lobby.Invite(p.Id);
            Settle();
            p.Steam.AcceptInvite(lea.View.Lobby);
            Settle();
        }
        Assert.Equal(LobbyKeys.MostPlayers, lea.View.Members.Count);
        Assert.Contains("The lobby is full.", others[7].Told);
        Assert.Equal(LobbyView.None.Lobby, others[7].View.Lobby);
    }

    [Fact]
    public void AMemberOnAnotherVersionIsShownButMarked()
    {
        var lea = Add("Lea");
        var old = Add("Old", version: "0.6.9");
        lea.Lobby.Open();
        Settle();
        lea.Lobby.Invite(old.Id);
        Settle();
        old.Steam.AcceptInvite(lea.View.Lobby);
        Settle();
        var shown = lea.View.Members.Single(m => m.Steam == old.Id);
        Assert.False(shown.SameVersion);
        Assert.Equal("0.6.9", shown.Version);
        Assert.Equal(Version, old.View.UpdateTo);
        Assert.Null(lea.View.UpdateTo);
    }

    [Fact]
    public void OnlyTheLeaderRemovesAndNeverDuringAGame()
    {
        var (lea, ann) = Pair();
        Assert.Equal("only the leader can remove a player", ann.Lobby.Remove(lea.Id));
        Assert.Null(lea.Lobby.Start("kidev.weekly-revenge:revenge", false));
        Settle();
        Assert.Equal("players cannot be removed during a game", lea.Lobby.Remove(ann.Id));
        lea.Lobby.Ended();
        Settle();
        Assert.Null(lea.Lobby.Remove(ann.Id));
        Settle();
        Assert.Contains("You were removed from the lobby.", ann.Told);
        Assert.Equal(LobbyView.None.Lobby, ann.View.Lobby);
        Assert.Equal(new[] { lea.Id }, Shown(lea));
    }

    [Fact]
    public void AnOwnerWhoNeverCountedIsNotFollowed()
    {
        var (lea, ann) = Pair();
        // A client that joined uninvited and became the owner: its data and lines are not the lobby's.
        var eve = _world.Player(76561198999999998UL, "Eve");
        eve.Join(lea.View.Lobby);
        Settle();
        var id = lea.View.Lobby;
        _world.Promote(id, eve.Me);
        eve.SendLine(id, new LobbyLine(LobbyLine.Install, new[] { ann.Id }, new[] { "evil.plugin", "1.0.0", "evil.plugin:x" }).Format());
        Settle();
        Assert.Empty(ann.Asked);
        Assert.Equal(LobbyView.None.Lobby, ann.View.Lobby);
        Assert.Contains("The lobby's new leader is not one of its players, so you left it.", ann.Told);
        Assert.DoesNotContain(ann.Id, _world.Lobby(id)!.Members);
    }

    [Fact]
    public void AnOwnerWhoCountedIsFollowed()
    {
        var (lea, ann) = Pair();
        var bob = Add("Bob");
        lea.Lobby.Invite(bob.Id);
        Settle();
        bob.Steam.AcceptInvite(lea.View.Lobby);
        Settle();
        _world.Promote(lea.View.Lobby, ann.Id);
        Settle();
        Assert.Equal(LobbyRole.Leader, ann.View.Role);
        Assert.Equal(new[] { lea.Id, ann.Id, bob.Id }, Shown(bob));
        Assert.DoesNotContain("The lobby's new leader is not one of its players, so you left it.", bob.Told);
    }

    [Fact]
    public void TheLeaderHandsOverBetweenGamesOnly()
    {
        var (lea, ann) = Pair();
        lea.Lobby.Start("m:x", false);
        Settle();
        Assert.Equal("the leader cannot change during a game", lea.Lobby.MakeLeader(ann.Id));
        lea.Lobby.Ended();
        Settle();
        Assert.Equal("only the leader can hand over the lead", ann.Lobby.MakeLeader(ann.Id));
        Assert.Null(lea.Lobby.MakeLeader(ann.Id));
        Settle();
        Assert.Equal(LobbyRole.Leader, ann.View.Role);
        Assert.Equal(LobbyRole.Member, lea.View.Role);
        Assert.True(ann.View.Members.Single(m => m.Steam == ann.Id).Leader);
    }

    [Fact]
    public void WhenTheOwnerLeavesTheNewOneCopiesTheLobbyForward()
    {
        var (lea, ann) = Pair();
        lea.Lobby.SetPolicy(InvitePolicy.All);
        var bob = Add("Bob");
        lea.Lobby.Invite(bob.Id);
        Settle();
        bob.Steam.AcceptInvite(lea.View.Lobby);
        Settle();
        var id = lea.View.Lobby;
        _world.Quit(lea.Steam);
        Settle();
        var l = _world.Lobby(id)!;
        Assert.Equal(ann.Id, l.Owner);
        Assert.Equal(LobbyRole.Leader, ann.View.Role);
        Assert.Equal("all", l.Data[LobbyKeys.Invite]);
        Assert.Contains(bob.Id, MemberData.ReadIds(l.Data[LobbyKeys.Invited]));
        Assert.Equal(new[] { ann.Id, bob.Id }, Shown(bob));
    }

    [Fact]
    public void ALeaderWhoQuitsDuringAGameEndsItAndTheOthersStay()
    {
        var (lea, ann) = Pair();
        var bob = Add("Bob");
        lea.Lobby.Invite(bob.Id);
        Settle();
        bob.Steam.AcceptInvite(lea.View.Lobby);
        Settle();
        lea.Lobby.Start("m:x", false);
        Settle();
        Assert.True(ann.View.GameRunning);
        _world.Quit(lea.Steam);
        Settle();
        Assert.Contains("The leader's game ended.", ann.Told);
        Assert.Contains("The leader's game ended.", bob.Told);
        Assert.False(ann.View.GameRunning);
        Assert.Equal(new[] { ann.Id, bob.Id }, Shown(bob));
    }

    [Fact]
    public void ATeamPickIsSeenByEveryone()
    {
        var (lea, ann) = Pair();
        Assert.Null(ann.Lobby.SetTeam(Team.Blue));
        Settle();
        Assert.Equal(Team.Blue, lea.View.Members.Single(m => m.Steam == ann.Id).Team);
        Assert.Equal("open a lobby first", Add("Bob").Lobby.SetTeam(Team.Red));
    }

    [Fact]
    public void AnInstallRequestForAPluginTheRegistryDoesNotApproveIsDropped()
    {
        var (lea, ann) = Pair();
        Assert.Null(lea.Lobby.AskInstall("<b>evil</b>", "1.0.0", "<b>evil</b>:x", new[] { ann.Id }));
        Settle();
        Assert.Empty(ann.Asked);
    }

    [Fact]
    public void AnAnswerCountsOnlyForTheRequestItWasShownFor()
    {
        var request = new InstallRequest("kidev.weekly-revenge", "1.1.0", "kidev.weekly-revenge:revenge", 1);
        Assert.Equal(new bool?[] { true, false, null, null, null, null },
            new[] { "yes kidev.weekly-revenge", "no kidev.weekly-revenge", "yes kidev.other", "yes", "", "maybe kidev.weekly-revenge" }.Select(request.Answers));
    }

    [Fact]
    public void AnInstallRequestReachesOnlyItsMembers()
    {
        var (lea, ann) = Pair();
        var bob = Add("Bob");
        lea.Lobby.Invite(bob.Id);
        Settle();
        bob.Steam.AcceptInvite(lea.View.Lobby);
        Settle();
        Assert.Equal("only the leader can ask", ann.Lobby.AskInstall("kidev.weekly-revenge", "1.1.0", "kidev.weekly-revenge:revenge", new[] { bob.Id }));
        Assert.Null(lea.Lobby.AskInstall("kidev.weekly-revenge", "1.1.0", "kidev.weekly-revenge:revenge", new[] { ann.Id }));
        Settle();
        var asked = Assert.Single(ann.Asked);
        Assert.Equal(("kidev.weekly-revenge", "1.1.0", "kidev.weekly-revenge:revenge", lea.Id), (asked.PluginId, asked.Version, asked.ModeId, asked.From));
        Assert.Empty(bob.Asked);
        Assert.Empty(lea.Asked);
    }

    [Fact]
    public void AcceptingAnInstallShowsInstallingUntilThePluginIsThere()
    {
        var (lea, ann) = Pair();
        lea.Lobby.AskInstall("kidev.weekly-revenge", "1.1.0", "kidev.weekly-revenge:revenge", new[] { ann.Id });
        Settle();
        ann.Lobby.Answer(ann.Asked.Single(), install: true);
        Settle();
        Assert.Equal(MemberState.Installing, lea.View.Members.Single(m => m.Steam == ann.Id).State);
        ann.Plugins = new List<PluginHeld> { new("kidev.weekly-revenge", "1.1.0", false) };
        Settle();
        var shown = lea.View.Members.Single(m => m.Steam == ann.Id);
        Assert.Equal(MemberState.Menu, shown.State);
        Assert.Contains(shown.Plugins, p => p.Id == "kidev.weekly-revenge" && p.Version == "1.1.0");
    }

    [Fact]
    public void DecliningAnInstallLeavesTheLobbyAndTellsTheOthers()
    {
        var (lea, ann) = Pair();
        lea.Lobby.PluginName = id => id == "kidev.weekly-revenge" ? "Weekly Revenge" : id;
        lea.Lobby.AskInstall("kidev.weekly-revenge", "1.1.0", "kidev.weekly-revenge:revenge", new[] { ann.Id });
        Settle();
        ann.Lobby.Answer(ann.Asked.Single(), install: false);
        Settle();
        Assert.Contains("You left the lobby.", ann.Told);
        Assert.Equal(LobbyView.None.Lobby, ann.View.Lobby);
        Assert.Contains("Ann declined to install Weekly Revenge and left the lobby.", lea.Told);
        Assert.Equal(new[] { lea.Id }, Shown(lea));
    }

    [Fact]
    public void OnlyTheLeaderStartsAndEndingClearsTheGame()
    {
        var (lea, ann) = Pair();
        Assert.Equal("Only the leader starts a game.", ann.Lobby.Start("m:x", false));
        Assert.Null(lea.Lobby.Start("m:x", true));
        Settle();
        Assert.True(ann.View.GameRunning);
        Assert.Equal("m:x", ann.View.Mode);
        Assert.True(ann.View.Records);
        Assert.NotEqual("", ann.View.StartToken);
        lea.Lobby.Ended();
        Settle();
        Assert.False(ann.View.GameRunning);
        Assert.Equal("", ann.View.StartToken);
    }

    [Fact]
    public void AMemberOutOfTheRunningGameCanRejoinIt()
    {
        var (lea, ann) = Pair();
        lea.Lobby.Start("m:x", false);
        ann.State = MemberState.Game;
        Settle();
        Assert.False(ann.View.CanRejoin);
        ann.State = MemberState.Menu;
        Settle();
        Assert.True(ann.View.CanRejoin);
        Assert.False(lea.View.CanRejoin);
    }

    [Fact]
    public void QuittingTheGameKeepsTheLobbyForTheNextStartButLeavingForgetsIt()
    {
        var (lea, ann) = Pair();
        var id = lea.View.Lobby;
        ann.Lobby.Dispose();
        Assert.Equal(id, ann.Saved.Read());
        ann.Lobby.Leave();
        Assert.Null(ann.Saved.Read());
    }

    [Fact]
    public void AfterARestartTheSavedLobbyIsJoinedAgain()
    {
        var (lea, ann) = Pair();
        var id = lea.View.Lobby;
        _world.Quit(ann.Steam);
        ann.Lobby.Dispose();
        Settle();
        var again = _world.Player(ann.Id, "Ann");
        var back = new Player(again, null!, ann.Saved) { Account = ann.Account };
        back.Lobby = NewLobby(again, Version, ann.Saved, null, () => back);
        Wire(back);
        _players.Remove(ann);
        _players.Add(back);
        Settle();
        Assert.Equal(id, back.View.Lobby);
        Assert.Contains(ann.Id, Shown(lea));
    }

    [Fact]
    public void AnInviteThatStartedTheGameIsJoinedOnStart()
    {
        var lea = Add("Lea");
        lea.Lobby.Open();
        Settle();
        var ann = Add("Ann", id: 76561198000000777UL, args: new[] { "game.exe", "+connect_lobby", lea.View.Lobby.ToString() });
        lea.Lobby.Invite(ann.Id);
        Settle();
        Assert.Equal(lea.View.Lobby, ann.View.Lobby);
        Assert.Equal(1, ann.Joins);
    }

    [Fact]
    public void DataHeardBeforeEnteringIsShownOnceIn()
    {
        _world.DataBeforeEntered = true;
        var (lea, ann) = Pair();
        Assert.Equal(new[] { lea.Id, ann.Id }, Shown(ann));
    }

    [Fact]
    public void ChangesInOneFrameRaiseOneChange()
    {
        var (lea, ann) = Pair();
        var before = lea.Changes.Count;
        ann.Lobby.SetTeam(Team.Red);
        ann.Plugins = new List<PluginHeld> { new("a", "1.0.0", false) };
        ann.Lobby.Tick();
        _world.Pump();
        lea.Lobby.Tick();
        Assert.Equal(before + 1, lea.Changes.Count);
        lea.Lobby.Tick();
        Assert.Equal(before + 1, lea.Changes.Count);
    }

    [Fact]
    public void ALobbyWithoutTheFormatIsLeftAtOnce()
    {
        var host = _world.Player(76561198555555555UL, "Old");
        host.Create(8);
        _world.Pump();
        var oldLobby = 9000UL;
        var ann = Add("Ann", args: new[] { "+connect_lobby", oldLobby.ToString() });
        Settle();
        Assert.Equal(LobbyView.None.Lobby, ann.View.Lobby);
        Assert.DoesNotContain(ann.Id, _world.Lobby(oldLobby)!.Members);
        Assert.Null(ann.Saved.Read());
    }

    [Fact]
    public void AcceptingAnotherInviteMovesToThatLobby()
    {
        var (lea, ann) = Pair();
        var bob = Add("Bob");
        bob.Lobby.Open();
        Settle();
        bob.Lobby.Invite(ann.Id);
        ann.Steam.AcceptInvite(bob.View.Lobby);
        Settle();
        Assert.Equal(bob.View.Lobby, ann.View.Lobby);
        Assert.Equal(new[] { lea.Id }, Shown(lea));
    }
}
