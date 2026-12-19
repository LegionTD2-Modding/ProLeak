using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using ProLeak.Core.Lobby;
using ProLeak.Core.Net;
using Steamworks;

namespace ProLeak.Game.Net;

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
internal sealed class LobbyRelay : IDisposable
{
    private const int DataChannel = 0;
    private const int ControlChannel = 1;
    private const int ChunkBytes = 16 * 1024;
    private const int MostPacketBytes = 512 * 1024;
    private const int MessagesPerRead = 64;
    // Steam's k_nSteamNetworkingSend_Reliable.
    private const int Reliable = 8;
    // The server's handshake: its version, then the connection's number.
    private const int HandshakeBytes = 3;

    private readonly string _version;
    private readonly Func<string> _account;
    private readonly IReadOnlyDictionary<string, (byte Tag, ushort Subject)> _messages;
    private readonly Action<string> _info;
    private readonly Action<string> _tell;
    private readonly List<IDisposable> _callbacks = new();
    private readonly Dictionary<ulong, Link> _links = new();
    private readonly byte[] _packet = new byte[MostPacketBytes];
    private readonly IntPtr[] _received = new IntPtr[MessagesPerRead];
    private RelayGate? _gate;
    private int _hostPort;
    private Proxy? _proxy;
    // The start this member last followed: a new one brings them to the leader's game.
    private string _followed = "";

    /// <param name="account">The player's PlayFab id.</param>
    /// <param name="tell">Shows the player a line (a toast).</param>
    public LobbyRelay(string version, Func<string> account, IReadOnlyDictionary<string, (byte Tag, ushort Subject)> messages, Action<string> info, Action<string> tell)
    {
        _version = version;
        _account = account;
        _messages = messages;
        _info = info;
        _tell = tell;
        _callbacks.Add(Callback<SteamNetworkingMessagesSessionRequest_t>.Create(SessionRequested));
        _callbacks.Add(Callback<SteamNetworkingMessagesSessionFailed_t>.Create(f => Close(f.m_info.m_identityRemote.GetSteamID64(), "the connection failed")));
        SteamNetworkingUtils.InitRelayNetworkAccess();
    }

    /// <summary>The relay's state changed: a member came into or left the leader's game.</summary>
    public event Action? Changed;

