using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using ProLeak.Core.Net;
using Steamworks;

namespace ProLeak.Game.Net;

/// <summary>
/// Friends playing a local game together. The host opens a friends-only Steam lobby and invites
/// through the Steam overlay; a friend who accepts joins it, and their ProLeak writes their
/// account and version into it. When the host starts a game, every friend's ProLeak opens a
/// loopback proxy, says hello to the host over Steam, and sends its game there.
///
/// The host's server stays on loopback: for each friend the host opens a loopback connection to it
/// and relays bytes between it and Steam. The session ticket never crosses: a friend's proxy keeps
/// it and asks the host to sign the seat in (<see cref="RelayMessage.Auth"/>); the host refuses a
/// friend it did not seat, and drops a link that sends a ticket all the same. Main thread.
/// </summary>
internal sealed class Friends : IDisposable
{
    public enum Role { None, Host, Guest }

    // Lobby data: the host's ProLeak version (a lobby without it is no ProLeak lobby), and its start.
    private const string VersionKey = "proleak";
    private const string StartKey = "start";
    private const string ModeKey = "mode";
    private const string RecordKey = "record";
    // Member data: a member's account.
    private const string AccountKey = "playfab";
    private const int DataChannel = 0;
    private const int ControlChannel = 1;
    private const int MostMembers = 8;
    private const int ChunkBytes = 16 * 1024;
    private const int MostPacketBytes = 512 * 1024;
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
    private RelayGate? _gate;
    private int _hostPort;
    private CSteamID _lobby = CSteamID.Nil;
    private Proxy? _proxy;
    private readonly ProLeak.Core.Net.SavedLobby? _saved;

    /// <param name="account">The player's PlayFab id.</param>
    /// <param name="tell">Shows the player a line (a toast).</param>
    /// <param name="saved">The friend's lobby kept across starts: joined again at start, to rejoin its game.</param>
    public Friends(string version, Func<string> account, IReadOnlyDictionary<string, (byte Tag, ushort Subject)> messages, Action<string> info, Action<string> tell,
        ProLeak.Core.Net.SavedLobby? saved = null)
    {
        _version = version;
        _account = account;
        _messages = messages;
        _info = info;
        _tell = tell;
        _saved = saved;
        _callbacks.Add(Callback<LobbyCreated_t>.Create(LobbyCreated));
        _callbacks.Add(Callback<LobbyEnter_t>.Create(LobbyEntered));
        _callbacks.Add(Callback<LobbyDataUpdate_t>.Create(LobbyData));
        _callbacks.Add(Callback<LobbyChatUpdate_t>.Create(_ => Changed?.Invoke()));
        _callbacks.Add(Callback<GameLobbyJoinRequested_t>.Create(JoinRequested));
        _callbacks.Add(Callback<P2PSessionRequest_t>.Create(SessionRequested));
        _callbacks.Add(Callback<P2PSessionConnectFail_t>.Create(SessionFailed));
        // An invite accepted while the game was closed, else the friend's lobby this player was in
        // when the game last closed: into it.
        if ((ProLeak.Core.Net.LobbyLaunch.InvitedLobby(Environment.GetCommandLineArgs()) ?? _saved?.Read()) is { } kept)
        {
            Is = Role.Guest;
            SteamMatchmaking.JoinLobby(new CSteamID(kept));
        }
    }

    // The account this player told the lobby last.
    private string _told = "";

    // Tells the lobby this player's account; again once the game has signed in, when it had not yet.
    private void TellAccount()
    {
        if (_lobby == CSteamID.Nil || ProLeak.Core.Net.LobbyLaunch.AccountToTell(_told, _account()) is not { } account) { return; }
        SteamMatchmaking.SetLobbyMemberData(_lobby, AccountKey, account);
        _told = account;
    }

    public Role Is { get; private set; }

    /// <summary>The lobby changed: opened, joined or left, a member came, went or told its data, a game started or ended.</summary>
    public event Action? Changed;

    /// <summary>This player accepted a friend's invite and is in their lobby.</summary>
    public event Action? Joined;

    /// <summary>This player's ProLeak version, which every friend must play.</summary>
    public string Version => _version;

