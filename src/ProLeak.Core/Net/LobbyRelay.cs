using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using ProLeak.Core.Lobby;

namespace ProLeak.Core.Net;

/// <summary>
/// Plays the leader's local game at the members' clients, over Steam's networking messages. When
/// the leader's game starts, each member's ProLeak opens a loopback proxy, says hello to the
/// leader, and sends its game there.
///
/// The leader's server stays on loopback: for each member the leader opens a loopback connection
/// to it and relays bytes between it and Steam. The session ticket never crosses: a member's
/// proxy keeps it and asks the leader to sign the seat in (<see cref="RelayMessage.Auth"/>). The
/// leader refuses a member it did not seat, and drops a link that sends a ticket all the same.
/// Sessions are taken only from the leader (at a member) or a seated member (at the leader).
/// Main thread.
/// </summary>
public sealed class LobbyRelay : IDisposable
{
    // The first byte of each message: what the rest is.
    private const byte ControlKind = 0;
    private const byte DataKind = 1;
    private const int ChunkBytes = 16 * 1024;
    /// <summary>A message is at most this many bytes.</summary>
    public const int MostPacketBytes = 512 * 1024;
    private const string GameOver = "the game is over";
    private const string LostConnection = "the connection failed";
    // The server's handshake: its version, then the connection's number.
    private const int HandshakeBytes = 3;

    /// <summary>A member waits this long for the leader to answer their hello.</summary>
    public const long AnswerMs = 20_000;

    /// <summary>A session is closed this long after its last message, so that the message arrives.</summary>
    public const long GoodbyeMs = 2_000;

    /// <summary>A link with a message that waited this long for Steam to take it is closed.</summary>
    public const long StallMs = 30_000;

    private readonly IRelayTransport _transport;
    private readonly string _version;
    private readonly Func<string> _account;
    private readonly IReadOnlyDictionary<string, (byte Tag, ushort Subject)> _messages;
    private readonly Action<string> _info;
    private readonly Action<string> _tell;
    private readonly Func<long> _clock;
    private readonly Dictionary<ulong, Link> _links = new();
    private RelayGate? _gate;
    private int _hostPort;
    private Proxy? _proxy;
    // The lobby last seen, and the start this member last answered: a new one brings them to the leader's game.
    private ulong _lobby;
    private string _followed = "";
    // What Steam had no room for yet, by player, in order.
    private readonly Dictionary<ulong, Queue<(byte[] Message, long Since)>> _waiting = new();
    private readonly HashSet<ulong> _broken = new();
    // Players told goodbye, whose session closes at this time.
    private readonly Dictionary<ulong, long> _leaving = new();

    /// <param name="account">The player's PlayFab id.</param>
    /// <param name="tell">Shows the player a line (a toast).</param>
    /// <param name="clockMs">Milliseconds.</param>
    public LobbyRelay(IRelayTransport transport, string version, Func<string> account, IReadOnlyDictionary<string, (byte Tag, ushort Subject)> messages,
        Action<string> info, Action<string> tell, Func<long> clockMs)
    {
        _transport = transport;
        _clock = clockMs;
        _version = version;
        _account = account;
        _messages = messages;
        _info = info;
        _tell = tell;
        _transport.Accepts = peer => _gate?.Invited(peer) == true || _proxy?.Host == peer;
        _transport.Failed += peer => Close(peer, LostConnection);
    }

    /// <summary>The relay's state changed: a member came into or left the leader's game.</summary>
    public event Action? Changed;

    /// <summary>A member's game should go to this loopback port (their proxy).</summary>
    public Action<string, ushort>? Connect { get; set; }
    /// <summary>At a member: null when the game is kept to the leader's server, else why it cannot be.</summary>
    public Func<string?>? Guarded { get; set; }

    /// <summary>The leader signs a member's seat in: their connection on the leader's server, and their account.</summary>
    public Action<ushort, string>? SignIn { get; set; }

    /// <summary>At the leader: a member's mode client told the mode's server: their slot, the message and its data.</summary>
    public Action<int, string, string>? Heard { get; set; }

    /// <summary>At a member: the leader's mode server told this client: the message and its data.</summary>
    public Action<string, string>? Told { get; set; }

    /// <summary>At a member: the mode the leader's game plays (<c>plugin:name</c>), once it started.</summary>
    public string Mode { get; private set; } = "";

    /// <summary>At a member: this client plays the leader's game (through its proxy).</summary>
    public bool InLeadersGame => _proxy != null;

    /// <summary>At a member: the leader's game is one ProLeak records.</summary>
    public bool Records { get; private set; }