    /// <summary>A member's game should go to this loopback port (their proxy).</summary>
    public Action<string, ushort>? Connect { get; set; }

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
        foreach (var peer in _links.Keys.ToList()) { Close(peer, "the game is over"); }
        _gate = null;
    }

    /// <summary>
    /// The lobby changed. A member follows a new start of the leader's game; a member who left
    /// the lobby, or whose leader changed, leaves the game they were relayed to.
    /// </summary>
    public void Follow(LobbyView view)
    {
        if (_proxy is { } proxy && (view.Role != LobbyRole.Member || view.Members.FirstOrDefault(m => m.Leader)?.Steam != proxy.Host || !view.GameRunning))
        {
            Leave(proxy, view.GameRunning ? "the leader changed" : "the leader's game ended");
        }
        if (view.Role != LobbyRole.Member || !view.GameRunning || view.StartToken == _followed) { return; }
        _followed = view.StartToken;
        if (_proxy == null) { Join(view); }
    }

    /// <summary>At a member: back into the leader's running game, to the same seat. Null, or why not.</summary>
    public string? Rejoin(LobbyView view)
    {
        if (!view.CanRejoin || _proxy != null) { return "there is no game to rejoin"; }
        Join(view);
        return null;
    }

    private void Join(LobbyView view)
    {
        if (view.Members.FirstOrDefault(m => m.Leader) is not { } leader) { return; }
        Mode = view.Mode;
        Records = view.Records;
        _proxy = new Proxy(leader.Steam, new RelayFilter(_messages));
        var me = view.Mine;
        Send(leader.Steam, ControlChannel, RelayMessage.SayHello(_account(), me?.Name ?? "", _version).ToBytes());
        _info($"LOBBY hello sent to the leader; proxy on {_proxy.Port}");
        Changed?.Invoke();
    }

    private void SessionRequested(SteamNetworkingMessagesSessionRequest_t r)
    {
        var identity = r.m_identityRemote;
        var peer = identity.GetSteamID64();
        if (_gate?.Invited(peer) == true || _proxy?.Host == peer) { SteamNetworkingMessages.AcceptSessionWithUser(ref identity); }
    }

    /// <summary>Each frame: Steam's messages in, the loopback sockets' bytes out.</summary>
    public void Tick()
    {
        foreach (var channel in new[] { ControlChannel, DataChannel })
        {
            int count;
            do
            {
                count = SteamNetworkingMessages.ReceiveMessagesOnChannel(channel, _received, _received.Length);
                for (var i = 0; i < count; i++)
                {
                    var message = SteamNetworkingMessage_t.FromIntPtr(_received[i]);
                    try
                    {
                        if (message.m_cbSize < 0 || message.m_cbSize > MostPacketBytes) { continue; }
                        Marshal.Copy(message.m_pData, _packet, 0, message.m_cbSize);
                        Received(message.m_identityPeer.GetSteamID64(), channel, message.m_cbSize);
                    }
                    finally { SteamNetworkingMessage_t.Release(_received[i]); }
                }
            }
            while (count == _received.Length);
        }
        foreach (var link in _links.Values.ToList()) { Pump(link); }
        if (_proxy != null) { Pump(_proxy); }
    }

    private void Received(ulong peer, int channel, int count)
    {
        if (_gate != null)
        {
            if (!_gate.Invited(peer)) { return; }
            if (channel == ControlChannel) { LeaderControl(peer, RelayMessage.Parse(_packet, count)); }
            else if (_links.TryGetValue(peer, out var link)) { FromMember(link, count); }
        }
        else if (_proxy is { } proxy && peer == proxy.Host)
        {
            if (channel == ControlChannel) { MemberControl(proxy, RelayMessage.Parse(_packet, count)); }
            else { proxy.ToGame(_packet, count); }
        }
    }

    private void LeaderControl(ulong peer, RelayMessage? m)
    {
        if (m == null || _gate == null) { return; }
        if (m.Op == RelayMessage.Hello)
        {
            var (slot, refusal) = _gate.Admit(peer, m, _version);
            if (refusal != null)
            {
                Send(peer, ControlChannel, RelayMessage.Refuse(refusal).ToBytes());
                return;
            }
            var tcp = new TcpClient(AddressFamily.InterNetwork) { NoDelay = true };
            tcp.Connect(IPAddress.Loopback, _hostPort);
            _links[peer] = new Link(peer, slot, m.PlayFabId, tcp, new RelayFilter(_messages));
            Send(peer, ControlChannel, RelayMessage.SayWelcome(_version).ToBytes());
            _info($"LOBBY {m.Name} came, to slot {slot}");
        }
        else if (m.Op == RelayMessage.Auth && _links.TryGetValue(peer, out var link) && link.Connection is { } connection)
        {
            SignIn?.Invoke(connection, link.PlayFabId);
        }
        else if (m.Op == RelayMessage.Mode && _links.TryGetValue(peer, out var teller)) { Heard?.Invoke(teller.Slot, m.Message, m.Data); }
        else if (m.Op == RelayMessage.Bye) { Close(peer, m.Reason.Length > 0 ? "they left: " + m.Reason : "they left"); }
    }

    /// <summary>At the leader: tells the member at <paramref name="connection"/>'s mode client. False when no member holds it.</summary>
    public bool TellMember(ushort connection, string message, string data)
    {
        var link = _links.Values.FirstOrDefault(l => l.Connection == connection);
        if (link == null) { return false; }
        Send(link.Peer, ControlChannel, RelayMessage.TellFriend(message, data).ToBytes());
        return true;
    }

    /// <summary>At a member: tells the leader's mode server, for the mode <paramref name="owner"/>'s plugin plays. Null, or why not.</summary>
    public string? TellLeader(string owner, string message, string data)
    {
        if (_proxy == null || Mode.Length == 0 || !Mode.StartsWith(owner + ":", StringComparison.Ordinal))
        {
            return "only the running mode's own plugin can tell its server";
        }
        Send(_proxy.Host, ControlChannel, RelayMessage.TellHost(message, data).ToBytes());
        return null;
    }

    private void MemberControl(Proxy proxy, RelayMessage? m)
    {
        if (m == null) { return; }
        if (m.Op == RelayMessage.Welcome)
        {
            _info("LOBBY the leader took us in");
            Connect?.Invoke("127.0.0.1", proxy.Port);
        }
        else if (m.Op == RelayMessage.Told) { Told?.Invoke(m.Message, m.Data); }
        else if (m.Op is RelayMessage.Refused or RelayMessage.Bye)
        {
            _tell(m.Op == RelayMessage.Refused ? "The leader's game did not take you: " + m.Reason + "." : "The leader's game is over.");
            Drop(proxy);
        }
    }

    // A member's bytes for the leader's server: whole messages, never a ticket.
    private void FromMember(Link link, int count)
    {
        var passed = link.Filter.Pass(_packet, count);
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
        var bytes = Available(link.Tcp, out var closed);
        if (bytes.Length > 0)
        {
            if (link.Connection == null)
            {
                link.Handshake.AddRange(bytes);
                if (link.Handshake.Count >= HandshakeBytes) { link.Connection = Convert.ToUInt16(link.Handshake[1] | link.Handshake[2] << 8); }
            }
            for (var at = 0; at < bytes.Length; at += ChunkBytes) { Send(link.Peer, DataChannel, bytes.Skip(at).Take(ChunkBytes).ToArray()); }
        }
        if (closed) { Close(link.Peer, "the server closed"); }
    }

    // The member's game: its bytes (no ticket) to the leader; when it asks to sign in, the leader is told.
    private void Pump(Proxy proxy)
    {
        proxy.Accept();
        var game = proxy.FromGame(out var closed);
        if (game.Length > 0)
        {
            var held = proxy.Filter.TicketsHeld;
            var passed = proxy.Filter.Pass(game, game.Length);
            if (proxy.Filter.Error != null) { closed = true; }
            for (var at = 0; at < passed.Length; at += ChunkBytes) { Send(proxy.Host, DataChannel, passed.Skip(at).Take(ChunkBytes).ToArray()); }
            if (proxy.Filter.TicketsHeld > held) { Send(proxy.Host, ControlChannel, RelayMessage.SignIn().ToBytes()); }
        }
        if (closed) { Leave(proxy, proxy.Filter.Error ?? "their game closed its connection"); }
    }

    // The member leaves the leader's game: the leader hears why, and logs it with its own.
    private void Leave(Proxy proxy, string why)
    {
        _info("LOBBY left the leader's game: " + why);
        Send(proxy.Host, ControlChannel, RelayMessage.SayBye(why).ToBytes());
        Drop(proxy);
    }

    private void Drop(Proxy proxy)
    {
        proxy.Dispose();
        if (_proxy == proxy) { _proxy = null; }
        CloseSession(proxy.Host);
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

    private static void Send(ulong peer, int channel, byte[] bytes)
    {
        var identity = Identity(peer);
        var pinned = GCHandle.Alloc(bytes, GCHandleType.Pinned);
        try
        {
            SteamNetworkingMessages.SendMessageToUser(ref identity, pinned.AddrOfPinnedObject(), Convert.ToUInt32(bytes.Length),
                Reliable, channel);
        }
        finally { pinned.Free(); }
    }

    private static SteamNetworkingIdentity Identity(ulong peer)
    {
        var identity = new SteamNetworkingIdentity();
        identity.SetSteamID64(peer);
        return identity;
    }

    private static void CloseSession(ulong peer)
    {
        var identity = Identity(peer);
        SteamNetworkingMessages.CloseSessionWithUser(ref identity);
    }

    private void Close(ulong peer, string why)
    {
        if (_links.TryGetValue(peer, out var link))
        {
            _links.Remove(peer);
            link.Tcp.Close();
            _gate?.Left(peer);
            Send(peer, ControlChannel, RelayMessage.SayBye(why).ToBytes());
            _info($"LOBBY link to a member closed: {why}");
            CloseSession(peer);
        }
        else if (_proxy is { } proxy && proxy.Host == peer)
        {
            _tell("The connection to the leader was lost.");
            Drop(proxy);
        }
    }

    public void Dispose()
    {
        Ended();
        if (_proxy is { } proxy) { Leave(proxy, "the game closed"); }
        foreach (var c in _callbacks) { c.Dispose(); }
        _callbacks.Clear();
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

        public Proxy(ulong host, RelayFilter filter)
        {
            Host = host;
            Filter = filter;
            _listener = new TcpListener(IPAddress.Loopback, 0);
            _listener.Start(1);
        }

        public ulong Host { get; }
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
