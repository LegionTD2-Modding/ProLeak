using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using ProLeak.Core.Leak;
using ProLeak.Core.Text;

namespace ProLeak.Core.Streaming;

/// <summary>What the stream shares: the game events, the log lines, the world (its rate a second, 0 when off).</summary>
public sealed class StreamShares
{
    public StreamShares(bool events, bool log, int world)
    {
        Events = events;
        Log = log;
        World = world < 0 ? 0 : world;
    }

    public bool Events { get; }
    public bool Log { get; }
    public int World { get; }

    internal Dictionary<string, object?> ToMap() => new() { ["events"] = Events, ["log"] = Log, ["world"] = World };
}

public sealed class StreamOptions
{
    public const int DefaultPort = 47600;

    /// <summary>The port on 127.0.0.1; 0 picks a free one.</summary>
    public int Port { get; set; } = DefaultPort;
    /// <summary>Browser origins allowed besides none.</summary>
    public IReadOnlyCollection<string> Origins { get; set; } = Array.Empty<string>();
    /// <summary>The token clients must present: 32 lowercase hex characters (see <see cref="StreamServer.NewToken"/>).</summary>
    public string Token { get; set; } = "";
    /// <summary>Where <c>{port, token}</c> is written while the server listens.</summary>
    public string TokenFile { get; set; } = "";
    /// <summary>The events the stream can share.</summary>
    public IReadOnlyList<string> Events { get; set; } = Array.Empty<string>();
    /// <summary>What the stream shares when it starts.</summary>
    public StreamShares Shares { get; set; } = new(true, false, 0);
    public string Version { get; set; } = "";
    public int MaxClients { get; set; } = 8;
    public int MaxPending { get; set; } = 16;
    public int QueueLimit { get; set; } = 1024;
    public int MaxFrameBytes { get; set; } = 64 * 1024;
    public TimeSpan HandshakeTimeout { get; set; } = TimeSpan.FromSeconds(5);
    /// <summary>A client that accepts no data for this long is disconnected.</summary>
    public TimeSpan Stall { get; set; } = TimeSpan.FromSeconds(10);
    public Action<string> Log { get; set; } = _ => { };
}

/// <summary>
/// The leak stream: a WebSocket server on 127.0.0.1 that sends every client the records of a
/// <see cref="LeakRing"/> that its <see cref="StreamShares"/> share. Clients make no requests. The
/// game thread reads <see cref="Wants"/>, <see cref="WantsLog"/> and <see cref="WantsWorld"/>, and
/// writes to the ring.
/// </summary>
public sealed class StreamServer
{
    internal sealed class Client
    {
        public Client(TcpClient tcp, NetworkStream stream, int queueLimit)
        {
            Tcp = tcp;
            Stream = stream;
            Queue = new ClientQueue(queueLimit);
            Name = tcp.Client?.RemoteEndPoint?.ToString() ?? "client";
        }

        public TcpClient Tcp { get; }
        public NetworkStream Stream { get; }
        public ClientQueue Queue { get; }
        private int _closed;
        public bool Closed => Volatile.Read(ref _closed) != 0;
        /// <summary>True for the one caller that closes the client.</summary>
        public bool MarkClosed() => Interlocked.Exchange(ref _closed, 1) == 0;
        /// <summary>The client's address, read while the socket is open: a closed one throws.</summary>
        public string Name { get; }
    }

    private readonly StreamOptions _opt;
    private readonly LeakRing _ring;
    private readonly object _lock = new();
    private readonly List<Client> _clients = new();
    private readonly HashSet<TcpClient> _handshaking = new();
    private readonly object _recompute = new();
    private TcpListener? _listener;
    private Thread? _accept;
    private Thread? _drain;
    private volatile bool _running;
    private volatile StreamShares _shares;
    private readonly HashSet<string> _events;
    private volatile bool _anyClient;
    private int _fullRequested;
    private volatile string _token = "";
    private int _pending;

    public StreamServer(StreamOptions options, LeakRing ring)
    {
        _opt = options;
        _ring = ring;
        _shares = options.Shares;
        _events = new HashSet<string>(options.Events, StringComparer.Ordinal);
    }