    /// <summary>
    /// At the leader: the game started with <paramref name="seats"/> (each member's Steam id, slot
    /// and account) on its server at <paramref name="port"/>. Only those members are let in.
    /// </summary>
    public void Started(int port, IReadOnlyList<(ulong Steam, int Slot, string PlayFabId)> seats)
    {
        _hostPort = port;
        _gate = new RelayGate();
        foreach (var (steam, slot, playFabId) in seats) { _gate.Invite(steam, slot, playFabId); }
        _info($"LOBBY game started on {port} for {seats.Count} member(s)");
    }

    /// <summary>At the leader: the game ended and its members' links close.</summary>
    public void Ended()
    {
        foreach (var peer in _links.Keys.ToList()) { Close(peer, GameOver); }
        _gate = null;
    }

    /// <summary>
    /// The lobby changed. A member with a seat follows a new start of the leader's game. A game
    /// that already runs when they enter the lobby waits for <see cref="Rejoin"/>. A member who
    /// left the lobby, or whose leader changed, leaves the game they were relayed to.
    /// </summary>
    public void Follow(LobbyView view)
    {
        var entered = view.Lobby != _lobby;
        _lobby = view.Lobby;
        if (_proxy is { } proxy && (view.Role != LobbyRole.Member || view.Members.FirstOrDefault(m => m.Leader)?.Steam != proxy.Host || !view.GameRunning))
        {
            Leave(proxy, view.GameRunning ? "the leader changed" : "the leader's game ended");
        }
        if (view.Role != LobbyRole.Member || !view.GameRunning || view.StartToken == _followed) { return; }
        _followed = view.StartToken;
        if (!entered && view.CanRejoin && _proxy == null && Join(view) is { } refused) { _info("LOBBY did not follow the leader's start: " + refused); }
    }

    /// <summary>At a member: back into the leader's running game, to the same seat. Null, or why not.</summary>
    public string? Rejoin(LobbyView view) => !view.CanRejoin || _proxy != null ? "there is no game to rejoin" : Join(view);

    private string? Join(LobbyView view)
    {
        if (view.Members.FirstOrDefault(m => m.Leader) is not { } leader) { return "the lobby has no leader"; }
        var account = _account();
        if (account.Length != LobbyLaunch.AccountLength) { return "the game is still signing in"; }
        Mode = view.Mode;
        Records = view.Records;
        // What was left for the leader belongs to an earlier link.
        if (_leaving.ContainsKey(leader.Steam)) { EndSession(leader.Steam); }
        _proxy = new Proxy(leader.Steam, new RelayFilter(_messages), _clock());
        Send(leader.Steam, ControlKind, RelayMessage.SayHello(account, view.Mine?.Name ?? "", _version).ToBytes());
        _info($"LOBBY hello sent to the leader; proxy on {_proxy.Port}");
        Changed?.Invoke();
        return null;
    }

    /// <summary>Each frame: Steam's messages in, the loopback sockets' bytes out.</summary>
    public void Tick()
    {
        _transport.Receive(Received);
        foreach (var link in _links.Values.ToList()) { Pump(link); }
        if (_proxy != null) { Pump(_proxy); }
        foreach (var peer in _waiting.Keys.ToList()) { Flush(peer); }
        foreach (var peer in _broken.ToList())
        {
            _broken.Remove(peer);
            if (_leaving.ContainsKey(peer)) { EndSession(peer); }
            else { Close(peer, LostConnection); }
        }
        if (_proxy is { Welcomed: false } unanswered && _clock() - unanswered.Since >= AnswerMs)
        {
            _tell("The leader's game did not answer.");
            Drop(unanswered);
        }
        foreach (var peer in _leaving.Where(kv => _clock() >= kv.Value).Select(kv => kv.Key).ToList()) { EndSession(peer); }
    }

    private void Received(ulong peer, byte[] packet, int count)
    {
        if (count < 1) { return; }
        var body = new byte[count - 1];
        Array.Copy(packet, 1, body, 0, body.Length);
        if (_gate != null)
        {
            if (!_gate.Invited(peer)) { return; }
            if (packet[0] == ControlKind) { LeaderControl(peer, RelayMessage.Parse(body, body.Length)); }
            else if (_links.TryGetValue(peer, out var link)) { FromMember(link, body); }
        }
        else if (_proxy is { } proxy && peer == proxy.Host)
        {
            if (packet[0] == ControlKind) { MemberControl(proxy, RelayMessage.Parse(body, body.Length)); }
            else if (proxy.Welcomed) { proxy.ToGame(body, body.Length); }
        }
    }

