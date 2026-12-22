using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using ProLeak.Core.Lobby;
using ProLeak.Core.Net;
using Xunit;

namespace ProLeak.Core.Tests;

// The relay between a member's game and the leader's server, over real loopback sockets and a
// simulated Steam in between.
public sealed class LobbyRelayTests : IDisposable
{
    private const string Version = "0.7.0";
    private const string Account = "0123456789ABCDEF";
    private const ulong LeaderId = 76561198000000001;
    private const ulong MemberId = 76561198000000002;
    private readonly Wire _wire = new();
    private readonly TcpListener _server = new(IPAddress.Loopback, 0);
    private readonly List<IDisposable> _open = new();
    private readonly LobbyRelay _leader;
    private readonly LobbyRelay _member;
    private readonly List<string> _leaderLog = new();
    private readonly List<string> _memberLog = new();
    private readonly List<string> _told = new();
    private readonly List<ushort> _connects = new();
    private string _account = Account;
    private long _now = 1_000_000;

    public LobbyRelayTests()
    {
        _server.Start();
        _leader = new LobbyRelay(_wire.Of(LeaderId), Version, () => "LEADER0000000000", MessageTable.Embedded(), _leaderLog.Add, _ => { }, () => _now);
        _member = new LobbyRelay(_wire.Of(MemberId), Version, () => _account, MessageTable.Embedded(), _memberLog.Add, _told.Add, () => _now);
        _member.Connect = (_, port) => _connects.Add(port);
    }

    public void Dispose()
    {
        _member.Dispose();
        _leader.Dispose();
        foreach (var o in _open) { o.Dispose(); }
        _server.Stop();
    }

    private int ServerPort => (_server.LocalEndpoint as IPEndPoint)!.Port;

    // The member's view of the lobby; a token means the leader's game runs.
    private static LobbyView Seen(string token, bool canRejoin, ulong lobby = 9000) => new(lobby, MemberId, LobbyRole.Member, InvitePolicy.Leader,
        new[]
        {
            new LobbyMember(LeaderId, "Lea", "LEADER0000000000", 0, MemberState.Game, Array.Empty<PluginHeld>(), true, Version, true),
            new LobbyMember(MemberId, "Ann", Account, 0, MemberState.Menu, Array.Empty<PluginHeld>(), false, Version, true),
        }, token.Length > 0 ? "m:x" : "", token, false, canRejoin, null);

    private void StartGame(string token = "t1")
    {
        _leader.Started(ServerPort, new[] { (MemberId, 2, Account) });
        _member.Follow(Seen("", false));
        _member.Follow(Seen(token, true));
    }

    private void Tick(int times = 1)
    {
        for (var i = 0; i < times; i++)
        {
            _leader.Tick();
            _member.Tick();
            _wire.Deliver();
        }
    }

    // Sockets answer in their own time: ticks until it holds.
    private void Until(Func<bool> holds, string what)
    {
        for (var i = 0; i < 500; i++)
        {
            Tick();
            if (holds()) { return; }
            Thread.Sleep(5);
        }
        Assert.Fail("never: " + what);
    }

    private static string Read(TcpClient c)
    {
        var buffer = new byte[1 << 20];
        var text = "";
        while (c.Available > 0) { text += System.Text.Encoding.ASCII.GetString(buffer, 0, c.GetStream().Read(buffer, 0, buffer.Length)); }
        return text;
    }

    // The member's game, connected through both relays to the leader's server.
    private (TcpClient Game, TcpClient Server) Play()
    {
        var before = _connects.Count;
        Until(() => _connects.Count > before && _server.Pending(), "the member's link to the server");
        var server = _server.AcceptTcpClient();
        var game = new TcpClient();
        game.Connect(IPAddress.Loopback, _connects[^1]);
        _open.Add(server);
        _open.Add(game);
        return (game, server);
    }

