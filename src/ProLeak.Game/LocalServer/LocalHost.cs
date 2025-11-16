using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Reflection;
using Assets.Api;
using HarmonyLib;
using ProLeak.Core.Logging;
using ProLeak.Core.Runtime;
using ProLeak.Server;
using aag.Natives;
using aag.Natives.Lib.Matchmaking.Common;
using aag.Natives.Lib.Networking.Common;
using aag.Natives.Lib.Networking.Messages;
using aag.Natives.Lib.Networking.Wrappers;

namespace ProLeak.Game.LocalServer;

/// <summary>
/// Hosts a <see cref="LocalMatch"/> in the game process on the client's own DarkRift 1 server
/// wrapper, bound to a free loopback port. Network callbacks arrive on DarkRift's threads and are
/// handed to the main thread; the match only ever runs there.
/// </summary>
internal sealed class LocalHost
{
    private readonly LogHub _log;
    private readonly MainThreadQueue _main;
    private readonly string _version;
    private DarkRift1NetworkServer? _server;
    private LocalMatch? _match;
    private Stopwatch _clock = new();

    public LocalHost(LogHub log, MainThreadQueue main, string version)
    {
        _log = log;
        _main = main;
        _version = version;
    }

    /// <summary>The running host, if any.</summary>
    public static LocalHost? Active { get; private set; }

    public ushort Port { get; private set; }

    public bool Running => _server != null;

    /// <summary>True when the client's game server is this host.</summary>
    public bool Serves(string? hostname) => Running && hostname == "127.0.0.1";

    /// <summary>
    /// Starts a local game: the game is prepared away from the frame and the client sent to it;
    /// the logo shows once the client opens its loading screen. Null, or why it cannot start.
    /// </summary>
    public string? Play()
    {
        if (Running || Active != null || _starting) { return "a local game is already running"; }
        var playFabId = ConfigApi.PlayFabId;
        if (string.IsNullOrEmpty(playFabId)) { return "log in to Legion TD 2 first"; }
        _starting = true;
        _main.Enqueue(() =>
        {
            _starting = false;
            var problem = Start(playFabId);
            if (problem != null) { _log.Log(LogHub.CoreSource, LogLevel.Warning, "LOCAL could not start: " + problem); }
        });
        return null;
    }

    private bool _starting;

    private string? Start(string playFabId)
    {
        if (Running || Active != null) { return "a local game is already running"; }
        var connect = Client.Connect;
        if (connect == null) { return "this game version does not expose the game server connection ProLeak needs"; }
        Port = FreePort();
        var gameId = Guid.NewGuid().ToString("N").Substring(0, 12);
        _match = new LocalMatch(new MatchOptions
        {
            GameId = gameId, Version = _version, TcpPort = Port, UdpPort = Port, StartedUtc = DateTime.UtcNow,
            PlayFabId = playFabId, DisplayName = ConfigApi.SavedUsername ?? "Player",
            // The map's own starting resources, read from the install; food, income and the first
            // build phase are ProLeak's values until the map's rules run.
            StartingGold = MapDefault("startinggold"), StartingMythium = MapDefault("startingmythium"),
            StartingWorkers = Constants.StartingWorkers, FoodCap = 15, Income = 0, BuildSeconds = 60,
        });
        _clock = Stopwatch.StartNew();
        var server = new DarkRift1NetworkServer();
        server.OnConnected += (id, ip) => _main.Enqueue(() => Apply(_match?.Connected(id)));
        server.OnDisconnected += (id, ip) => _main.Enqueue(() => Left(id));
        server.Listen(Received);
        server.StartServer(Port);
        _server = server;
        Active = this;
        Info($"LOCAL listening on 127.0.0.1:{Port} game {gameId}");
        _main.Enqueue(() => Join(connect, server));
        return null;
    }

    private void Join(Action<string, ushort> connect, DarkRift1NetworkServer server)
    {
        if (_server != server) { return; }
        try
        {
            connect("127.0.0.1", Port);
        }
        catch (Exception e)
        {
            _log.Log(LogHub.CoreSource, LogLevel.Warning, "LOCAL could not send the client to the local server: " + e.Message);
            Stop();
        }
    }

