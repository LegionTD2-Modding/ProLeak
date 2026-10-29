using System.Collections.Generic;
using System.IO;
using System.Linq;
using ProLeak.Core.Config;
using ProLeak.Core.Events;
using ProLeak.Core.Leak;
using ProLeak.Core.Logging;
using ProLeak.Core.Streaming;
using ProLeak.Core.Text;
using ProLeak.Core.World;

namespace ProLeak.Python;

/// <summary>
/// Turns the leak stream on and off from the config and the Mods menu, and sets what it shares.
/// The bus and the log write to the ring only while a client is connected and their share is
/// on; <see cref="Tick"/> writes the world at the set rate likewise. Main thread.
/// </summary>
public sealed class StreamControl
{
    private readonly CoreConfig _config;
    private readonly string _configPath;
    private readonly string _tokenFile;
    private readonly EventRegistry _registry;
    private readonly LogHub _log;
    private readonly string _version;
    private readonly LeakRing _ring = new(65536);
    private readonly System.Func<long> _frame;
    private readonly WorldFeed _feed = new();
    private long _nextWorldMs = long.MinValue;
    private StreamServer? _server;
    private string? _error;

    public StreamControl(CoreConfig config, string configPath, string dataDir, EventRegistry registry, EventBus bus, LogHub log,
        System.Func<long> frame, string version)
    {
        _config = config;
        _configPath = configPath;
        _tokenFile = Path.Combine(dataDir, "stream.json");
        _registry = registry;
        _log = log;
        _version = version;
        _frame = frame;
        LeakTap.Attach(bus, _ring, Wants);
        log.AddSink(LeakTap.LogSink(_ring, frame, () => _server?.WantsLog == true));
    }

    /// <summary>True when the stream shares <paramref name="eventName"/> with a connected client.</summary>
    public bool Wants(string eventName) => _server?.Wants(eventName) == true;

    /// <summary>Starts the server when the config asks for it. Null, or why it could not start.</summary>
    public string? StartFromConfig() => _config.Stream ? Start() : null;

    /// <summary>Saves <c>stream:</c> and starts or stops the server. Null, or why it could not start.</summary>
    public string? Set(bool on)
    {
        if (_config.Stream != on)
        {
            _config.Stream = on;
            _config.Save(_configPath);
        }
        if (!on)
        {
            Stop();
            return null;
        }
        return Start();
    }

    /// <summary>
    /// Saves what the stream shares and tells a running stream's clients. <paramref name="rate"/>
    /// is the world's updates a second, 1 to <see cref="CoreConfig.MaxStreamWorldRate"/>.
    /// </summary>
    public void SetShares(bool events, bool log, bool world, int rate)
    {
        if (rate < 1 || rate > CoreConfig.MaxStreamWorldRate)
        {
            throw new System.ArgumentOutOfRangeException(nameof(rate), $"the world rate is 1 to {CoreConfig.MaxStreamWorldRate} a second");
        }
        if (_config.StreamEvents == events && _config.StreamLog == log && _config.StreamWorld == world && _config.StreamWorldRate == rate) { return; }
        _config.StreamEvents = events;
        _config.StreamLog = log;
        _config.StreamWorld = world;
        _config.StreamWorldRate = rate;
        _config.Save(_configPath);
        _server?.SetShares(Shares());
        if (!world) { _feed.Reset(); }
    }

    /// <summary>True while a connected client is sent the world.</summary>
    public bool WatchesWorld => _server?.WantsWorld == true;

    /// <summary>A new game is shown: the next world record holds the whole world.</summary>
    public void ResetWorld() => _feed.Reset();

    /// <summary>
    /// Writes the world to the stream when it is shared with a connected client and its time has
    /// come (<c>stream_world_rate</c> times a second, by <paramref name="nowMs"/>). The world is
    /// read only then. Main thread, each frame.
    /// </summary>
    public void Tick(System.Func<WorldFrame?> world, System.Func<IReadOnlyDictionary<string, IReadOnlyList<float>>> regions, long nowMs)
    {
        var server = _server;
        if (server == null || !server.WantsWorld)
        {
            _feed.Reset();
            _nextWorldMs = long.MinValue;
            return;
        }
        if (nowMs < _nextWorldMs) { return; }
        var period = 1000L / System.Math.Max(1, server.Shares.World);
        _nextWorldMs = _nextWorldMs == long.MinValue || nowMs - _nextWorldMs >= period ? nowMs + period : _nextWorldMs + period;
        var json = _feed.Next(world(), regions, server.TakeFullRequest(), StreamServer.Now());
        if (json == null) { return; }
        _ring.Write(new LeakRecord("world", "world", "post", false, new Dictionary<string, object?> { ["json"] = json },
            System.DateTime.UtcNow.Ticks, _frame(), 0));
    }

    private StreamShares Shares() =>
        new(_config.StreamEvents, _config.StreamLog, _config.StreamWorld ? _config.StreamWorldRate : 0);

    public void Stop()
    {
        _server?.Stop();
        _server = null;
        _error = null;
    }

    /// <summary>
    /// Replaces the token with a fresh one and saves it; a running stream disconnects the clients
    /// that used the old token. Null, or why it failed.
    /// </summary>
    public string? Renew()
    {
        _config.StreamToken = StreamServer.NewToken();
        _config.Save(_configPath);
        return _server?.SetToken(_config.StreamToken);
    }

    // The token lives in the config, so overlays keep working across game starts until it is renewed.
    private string Token()
    {
        if (_config.StreamToken == null)
        {
            _config.StreamToken = StreamServer.NewToken();
            _config.Save(_configPath);
        }
        return _config.StreamToken;
    }

    private string? Start()
    {
        if (_server?.Running == true) { return null; }
        var events = _registry.All.Where(s => s.Origin == EventOrigin.Curated).Select(s => s.Name).OrderBy(n => n, System.StringComparer.Ordinal).ToList();
        var server = new StreamServer(new StreamOptions
        {
            Port = _config.StreamPort,
            Origins = _config.StreamOrigins.ToList(),
            TokenFile = _tokenFile,
            Token = Token(),
            Events = events,
            Shares = Shares(),
            Version = _version,
            Log = m => _log.Log(LogHub.CoreSource, LogLevel.Info, m),
        }, _ring);
        _error = server.Start();
        if (_error != null)
        {
            _log.Log(LogHub.CoreSource, LogLevel.Warning, _error);
            return _error;
        }
        _server = server;
        return null;
    }

    /// <summary>JSON <c>{enabled, running, port, clients, error, events, log, world, rate}</c> for the Mods menu.</summary>
    public string StatusJson() => Json.Write(new Dictionary<string, object?>
    {
        ["enabled"] = _config.Stream,
        ["running"] = _server?.Running == true,
        ["port"] = _config.StreamPort,
        ["clients"] = _server?.Clients ?? 0,
        ["error"] = _error,
        ["events"] = _config.StreamEvents,
        ["log"] = _config.StreamLog,
        ["world"] = _config.StreamWorld,
        ["rate"] = _config.StreamWorldRate,
    });
}