    // The server's end of the member's link, once its handshake named connection 0.
    private TcpClient PlaySignedIn()
    {
        var (_, server) = Play();
        server.GetStream().Write(new byte[] { 1, 0, 0 }, 0, 3);
        Until(() => _leader.TellMember(0, "m", "{}"), "the connection's number");
        return server;
    }

    private static bool Closed(TcpClient c) => c.Client.Poll(0, SelectMode.SelectRead) && c.Client.Available == 0;

    private static byte[] Text(string s) => System.Text.Encoding.ASCII.GetBytes(s);

    [Fact]
    public void AStartBringsASeatedMemberInAndTheServersBytesReachTheirGame()
    {
        StartGame();
        var (game, server) = Play();
        server.GetStream().Write(Text("hello game"), 0, 10);
        var got = "";
        Until(() => (got += Read(game)) == "hello game", "the server's bytes");
        Assert.True(_member.InLeadersGame);
    }

    [Fact]
    public void AGameAlreadyRunningWhenEnteringTheLobbyWaitsForRejoin()
    {
        _leader.Started(ServerPort, new[] { (MemberId, 2, Account) });
        _member.Follow(Seen("t1", true));
        Assert.False(_member.InLeadersGame);
        Assert.Null(_member.Rejoin(Seen("t1", true)));
        Play();
        Assert.True(_member.InLeadersGame);
    }

    [Fact]
    public void AStartThatDoesNotSeatThisPlayerIsNotFollowed()
    {
        _member.Follow(Seen("", false));
        _member.Follow(Seen("t1", false));
        Assert.False(_member.InLeadersGame);
    }

    [Fact]
    public void RejoiningWaitsForTheAccount()
    {
        _leader.Started(ServerPort, new[] { (MemberId, 2, Account) });
        _account = "";
        _member.Follow(Seen("t1", true));
        Assert.Equal("the game is still signing in", _member.Rejoin(Seen("t1", true)));
        Assert.False(_member.InLeadersGame);
        _account = Account;
        Assert.Null(_member.Rejoin(Seen("t1", true)));
        Play();
    }

    [Fact]
    public void ALeaderWhoNeverAnswersLetsTheMemberTryAgain()
    {
        _member.Follow(Seen("", false));
        _member.Follow(Seen("t1", true));                                        // the leader's relay has no game
        Tick(3);
        Assert.True(_member.InLeadersGame);
        _now += LobbyRelay.AnswerMs - 1;
        Tick();
        Assert.True(_member.InLeadersGame);
        _now += 1;
        Tick();
        Assert.False(_member.InLeadersGame);
        Assert.Equal("The leader's game did not answer.", _told.Single());
        _leader.Started(ServerPort, new[] { (MemberId, 2, Account) });
        Assert.Null(_member.Rejoin(Seen("t1", true)));
        Play();
    }

    [Fact]
    public void AnAnsweredMemberNeverTimesOut()
    {
        StartGame();
        Play();
        _now += LobbyRelay.AnswerMs * 10;
        Tick(3);
        Assert.True(_member.InLeadersGame);
    }

    [Fact]
    public void AnUnreadableHelloIsRefusedAloud()
    {
        _leader.Started(ServerPort, new[] { (MemberId, 2, Account) });
        var heard = new List<string>();
        _wire.Of(MemberId).Send(LeaderId, new byte[] { 0 }.Concat(RelayMessage.SayHello("", "Ann", Version).ToBytes()).ToArray());
        _wire.Deliver();
        _leader.Tick();
        _wire.Deliver();
        _wire.Of(MemberId).Receive((_, b, n) => heard.Add(RelayMessage.Parse(b.Skip(1).ToArray(), n - 1)?.Op ?? "?"));
        Assert.Equal(new[] { RelayMessage.Refused }, heard);
    }

    // A game message as DarkRift 1 frames it, with the header's sender, distribution and destination.
    private static byte[] Frame(ushort sender, byte distribution, ushort destination, byte tag, ushort subject, params byte[] data)
    {
        var body = new List<byte> { 1 };
        body.AddRange(BitConverter.GetBytes(sender));
        body.Add(distribution);
        body.AddRange(BitConverter.GetBytes(destination));
        body.Add(tag);
        body.AddRange(BitConverter.GetBytes(subject));
        body.AddRange(data);
        return DarkRiftFrames.Marker.Concat(BitConverter.GetBytes(Convert.ToUInt32(body.Count))).Concat(body).ToArray();
    }