    private void LeaderControl(ulong peer, RelayMessage? m)
    {
        if (_gate == null) { return; }
        if (m == null)
        {
            // Without a link it can only be a hello: its sender waits for an answer.
            if (!_links.ContainsKey(peer)) { Refuse(peer, "your hello could not be read"); }
            return;
        }
        if (m.Op == RelayMessage.Hello)
        {
            var (slot, refusal) = _gate.Admit(peer, m, _version);
            if (refusal != null)
            {
                Refuse(peer, refusal);
                return;
            }
            // A member who says hello again lost their link, whatever this side still believes.
            if (_links.TryGetValue(peer, out var old)) { Unlink(old, "they came back"); }
            _leaving.Remove(peer);
            var tcp = new TcpClient(AddressFamily.InterNetwork) { NoDelay = true };
            tcp.Connect(IPAddress.Loopback, _hostPort);
            _links[peer] = new Link(peer, slot, m.PlayFabId, tcp, new RelayFilter(_messages));
            Send(peer, ControlKind, RelayMessage.SayWelcome(_version).ToBytes());
            _info($"LOBBY {m.Name} came, to slot {slot}");
        }
        else if (m.Op == RelayMessage.Auth && _links.TryGetValue(peer, out var link) && link.Connection is { } connection)
        {
            SignIn?.Invoke(connection, link.PlayFabId);
        }
        else if (m.Op == RelayMessage.Mode && _links.TryGetValue(peer, out var teller)) { Heard?.Invoke(teller.Slot, m.Message, m.Data); }
        else if (m.Op == RelayMessage.Bye)
        {
            if (_links.TryGetValue(peer, out var gone)) { Unlink(gone, m.Reason.Length > 0 ? "they left: " + m.Reason : "they left"); }
            LeaveSession(peer);
        }
    }

    /// <summary>At the leader: tells the member at <paramref name="connection"/>'s mode client. False when no member holds it.</summary>
    public bool TellMember(ushort connection, string message, string data)
    {
        var link = _links.Values.FirstOrDefault(l => l.Connection == connection);
        if (link == null) { return false; }
        Send(link.Peer, ControlKind, RelayMessage.TellFriend(message, data).ToBytes());
        return true;
    }

    /// <summary>At a member: tells the leader's mode server, for the mode <paramref name="owner"/>'s plugin plays. Null, or why not.</summary>
    public string? TellLeader(string owner, string message, string data)
    {
        if (_proxy == null || Mode.Length == 0 || !Mode.StartsWith(owner + ":", StringComparison.Ordinal))
        {
            return "only the running mode's own plugin can tell its server";
        }
        Send(_proxy.Host, ControlKind, RelayMessage.TellHost(message, data).ToBytes());
        return null;
    }

    /// <summary>At a member: one of ProLeak's own messages (core/) for the leader's mode server. False when no mode of a leader plays here.</summary>
    public bool TellLeaderCore(string message, string data)
    {
        if (_proxy == null || Mode.Length == 0) { return false; }
        Send(_proxy.Host, ControlKind, RelayMessage.TellHost(message, data).ToBytes());
        return true;
    }

    private void MemberControl(Proxy proxy, RelayMessage? m)
    {
        if (m == null) { return; }
        if (m.Op == RelayMessage.Welcome)
        {
            if (Guarded?.Invoke() is { } unsafeGame)
            {
                _tell("ProLeak did not join the leader's game: " + unsafeGame + ".");
                Leave(proxy, unsafeGame);
                return;
            }
            proxy.Welcomed = true;
            _info("LOBBY the leader took us in");
            Connect?.Invoke("127.0.0.1", proxy.Port);
        }
        else if (m.Op == RelayMessage.Told) { Told?.Invoke(m.Message, m.Data); }
        else if (m.Op == RelayMessage.Refused)
        {
            _tell("The leader's game did not take you: " + m.Reason + ".");
            Drop(proxy);
        }
        // A goodbye before the welcome is an earlier link's.
        else if (m.Op == RelayMessage.Bye && proxy.Welcomed)
        {
            _tell(m.Reason == GameOver ? "The leader's game is over." : "You are out of the leader's game: " + m.Reason + ".");
            Drop(proxy);
        }
    }