    /// <summary>A friend's game should go to this loopback port (their proxy); set by the guest side.</summary>
    public Action<string, ushort>? Connect { get; set; }

    /// <summary>The host signs a friend's seat in: their connection on the host's server, and their account.</summary>
    public Action<ushort, string>? SignIn { get; set; }

    /// <summary>At the host: a friend's mode client told the mode's server: their slot, the message and its data.</summary>
    public Action<int, string, string>? Heard { get; set; }

    /// <summary>At a friend: the host's mode server told this client: the message and its data.</summary>
    public Action<string, string>? Told { get; set; }

    /// <summary>At a friend: the mode the host's game plays (<c>plugin:name</c>), once it started.</summary>
    public string Mode { get; private set; } = "";

    /// <summary>At a friend: this client plays the host's game (through its proxy).</summary>
    public bool InFriendsGame => Is == Role.Guest && _proxy != null;

    /// <summary>At a friend: the host's game is one ProLeak records (the plain game, or a mode that asks to).</summary>
    public bool Records { get; private set; }

    /// <summary>The members besides this player: Steam id, name, account and ProLeak version.</summary>
    public IReadOnlyList<(ulong Steam, string Name, string PlayFabId, string Version)> Members()
    {
        if (_lobby == CSteamID.Nil) { return Array.Empty<(ulong, string, string, string)>(); }
        var me = SteamUser.GetSteamID();
        var members = new List<(ulong, string, string, string)>();
        for (var i = 0; i < SteamMatchmaking.GetNumLobbyMembers(_lobby); i++)
        {
            var m = SteamMatchmaking.GetLobbyMemberByIndex(_lobby, i);
            if (m == me) { continue; }
            members.Add((m.m_SteamID, SteamFriends.GetFriendPersonaName(m), SteamMatchmaking.GetLobbyMemberData(_lobby, m, AccountKey),
                SteamMatchmaking.GetLobbyMemberData(_lobby, m, VersionKey)));
        }
        return members;
    }

    /// <summary>The friends who can play: those on this ProLeak version who told their account.</summary>
    public IReadOnlyList<(ulong Steam, string Name, string PlayFabId)> Ready() =>
        Members().Where(m => m.Version == _version && m.PlayFabId.Length == 16).Select(m => (m.Steam, m.Name, m.PlayFabId)).ToList();

    /// <summary>Opens a friends-only lobby this player hosts. Null, or why not.</summary>
    public string? Host()
    {
        if (Is != Role.None) { return Is == Role.Host ? null : "leave your friend's lobby first"; }
        SteamMatchmaking.CreateLobby(ELobbyType.k_ELobbyTypeFriendsOnly, MostMembers);
        Is = Role.Host;
        return null;
    }

    /// <summary>The Steam overlay's invite dialog, for the host's lobby.</summary>
    public string? Invite()
    {
        if (Is != Role.Host || _lobby == CSteamID.Nil) { return "open a lobby first"; }
        SteamFriends.ActivateGameOverlayInviteDialog(_lobby);
        return null;
    }

    /// <summary>
    /// The host's game started with <paramref name="seats"/> (each friend's Steam id, slot and
    /// account) on its server at <paramref name="port"/>: the friends are told to come.
    /// </summary>
    public void Started(int port, IReadOnlyList<(ulong Steam, int Slot, string PlayFabId)> seats, string mode, bool record)
    {
        if (Is != Role.Host || _lobby == CSteamID.Nil) { return; }
        SteamMatchmaking.SetLobbyData(_lobby, ModeKey, mode);
        SteamMatchmaking.SetLobbyData(_lobby, RecordKey, record ? "1" : "0");
        _hostPort = port;
        _gate = new RelayGate();
        foreach (var (steam, slot, playFabId) in seats) { _gate.Invite(steam, slot, playFabId); }
        SteamMatchmaking.SetLobbyData(_lobby, StartKey, Guid.NewGuid().ToString("N"));
        _info($"FRIENDS game started on {port} for {seats.Count} friend(s)");
        Changed?.Invoke();
    }