    private static byte[] ReadBytes(TcpClient c)
    {
        var got = new List<byte>();
        var buffer = new byte[4096];
        while (c.Available > 0) { got.AddRange(buffer.Take(c.GetStream().Read(buffer, 0, buffer.Length))); }
        return got.ToArray();
    }

    // DarkRift's server trusts a message's own header: the leader writes the member's connection
    // into it and sends it to the server alone, so a member never speaks for another seat or
    // reaches another player's game.
    [Fact]
    public void AMembersMessagesSpeakForTheirOwnConnectionAndReachOnlyTheServer()
    {
        StartGame();
        var (game, server) = Play();
        server.GetStream().Write(new byte[] { 1, 4, 0 }, 0, 3);
        Until(() => _leader.TellMember(4, "m", "{}"), "the connection's number");
        var forged = Frame(sender: 9, distribution: 0, destination: 7, tag: 2, subject: 40, 0xAB, 0xCD);
        game.GetStream().Write(forged, 0, forged.Length);
        var got = new byte[0];
        Until(() => (got = got.Concat(ReadBytes(server)).ToArray()).Length >= forged.Length, "the member's message");
        Assert.Equal(Frame(sender: 4, distribution: 1, destination: 0, tag: 2, subject: 40, 0xAB, 0xCD), got);
    }

    [Fact]
    public void AMessageBeforeTheServerNamedTheConnectionClosesTheLink()
    {
        StartGame();
        var (game, server) = Play();
        var early = Frame(sender: 0, distribution: 1, destination: 0, tag: 2, subject: 40);
        game.GetStream().Write(early, 0, early.Length);
        Until(() => Closed(server), "the leader closes the link");
        Assert.Contains(_leaderLog, l => l.Contains("before the server named"));
    }

    [Fact]
    public void AGameThatCannotBeKeptToTheLeadersServerDoesNotJoin()
    {
        _member.Guarded = () => "this game version cannot be kept to the leader's server";
        StartGame();
        Until(() => !_member.InLeadersGame, "the member gives up");
        Assert.Empty(_connects);
        Assert.Equal("ProLeak did not join the leader's game: this game version cannot be kept to the leader's server.", _told.Single());
    }

    [Fact]
    public void AMemberWhoLeavesIsHeardAndTheirServerConnectionCloses()
    {
        StartGame();
        var (game, server) = Play();
        Tick(3);
        game.Close();
        Until(() => Closed(server), "the leader closes the member's connection");
        Assert.Contains(_leaderLog, l => l.Contains("they left: their game closed its connection"));
        Assert.Null(_member.Rejoin(Seen("t1", true)));
        Play();
    }

    [Fact]
    public void AMemberTheServerDropsIsToldAndCanRejoin()
    {
        StartGame();
        var (_, server) = Play();
        server.Close();
        Until(() => !_member.InLeadersGame, "the member hears the server dropped them");
        Assert.Equal("You are out of the leader's game: the server closed.", _told.Single());
        Assert.Null(_member.Rejoin(Seen("t1", true)));
        Play();
    }

    [Fact]
    public void TheEndOfTheGameIsToldAsTheEnd()
    {
        StartGame();
        Play();
        _leader.Ended();
        Until(() => !_member.InLeadersGame, "the member hears the end");
        Assert.Equal("The leader's game is over.", _told.Single());
    }

    [Fact]
    public void AnEndedSessionIsClosedOnceTheGoodbyeHadTimeToArrive()
    {
        StartGame();
        Play();
        _leader.Ended();
        Assert.Empty(_wire.Of(LeaderId).Closed);
        _now += LobbyRelay.GoodbyeMs;
        Tick();
        Assert.Equal(new[] { MemberId }, _wire.Of(LeaderId).Closed);
    }

