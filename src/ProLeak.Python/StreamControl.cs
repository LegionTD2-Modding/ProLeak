using System.Collections.Generic;
using System.IO;
using System.Linq;
using ProLeak.Core.Config;
using ProLeak.Core.Events;
using ProLeak.Core.Leak;
using ProLeak.Core.Logging;
using ProLeak.Core.Streaming;
using ProLeak.Core.Text;

namespace ProLeak.Python;

/// <summary>
/// Turns the leak stream on and off from the config and the Mods menu. The bus and the log write
/// to the ring only while a client of a running server wants what they carry. Main thread.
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
        LeakTap.Attach(bus, _ring, Wants);
        log.AddSink(LeakTap.LogSink(_ring, frame, () => _server?.WantsLog == true));
    }

    /// <summary>True when a stream client subscribed to <paramref name="eventName"/>.</summary>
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

    /// <summary>JSON <c>{enabled, running, port, clients, error}</c> for the Mods menu.</summary>
    public string StatusJson() => Json.Write(new Dictionary<string, object?>
    {
        ["enabled"] = _config.Stream,
        ["running"] = _server?.Running == true,
        ["port"] = _config.StreamPort,
        ["clients"] = _server?.Clients ?? 0,
        ["error"] = _error,
    });
}