    /// <summary>The host's game ended: its friends' links close; the lobby stays for the next one.</summary>
    public void Ended()
    {
        if (Is != Role.Host) { return; }
        foreach (var peer in _links.Keys.ToList()) { Close(peer, "the game is over"); }
        _gate = null;
        if (_lobby != CSteamID.Nil) { SteamMatchmaking.SetLobbyData(_lobby, StartKey, ""); }
        Changed?.Invoke();
    }

    public void Leave()
    {
        foreach (var peer in _links.Keys.ToList()) { Close(peer, "the game is over"); }
        _proxy?.Dispose();
        _proxy = null;
        if (_lobby != CSteamID.Nil) { SteamMatchmaking.LeaveLobby(_lobby); }
        _lobby = CSteamID.Nil;
        _gate = null;
        Is = Role.None;
        _saved?.Write(null);
        Changed?.Invoke();
    }

    private void LobbyCreated(LobbyCreated_t c)
    {
        if (Is != Role.Host) { return; }
        if (c.m_eResult != EResult.k_EResultOK)
        {
            Is = Role.None;
            _tell("The lobby could not open: " + c.m_eResult);
            Changed?.Invoke();
            return;
        }
        _lobby = new CSteamID(c.m_ulSteamIDLobby);
        SteamMatchmaking.SetLobbyData(_lobby, VersionKey, _version);
        _told = "";
        TellAccount();
        SteamMatchmaking.SetLobbyMemberData(_lobby, VersionKey, _version);
        _tell("Your lobby is open: invite friends, then play a mode.");
        Changed?.Invoke();
    }

    // A friend accepted the host's invite in the Steam overlay.
    private void JoinRequested(GameLobbyJoinRequested_t r)
    {
        if (Is != Role.None) { return; }
        Is = Role.Guest;
        SteamMatchmaking.JoinLobby(r.m_steamIDLobby);
    }

    private void LobbyEntered(LobbyEnter_t e)
    {
        if (Is != Role.Guest) { return; }
        var lobby = new CSteamID(e.m_ulSteamIDLobby);
        // A lobby that is gone (the one kept from the last start, its host away) lets nobody in.
        if (e.m_EChatRoomEnterResponse != Convert.ToUInt32(EChatRoomEnterResponse.k_EChatRoomEnterResponseSuccess))
        {
            Is = Role.None;
            _saved?.Write(null);
            Changed?.Invoke();
            return;
        }
        var version = SteamMatchmaking.GetLobbyData(lobby, VersionKey);
        if (version.Length == 0)
        {
            // Some other game's lobby.
            SteamMatchmaking.LeaveLobby(lobby);
            Is = Role.None;
            _saved?.Write(null);
            Changed?.Invoke();
            return;
        }
        _lobby = lobby;
        _told = "";
        TellAccount();
        SteamMatchmaking.SetLobbyMemberData(_lobby, VersionKey, _version);
        _saved?.Write(lobby.m_SteamID);
        _tell(version == _version
            ? $"You joined {SteamFriends.GetFriendPersonaName(SteamMatchmaking.GetLobbyOwner(_lobby))}'s lobby; the game starts when they play."
            : $"The host plays ProLeak {version} and you play {_version}: update to the same version to play together.");
        Changed?.Invoke();
        Joined?.Invoke();
    }

    /// <summary>At a friend: the host's game runs and this player is not in it (they left, or it dropped them).</summary>
    public bool CanRejoin => Is == Role.Guest && _proxy == null && _lobby != CSteamID.Nil && SteamMatchmaking.GetLobbyData(_lobby, StartKey).Length > 0;

    /// <summary>At a friend: back into the host's running game, to the same seat. Null, or why not.</summary>
    public string? Rejoin()
    {
        if (!CanRejoin) { return "there is no game to rejoin"; }
        Join();
        return null;
    }

    // The host started: the friend's proxy opens and says hello.
    private void LobbyData(LobbyDataUpdate_t u)
    {
        if (_lobby.m_SteamID == u.m_ulSteamIDLobby) { Changed?.Invoke(); }
        if (Is != Role.Guest || _lobby.m_SteamID != u.m_ulSteamIDLobby || u.m_ulSteamIDMember != u.m_ulSteamIDLobby || _proxy != null) { return; }
        if (SteamMatchmaking.GetLobbyData(_lobby, StartKey).Length == 0) { return; }
        Join();
    }