    // A member's bytes for the leader's server: whole messages, never a ticket, each from the
    // member's own connection and for the server alone (DarkRift's server trusts the header).
    private void FromMember(Link link, byte[] bytes)
    {
        if (link.Connection is not { } connection)
        {
            Close(link.Peer, "a message came before the server named the connection");
            return;
        }
        var passed = link.Filter.Pass(bytes, bytes.Length, connection);
        if (link.Filter.Error != null || link.Filter.TicketsHeld > 0)
        {
            Close(link.Peer, link.Filter.Error ?? "a session ticket came through the relay");
            return;
        }
        try { link.Stream.Write(passed, 0, passed.Length); }
        catch (Exception e) when (e is System.IO.IOException || e is ObjectDisposedException) { Close(link.Peer, "the server closed"); }
    }

    // The leader's server's bytes for a member; the first are its handshake, which names the connection.
    private void Pump(Link link)
    {
        // The server's bytes wait in its socket while Steam has no room for more.
        if (_waiting.ContainsKey(link.Peer)) { return; }
        var bytes = Available(link.Tcp, out var closed);
        if (bytes.Length > 0)
        {
            if (link.Connection == null)
            {
                link.Handshake.AddRange(bytes);
                if (link.Handshake.Count >= HandshakeBytes) { link.Connection = Convert.ToUInt16(link.Handshake[1] | link.Handshake[2] << 8); }
            }
            for (var at = 0; at < bytes.Length; at += ChunkBytes) { Send(link.Peer, DataKind, bytes.Skip(at).Take(ChunkBytes).ToArray()); }
        }
        if (closed) { Close(link.Peer, "the server closed"); }
    }

    // The member's game: its bytes (no ticket) to the leader; when it asks to sign in, the leader is told.
    private void Pump(Proxy proxy)
    {
        proxy.Accept();
        if (_waiting.ContainsKey(proxy.Host)) { return; }
        var game = proxy.FromGame(out var closed);
        if (game.Length > 0)
        {
            var held = proxy.Filter.TicketsHeld;
            var passed = proxy.Filter.Pass(game, game.Length);
            if (proxy.Filter.Error != null) { closed = true; }
            for (var at = 0; at < passed.Length; at += ChunkBytes) { Send(proxy.Host, DataKind, passed.Skip(at).Take(ChunkBytes).ToArray()); }
            if (proxy.Filter.TicketsHeld > held) { Send(proxy.Host, ControlKind, RelayMessage.SignIn().ToBytes()); }
        }
        if (closed) { Leave(proxy, proxy.Filter.Error ?? "their game closed its connection"); }
    }

    // The member leaves the leader's game: the leader hears why, and logs it with its own.
    private void Leave(Proxy proxy, string why)
    {
        _info("LOBBY left the leader's game: " + why);
        Send(proxy.Host, ControlKind, RelayMessage.SayBye(why).ToBytes());
        Drop(proxy);
    }

    private void Drop(Proxy proxy)
    {
        proxy.Dispose();
        if (_proxy == proxy) { _proxy = null; }
        LeaveSession(proxy.Host);
        Changed?.Invoke();
    }

    private static byte[] Available(TcpClient tcp, out bool closed)
    {
        closed = false;
        try
        {
            var socket = tcp.Client;
            if (socket.Poll(0, SelectMode.SelectRead) && socket.Available == 0)
            {
                closed = true;
                return Array.Empty<byte>();
            }
            var count = Math.Min(socket.Available, MostPacketBytes);
            if (count == 0) { return Array.Empty<byte>(); }
            var buffer = new byte[count];
            var read = socket.Receive(buffer, 0, count, SocketFlags.None);
            return read == count ? buffer : buffer.Take(read).ToArray();
        }
        catch (Exception e) when (e is SocketException || e is ObjectDisposedException)
        {
            closed = true;
            return Array.Empty<byte>();
        }
    }

    private void Send(ulong peer, byte kind, byte[] bytes)
    {
        var message = new byte[bytes.Length + 1];
        message[0] = kind;
        bytes.CopyTo(message, 1);
        if (_waiting.TryGetValue(peer, out var backlog))
        {
            backlog.Enqueue((message, _clock()));
            return;
        }
        Give(peer, message);
    }

    // A refusal answers a hello nobody needs to hear twice: none waits behind another message.
    private void Refuse(ulong peer, string why)
    {
        if (!_waiting.ContainsKey(peer)) { Send(peer, ControlKind, RelayMessage.Refuse(why).ToBytes()); }
    }

    // Hands a message to Steam, or keeps it for later: false when it was not taken.
    private bool Give(ulong peer, byte[] message)
    {
        switch (_transport.Send(peer, message))
        {
            case RelaySend.Sent: return true;
            case RelaySend.Broken:
                _broken.Add(peer);
                return false;
            default:
                if (!_waiting.ContainsKey(peer)) { _waiting[peer] = new Queue<(byte[] Message, long Since)>(new[] { (message, _clock()) }); }
                return false;
        }
    }

