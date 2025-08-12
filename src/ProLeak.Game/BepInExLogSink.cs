using System.Collections.Concurrent;
using BepInEx.Logging;
using ProLeak.Core.Logging;
using BepLevel = BepInEx.Logging.LogLevel;
using CoreLevel = ProLeak.Core.Logging.LogLevel;

namespace ProLeak.Game;

/// <summary>Writes each source to its own BepInEx log source, named ProLeak/&lt;source&gt;.</summary>
internal sealed class BepInExLogSink : ILogSink
{
    private readonly ConcurrentDictionary<string, ManualLogSource> _sources = new();

    public void Write(in LogRecord r)
    {
        var source = _sources.GetOrAdd(r.Source, s => Logger.CreateLogSource("ProLeak/" + s));
        var level = r.Level switch
        {
            CoreLevel.Debug => BepLevel.Debug,
            CoreLevel.Info => BepLevel.Info,
            CoreLevel.Warning => BepLevel.Warning,
            _ => BepLevel.Error,
        };
        source.Log(level, r.Message);
    }
}
