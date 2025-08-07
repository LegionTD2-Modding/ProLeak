using System;
using System.Collections.Generic;

namespace ProLeak.Core.Logging;

public enum LogLevel { Debug, Info, Warning, Error }

public readonly struct LogRecord
{
    public LogRecord(DateTime utc, string source, LogLevel level, string message)
    {
        Utc = utc;
        Source = source;
        Level = level;
        Message = message;
    }

    public DateTime Utc { get; }
    public string Source { get; }
    public LogLevel Level { get; }
    public string Message { get; }
}

public interface ILogSink
{
    void Write(in LogRecord r);
}

public sealed class LogHub
{
    public const string CoreSource = "core";

    private readonly object _lock = new();
    private ILogSink[] _sinks = Array.Empty<ILogSink>();

    public void AddSink(ILogSink sink)
    {
        lock (_lock)
        {
            var list = new List<ILogSink>(_sinks) { sink };
            _sinks = list.ToArray();
        }
    }

    public void Log(string source, LogLevel level, string message)
    {
        var r = new LogRecord(DateTime.UtcNow, source, level, message);
        foreach (var s in _sinks)
        {
            try { s.Write(r); }
            catch (Exception) { }   // a failing sink must not take the others or the caller down
        }
    }
}