    /// <summary>Main thread, each frame: deadlines in the match.</summary>
    public void Tick()
    {
        if (_match != null) { Apply(_match.Tick(_clock.Elapsed)); }
    }

    public void Stop()
    {
        if (_server == null) { return; }
        _server = null;
        _match = null;
        Active = null;
        try
        {
            Client.CloseServer?.Invoke();
        }
        catch (Exception e)
        {
            _log.Log(LogHub.CoreSource, LogLevel.Warning, "LOCAL stop: " + e.Message);
        }
        Info("LOCAL stopped");
    }

    private void Left(ushort connection)
    {
        Info($"LOCAL client {connection} left");
        _match?.Disconnected(connection);
        if (_match?.State == MatchState.Closed) { Stop(); }
    }

    // A DarkRift thread. Messages are decoded here, while the reader is valid, and handled on the main thread.
    private void Received(ushort sender, byte tag, ushort subject, INetworkReader reader)
    {
        _main.Enqueue(() => Info($"LOCAL in {NameOf(tag, subject)} from {sender}"));
        if (Is(tag, subject, Ticket))
        {
            var m = new AuthenticateSessionTicketMessage();
            m.DeserializePayload(ref reader);
            m.sessionTicket = null;                       // a PlayFab credential: never kept or logged
            var playFabId = m.playFabId ?? "";
            var spectate = m.isSpectate;
            _main.Enqueue(() => Apply(_match?.Authenticate(sender, playFabId, spectate)));
        }
        else if (tag == HandshakeTag && subject == RequestWelcome)
        {
            _main.Enqueue(() => Apply(_match?.RequestWelcome(sender)));
        }
        else if (Is(tag, subject, Progress))
        {
            var m = new SendRefreshLoadingProgressMessage();
            m.DeserializePayload(ref reader);
            var progress = m.progress;
            _main.Enqueue(() => Apply(_match?.LoadingProgress(sender, progress)));
        }
        else if (Is(tag, subject, DoneLoading))
        {
            _main.Enqueue(() => Apply(_match?.DoneLoading(sender)));
        }
        else if (Is(tag, subject, FinishedLoading))
        {
            _main.Enqueue(() => Apply(_match?.FinishedLoading(sender)));
        }
        else if (Is(tag, subject, AckTime))
        {
            var m = new AckServerTimeMessage();
            m.DeserializePayload(ref reader);
            var tick = m.tick;
            _main.Enqueue(() => Apply(_match?.AckTime(sender, tick)));
        }
    }

    // The client messages the host reads, numbered by the game's own message classes.
    private static readonly GenericMessage Ticket = new AuthenticateSessionTicketMessage();
    private static readonly GenericMessage Progress = new SendRefreshLoadingProgressMessage();
    private static readonly GenericMessage DoneLoading = new DoneLoadingGameMessage();
    private static readonly GenericMessage FinishedLoading = new FinishedLoadingScreenMessage();
    private static readonly GenericMessage AckTime = new AckServerTimeMessage();
    private static readonly byte HandshakeTag = Ticket.Tag;
    private static readonly ushort RequestWelcome = Convert.ToUInt16(Handshakes.RequestGameServerWelcome);

    private static bool Is(byte tag, ushort subject, GenericMessage m) => tag == m.Tag && subject == m.Subject;

    private static string NameOf(byte tag, ushort subject)
    {
        if (tag == 0 && subject < Constants.Handshakes_Names.Length) { return "handshake " + Constants.Handshakes_Names[subject]; }
        if (tag == 1 && subject < Constants.ClientToServerMessages_Names.Length) { return Constants.ClientToServerMessages_Names[subject]; }
        return $"tag {tag} subject {subject}";
    }