    private void Join()
    {
        var host = SteamMatchmaking.GetLobbyOwner(_lobby);
        Mode = SteamMatchmaking.GetLobbyData(_lobby, ModeKey);
        Records = SteamMatchmaking.GetLobbyData(_lobby, RecordKey) == "1";
        _proxy = new Proxy(host.m_SteamID, new RelayFilter(_messages));
        Send(host.m_SteamID, ControlChannel, RelayMessage.SayHello(_account(), SteamFriends.GetPersonaName(), _version).ToBytes());
        _info($"FRIENDS hello sent to the host; proxy on {_proxy.Port}");
    }

    // Steam asks whether a peer may talk to this player: the host takes friends it seated, a
    // friend takes their host only.
    private void SessionRequested(P2PSessionRequest_t r)
    {
        var peer = r.m_steamIDRemote.m_SteamID;
        var allowed = Is == Role.Host ? _gate?.Invited(peer) == true : Is == Role.Guest && _proxy?.Host == peer;
        if (allowed) { SteamNetworking.AcceptP2PSessionWithUser(r.m_steamIDRemote); }
    }

    private void SessionFailed(P2PSessionConnectFail_t f) => Close(f.m_steamIDRemote.m_SteamID, "the connection failed");

    /// <summary>Each frame: Steam's packets in, the loopback sockets' bytes out.</summary>
    public void Tick()
    {
        TellAccount();
        foreach (var channel in new[] { ControlChannel, DataChannel })
        {
            while (SteamNetworking.IsP2PPacketAvailable(out var size, channel))
            {
                if (!SteamNetworking.ReadP2PPacket(_packet, Convert.ToUInt32(_packet.Length), out size, out var from, channel)) { break; }
                if (size > MostPacketBytes) { continue; }
                Received(from.m_SteamID, channel, Convert.ToInt32(size));
            }
        }
        foreach (var link in _links.Values.ToList()) { Pump(link); }
        if (_proxy != null) { Pump(_proxy); }
    }

    private void Received(ulong peer, int channel, int count)
    {
        if (Is == Role.Host)
        {
            if (_gate == null || !_gate.Invited(peer)) { return; }
            if (channel == ControlChannel) { HostControl(peer, RelayMessage.Parse(_packet, count)); }
            else if (_links.TryGetValue(peer, out var link)) { FromFriend(link, count); }
        }
        else if (Is == Role.Guest && _proxy is { } proxy && peer == proxy.Host)
        {
            if (channel == ControlChannel) { GuestControl(proxy, RelayMessage.Parse(_packet, count)); }
            else { proxy.ToGame(_packet, count); }
        }
    }