    public int Port { get; private set; }

    public StreamOptions Options => _opt;

    public int Clients
    {
        get
        {
            lock (_lock) { return _clients.Count; }
        }
    }

    public bool Running => _running;

    /// <summary>Accepted connections whose handshake has not finished.</summary>
    internal int Handshaking
    {
        get
        {
            lock (_lock) { return _handshaking.Count; }
        }
    }

    /// <summary>What the stream shares now.</summary>
    public StreamShares Shares => _shares;

    /// <summary>True when the stream shares events, <paramref name="eventName"/> is one of them, and a client is connected. Any thread, lock free.</summary>
    public bool Wants(string eventName) => _running && _anyClient && _shares.Events && _events.Contains(eventName);

    /// <summary>True when the stream shares the log and a client is connected.</summary>
    public bool WantsLog => _running && _anyClient && _shares.Log;

    /// <summary>True when the stream shares the world and a client is connected.</summary>
    public bool WantsWorld => _running && _anyClient && _shares.World > 0;

    /// <summary>
    /// True once after a client connected or lost world messages: the next world record must hold
    /// the whole world. Any thread.
    /// </summary>
    public bool TakeFullRequest() => Interlocked.Exchange(ref _fullRequested, 0) != 0;

    /// <summary>
    /// Changes what the stream shares and tells every client. Turning the world off ends it for
    /// them (<c>world.end</c>); turning it on makes the next world record whole.
    /// </summary>
    public void SetShares(StreamShares shares)
    {
        var before = _shares;
        _shares = shares;
        if (shares.World > 0) { Interlocked.Exchange(ref _fullRequested, 1); }
        var frames = new List<byte[]> { Frames.Text(Json.Write(new Dictionary<string, object?> { ["type"] = "shares", ["shares"] = shares.ToMap() })) };
        if (before.World > 0 && shares.World == 0)
        {
            frames.Add(Frames.Text(Json.Write(new Dictionary<string, object?> { ["type"] = "world.end", ["time"] = Now() })));
        }
        List<Client> all;
        lock (_lock) { all = _clients.ToList(); }
        foreach (var c in all)
        {
            foreach (var f in frames) { c.Queue.Add(f); }
        }
    }

    /// <summary>The stream's time stamp for now (UTC, milliseconds).</summary>
    public static string Now() => Time(DateTime.UtcNow.Ticks);

    /// <summary>Starts listening; null on success, else why not.</summary>
    public string? Start()
    {
        if (_running) { return null; }
        if (!ValidToken(_opt.Token)) { return "stream: the token must be 32 hex characters"; }
        var listener = new TcpListener(IPAddress.Loopback, _opt.Port);
        try
        {
            listener.Start();
        }
        catch (SocketException e)
        {
            return $"stream: port {_opt.Port} is in use ({e.Message})";
        }
        _listener = listener;
        Port = (listener.LocalEndpoint as IPEndPoint)?.Port ?? _opt.Port;
        _token = _opt.Token;
        try
        {
            WriteTokenFile();
        }
        catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
        {
            listener.Stop();
            return $"stream: cannot write {_opt.TokenFile} ({e.Message})";
        }
        _running = true;
        _accept = new Thread(AcceptLoop) { IsBackground = true, Name = "ProLeak stream accept" };
        _drain = new Thread(DrainLoop) { IsBackground = true, Name = "ProLeak stream drain" };
        _accept.Start();
        _drain.Start();
        _opt.Log($"stream: listening on 127.0.0.1:{Port}");
        return null;
    }

    /// <summary>Closes every client, stops listening and deletes the token file.</summary>
    public void Stop()
    {
        if (!_running) { return; }
        _running = false;
        _listener?.Stop();
        List<Client> all;
        List<TcpClient> pending;
        lock (_lock)
        {
            all = _clients.ToList();
            pending = _handshaking.ToList();
        }
        // Shut the sockets down without writing: a write could block the calling (main) thread.
        foreach (var c in all) { Close(c); }
        foreach (var tcp in pending) { tcp.Close(); }
        _accept?.Join(2000);
        _drain?.Join(2000);
        lock (_lock) { _clients.Clear(); }
        Recompute();
        try
        {
            if (File.Exists(_opt.TokenFile)) { File.Delete(_opt.TokenFile); }
        }
        catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
        {
            _opt.Log($"stream: cannot delete {_opt.TokenFile} ({e.Message})");
        }
        _opt.Log("stream: stopped");
    }

