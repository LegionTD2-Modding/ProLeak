using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using ProLeak.Core.Leak;
using ProLeak.Core.Streaming;
using ProLeak.Core.Text;
using Xunit;

namespace ProLeak.Core.Tests;

public class StreamServerTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "proleak-stream-" + Guid.NewGuid().ToString("N"));
    private readonly LeakRing _ring = new(4096);
    private readonly StreamServer _server;
    private readonly List<string> _log = new();
    private static readonly string Token0 = StreamServer.NewToken();

    // How long a test waits for what it expects before it fails. A passing test never waits this
    // long, so it can be generous enough for a loaded machine.
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(30);

    public StreamServerTests()
    {
        Directory.CreateDirectory(_dir);
        _server = new StreamServer(new StreamOptions
        {
            Port = 0,
            Origins = new[] { "null" },
            TokenFile = Path.Combine(_dir, "stream.json"),
            Events = new[] { "wave.started", "unit.built", "unit.died" },
            Version = "0.1.0",
            Token = Token0,
            MaxClients = 2,
            Log = m => { lock (_log) { _log.Add(m); } },
        }, _ring);
        Assert.Null(_server.Start());
    }

    public void Dispose()
    {
        _server.Stop();
        Directory.Delete(_dir, true);
    }

    private (int Port, string Token) Discover()
    {
        var obj = Assert.IsAssignableFrom<IReadOnlyDictionary<string, object?>>(JsonTree.Parse(File.ReadAllText(Path.Combine(_dir, "stream.json"))));
        return (int.Parse(Assert.IsType<string>(obj["port"])), Assert.IsType<string>(obj["token"]));
    }

    private static string RawHandshake(int port, string path, string? origin = null)
    {
        using var tcp = new TcpClient("127.0.0.1", port);
        var s = tcp.GetStream();
        var req = $"GET {path} HTTP/1.1\r\nHost: x\r\nUpgrade: websocket\r\nConnection: Upgrade\r\nSec-WebSocket-Key: dGhlIHNhbXBsZSBub25jZQ==\r\nSec-WebSocket-Version: 13\r\n" +
                  (origin == null ? "" : $"Origin: {origin}\r\n") + "\r\n";
        var bytes = Encoding.ASCII.GetBytes(req);
        s.Write(bytes, 0, bytes.Length);
        var buffer = new byte[1024];
        s.ReadTimeout = Convert.ToInt32(Patience.TotalMilliseconds);
        var n = s.Read(buffer, 0, buffer.Length);
        return Encoding.ASCII.GetString(buffer, 0, n).Split('\r')[0];
    }

    private async Task<ClientWebSocket> Connect(string? origin = null)
    {
        var (port, token) = Discover();
        var ws = new ClientWebSocket();
        if (origin != null) { ws.Options.SetRequestHeader("Origin", origin); }
        await ws.ConnectAsync(new Uri($"ws://127.0.0.1:{port}/?token={token}"), CancellationToken.None);
        return ws;
    }

    private static async Task<string> Receive(ClientWebSocket ws)
    {
        using var cts = new CancellationTokenSource(Patience);
        var buffer = new byte[1 << 20];
        var r = await ws.ReceiveAsync(buffer, cts.Token);
        return Encoding.UTF8.GetString(buffer, 0, r.Count);
    }

    private static Task Send(ClientWebSocket ws, string text) =>
        ws.SendAsync(Encoding.UTF8.GetBytes(text), WebSocketMessageType.Text, true, CancellationToken.None);

    private void Emit(string name, int n = 1)
    {
        for (var i = 0; i < n; i++)
        {
            if (_server.Wants(name))
            {
                _ring.Write(new LeakRecord("event", name, "post", false, new Dictionary<string, object?> { ["unit"] = i }, DateTime.UtcNow.Ticks, 5, 0));
            }
        }
    }

    [Fact]
    public void TheTokenFileNamesThePortAndTheGivenToken()
    {
        var (port, token) = Discover();
        Assert.Equal(_server.Port, port);
        Assert.Equal(Token0, token);
    }

    [Fact]
    public void AServerWithoutAProperTokenDoesNotStart()
    {
        var bad = Extra("bad.json");
        bad.Options.Token = "short";
        Assert.Contains("token", bad.Start());
        Assert.False(bad.Running);
        Assert.False(File.Exists(Path.Combine(_dir, "bad.json")));
        Assert.Contains("token", _server.SetToken("nope"));
        Assert.Equal(Token0, Discover().Token);
    }

    [Fact]
    public void NewTokensAreRandomHex()
    {
        var a = StreamServer.NewToken();
        Assert.Matches("^[0-9a-f]{32}$", a);
        Assert.NotEqual(a, StreamServer.NewToken());
    }

    [Fact]
    public async Task ANewTokenCutsTheOldClientsAndRefusesTheOldToken()
    {
        using var ws = await Connect();
        await Receive(ws);
        var (port, old) = Discover();
        var renewed = StreamServer.NewToken();
        Assert.Null(_server.SetToken(renewed));
        await WaitFor(() => _server.Clients == 0);
        Assert.Equal(renewed, Discover().Token);
        Assert.Equal("HTTP/1.1 403 Forbidden", RawHandshake(port, "/?token=" + old));
        Assert.Equal("HTTP/1.1 101 Switching Protocols", RawHandshake(port, "/?token=" + renewed));
    }

    [Fact]
    public void AWrongOrMissingTokenIsRefused()
    {
        var (port, token) = Discover();
        Assert.Equal("HTTP/1.1 403 Forbidden", RawHandshake(port, "/?token=" + new string('0', 32)));
        Assert.Equal("HTTP/1.1 403 Forbidden", RawHandshake(port, "/"));
        Assert.Equal("HTTP/1.1 101 Switching Protocols", RawHandshake(port, "/?token=" + token));
    }

    [Fact]
    public void AnUnlistedOriginIsRefusedAndAListedOneAccepted()
    {
        var (port, token) = Discover();
        Assert.Equal("HTTP/1.1 403 Forbidden", RawHandshake(port, "/?token=" + token, "https://evil.example"));
        Assert.Equal("HTTP/1.1 101 Switching Protocols", RawHandshake(port, "/?token=" + token, "null"));
    }

    [Fact]
    public async Task HelloSaysWhatIsSharedThenEveryEventFollows()
    {
        Assert.False(_server.Wants("unit.built"));                       // nothing reaches the ring without a client
        using var ws = await Connect();
        var hello = await Receive(ws);
        Assert.Contains("\"type\":\"hello\"", hello);
        Assert.Contains("\"protocol\":2", hello);
        Assert.Contains("\"shares\":{\"events\":true,\"log\":false,\"world\":0}", hello);
        Assert.Contains("\"unit.built\"", hello);
        await WaitFor(() => _server.Wants("unit.built"));
        Assert.True(_server.Wants("wave.started"));
        Assert.False(_server.Wants("net.in.unknown"));                    // only the events the stream can share
        Emit("wave.started");
        Emit("unit.built");
        Assert.Contains("\"name\":\"wave.started\"", await Receive(ws));
        var msg = await Receive(ws);
        Assert.Contains("\"type\":\"event\"", msg);
        Assert.Contains("\"name\":\"unit.built\"", msg);
        Assert.Contains("\"fields\":{\"unit\":0}", msg);
    }

    [Fact]
    public async Task EventsAreNotSentOnceTheyAreNoLongerShared()
    {
        using var ws = await Connect();
        await Receive(ws);
        await WaitFor(() => _server.Wants("unit.built"));
        _server.SetShares(new StreamShares(false, true, 0));
        Assert.Contains("\"type\":\"shares\",\"shares\":{\"events\":false,\"log\":true,\"world\":0}", await Receive(ws));
        Assert.False(_server.Wants("unit.built"));
        _ring.Write(new LeakRecord("event", "unit.built", "post", false, new Dictionary<string, object?>(), DateTime.UtcNow.Ticks, 1, 0));
        _ring.Write(new LeakRecord("log", "core", "info", false, new Dictionary<string, object?> { ["message"] = "after" }, DateTime.UtcNow.Ticks, 1, 0));
        Assert.Contains("\"message\":\"after\"", await Receive(ws));      // the event written before the change is not sent
    }

    [Fact]
    public async Task ChangedSharesReachEveryClient()
    {
        using var a = await Connect();
        using var b = await Connect();
        await Receive(a);
        await Receive(b);
        _server.SetShares(new StreamShares(true, false, 15));
        Assert.Contains("\"world\":15", await Receive(a));
        Assert.Contains("\"world\":15", await Receive(b));
        Assert.Equal(15, _server.Shares.World);
    }

    [Fact]
    public async Task ANewClientAsksForAWholeWorld()
    {
        _server.SetShares(new StreamShares(true, false, 10));
        _server.TakeFullRequest();
        Assert.False(_server.TakeFullRequest());
        using var ws = await Connect();
        await Receive(ws);
        await WaitFor(() => _server.WantsWorld);
        Assert.True(_server.TakeFullRequest());
        Assert.False(_server.TakeFullRequest());
    }

    [Fact]
    public async Task WorldRecordsGoToEveryClientWhileTheWorldIsShared()
    {
        using var a = await Connect();
        using var b = await Connect();
        await Receive(a);
        await Receive(b);
        Assert.False(_server.WantsWorld);
        World("{\"type\":\"world.update\",\"n\":1}");
        Emit("wave.started");                                                // drained in order: the world record went first
        Assert.Contains("wave.started", await Receive(a));
        Assert.Contains("wave.started", await Receive(b));
        _server.SetShares(new StreamShares(true, false, 10));
        await Receive(a);
        await Receive(b);
        Assert.True(_server.WantsWorld);
        World("{\"type\":\"world.update\",\"n\":2}");
        Assert.Equal("{\"type\":\"world.update\",\"n\":2}", await Receive(a));
        Assert.Equal("{\"type\":\"world.update\",\"n\":2}", await Receive(b));
    }

    [Fact]
    public async Task TurningTheWorldOffEndsIt()
    {
        _server.SetShares(new StreamShares(true, false, 10));
        using var ws = await Connect();
        Assert.Contains("\"world\":10", await Receive(ws));
        _server.SetShares(new StreamShares(true, false, 0));
        Assert.Contains("\"world\":0", await Receive(ws));
        Assert.Contains("\"type\":\"world.end\"", await Receive(ws));
        Assert.False(_server.WantsWorld);
    }

    private void World(string json) =>
        _ring.Write(new LeakRecord("world", "world", "post", false, new Dictionary<string, object?> { ["json"] = json }, DateTime.UtcNow.Ticks, 1, 0));

    [Fact]
    public async Task AnEventNoPluginHandlesStillReachesTheStream()
    {
        var registry = new ProLeak.Core.Events.EventRegistry();
        registry.Register(new ProLeak.Core.Events.EventSpec("unit.built", ProLeak.Core.Events.EventOrigin.Curated, new[]
        {
            new ProLeak.Core.Events.FieldSpec("unit", ProLeak.Core.Events.FieldType.Integer, typeof(int)),
        }, cancellable: false, postOnly: true));
        var bus = new ProLeak.Core.Events.EventBus(registry, ProLeak.Core.Gating.Gate.From(new FixedConnection()), new NoFaults(), _ => 0);
        LeakTap.Attach(bus, _ring, _server.Wants);
        Assert.False(bus.HasHandlers("unit.built", ProLeak.Core.Events.Phase.Post));
        using var ws = await Connect();
        await Receive(ws);
        await WaitFor(() => bus.HasHandlers("unit.built", ProLeak.Core.Events.Phase.Post));
        bus.Post("unit.built", new ProLeak.Core.Events.DictionaryPayload(new Dictionary<string, object?> { ["unit"] = 6 }), 9);
        var msg = await Receive(ws);
        Assert.Contains("\"name\":\"unit.built\"", msg);
        Assert.Contains("\"fields\":{\"unit\":6}", msg);
    }

    private sealed class FixedConnection : ProLeak.Core.Gating.IConnectionSource
    {
        public ProLeak.Core.Gating.ConnectionSnapshot Current => ProLeak.Core.Gating.ConnectionSnapshot.Menu;
    }

    private sealed class NoFaults : ProLeak.Core.Events.IHandlerFaults
    {
        public void OnHandlerException(string owner, string eventName, Exception error) { }
    }

    [Fact]
    public async Task ARequestIsRefusedAndTheConnectionStays()
    {
        using var ws = await Connect();
        await Receive(ws);
        await Send(ws, "{\"type\": \"subscribe\", \"events\": [\"unit.built\"]}");
        Assert.Contains("the stream takes no requests", await Receive(ws));
        Assert.Equal(WebSocketState.Open, ws.State);
        Emit("unit.built");
        Assert.Contains("\"name\":\"unit.built\"", await Receive(ws));
    }

    [Fact]
    public async Task ALogLineGoesOutOnlyWhenTheLogIsShared()
    {
        using var ws = await Connect();
        await Receive(ws);
        Assert.False(_server.WantsLog);
        _server.SetShares(new StreamShares(true, true, 0));
        await Receive(ws);
        await WaitFor(() => _server.WantsLog);
        _ring.Write(new LeakRecord("log", "kidev.unit-tags", "info", false, new Dictionary<string, object?> { ["message"] = "hi" }, DateTime.UtcNow.Ticks, 1, 0));
        var msg = await Receive(ws);
        Assert.Contains("\"type\":\"log\"", msg);
        Assert.Contains("\"source\":\"kidev.unit-tags\"", msg);
        Assert.Contains("\"message\":\"hi\"", msg);
    }

    [Fact]
    public async Task ClientsBeyondTheLimitAreRefused()
    {
        using var a = await Connect();
        using var b = await Connect();
        await WaitFor(() => _server.Clients == 2);
        var (port, token) = Discover();
        Assert.Equal("HTTP/1.1 503 Service Unavailable", RawHandshake(port, "/?token=" + token));
        await a.CloseAsync(WebSocketCloseStatus.NormalClosure, "", CancellationToken.None);
        await WaitFor(() => _server.Clients == 1);
        using var c = await Connect();
        Assert.Equal(WebSocketState.Open, c.State);
    }

    [Fact]
    public void AHalfHandshakeIsDroppedAfterTheDeadline()
    {
        var server = Extra("half.json", new StreamOptions { HandshakeTimeout = TimeSpan.FromMilliseconds(300) });
        Assert.Null(server.Start());
        try
        {
            using var tcp = new TcpClient("127.0.0.1", server.Port);
            var s = tcp.GetStream();
            var bytes = Encoding.ASCII.GetBytes("GET / HTTP/1.1\r\n");
            s.Write(bytes, 0, bytes.Length);
            s.ReadTimeout = Convert.ToInt32(Patience.TotalMilliseconds);
            var reply = new StringBuilder();
            var buffer = new byte[256];
            int n;
            while ((n = s.Read(buffer, 0, buffer.Length)) > 0) { reply.Append(Encoding.ASCII.GetString(buffer, 0, n)); }
            Assert.StartsWith("HTTP/1.1 400", reply.ToString());       // refused, then the server hung up
        }
        finally
        {
            server.Stop();
        }
    }

    [Fact]
    public async Task AFrameSentWithTheHandshakeIsNotLost()
    {
        var (port, token) = Discover();
        using var tcp = new TcpClient("127.0.0.1", port);
        var s = tcp.GetStream();
        var bytes = Encoding.ASCII.GetBytes($"GET /?token={token} HTTP/1.1\r\nHost: x\r\nUpgrade: websocket\r\nConnection: Upgrade\r\nSec-WebSocket-Key: a2V5a2V5a2V5a2V5a2V5aw==\r\nSec-WebSocket-Version: 13\r\n\r\n")
            .Concat(MaskedText("{\"type\": \"subscribe\"}")).ToArray();
        s.Write(bytes, 0, bytes.Length);                                    // one write: both arrive together
        s.ReadTimeout = Convert.ToInt32(Patience.TotalMilliseconds);
        var seen = new StringBuilder();
        var buffer = new byte[4096];
        while (!seen.ToString().Contains("takes no requests"))
        {
            var n = s.Read(buffer, 0, buffer.Length);
            Assert.True(n > 0);
            seen.Append(Encoding.UTF8.GetString(buffer, 0, n));
        }
    }

    [Fact]
    public async Task AClientThatStopsReadingIsCutOff()
    {
        var ring = new LeakRing(4096);
        var server = Extra("stall.json", new StreamOptions
        {
            Stall = TimeSpan.FromMilliseconds(500),
            Log = m => { lock (_log) { _log.Add(m); } },
        }, ring);
        Assert.Null(server.Start());
        try
        {
            var token = Token(Path.Combine(_dir, "stall.json"));
            using var tcp = new TcpClient { ReceiveBufferSize = 4096 };
            tcp.Connect("127.0.0.1", server.Port);
            var s = tcp.GetStream();
            var req = Encoding.ASCII.GetBytes($"GET /?token={token} HTTP/1.1\r\nHost: x\r\nUpgrade: websocket\r\nConnection: Upgrade\r\nSec-WebSocket-Key: a2V5a2V5a2V5a2V5a2V5aw==\r\nSec-WebSocket-Version: 13\r\n\r\n");
            s.Write(req, 0, req.Length);
            await WaitFor(() => server.Wants("unit.built"));
            var big = new string('x', 60_000);
            var deadline = DateTime.UtcNow + Patience;
            while (server.Clients > 0 && DateTime.UtcNow < deadline)
            {
                ring.Write(new LeakRecord("event", "unit.built", "post", false, new Dictionary<string, object?> { ["pad"] = big }, DateTime.UtcNow.Ticks, 1, 0));
                await Task.Delay(1);
            }
            Assert.Equal(0, server.Clients);
            lock (_log) { Assert.Contains(_log, l => l.Contains("stopped reading")); }
        }
        finally
        {
            server.Stop();
        }
    }

    [Fact]
    public async Task StoppingClosesEveryClientAndRemovesTheTokenFile()
    {
        using var ws = await Connect();
        await Receive(ws);
        _server.Stop();
        Assert.False(File.Exists(Path.Combine(_dir, "stream.json")));
        Assert.Equal(0, _server.Clients);
        var buffer = new byte[64];
        using var cts = new CancellationTokenSource(Patience);
        try
        {
            var r = await ws.ReceiveAsync(buffer, cts.Token);
            Assert.Equal(WebSocketMessageType.Close, r.MessageType);
        }
        catch (WebSocketException)
        {
            // the socket closed without a close frame: also stopped
        }
        Assert.False(_server.Wants("unit.built"));
    }

    [Fact]
    public void ABusyPortIsReportedAndLeavesNoTokenFile()
    {
        var other = new StreamServer(new StreamOptions
        {
            Port = _server.Port, TokenFile = Path.Combine(_dir, "other.json"), Events = new[] { "unit.built" }, Version = "0.1.0",
            Token = StreamServer.NewToken(),
        }, new LeakRing(16));
        Assert.Contains("port", other.Start());
        Assert.False(File.Exists(Path.Combine(_dir, "other.json")));
        other.Stop();
    }

    private StreamServer Extra(string file, StreamOptions? tweak = null, LeakRing? ring = null)
    {
        var o = tweak ?? new StreamOptions();
        o.Port = 0;
        o.TokenFile = Path.Combine(_dir, file);
        o.Events = new[] { "unit.built", "unit.died" };
        o.Version = "0.1.0";
        o.Token = StreamServer.NewToken();
        var server = new StreamServer(o, ring ?? new LeakRing(16));
        return server;
    }

    private static string Token(string file)
    {
        var obj = Assert.IsAssignableFrom<IReadOnlyDictionary<string, object?>>(JsonTree.Parse(File.ReadAllText(file)));
        return Assert.IsType<string>(obj["token"]);
    }

    [Fact]
    public async Task RingLossesAreReportedToEveryClientAndAskForAWholeWorld()
    {
        var ring = new LeakRing(8);
        var server = Extra("lossy.json", null, ring);
        Assert.Null(server.Start());
        try
        {
            var token = Token(Path.Combine(_dir, "lossy.json"));
            async Task<ClientWebSocket> Open()
            {
                var ws = new ClientWebSocket();
                await ws.ConnectAsync(new Uri($"ws://127.0.0.1:{server.Port}/?token={token}"), CancellationToken.None);
                await Receive(ws);
                return ws;
            }
            using var a = await Open();
            using var b = await Open();
            await WaitFor(() => server.Wants("unit.built"));
            server.TakeFullRequest();
            for (var i = 0; i < 20_000; i++)
            {
                ring.Write(new LeakRecord("event", "unit.built", "post", false, new Dictionary<string, object?>(), DateTime.UtcNow.Ticks, 1, 0));
            }
            foreach (var ws in new[] { a, b })
            {
                var seen = new List<string>();
                while (!seen.Any(m => m.Contains("\"dropped\""))) { seen.Add(await Receive(ws)); }
            }
            Assert.True(server.TakeFullRequest());
        }
        finally
        {
            server.Stop();
        }
    }

    [Fact]
    public async Task ABinaryFrameEndsTheConnectionAfterAnError()
    {
        using var ws = await Connect();
        await Receive(ws);
        await ws.SendAsync(new byte[] { 1, 2 }, WebSocketMessageType.Binary, true, CancellationToken.None);
        Assert.Contains("binary frames are not supported", await Receive(ws));
        await WaitFor(() => _server.Clients == 0);
    }

    [Fact]
    public async Task HandshakesBeyondThePendingLimitAreDroppedAtOnce()
    {
        // The handshake deadline is far beyond the read timeout: a second handshake that waited for
        // the first one's slot would time out the read instead of reading the server's hang-up.
        var server = Extra("pending.json", new StreamOptions { MaxPending = 1, HandshakeTimeout = TimeSpan.FromMinutes(10) });
        Assert.Null(server.Start());
        try
        {
            using var first = new TcpClient("127.0.0.1", server.Port);         // holds the only pending slot
            await WaitFor(() => server.Handshaking == 1);
            using var second = new TcpClient("127.0.0.1", server.Port);
            var s = second.GetStream();
            s.ReadTimeout = Convert.ToInt32(Patience.TotalMilliseconds);
            Assert.Equal(0, s.Read(new byte[8], 0, 8));
            first.Close();                                                      // frees the slot
            await WaitFor(() => server.Handshaking == 0);
            Assert.Equal("HTTP/1.1 101 Switching Protocols", RawHandshake(server.Port, "/?token=" + Token(Path.Combine(_dir, "pending.json"))));
        }
        finally
        {
            server.Stop();
        }
    }

    [Fact]
    public async Task StoppingEndsHandshakesInProgress()
    {
        // The handshake deadline is far beyond the read timeout: a stop that waited for it would time
        // out the read instead of ending the connection.
        var server = Extra("slow.json", new StreamOptions { HandshakeTimeout = TimeSpan.FromMinutes(10) });
        Assert.Null(server.Start());
        using var tcp = new TcpClient("127.0.0.1", server.Port);
        var s = tcp.GetStream();
        var bytes = Encoding.ASCII.GetBytes("GET / HTTP/1.1\r\n");
        s.Write(bytes, 0, bytes.Length);
        await WaitFor(() => server.Handshaking == 1);
        server.Stop();
        s.ReadTimeout = Convert.ToInt32(Patience.TotalMilliseconds);
        try
        {
            while (s.Read(new byte[64], 0, 64) > 0) { }
        }
        catch (IOException e) when (e.InnerException is not SocketException { SocketErrorCode: SocketError.TimedOut or SocketError.WouldBlock })
        {
            // reset by the server: also ended
        }
    }

    // The server reads a handshake a byte at a time; a stop closes the connection between two of
    // those reads. A server thread that threw there would end the whole process (the game's too).
    [Fact]
    public void StoppingWhileAHandshakeIsReadEndsItQuietly()
    {
        var partial = Encoding.ASCII.GetBytes("GET / HTTP/1.1\r\nX: " + new string('x', 8000));
        for (var i = 0; i < 50; i++)
        {
            var server = Extra("racing.json", new StreamOptions { HandshakeTimeout = TimeSpan.FromMinutes(10) });
            Assert.Null(server.Start());
            using var tcp = new TcpClient("127.0.0.1", server.Port);
            tcp.GetStream().Write(partial, 0, partial.Length);
            Assert.True(SpinWait.SpinUntil(() => server.Handshaking == 1, Patience));
            server.Stop();
        }
    }

    // A new token closes the clients it cuts, possibly while their server threads still finish
    // admitting them.
    [Fact]
    public void CuttingClientsAsTheyAreAdmittedEndsThemQuietly()
    {
        var (port, token) = Discover();
        for (var i = 0; i < 500; i++)
        {
            Assert.Equal("HTTP/1.1 101 Switching Protocols", RawHandshake(port, "/?token=" + token));
            token = StreamServer.NewToken();
            Assert.Null(_server.SetToken(token));
        }
    }

    // A read that races a close can find the stream open but no longer readable. A write-only
    // stream fails the same check every time.
    [Fact]
    public void AStreamThatStopsBeingReadableEndsTheConnection()
    {
        using var tcp = new TcpClient("127.0.0.1", _server.Port);
        using var stream = new NetworkStream(tcp.Client, FileAccess.Write);
        Assert.Throws<InvalidOperationException>(() => stream.Read(new byte[1], 0, 1));
        var (frame, error) = StreamServer.ReadFrame(stream, 1024);
        Assert.Null(frame);
        Assert.Equal(Frames.Closed, error);
    }

    [Fact]
    public void AnOpenStreamGivesItsFrame()
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        try
        {
            using var sender = new TcpClient();
            sender.Connect(Assert.IsType<IPEndPoint>(listener.LocalEndpoint));
            using var receiver = listener.AcceptTcpClient();
            var bytes = MaskedText("hi");
            sender.GetStream().Write(bytes, 0, bytes.Length);
            var (frame, error) = StreamServer.ReadFrame(receiver.GetStream(), 1024);
            Assert.Null(error);
            Assert.Equal("hi", Encoding.UTF8.GetString(frame!.Payload));
        }
        finally
        {
            listener.Stop();
        }
    }

    // The log names a client that another thread may be closing.
    [Fact]
    public void AClientKeepsItsNameOnceItsSocketIsClosed()
    {
        using var tcp = new TcpClient("127.0.0.1", _server.Port);
        var client = new StreamServer.Client(tcp, tcp.GetStream(), 4);
        var address = tcp.Client.RemoteEndPoint?.ToString();
        tcp.Client.Dispose();
        Assert.Equal(address, client.Name);
    }

    [Fact]
    public void AFailedTokenFileWriteLeavesNoTemporaryFile()
    {
        var path = Path.Combine(_dir, "blocked.json");
        Directory.CreateDirectory(path);                                       // a folder where the file goes
        var server = Extra("blocked.json");
        Assert.Contains("cannot write", server.Start());
        Assert.False(File.Exists(path + ".tmp"));
        Assert.False(server.Running);
    }

    [Fact]
    public async Task WantsFollowsTheClientsUnderChurn()
    {
        // Up to 41 handshakes run at once here: the pending limit (its own tests cover it) stays above that.
        var server = Extra("churn.json", new StreamOptions { MaxClients = 48, MaxPending = 48 });
        Assert.Null(server.Start());
        try
        {
            var token = Token(Path.Combine(_dir, "churn.json"));
            async Task<ClientWebSocket> Open()
            {
                var ws = new ClientWebSocket();
                await ws.ConnectAsync(new Uri($"ws://127.0.0.1:{server.Port}/?token={token}"), CancellationToken.None);
                await Receive(ws);
                return ws;
            }
            var tasks = new List<Task>();
            for (var i = 0; i < 40; i++)
            {
                tasks.Add(Task.Run(async () =>
                {
                    using var brief = await Open();
                    await brief.CloseAsync(WebSocketCloseStatus.NormalClosure, "", CancellationToken.None);
                }));
            }
            await Task.WhenAll(tasks);
            await WaitFor(() => server.Clients == 0);
            await WaitFor(() => !server.Wants("unit.built"));
            using var steady = await Open();
            await WaitFor(() => server.Wants("unit.built"));
        }
        finally
        {
            server.Stop();
        }
    }

    private static byte[] MaskedText(string text)
    {
        var payload = Encoding.UTF8.GetBytes(text);
        var frame = new List<byte> { 0x81, Convert.ToByte(0x80 | payload.Length), 0, 0, 0, 0 };
        frame.AddRange(payload);
        return frame.ToArray();
    }

    private static async Task WaitFor(Func<bool> condition)
    {
        var deadline = DateTime.UtcNow + Patience;
        while (!condition())
        {
            Assert.True(DateTime.UtcNow < deadline, "timed out");
            await Task.Delay(10);
        }
    }
}