    [Fact]
    public void ANewHelloReplacesALinkTheLeaderStillThinksIsThere()
    {
        StartGame();
        var (_, server) = Play();
        _wire.DropFrom(MemberId);                                                // the goodbye is lost
        _member.Follow(Seen("", false));
        Tick(2);
        _wire.DropFrom(0);
        Assert.False(Closed(server));
        Assert.Null(_member.Rejoin(Seen("t2", true)));
        Play();
        Assert.True(Closed(server));
    }

    [Fact]
    public void ABrokenConnectionClosesTheLinkAtTheNextSend()
    {
        StartGame();
        var (_, server) = Play();
        _wire.Of(LeaderId).Next = RelaySend.Broken;
        server.GetStream().Write(Text("x"), 0, 1);
        Until(() => Closed(server), "the link to a lost member closes");
        Assert.Contains(_leaderLog, l => l.Contains("the connection failed"));
    }

    [Fact]
    public void ABusyConnectionDelaysBytesAndLosesNone()
    {
        StartGame();
        var (game, server) = Play();
        Tick(3);
        _wire.Of(LeaderId).Next = RelaySend.Full;
        var sent = string.Concat(Enumerable.Range(0, 20_000).Select(i => Convert.ToChar('a' + i % 26)));
        server.GetStream().Write(Text(sent), 0, sent.Length);
        for (var i = 0; i < 10; i++)
        {
            Tick();
            Thread.Sleep(5);
        }
        Assert.Equal("", Read(game));
        _wire.Of(LeaderId).Next = RelaySend.Sent;
        var got = "";
        Until(() => (got += Read(game)).Length >= sent.Length, "the held bytes");
        Assert.Equal(sent, got);
    }

    [Fact]
    public void AMemberWhoTakesNothingIsDroppedButASlowOneStays()
    {
        StartGame();
        var server = PlaySignedIn();
        var steam = _wire.Of(LeaderId);
        for (var i = 0; i < 5; i++)
        {
            // Slow: full for most of the limit, then a little goes through.
            steam.Next = RelaySend.Full;
            _leader.TellMember(0, "m", "{}");
            server.GetStream().Write(Text("x"), 0, 1);
            Thread.Sleep(20);
            Tick(2);
            _now += LobbyRelay.StallMs - 1;
            Tick();
            steam.Next = RelaySend.Sent;
            Tick(2);
        }
        Assert.False(Closed(server));
        steam.Next = RelaySend.Full;
        server.GetStream().Write(Text("x"), 0, 1);
        Thread.Sleep(20);
        Tick(2);
        _now += LobbyRelay.StallMs;
        Tick(2);
        Until(() => Closed(server), "the link to a member who takes nothing closes");
    }

    // One message taken now and then does not keep a growing queue alive.
    [Fact]
    public void AMemberTellsTheLeadersServerProLeaksOwnMessagesWhileAModePlays()
    {
        var heard = new List<(int, string, string)>();
        _leader.Heard += (slot, message, data) => heard.Add((slot, message, data));
        Assert.False(_member.TellLeaderCore("core/unit_spell", "{}"));
        StartGame();
        Play();
        Tick(2);
        Assert.True(_member.TellLeaderCore("core/unit_spell", "{}"));
        Tick(2);
        Assert.Equal((2, "core/unit_spell", "{}"), Assert.Single(heard));
    }

    [Fact]
    public void AMemberWhoFallsEverFurtherBehindIsDropped()
    {
        StartGame();
        var server = PlaySignedIn();
        var steam = _wire.Of(LeaderId);
        steam.Next = RelaySend.Full;
        for (var i = 0; i < 8; i++)
        {
            for (var told = 0; told < 5; told++) { _leader.TellMember(0, "m", "{}"); }
            steam.Room = 1;
            Tick();
            _now += LobbyRelay.StallMs / 4;
        }
        Until(() => Closed(server), "the link to a member who falls ever further behind closes");
    }

