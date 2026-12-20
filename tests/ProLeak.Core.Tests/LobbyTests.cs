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
        public FakeInstaller Installer { get; } = new();
    }

    private sealed class FakeInstaller : ILobbyInstaller
    {
        public Func<string, bool?> Approves { get; set; } = id => id == "kidev.weekly-revenge";
        public List<string> Looked { get; } = new();
        public List<string> Installed { get; } = new();
        public string? Refusal { get; set; }
        public bool Busy { get; set; }
        public string? Error { get; set; }

        public bool? Approved(string plugin) => Approves(plugin);
        public void LookUp(string plugin) => Looked.Add(plugin);

        public string? Install(string plugin)
        {
            if (Refusal != null) { return Refusal; }
            Installed.Add(plugin);
            Busy = true;
            return null;
        }

        public (bool Busy, string? Error) State(string plugin) => (Busy, Error);
        public List<string> Finished { get; } = new();
        public void Finish(string plugin) => Finished.Add(plugin);
    }

    private Player Add(string name, string version = Version, IReadOnlyList<string>? args = null, ulong? id = null)
    {
        var steamId = id ?? 76561198000000001UL + Convert.ToUInt64(_players.Count);
        var steam = _world.Player(steamId, name);
        var saved = new SavedLobby(Path.Combine(_dir, name + ".txt"));
        var p = new Player(steam, null!, saved) { Account = (name.ToUpperInvariant() + "0000000000000000").Substring(0, 16) };
        p.Lobby = NewLobby(steam, version, saved, args, () => p);
        Wire(p);
        _players.Add(p);
        return p;
    }

    private LobbySession NewLobby(FakeSteam steam, string version, SavedLobby saved, IReadOnlyList<string>? args, Func<Player> me) =>
        new(steam, version, () => me().Account, () => me().Plugins, () => me().State, saved, () => _now, args ?? Array.Empty<string>())
        {
            Installer = me().Installer,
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
        Assert.Equal("2", l.Data[LobbyKeys.Protocol]);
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
    public void ASteamNameShowsOnlyAsText()
    {
        var (lea, ann) = Pair();
        _world.Rename(ann.Steam, "<b>Ann</b>");
        Settle();
        Assert.Equal("bAnn/b", lea.View.Members.Single(m => m.Steam == ann.Id).Name);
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
    public void EveryoneCanPauseUntilTheLeaderKeepsItAndEveryMemberSeesTheRule()
    {
        var (lea, ann) = Pair();
        Assert.True(ann.View.EveryonePauses);
        Assert.Null(lea.Lobby.SetPause(everyone: false));
        Settle();
        Assert.False(ann.View.EveryonePauses);
        Assert.False(lea.View.EveryonePauses);
        Assert.Null(lea.Lobby.SetPause(everyone: true));
        Settle();
        Assert.True(ann.View.EveryonePauses);
    }

    [Fact]
    public void AMemberCannotChangeWhoPauses()
    {
        var (lea, ann) = Pair();
        Assert.Equal("only the leader can change who pauses", ann.Lobby.SetPause(everyone: false));
        Settle();
        Assert.True(lea.View.EveryonePauses);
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
        Assert.Null(lea.Lobby.Kick(bob.Id));
        Settle();
        Assert.Equal("Kicked by the leader", ann.Lobby.Invite(bob.Id));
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
        Assert.Contains("You were kicked from the lobby.", eve.Told);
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
        Assert.Equal("only the leader can kick a player", ann.Lobby.Kick(lea.Id));
        Assert.Null(lea.Lobby.Start("kidev.weekly-revenge:revenge", false, _players.Select(p => p.Id).ToList()));
        Settle();
        Assert.Equal("players cannot be kicked during a game", lea.Lobby.Kick(ann.Id));
        lea.Lobby.Ended();
        Settle();
        Assert.Null(lea.Lobby.Kick(ann.Id));
        Settle();
        Assert.Contains("You were kicked from the lobby.", ann.Told);
        Assert.Equal(LobbyView.None.Lobby, ann.View.Lobby);
        Assert.Equal(new[] { lea.Id }, Shown(lea));
    }

    [Fact]
    public void APlayerRemovedTwiceLeavesTwice()
    {
        var (lea, ann) = Pair();
        for (var i = 0; i < 2; i++)
        {
            Assert.Null(lea.Lobby.Kick(ann.Id));
            Settle();
            Assert.Equal(LobbyRole.None, ann.View.Role);
            Assert.DoesNotContain(ann.Id, _world.Lobby(lea.View.Lobby)!.Members);
            Assert.Equal(i + 1, ann.Told.Count(t => t == "You were kicked from the lobby."));
            Assert.Null(lea.Lobby.Invite(ann.Id));
            Settle();
            ann.Steam.AcceptInvite(lea.View.Lobby);
            Settle();
            Assert.Equal(new[] { lea.Id, ann.Id }, Shown(lea));
        }
    }

    [Fact]
    public void AnUninvitedFriendIsSentAwayEachTimeTheyCome()
    {
        var lea = Add("Lea");
        var bob = Add("Bob");
        lea.Lobby.Open();
        Settle();
        for (var i = 0; i < 2; i++)
        {
            bob.Steam.AcceptInvite(lea.View.Lobby);
            Settle();
            _now += LobbyKeys.ProtocolGraceMs;
            Settle();
            Assert.DoesNotContain(bob.Id, _world.Lobby(lea.View.Lobby)!.Members);
        }
    }

    [Fact]
    public void APlayerOnTheRemovedListLeavesWithoutBeingTold()
    {
        var (lea, ann) = Pair();
        // The leader's line never came: only the list says so.
        lea.Steam.SetLobbyData(lea.View.Lobby, LobbyKeys.Removed, MemberData.WriteIds(new[] { ann.Id }));
        _world.Pump();
        ann.Lobby.Tick();
        Assert.Equal(LobbyRole.None, ann.View.Role);
        Assert.Equal("You were kicked from the lobby.", ann.Told.Single());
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
        lea.Lobby.Start("m:x", false, _players.Select(p => p.Id).ToList());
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
        lea.Lobby.Start("m:x", false, _players.Select(p => p.Id).ToList());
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
    public void ASlotPickIsSeenByEveryone()
    {
        var (lea, ann) = Pair();
        Assert.Null(ann.Lobby.SetSlot(6));
        Settle();
        var seen = lea.View.Members.Single(m => m.Steam == ann.Id);
        Assert.Equal(6, seen.Slot);
        Assert.Equal(Team.East, seen.Team);
        Assert.Equal(0, lea.View.Members.Single(m => m.Steam == lea.Id).Slot);
        Assert.Equal("open a lobby first", Add("Bob").Lobby.SetSlot(1));
        Assert.Equal("slots are 1 to 8", ann.Lobby.SetSlot(9));
        _now += LobbySession.SlotCooldownMs;
        Assert.Null(ann.Lobby.SetSlot(0));
        Settle();
        Assert.Equal(Team.None, lea.View.Members.Single(m => m.Steam == ann.Id).Team);
    }

    [Fact]
    public void ATakenSlotCannotBePicked()
    {
        var (lea, ann) = Pair();
        Assert.Null(lea.Lobby.SetSlot(2));
        Settle();
        Assert.Equal("that slot is taken", ann.Lobby.SetSlot(2));
    }

    [Fact]
    public void TheEarlierJoinerKeepsASlotBothClaimed()
    {
        var (lea, ann) = Pair();
        lea.Lobby.SetSlot(6);
        ann.Lobby.SetSlot(6);
        Settle();
        foreach (var p in new[] { lea, ann })
        {
            Assert.Equal(6, p.View.Members.Single(m => m.Steam == lea.Id).Slot);
            Assert.Equal(0, p.View.Members.Single(m => m.Steam == ann.Id).Slot);
        }
        Assert.Equal("", _world.Lobby(lea.View.Lobby)!.MemberData[ann.Id][LobbyKeys.Slot]);
        Assert.Contains("Lea took that slot first.", ann.Told);
    }

    [Fact]
    public void ABotSlotBeatsAMembersClaim()
    {
        var (lea, ann) = Pair();
        ann.Lobby.SetSlot(7);
        Assert.Null(lea.Lobby.SetBot(7, true));
        Settle();
        Assert.Equal(new[] { 7 }, ann.View.Bots);
        Assert.Equal(0, lea.View.Members.Single(m => m.Steam == ann.Id).Slot);
    }

    [Fact]
    public void OnlyTheLeaderAddsBotsAndOnlyToAFreeSlot()
    {
        var (lea, ann) = Pair();
        Assert.Equal("only the leader adds bots", ann.Lobby.SetBot(3, true));
        ann.Lobby.SetSlot(5);
        Settle();
        Assert.Equal("that slot is taken", lea.Lobby.SetBot(5, true));
        Assert.Equal("slots are 1 to 8", lea.Lobby.SetBot(0, true));
        Assert.Null(lea.Lobby.SetBot(3, true));
        Assert.Null(lea.Lobby.SetBot(8, true));
        Settle();
        Assert.Equal("3,8", _world.Lobby(lea.View.Lobby)!.Data[LobbyKeys.Bots]);
        Assert.Equal(new[] { 3, 8 }, ann.View.Bots);
        Assert.Equal("that slot is taken", ann.Lobby.SetSlot(3));
        Assert.Null(lea.Lobby.SetBot(3, false));
        Settle();
        Assert.Equal(new[] { 8 }, ann.View.Bots);
    }

    [Fact]
    public void SlotsAndBotsChangeOnlyBetweenGames()
    {
        var (lea, ann) = Pair();
        lea.Lobby.Start("m:x", false, _players.Select(p => p.Id).ToList());
        Settle();
        Assert.Equal("slots change between games", ann.Lobby.SetSlot(2));
        Assert.Equal("slots change between games", lea.Lobby.SetBot(2, true));
        lea.Lobby.Ended();
        Settle();
        Assert.Null(ann.Lobby.SetSlot(2));
    }

    [Fact]
    public void ANewLeaderKeepsTheBots()
    {
        var (lea, ann) = Pair();
        lea.Lobby.SetBot(4, true);
        Settle();
        var id = lea.View.Lobby;
        _world.Quit(lea.Steam);
        Settle();
        Assert.Equal(LobbyRole.Leader, ann.View.Role);
        Assert.Equal("4", _world.Lobby(id)!.Data[LobbyKeys.Bots]);
        Assert.Equal(new[] { 4 }, ann.View.Bots);
    }

    [Fact]
    public void APlayerWaitsASecondBetweenTheirOwnMoves()
    {
        var (lea, ann) = Pair();
        Assert.Null(ann.Lobby.SetSlot(2));
        Assert.Equal("wait a second between moves", ann.Lobby.SetSlot(3));
        _now += LobbySession.SlotCooldownMs - 1;
        Assert.Equal("wait a second between moves", ann.Lobby.SetSlot(0));
        _now += 1;
        Assert.Null(ann.Lobby.SetSlot(3));
        // A refused pick does not restart the wait, and the leader never waits.
        Assert.Equal("slots are 1 to 8", ann.Lobby.SetSlot(9));
        Assert.Null(lea.Lobby.SetSlot(1));
        Assert.Null(lea.Lobby.SetSlot(5));
        Settle();
        Assert.Equal(3, lea.View.Members.Single(m => m.Steam == ann.Id).Slot);
        Assert.Equal(5, ann.View.Members.Single(m => m.Steam == lea.Id).Slot);
    }

    [Fact]
    public void OnlyTheLeaderLocksAFreeSlotAndNobodyTakesALockedOne()
    {
        var (lea, ann) = Pair();
        Assert.Equal("only the leader locks slots", ann.Lobby.SetLock(3, true));
        Assert.Equal("slots are 1 to 8", lea.Lobby.SetLock(9, true));
        ann.Lobby.SetSlot(5);
        lea.Lobby.SetSlot(1);
        lea.Lobby.SetBot(2, true);
        Settle();
        Assert.Equal("that slot is taken", lea.Lobby.SetLock(5, true));
        Assert.Equal("that slot is taken", lea.Lobby.SetLock(1, true));
        Assert.Equal("that slot is taken", lea.Lobby.SetLock(2, true));
        Assert.Null(lea.Lobby.SetLock(3, true));
        Settle();
        Assert.Equal(new[] { 3 }, ann.View.Locked);
        Assert.Equal("3", _world.Lobby(lea.View.Lobby)!.Data[LobbyKeys.Locked]);
        _now += LobbySession.SlotCooldownMs;
        Assert.Equal("that slot is taken", ann.Lobby.SetSlot(3));
        Assert.Equal("that slot is taken", lea.Lobby.SetBot(3, true));
        Assert.Equal("that slot is taken", lea.Lobby.SetSlot(3));
        Assert.Null(lea.Lobby.SetLock(3, false));
        Settle();
        Assert.Empty(ann.View.Locked);
        Assert.Null(ann.Lobby.SetSlot(3));
    }

    [Fact]
    public void ALockBeatsAMembersClaimAndTheyHearWhy()
    {
        var (lea, ann) = Pair();
        ann.Lobby.SetSlot(7);
        Assert.Null(lea.Lobby.SetLock(7, true));
        Settle();
        Assert.Equal(0, lea.View.Members.Single(m => m.Steam == ann.Id).Slot);
        Assert.Contains("The leader locked that slot.", ann.Told);
    }

    [Fact]
    public void TheLeaderBotsNeverTakeTheLeadersOwnSlot()
    {
        var (lea, _) = Pair();
        lea.Lobby.SetSlot(4);
        Settle();
        Assert.Equal("that slot is taken", lea.Lobby.SetBot(4, true));
        Assert.Equal("that slot is taken", lea.Lobby.SetLock(4, true));
    }

    [Fact]
    public void TheLeaderMovesAPlayerAnywhereWithoutTheirWait()
    {
        var (lea, ann) = Pair();
        var bob = Add("Bob");
        lea.Lobby.Invite(bob.Id);
        Settle();
        bob.Steam.AcceptInvite(lea.View.Lobby);
        Settle();
        Assert.Null(ann.Lobby.SetSlot(2));
        Assert.Null(lea.Lobby.Move(ann.Id, 6));
        Settle();
        foreach (var p in new[] { lea, ann, bob }) { Assert.Equal(6, p.View.Members.Single(m => m.Steam == ann.Id).Slot); }
        Assert.Null(lea.Lobby.Move(ann.Id, 0));
        Settle();
        Assert.Equal(0, bob.View.Members.Single(m => m.Steam == ann.Id).Slot);
        // Ann's own wait started with her own pick only.
        _now += LobbySession.SlotCooldownMs;
        Assert.Null(ann.Lobby.SetSlot(8));
        Settle();
        Assert.Equal("that slot is taken", lea.Lobby.Move(bob.Id, 8));
        lea.Lobby.SetLock(1, true);
        Settle();
        Assert.Equal("that slot is taken", lea.Lobby.Move(bob.Id, 1));
        Assert.Equal("slots are 0 to 8", lea.Lobby.Move(bob.Id, 9));
        Assert.Equal("no such player", lea.Lobby.Move(lea.Id, 3));
        Assert.Equal("no such player", lea.Lobby.Move(12345, 3));
        Assert.Equal("only the leader moves players", ann.Lobby.Move(bob.Id, 3));
        lea.Lobby.Start("m:x", false, _players.Select(p => p.Id).ToList());
        Settle();
        Assert.Equal("slots change between games", lea.Lobby.Move(bob.Id, 3));
    }

    [Fact]
    public void AMoveFromAnyoneButTheLeaderIsIgnored()
    {
        var (lea, ann) = Pair();
        var bob = Add("Bob");
        lea.Lobby.Invite(bob.Id);
        Settle();
        bob.Steam.AcceptInvite(lea.View.Lobby);
        Settle();
        ann.Steam.SendLine(lea.View.Lobby, new LobbyLine(LobbyLine.Move, new[] { bob.Id }, new[] { "3" }).Format());
        Settle();
        Assert.Equal(0, lea.View.Members.Single(m => m.Steam == bob.Id).Slot);
        lea.Steam.SendLine(lea.View.Lobby, new LobbyLine(LobbyLine.Move, new[] { bob.Id }, new[] { "3" }).Format());
        Settle();
        Assert.Equal(3, lea.View.Members.Single(m => m.Steam == bob.Id).Slot);
    }

    [Fact]
    public void TheLeaderMovesABotToAFreeSlot()
    {
        var (lea, ann) = Pair();
        lea.Lobby.SetBot(3, true);
        ann.Lobby.SetSlot(5);
        Settle();
        Assert.Equal("only the leader moves bots", ann.Lobby.MoveBot(3, 7));
        Assert.Equal("there is no bot there", lea.Lobby.MoveBot(4, 7));
        Assert.Equal("that slot is taken", lea.Lobby.MoveBot(3, 5));
        Assert.Equal("slots are 1 to 8", lea.Lobby.MoveBot(3, 0));
        Assert.Null(lea.Lobby.MoveBot(3, 7));
        Settle();
        Assert.Equal(new[] { 7 }, ann.View.Bots);
    }

    [Fact]
    public void ADroppedCardMovesItsPlayerOrIsTheLeadersMove()
    {
        var (lea, ann) = Pair();
        var annCard = ann.Id.ToString(System.Globalization.CultureInfo.InvariantCulture);
        Assert.Null(ann.Lobby.Place(annCard, 4));
        Assert.Equal("wait a second between moves", ann.Lobby.Place(annCard, 5));
        Assert.Equal("only the leader moves players", ann.Lobby.Place(lea.Id.ToString(System.Globalization.CultureInfo.InvariantCulture), 5));
        Assert.Null(lea.Lobby.SetBot(2, true));
        Settle();
        Assert.Null(lea.Lobby.Place(annCard, 0));
        Assert.Null(lea.Lobby.Place("bot2", 6));
        Assert.Equal("bots stay in a team", lea.Lobby.Place("bot6", 0));
        Assert.Equal("slots are 1 to 8", lea.Lobby.Place("botx", 3));
        Assert.Equal("no such player", lea.Lobby.Place("nobody", 3));
        Settle();
        Assert.Equal(0, lea.View.Members.Single(m => m.Steam == ann.Id).Slot);
        Assert.Equal(new[] { 6 }, ann.View.Bots);
    }

    [Fact]
    public void EveryPlayerSeesTheLobbyChatInOrder()
    {
        var (lea, ann) = Pair();
        Assert.Null(ann.Lobby.Say("  gl  hf "));
        Assert.Null(lea.Lobby.Say("ready?"));
        Settle();
        foreach (var p in new[] { lea, ann })
        {
            Assert.Equal(new[] { ("Ann", "gl  hf"), ("Lea", "ready?") }, p.View.Chat.Select(c => (c.Name, c.Text)));
            Assert.Equal(new[] { ann.Id, lea.Id }, p.View.Chat.Select(c => c.Steam));
        }
        Assert.Equal("say something", ann.Lobby.Say(" \t "));
        Assert.Equal("open a lobby first", Add("Bob").Lobby.Say("hi"));
    }

    [Fact]
    public void AChatLineIsCleanedCutAndKeptAmongTheLastFifty()
    {
        var (lea, ann) = Pair();
        ann.Lobby.Say("a\u0007b\nc" + new string('x', 300));
        Settle();
        var line = lea.View.Chat.Single().Text;
        Assert.Equal(LobbyChat.MostChars, line.Length);
        Assert.StartsWith("ab c", line);
        for (var i = 0; i < LobbyChat.MostLines + 5; i++) { ann.Lobby.Say("line " + i); }
        Settle();
        Assert.Equal(LobbyChat.MostLines, lea.View.Chat.Count);
        Assert.Equal("line " + (LobbyChat.MostLines + 4), lea.View.Chat.Last().Text);
    }

    [Fact]
    public void ChatFromSomeoneWhoDoesNotCountIsIgnoredAndLeavingClearsIt()
    {
        var (lea, ann) = Pair();
        var eve = _world.Player(76561198999999998UL, "Eve");
        eve.Join(lea.View.Lobby);
        Settle();
        eve.SendLine(lea.View.Lobby, new LobbyLine(LobbyLine.Chat, Array.Empty<ulong>(), new[] { LobbyLine.Escape("hello") }).Format());
        ann.Lobby.Say("hi");
        Settle();
        Assert.Equal(new[] { "hi" }, lea.View.Chat.Select(c => c.Text));
        ann.Lobby.Leave();
        Settle();
        Assert.Empty(ann.View.Chat);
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
        ann.Installer.Busy = false;
        Settle();
        var shown = lea.View.Members.Single(m => m.Steam == ann.Id);
        Assert.Equal(MemberState.Menu, shown.State);
        Assert.Contains(shown.Plugins, p => p.Id == "kidev.weekly-revenge" && p.Version == "1.1.0");
    }

    private InstallRequest AskedBy(Player lea, Player ann)
    {
        lea.Lobby.AskInstall("kidev.weekly-revenge", "1.1.0", "kidev.weekly-revenge:revenge", new[] { ann.Id });
        Settle();
        return ann.Asked.Single();
    }

    private static MemberState StateOf(Player seenBy, Player who) => seenBy.View.Members.Single(m => m.Steam == who.Id).State;

    // The registry approves a newer version than the leader's, or the plugin does not load: the install is over all the same.
    [Fact]
    public void AnInstallThatEndsWithAnotherVersionIsStillOver()
    {
        var (lea, ann) = Pair();
        Assert.Null(ann.Lobby.Answer(AskedBy(lea, ann), install: true));
        Settle();
        Assert.Equal(MemberState.Installing, StateOf(lea, ann));
        ann.Plugins = new List<PluginHeld> { new("kidev.weekly-revenge", "1.2.0", false) };
        Assert.Empty(ann.Installer.Finished);
        ann.Installer.Busy = false;
        Settle();
        Assert.Equal(MemberState.Menu, StateOf(lea, ann));
        Assert.Empty(ann.Told);
        Assert.Equal(new[] { "kidev.weekly-revenge" }, ann.Installer.Finished);
    }

    [Fact]
    public void AnInstallThatFailsIsOverAndSaysWhy()
    {
        var (lea, ann) = Pair();
        ann.Lobby.PluginName = _ => "Weekly Revenge";
        ann.Lobby.Answer(AskedBy(lea, ann), install: true);
        Settle();
        ann.Installer.Error = "download failed";
        ann.Installer.Busy = false;
        Settle();
        Assert.Equal(MemberState.Menu, StateOf(lea, ann));
        Assert.Equal("Weekly Revenge could not be installed: download failed.", ann.Told.Single());
        Assert.Empty(ann.Installer.Finished);
    }

    [Fact]
    public void AnInstallThatCannotStartShowsNothingInstalling()
    {
        var (lea, ann) = Pair();
        ann.Installer.Refusal = "restart the game first";
        Assert.Equal("restart the game first", ann.Lobby.Answer(AskedBy(lea, ann), install: true));
        Settle();
        Assert.Equal(MemberState.Menu, StateOf(lea, ann));
        Assert.Equal(new[] { lea.Id, ann.Id }, Shown(lea));
    }

    [Fact]
    public void ARequestWaitsUntilTheRegistryAnswers()
    {
        var (lea, ann) = Pair();
        bool? approves = null;
        ann.Installer.Approves = _ => approves;
        lea.Lobby.AskInstall("kidev.weekly-revenge", "1.1.0", "kidev.weekly-revenge:revenge", new[] { ann.Id });
        Settle();
        Assert.Empty(ann.Asked);
        Assert.Contains("kidev.weekly-revenge", ann.Installer.Looked);
        approves = true;
        Settle();
        Assert.Equal("kidev.weekly-revenge", ann.Asked.Single().PluginId);
    }

    [Fact]
    public void ARequestTheRegistryNeverAnswersIsDroppedAloud()
    {
        var (lea, ann) = Pair();
        ann.Installer.Approves = _ => null;
        lea.Lobby.AskInstall("kidev.weekly-revenge", "1.1.0", "kidev.weekly-revenge:revenge", new[] { ann.Id });
        Settle();
        Assert.Empty(ann.Told);
        _now += LobbySession.RegistryMs;
        Settle();
        Assert.Equal("Your lobby leader asked you to install a plugin, but the plugin registry could not be reached.", ann.Told.Single());
        ann.Installer.Approves = _ => true;
        Settle();
        Assert.Empty(ann.Asked);
    }

    [Fact]
    public void OnlyASeatedPlayerInTheMenusCanRejoin()
    {
        var (lea, ann) = Pair();
        lea.Lobby.Start("m:x", false, new[] { lea.Id });
        Settle();
        Assert.True(ann.View.GameRunning);
        Assert.False(ann.View.CanRejoin);
        lea.Lobby.Ended();
        lea.Lobby.Start("m:x", false, new[] { lea.Id, ann.Id });
        ann.State = MemberState.Busy;
        Settle();
        Assert.False(ann.View.CanRejoin);
        ann.State = MemberState.Menu;
        Settle();
        Assert.True(ann.View.CanRejoin);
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
        Assert.Equal("Only the leader starts a game.", ann.Lobby.Start("m:x", false, _players.Select(p => p.Id).ToList()));
        Assert.Null(lea.Lobby.Start("m:x", true, _players.Select(p => p.Id).ToList()));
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
        lea.Lobby.Start("m:x", false, _players.Select(p => p.Id).ToList());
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
        ann.Lobby.SetSlot(2);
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
    public void ANewSteamNameIsShownAndAStrangersChangesNothing()
    {
        var (lea, ann) = Pair();
        var bob = Add("Bob");
        Settle();
        var before = lea.Changes.Count;
        _world.Rename(bob.Steam, "Bobby");
        Settle();
        Assert.Equal(before, lea.Changes.Count);
        _world.Rename(ann.Steam, "Anna");
        Settle();
        Assert.Equal("Anna", lea.View.Members.Single(m => m.Steam == ann.Id).Name);
        Assert.Equal(before + 1, lea.Changes.Count);
    }

    [Fact]
    public void ALobbyWhoseOwnerSteamDoesNotNameForAWhileIsKept()
    {
        var (lea, ann) = Pair();
        var id = lea.View.Lobby;
        ann.Steam.OwnerUnknown = true;
        ann.Lobby.SetSlot(2);
        Settle();
        _now += LobbySession.OwnerMs - 1;
        Settle();
        Assert.Equal(id, ann.View.Lobby);
        Assert.Equal(LobbyRole.Member, ann.View.Role);
        Assert.Contains(ann.View.Members, m => m.Leader);
        ann.Steam.OwnerUnknown = false;
        Settle();
        _now += LobbySession.OwnerMs;
        Settle();
        Assert.Equal(id, ann.View.Lobby);
        Assert.Empty(ann.Told);
        Assert.Equal(2, lea.View.Members.Single(m => m.Steam == ann.Id).Slot);
    }

    [Fact]
    public void ALobbyWhoseOwnerSteamNeverNamesAgainIsLeftAloudAndKeptForTheNextStart()
    {
        var (lea, ann) = Pair();
        var id = lea.View.Lobby;
        ann.Steam.OwnerUnknown = true;
        Settle();
        _now += LobbySession.OwnerMs;
        Settle();
        Assert.Equal(LobbyView.None.Lobby, ann.View.Lobby);
        Assert.Equal("The connection to the Steam lobby was lost.", ann.Told.Single());
        Assert.Equal(id, ann.Saved.Read());
    }

    [Fact]
    public void AnOwnerNamedOnlyAfterEnteringIsTheLeader()
    {
        var lea = Add("Lea");
        var ann = Add("Ann");
        lea.Lobby.Open();
        Settle();
        lea.Lobby.Invite(ann.Id);
        ann.Steam.OwnerUnknown = true;
        ann.Steam.AcceptInvite(lea.View.Lobby);
        Settle();
        ann.Steam.OwnerUnknown = false;
        Settle();
        Assert.Equal(lea.View.Lobby, ann.View.Lobby);
        Assert.Equal(lea.Id, ann.View.Members.Single(m => m.Leader).Steam);
        Assert.Empty(ann.Told);
    }

    [Theory]
    [InlineData(LobbyEntry.Gone, "That lobby is closed.")]
    [InlineData(LobbyEntry.Full, "The lobby is full.")]
    [InlineData(LobbyEntry.Refused, "Steam did not let you into the lobby.")]
    [InlineData(LobbyEntry.Failed, "Steam could not join the lobby. Try again.")]
    public void AnInviteThatCannotBeJoinedSaysWhy(LobbyEntry answer, string told)
    {
        var lea = Add("Lea");
        lea.Lobby.Open();
        Settle();
        var ann = Add("Ann");
        _world.JoinAnswer = answer;
        ann.Steam.AcceptInvite(lea.View.Lobby);
        Settle();
        Assert.Equal(told, ann.Told.Single());
        Assert.Equal(LobbyView.None.Lobby, ann.View.Lobby);
    }

    [Theory]
    [InlineData(LobbyEntry.Failed, true)]
    [InlineData(LobbyEntry.Gone, false)]
    public void ASavedLobbyIsForgottenOnlyWhenItIsGoneAndNeverAloud(LobbyEntry answer, bool kept)
    {
        Directory.CreateDirectory(_dir);
        new SavedLobby(Path.Combine(_dir, "Ann.txt")).Write(9123UL);
        _world.JoinAnswer = answer;
        var ann = Add("Ann");
        Settle();
        Assert.Empty(ann.Told);
        Assert.Equal(kept ? 9123UL : null, ann.Saved.Read());
    }

    [Fact]
    public void AMembersInvitesCannotGrowTheListPastItsLimitButTheLeadersAlwaysFit()
    {
        var (lea, ann) = Pair();
        lea.Lobby.SetPolicy(InvitePolicy.All);
        Settle();
        for (var i = 0; i < LobbyKeys.MostInvited + 20; i++)
        {
            ann.Steam.SendLine(lea.View.Lobby, new LobbyLine(LobbyLine.Invited, new[] { lea.Id }, new[] { (5000 + i).ToString() }).Format());
        }
        Settle();
        IReadOnlyList<ulong> Invited() => MemberData.ReadIds(_world.Lobby(lea.View.Lobby)!.Data[LobbyKeys.Invited]);
        Assert.Equal(LobbyKeys.MostInvited, Invited().Count);
        Assert.Equal("the lobby has too many open invites, so only the leader can invite", ann.Lobby.Invite(777UL));
        Assert.Null(lea.Lobby.Invite(888UL));
        Settle();
        Assert.Equal(LobbyKeys.MostInvited, Invited().Count);
        Assert.Contains(888UL, Invited());
        Assert.DoesNotContain(5000UL, Invited());                                // the oldest who never came
        Assert.Equal(new[] { lea.Id, ann.Id }, Shown(lea));
    }

    [Fact]
    public void ADeclineIsToldOnceAndOnlyFromAPlayerOfTheLobby()
    {
        var (lea, ann) = Pair();
        var eve = _world.Player(76561198999999998UL, "Eve");
        eve.Join(lea.View.Lobby);
        Settle();
        var line = new LobbyLine(LobbyLine.Declined, Array.Empty<ulong>(), new[] { "kidev.weekly-revenge" }).Format();
        for (var i = 0; i < 5; i++) { eve.SendLine(lea.View.Lobby, line); }
        Settle();
        Assert.Empty(lea.Told);
        for (var i = 0; i < 5; i++)
        {
            ann.Steam.SendLine(lea.View.Lobby, line);
            Settle();
        }
        Assert.Single(lea.Told);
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