    private void HostControl(ulong peer, RelayMessage? m)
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
            _info($"FRIENDS {m.Name} came, to slot {slot}");
        }
        else if (m.Op == RelayMessage.Auth && _links.TryGetValue(peer, out var link) && link.Connection is { } connection)
        {
            SignIn?.Invoke(connection, link.PlayFabId);
        }
        else if (m.Op == RelayMessage.Mode && _links.TryGetValue(peer, out var teller)) { Heard?.Invoke(teller.Slot, m.Message, m.Data); }
        else if (m.Op == RelayMessage.Bye) { Close(peer, m.Reason.Length > 0 ? "they left: " + m.Reason : "they left"); }
    }

    /// <summary>At the host: tells the friend at <paramref name="connection"/>'s mode client. False when no friend holds it.</summary>
    public bool TellFriend(ushort connection, string message, string data)
    {
        var link = _links.Values.FirstOrDefault(l => l.Connection == connection);
        if (link == null) { return false; }
        Send(link.Peer, ControlChannel, RelayMessage.TellFriend(message, data).ToBytes());
        return true;
    }

    /// <summary>At a friend: tells the host's mode server, for the mode <paramref name="owner"/>'s plugin plays. Null, or why not.</summary>
    public string? TellHost(string owner, string message, string data)
    {
        if (Is != Role.Guest || _proxy == null || Mode.Length == 0) { return "only the running mode's own plugin can tell its server"; }
        if (!Mode.StartsWith(owner + ":", StringComparison.Ordinal)) { return "only the running mode's own plugin can tell its server"; }
        Send(_proxy.Host, ControlChannel, RelayMessage.TellHost(message, data).ToBytes());
        return null;
    }

    private void GuestControl(Proxy proxy, RelayMessage? m)
    {
        if (m == null) { return; }
        if (m.Op == RelayMessage.Welcome)
        {
            _info("FRIENDS the host took us in");
            Connect?.Invoke("127.0.0.1", proxy.Port);
        }
        else if (m.Op == RelayMessage.Told) { Told?.Invoke(m.Message, m.Data); }
        else if (m.Op is RelayMessage.Refused or RelayMessage.Bye)
        {
            _tell(m.Op == RelayMessage.Refused ? "The host's game did not take you: " + m.Reason + "." : "The host's game is over.");
            proxy.Dispose();
            _proxy = null;
            Changed?.Invoke();
        }
    }

    // A friend's bytes for the host's server: whole messages, never a ticket.
    private void FromFriend(Link link, int count)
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

    // The host's server's bytes for a friend; the first are its handshake, which names the connection.
    private void Pump(Link link)
    {
        var bytes = Available(link.Tcp, out var closed);
        if (bytes.Length > 0)
        {
            if (link.Connection == null)
            {
                link.Handshake.AddRange(bytes);
                if (link.Handshake.Count >= HandshakeBytes)
                {
                    link.Connection = Convert.ToUInt16(link.Handshake[1] | link.Handshake[2] << 8);
                }
            }
            for (var at = 0; at < bytes.Length; at += ChunkBytes)
            {
                Send(link.Peer, DataChannel, bytes.Skip(at).Take(ChunkBytes).ToArray());
            }
        }
        if (closed) { Close(link.Peer, "the server closed"); }
    }

    // The friend's game: its bytes (no ticket) to the host; when it asks to sign in, the host is told.
    private void Pump(Proxy proxy)
    {
        proxy.Accept();
        var game = proxy.FromGame(out var closed);
        if (game.Length > 0)
        {
            var held = proxy.Filter.TicketsHeld;
            var passed = proxy.Filter.Pass(game, game.Length);
            if (proxy.Filter.Error != null) { closed = true; }
            for (var at = 0; at < passed.Length; at += ChunkBytes)
            {
                Send(proxy.Host, DataChannel, passed.Skip(at).Take(ChunkBytes).ToArray());
            }
            if (proxy.Filter.TicketsHeld > held) { Send(proxy.Host, ControlChannel, RelayMessage.SignIn().ToBytes()); }
        }
        if (closed)
        {
            // The host hears why, and logs it with its own.
            var why = proxy.Filter.Error ?? "their game closed its connection";
            _info("FRIENDS left the host's game: " + why);
            Send(proxy.Host, ControlChannel, RelayMessage.SayBye(why).ToBytes());
            proxy.Dispose();
            _proxy = null;
            Changed?.Invoke();
        }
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

    private static void Send(ulong peer, int channel, byte[] bytes) =>
        SteamNetworking.SendP2PPacket(new CSteamID(peer), bytes, Convert.ToUInt32(bytes.Length), EP2PSend.k_EP2PSendReliable, channel);

    private void Close(ulong peer, string why)
    {
        if (_links.TryGetValue(peer, out var link))
        {
            _links.Remove(peer);
            link.Tcp.Close();
            _gate?.Left(peer);
            Send(peer, ControlChannel, RelayMessage.SayBye(why).ToBytes());
            _info($"FRIENDS link to a friend closed: {why}");
        }
        else if (_proxy?.Host == peer)
        {
            _proxy.Dispose();
            _proxy = null;
            _tell("The connection to the host was lost.");
            Changed?.Invoke();
        }
        SteamNetworking.CloseP2PSessionWithUser(new CSteamID(peer));
    }

    public void Dispose()
    {
        Leave();
        foreach (var c in _callbacks) { c.Dispose(); }
        _callbacks.Clear();
    }

    // A friend's link at the host: their seat and the loopback connection to the server.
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

    // The friend's side: a loopback port for their game, which only that game may use.
    private sealed class Proxy : IDisposable
    {
        private readonly TcpListener _listener;
        // What the host sent before the game came (the server's handshake and welcome).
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