    [Fact]
    public void RefusalsDoNotPileUpForAPlayerWhoTakesNothing()
    {
        _leader.Started(ServerPort, new[] { (MemberId, 2, Account) });
        var steam = _wire.Of(LeaderId);
        steam.Next = RelaySend.Full;
        for (var i = 0; i < 50; i++)
        {
            _wire.Inject(MemberId, LeaderId, new byte[] { 0, 1, 2 });
            _wire.Deliver();
            _leader.Tick();
        }
        steam.Next = RelaySend.Sent;
        _leader.Tick();
        _wire.Deliver();
        Assert.Single(_wire.Of(MemberId).Inbox);
    }

    [Fact]
    public void BytesOfAnOldLinkNeverReachTheNewOne()
    {
        StartGame();
        var (_, server) = Play();
        Tick(3);
        _member.Follow(Seen("", false));                                         // out of the game
        Assert.Null(_member.Rejoin(Seen("t2", true)));
        _wire.Inject(LeaderId, MemberId, new byte[] { 1 }.Concat(Text("stale")).ToArray());
        _wire.Deliver();
        _member.Tick();
        var (game, again) = Play();
        again.GetStream().Write(Text("fresh"), 0, 5);
        var got = "";
        Until(() => (got += Read(game)).Length >= 5, "the new link's bytes");
        Assert.Equal("fresh", got);
        Assert.True(Closed(server));
    }

    [Fact]
    public void APlayerWithoutASeatIsNotHeard()
    {
        _leader.Started(ServerPort, Array.Empty<(ulong, int, string)>());
        Assert.False(_wire.Of(LeaderId).Accepts(MemberId));
        _member.Follow(Seen("", false));
        _member.Follow(Seen("t1", true));
        Tick(5);
        Assert.False(_server.Pending());
    }

    /// <summary>Steam's networking messages in memory: ordered, and lost when their session closes before they arrive.</summary>
    private sealed class Wire
    {
        private readonly Dictionary<ulong, End> _ends = new();
        private readonly List<(ulong From, ulong To, byte[] Bytes)> _flying = new();
        private ulong _dropped;

        public End Of(ulong id)
        {
            if (!_ends.TryGetValue(id, out var e)) { _ends[id] = e = new End(this, id); }
            return e;
        }

        public void DropFrom(ulong id) => _dropped = id;
        public void Inject(ulong from, ulong to, byte[] bytes) => _flying.Insert(0, (from, to, bytes));

        public void Deliver()
        {
            foreach (var (from, to, bytes) in _flying)
            {
                if (from != _dropped) { Of(to).Inbox.Add((from, bytes)); }
            }
            _flying.Clear();
        }

        public sealed class End : IRelayTransport
        {
            private readonly Wire _wire;
            private readonly ulong _id;

            public End(Wire wire, ulong id)
            {
                _wire = wire;
                _id = id;
            }

            public List<(ulong From, byte[] Bytes)> Inbox { get; } = new();
            public List<ulong> Closed { get; } = new();
            public RelaySend Next { get; set; } = RelaySend.Sent;
            // Messages taken before Next answers.
            public int Room { get; set; }
            public Func<ulong, bool> Accepts { get; set; } = _ => false;
            public event Action<ulong>? Failed { add { } remove { } }

            public RelaySend Send(ulong peer, byte[] bytes)
            {
                var answer = Room > 0 ? RelaySend.Sent : Next;
                if (Room > 0) { Room--; }
                if (answer == RelaySend.Sent) { _wire._flying.Add((_id, peer, bytes)); }
                return answer;
            }

            public void Close(ulong peer)
            {
                Closed.Add(peer);
                _wire._flying.RemoveAll(m => m.From == _id && m.To == peer);
            }

            public void Receive(Action<ulong, byte[], int> each)
            {
                var now = Inbox.ToList();
                Inbox.Clear();
                foreach (var (from, bytes) in now) { each(from, bytes, bytes.Length); }
            }

            public void Dispose() { }
        }
    }
}