    private void Flush(ulong peer)
    {
        var backlog = _waiting[peer];
        while (backlog.Count > 0)
        {
            var (message, since) = backlog.Peek();
            if (!Give(peer, message))
            {
                // The oldest message's age, so a player who takes one now and then cannot let the rest pile up.
                if (_clock() - since >= StallMs) { _broken.Add(peer); }
                return;
            }
            backlog.Dequeue();
        }
        _waiting.Remove(peer);
    }

    // The session closes a little later: closing it now would lose the goodbye on its way.
    private void LeaveSession(ulong peer) => _leaving[peer] = _clock() + GoodbyeMs;

    private void EndSession(ulong peer)
    {
        _leaving.Remove(peer);
        _waiting.Remove(peer);
        _transport.Close(peer);
    }

    private void Unlink(Link link, string why)
    {
        _links.Remove(link.Peer);
        _waiting.Remove(link.Peer);
        link.Tcp.Close();
        _info($"LOBBY link to a member closed: {why}");
    }

    private void Close(ulong peer, string why)
    {
        if (_links.TryGetValue(peer, out var link))
        {
            Unlink(link, why);
            if (why == LostConnection)
            {
                EndSession(peer);
                return;
            }
            Send(peer, ControlKind, RelayMessage.SayBye(why).ToBytes());
            LeaveSession(peer);
        }
        else if (_proxy is { } proxy && proxy.Host == peer)
        {
            _tell("The connection to the leader was lost.");
            Drop(proxy);
            EndSession(peer);
        }
    }

    public void Dispose()
    {
        Ended();
        if (_proxy is { } proxy) { Leave(proxy, "the game closed"); }
        _transport.Dispose();
    }

    // A member's link at the leader: their seat and the loopback connection to the server.
    private sealed class Link
    {
        public Link(ulong peer, int slot, string playFabId, TcpClient tcp, RelayFilter filter)
        {
            Peer = peer;
            Slot = slot;
            PlayFabId = playFabId;
            Tcp = tcp;
            Stream = tcp.GetStream();
            Filter = filter;
        }

        public ulong Peer { get; }
        public int Slot { get; }
        public string PlayFabId { get; }
        public TcpClient Tcp { get; }
        public NetworkStream Stream { get; }
        public RelayFilter Filter { get; }
        public List<byte> Handshake { get; } = new();
        public ushort? Connection { get; set; }
    }

    // The member's side: a loopback port for their game, which only that game may use.
    private sealed class Proxy : IDisposable
    {
        private readonly TcpListener _listener;
        // What the leader sent before the game came (the server's handshake and welcome).
        private readonly List<byte> _held = new();
        private TcpClient? _game;

        public Proxy(ulong host, RelayFilter filter, long since)
        {
            Host = host;
            Since = since;
            Filter = filter;
            _listener = new TcpListener(IPAddress.Loopback, 0);
            _listener.Start(1);
        }

        public ulong Host { get; }
        // When the hello went out, and whether the leader took this member in.
        public long Since { get; }
        public bool Welcomed { get; set; }
        public RelayFilter Filter { get; }
        public ushort Port => _listener.LocalEndpoint is IPEndPoint end ? Convert.ToUInt16(end.Port) : Convert.ToUInt16(0);

        // The game's one connection; any other is turned away.
        public void Accept()
        {
            while (_listener.Pending())
            {
                var c = _listener.AcceptTcpClient();
                if (_game == null)
                {
                    c.NoDelay = true;
                    _game = c;
                    if (_held.Count > 0)
                    {
                        ToGame(_held.ToArray(), _held.Count);
                        _held.Clear();
                    }
                }
                else { c.Close(); }
            }
        }

        public byte[] FromGame(out bool closed)
        {
            closed = false;
            return _game == null ? Array.Empty<byte>() : Available(_game, out closed);
        }

        public void ToGame(byte[] bytes, int count)
        {
            if (_game == null)
            {
                if (_held.Count + count > MostPacketBytes) { return; }
                for (var i = 0; i < count; i++) { _held.Add(bytes[i]); }
                return;
            }
            try { _game.GetStream().Write(bytes, 0, count); }
            catch (Exception e) when (e is System.IO.IOException || e is ObjectDisposedException) { _game = null; }
        }

        public void Dispose()
        {
            _game?.Close();
            _listener.Stop();
        }
    }
}