    private void Apply(IReadOnlyList<object>? outputs)
    {
        if (outputs == null || _server == null) { return; }
        foreach (var o in outputs)
        {
            switch (o)
            {
                case AuthenticatedOut a:
                    Send(new AuthenticatedMessage { authenticated = a.Authenticated }, a.Connection);
                    break;
                case WelcomeOut w:
                    Send(Welcome(w), w.Connection);
                    break;
                case ReadyOut r:
                    Send(new MatchmakingPlayerReadyMessage { readyPlayers = r.Ready, expectedPlayers = r.Expected }, r.Connection);
                    break;
                case AllReadyOut all:
                    Send(new MatchmakingPlayerAllReadyMessage { expectedPlayers = all.Expected }, all.Connection);
                    break;
                case MapOut map:
                    Send(new MapMessage { mapName = map.MapName, hash64 = "", player = Convert.ToUInt16(map.Slot) }, map.Connection);
                    break;
                case ProgressOut p:
                    Send(new RefreshLoadingProgressMessage { player = Convert.ToUInt16(p.Slot), progress = p.Progress }, p.Connection);
                    break;
                case ServerTimeOut t:
                    Send(new SendServerTimeMessage { currentTime = t.CurrentTime }, t.Connection);
                    break;
                case AckAckOut ack:
                    Send(new AckAckServerTimeMessage { currentTime = ack.CurrentTime, rtt = ack.Rtt }, ack.Connection, quiet: true);
                    break;
                case HeartbeatOut beat:
                    Send(new SyncTimeHeartbeatMessage { currentTime = beat.CurrentTime, forced = false }, beat.Connection, quiet: true);
                    break;
                case ControllerOut c:
                    Send(new SyncPlayerControllerMessage
                    {
                        tick = c.Tick, player = Convert.ToUInt16(c.Slot), controller = c.PlayFabId, name = c.Name, muted = false,
                    }, c.Connection);
                    break;
                case PlayerStateOut ps:
                    Send(PlayerState(ps), ps.Connection);
                    break;
                case WaveNumberOut wn:
                    Send(new SetWaveNumberMessage { waveNumber = wn.Wave }, wn.Connection);
                    break;
                case MinimapOut mm:
                    Send(new SetMinimapImageMessage { minimapPath = mm.Image }, mm.Connection);
                    break;
                case WaveTimeOut wt:
                    Send(new SetWaveTimeMessage { endTick = wt.EndTick, isPaused = wt.Paused }, wt.Connection);
                    break;
                case StartedOut st:
                    Send(new GameStartedMessage
                    {
                        tick = st.Tick, showPregame = st.ShowPregame, missionId = "",
                        settings = new aag.Natives.Lib.ViewObjects.CustomGameSettingsProperties(),
                    }, st.Connection);
                    break;
                case BootOut b:
                    Info($"LOCAL turning away client {b.Connection}");
                    _server.Boot(b.Connection);
                    break;
            }
        }
        if (_match?.State == MatchState.Closed) { Stop(); }
    }

    private void Send(GenericMessage message, ushort connection, bool quiet = false)
    {
        if (_server == null) { return; }
        FillNullStrings(message);
        try
        {
            var writer = _server.CreateWriter(message);
            message.SerializePayload(ref writer);
            _server.SendMessage(message.Tag, message.Subject, writer, connection);
        }
        catch (Exception e)
        {
            // One message that cannot be written must not hold back the rest of its batch.
            _log.Log(LogHub.CoreSource, LogLevel.Warning, $"LOCAL could not send {message.GetType().Name}: {e.Message}");
            return;
        }
        if (!quiet) { Info($"LOCAL out {message.GetType().Name} to {connection}"); }
    }

    // The game's writer refuses a null string; an empty one reads the same to the client.
    private void FillNullStrings(GenericMessage message)
    {
        foreach (var field in message.GetType().GetFields(BindingFlags.Public | BindingFlags.Instance))
        {
            if (field.FieldType == typeof(string) && field.GetValue(message) == null)
            {
                field.SetValue(message, "");
                Info($"LOCAL {message.GetType().Name}.{field.Name} was null; sent empty");
            }
        }
    }

    private static ForceSyncPlayerMessage PlayerState(PlayerStateOut p) => new()
    {
        tick = p.Tick, player = Convert.ToUInt16(p.Slot), name = p.Name, controller = p.PlayFabId, image = "",
        gold = p.Gold, mythium = p.Mythium, foodUsed = 0, foodCap = p.FoodCap, income = p.Income, workers = p.Workers,
        value = 0, isConnected = true, defenderPlayer = 0, attackerPlayer = 0, powerupChoices = new List<string>(),
        powerupSelected = "", rolls = new List<string>(), legionUnitType = "", partyMembers = new List<string>(),
    };