    public static bool ValidToken(string? token) =>
        token != null && token.Length == 32 && token.All(c => (c >= '0' && c <= '9') || (c >= 'a' && c <= 'f'));

    /// <summary>
    /// Replaces the token: the token file is rewritten and every connected client, which proved the
    /// old token, is disconnected. Null, or why the token was refused.
    /// </summary>
    public string? SetToken(string token)
    {
        if (!ValidToken(token)) { return "stream: the token must be 32 hex characters"; }
        _opt.Token = token;
        if (!_running) { return null; }
        _token = token;
        try
        {
            WriteTokenFile();
        }
        catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
        {
            _opt.Log($"stream: cannot write {_opt.TokenFile} ({e.Message})");
        }
        List<Client> all;
        lock (_lock) { all = _clients.ToList(); }
        foreach (var c in all) { Close(c); }
        return null;
    }

    /// <summary>A fresh token: 128 random bits as 32 hex characters.</summary>
    public static string NewToken()
    {
        var bytes = new byte[16];
        using (var rng = RandomNumberGenerator.Create()) { rng.GetBytes(bytes); }
        return string.Concat(bytes.Select(b => b.ToString("x2", CultureInfo.InvariantCulture)));
    }

    private void WriteTokenFile()
    {
        var dir = Path.GetDirectoryName(_opt.TokenFile);
        if (!string.IsNullOrEmpty(dir)) { Directory.CreateDirectory(dir); }
        var tmp = _opt.TokenFile + ".tmp";
        if (File.Exists(tmp)) { File.Delete(tmp); }
        try
        {
            // CreateNew: a file planted at this path between the delete and the write is refused.
            using (var file = new FileStream(tmp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            using (var writer = new StreamWriter(file, new UTF8Encoding(false)))
            {
                writer.Write(Json.Write(new Dictionary<string, object?> { ["port"] = Port, ["token"] = _token }));
            }
            if (File.Exists(_opt.TokenFile)) { File.Delete(_opt.TokenFile); }
            File.Move(tmp, _opt.TokenFile);
        }
        catch (Exception) when (File.Exists(tmp))
        {
            File.Delete(tmp);                    // never leave the live token behind
            throw;
        }
    }

    private void AcceptLoop()
    {
        while (_running)
        {
            TcpClient tcp;
            try
            {
                tcp = _listener!.AcceptTcpClient();
            }
            catch (Exception e) when (e is SocketException || e is ObjectDisposedException || e is InvalidOperationException)
            {
                break;
            }
            if (Interlocked.Increment(ref _pending) > _opt.MaxPending)
            {
                Interlocked.Decrement(ref _pending);
                tcp.Close();
                continue;
            }
            new Thread(() => Serve(tcp)) { IsBackground = true, Name = "ProLeak stream client" }.Start();
        }
    }

    private void Serve(TcpClient tcp)
    {
        Client? client = null;
        // Stop, or a new token, can close the connection from another thread at any point below.
        // Closing a TcpClient drops its socket, so the options go on the socket itself, whose
        // members then throw ObjectDisposedException.
        Socket socket;
        lock (_lock)
        {
            if (!_running)
            {
                tcp.Close();
                Interlocked.Decrement(ref _pending);
                return;
            }
            socket = tcp.Client;
            _handshaking.Add(tcp);
        }
        try
        {
            var stream = tcp.GetStream();
            var request = ReadRequest(socket, stream);
            var refusal = request == null ? Handshake.Refuse(400, "Bad Request") : Admit(request);
            if (refusal != null)
            {
                Write(stream, Encoding.ASCII.GetBytes(refusal));
                tcp.Close();
                return;
            }
            client = new Client(tcp, stream, _opt.QueueLimit);
            lock (_lock)
            {
                if (!_running || _clients.Count >= _opt.MaxClients)
                {
                    Write(stream, Encoding.ASCII.GetBytes(Handshake.Refuse(503, "Service Unavailable")));
                    tcp.Close();
                    return;
                }
                _clients.Add(client);
            }
            Write(stream, Encoding.ASCII.GetBytes(Handshake.Accept(request!.Key)));
            socket.ReceiveTimeout = 0;
            socket.SendTimeout = Convert.ToInt32(_opt.Stall.TotalMilliseconds);
            var shares = _shares;
            client.Queue.Add(Json.Write(new Dictionary<string, object?>
            {
                ["type"] = "hello", ["protocol"] = 2, ["proleak"] = _opt.Version, ["shares"] = shares.ToMap(),
                ["events"] = shares.Events ? _opt.Events.ToList() : new List<string>(),
            }));
            Interlocked.Exchange(ref _fullRequested, 1);
            Recompute();
            var c = client;
            new Thread(() => WriteLoop(c)) { IsBackground = true, Name = "ProLeak stream writer" }.Start();
        }
        catch (Exception e) when (e is IOException || e is SocketException || e is ObjectDisposedException || e is InvalidOperationException)
        {
            if (client != null) { Close(client); }
            else { tcp.Close(); }
            return;
        }
        finally
        {
            lock (_lock) { _handshaking.Remove(tcp); }
            Interlocked.Decrement(ref _pending);
        }
        ReadLoop(client);
    }

    // The whole request must arrive within the handshake deadline, however slowly it trickles.
    // It is read a byte at a time, so a frame sent right behind it stays in the stream.
    private HandshakeRequest? ReadRequest(Socket socket, NetworkStream stream)
    {
        var watch = Stopwatch.StartNew();
        var buffer = new byte[Handshake.MaxRequestBytes];
        var length = 0;
        while (length < buffer.Length)
        {
            var left = _opt.HandshakeTimeout - watch.Elapsed;
            if (left <= TimeSpan.Zero) { return null; }
            socket.ReceiveTimeout = Math.Max(1, Convert.ToInt32(left.TotalMilliseconds));
            int n;
            try
            {
                n = stream.Read(buffer, length, 1);
            }
            catch (IOException)
            {
                return null;
            }
            if (n <= 0) { return null; }
            length++;
            if (length >= 4 && buffer[length - 4] == '\r' && buffer[length - 3] == '\n' && buffer[length - 2] == '\r' && buffer[length - 1] == '\n')
            {
                var (request, _) = Handshake.Parse(Encoding.ASCII.GetString(buffer, 0, length));
                return request;
            }
        }
        return null;
    }

    private string? Admit(HandshakeRequest request)
    {
        if (request.Token == null || !SameToken(request.Token, _token)) { return Handshake.Refuse(403, "Forbidden"); }
        if (request.Origin != null && !_opt.Origins.Contains(request.Origin)) { return Handshake.Refuse(403, "Forbidden"); }
        return null;
    }

    private static bool SameToken(string given, string expected)
    {
        if (given.Length != expected.Length) { return false; }
        var diff = 0;
        for (var i = 0; i < given.Length; i++) { diff |= given[i] ^ expected[i]; }
        return diff == 0;
    }

    private void ReadLoop(Client client)
    {
        while (!client.Closed && _running)
        {
            var (frame, error) = ReadFrame(client.Stream, _opt.MaxFrameBytes);
            if (error == Frames.Closed) { break; }
            if (frame == null)
            {
                // The writer sends the error, then the close frame, then hangs up.
                Error(client, error ?? "bad frame");
                client.Queue.AddClose();
                return;
            }
            switch (frame.Opcode)
            {
                case Opcode.Text:
                    Error(client, "the stream takes no requests");
                    break;
                case Opcode.Ping:
                    client.Queue.AddPong(frame.Payload);
                    break;
                case Opcode.Close:
                    client.Queue.AddClose();
                    return;
            }
        }
        Close(client);
    }

    // Another thread can close the connection at any point of a read. A stream closed between the
    // read's own checks throws InvalidOperationException.
    internal static (Frame? Frame, string? Error) ReadFrame(NetworkStream stream, int maxPayload)
    {
        try
        {
            return Frames.Read(stream, maxPayload);
        }
        catch (Exception e) when (e is IOException || e is ObjectDisposedException || e is InvalidOperationException)
        {
            return (null, Frames.Closed);
        }
    }

    private static void Error(Client client, string message) =>
        client.Queue.Add(Json.Write(new Dictionary<string, object?> { ["type"] = "error", ["message"] = message }));

    private void WriteLoop(Client client)
    {
        while (!client.Closed)
        {
            if (!client.Queue.TryTake(out var frame))
            {
                client.Queue.Wait(200);
                continue;
            }
            try
            {
                Write(client.Stream, frame);
                if (frame[0] == 0x88)
                {
                    Close(client);
                    return;
                }
            }
            catch (IOException e) when (e.InnerException is SocketException { SocketErrorCode: SocketError.TimedOut } || e.InnerException is SocketException { SocketErrorCode: SocketError.WouldBlock })
            {
                _opt.Log($"stream: {client.Name} stopped reading for {_opt.Stall.TotalSeconds} s; disconnected");
                Close(client);
                return;
            }
            catch (Exception e) when (e is IOException || e is ObjectDisposedException || e is InvalidOperationException)
            {
                Close(client);
                return;
            }
        }
    }

    private static void Write(NetworkStream stream, byte[] bytes) => stream.Write(bytes, 0, bytes.Length);

    private void Close(Client client)
    {
        if (!client.MarkClosed()) { return; }
        try
        {
            client.Tcp.Client?.Shutdown(SocketShutdown.Both);
        }
        catch (Exception e) when (e is SocketException || e is ObjectDisposedException)
        {
            // already gone
        }
        client.Tcp.Close();
        lock (_lock) { _clients.Remove(client); }
        Recompute();
    }

    // Serialised, so a slower computation from an older state never overwrites a newer one.
    private void Recompute()
    {
        lock (_recompute)
        {
            lock (_lock) { _anyClient = _clients.Any(c => !c.Closed); }
        }
    }

    private void DrainLoop()
    {
        long seenDropped = _ring.Dropped;
        while (_running)
        {
            var dropped = _ring.Dropped;
            List<Client> all;
            lock (_lock) { all = _clients.ToList(); }
            if (dropped > seenDropped)
            {
                foreach (var c in all) { c.Queue.AddDropped(dropped - seenDropped); }
                seenDropped = dropped;
                Interlocked.Exchange(ref _fullRequested, 1);       // a world update may be among the lost
            }
            var any = false;
            var shares = _shares;
            while (_ring.TryRead(out var record))
            {
                any = true;
                var text = record.Channel switch
                {
                    "log" => shares.Log ? LogJson(record) : null,
                    "world" => shares.World > 0 && record.Fields.TryGetValue("json", out var json) ? json as string : null,
                    _ => shares.Events ? EventJson(record) : null,
                };
                if (text == null) { continue; }
                var frame = Frames.Text(text);
                var world = record.Channel == "world";
                foreach (var c in all.Where(c => !c.Closed))
                {
                    if (world ? !c.Queue.AddWorld(frame) : !c.Queue.Add(frame))
                    {
                        if (world) { Interlocked.Exchange(ref _fullRequested, 1); }
                    }
                }
            }
            if (!any) { Thread.Sleep(5); }
        }
    }

    private static string Time(long ticks) =>
        new DateTime(ticks, DateTimeKind.Utc).ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'", CultureInfo.InvariantCulture);

    private static string EventJson(LeakRecord r) => Json.Write(new Dictionary<string, object?>
    {
        ["type"] = "event", ["name"] = r.Name, ["phase"] = r.Phase, ["cancelled"] = r.Cancelled,
        ["frame"] = r.Frame, ["time"] = Time(r.UtcTicks), ["fields"] = r.Fields,
    });

    private static string LogJson(LeakRecord r) => Json.Write(new Dictionary<string, object?>
    {
        ["type"] = "log", ["time"] = Time(r.UtcTicks), ["level"] = r.Phase, ["source"] = r.Name,
        ["message"] = r.Fields.TryGetValue("message", out var m) ? m : "",
    });
}