    private static GameServerWelcomeMessage Welcome(WelcomeOut w)
    {
        var ids = new List<string>(w.SlotIds).ToArray();
        var names = new string[ids.Length];
        var avatars = new string[ids.Length];
        for (var i = 0; i < ids.Length; i++)
        {
            names[i] = "";
            avatars[i] = "";
        }
        names[w.Slot] = w.DisplayName;
        var me = MatchedPlayer.Create(w.PlayFabId, w.DisplayName);
        return new GameServerWelcomeMessage
        {
            connectionId = w.Connection,
            matchInfo = new Match(new Team(new Party(me)), new Team(new Party(MatchedPlayer.Create(WelcomeOut.Closed))), QueueType.Custom),
            GameStartTime = w.StartedUtc.Ticks,
            GameVersionString = "ProLeak local server",
            hostname = "127.0.0.1",
            tcpPort = w.TcpPort,
            udpPort = w.UdpPort,
            slotIds = ids,
            displayNames = names,
            totalXps = new int[ids.Length],
            ratings = new float[ids.Length],
            avatars = avatars,
            profileModifiers = new LoadingScreenProfileModifier[ids.Length],
            isReconnect = false,
            isSpectate = false,
            hexGameId = w.GameId,
            debugInfo = "",
            buildId = w.BuildId,
            serverId = w.GameId,
            startedTicks = w.StartedUtc.Ticks,
            missionId = "",
            incomeBonuses = new int[Constants.Max_Connected_Players],
        };
    }

    private int MapDefault(string field)
    {
        var text = aag.Natives.Api.MapApi.GetDefaultValue(field)?.ToString();
        if (int.TryParse(text, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out var v)) { return v; }
        _log.Log(LogHub.CoreSource, LogLevel.Warning, $"LOCAL the map has no {field} default ({text ?? "none"}); using 0");
        return 0;
    }

    private static ushort FreePort()
    {
        var probe = new TcpListener(IPAddress.Loopback, 0);
        probe.Start();
        var port = (probe.LocalEndpoint as IPEndPoint)?.Port ?? 0;
        probe.Stop();
        return Convert.ToUInt16(port);
    }

    private void Info(string message) => _log.Log(LogHub.CoreSource, LogLevel.Info, message);

    /// <summary>
    /// The client members the host needs that the stripped references do not expose: the client's
    /// <c>Multiplayer.Z.Connect</c>, <c>PlayFabApi.ToPortList</c> and DarkRift 1's server close.
    /// Null when this game version lacks them.
    /// </summary>
    private static class Client
    {
        private const BindingFlags All = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static |
                                         BindingFlags.Instance | BindingFlags.FlattenHierarchy;

        public static readonly Action<string, ushort>? Connect = MakeConnect();
        public static readonly Action? CloseServer = MakeClose();

        /// <summary>The host the client's game connection last aimed at.</summary>
        public static string? LastHostname()
        {
            var multiplayer = Multiplayer();
            return multiplayer?.GetType().GetProperty("LastHostname", All)?.GetValue(multiplayer) as string;
        }

        private static object? Multiplayer() =>
            AccessTools.TypeByName("Assets.Services.Multiplayer")?.GetProperty("Z", All)?.GetValue(null);

        private static Action<string, ushort>? MakeConnect()
        {
            var type = AccessTools.TypeByName("Assets.Services.Multiplayer");
            var connect = type == null ? null : AccessTools.Method(type, "Connect");
            var toPorts = AccessTools.Method(typeof(PlayFabApi), "ToPortList");
            if (connect == null || toPorts == null) { return null; }
            return (host, port) =>
            {
                var ports = toPorts.Invoke(null, new object[] { Convert.ToInt32(port), Convert.ToInt32(port) });
                connect.Invoke(Multiplayer(), new[] { host, ports, LegionTD2ServerType.GameServer });
            };
        }

        private static Action? MakeClose()
        {
            var close = AccessTools.TypeByName("DarkRift1.DarkRiftServer")?.GetMethod("Close", new[] { typeof(bool) });
            if (close == null) { return null; }
            return () => close.Invoke(null, new object[] { false });
        }
    }

    /// <summary>True when the client's current game server is this running host.</summary>
    public static bool ServesTheClient() => Active?.Serves(Client.LastHostname()) == true;
}
