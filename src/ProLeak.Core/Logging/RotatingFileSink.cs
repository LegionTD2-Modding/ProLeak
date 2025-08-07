using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

namespace ProLeak.Core.Logging;

public sealed class RotatingFileSink : ILogSink, IDisposable
{
    private readonly string _dir;
    private readonly long _maxBytes;
    private readonly int _keep;
    private readonly object _lock = new();
    private readonly Dictionary<string, StreamWriter> _writers = new(StringComparer.Ordinal);

    public RotatingFileSink(string directory, long maxBytes = 5 * 1024 * 1024, int keep = 3)
    {
        _dir = directory;
        _maxBytes = maxBytes;
        _keep = keep;
        Directory.CreateDirectory(directory);
    }

    public void Write(in LogRecord r)
    {
        var line = $"{r.Utc.ToString("yyyy-MM-dd HH:mm:ss.fff", CultureInfo.InvariantCulture)} {r.Level.ToString().ToUpperInvariant()} {r.Message}";
        lock (_lock)
        {
            var name = SafeName(r.Source);
            var w = Writer(name);
            if (w.BaseStream.Length + line.Length + 2 > _maxBytes && w.BaseStream.Length > 0)
            {
                Rotate(name);
                w = Writer(name);
            }
            w.WriteLine(line);
        }
    }

    public void Flush()
    {
        lock (_lock) { foreach (var w in _writers.Values) { w.Flush(); } }
    }

    public void Dispose()
    {
        lock (_lock)
        {
            foreach (var w in _writers.Values) { w.Dispose(); }
            _writers.Clear();
        }
    }

    private static string SafeName(string source)
    {
        var chars = source.Select(c => char.IsLetterOrDigit(c) || c == '.' || c == '-' || c == '_' ? c : '_').ToArray();
        var s = new string(chars).Trim('.');
        return s.Length == 0 ? "unnamed" : s;
    }

    private StreamWriter Writer(string name)
    {
        if (!_writers.TryGetValue(name, out var w))
        {
            var stream = new FileStream(Path.Combine(_dir, name + ".log"), FileMode.Append, FileAccess.Write, FileShare.Read);
            w = new StreamWriter(stream, new UTF8Encoding(false)) { AutoFlush = true };
            _writers[name] = w;
        }
        return w;
    }

    private void Rotate(string name)
    {
        _writers[name].Dispose();
        _writers.Remove(name);
        var basePath = Path.Combine(_dir, name + ".log");
        var oldest = $"{basePath}.{_keep}";
        if (File.Exists(oldest)) { File.Delete(oldest); }
        for (var i = _keep - 1; i >= 1; i--)
        {
            var from = $"{basePath}.{i}";
            if (File.Exists(from)) { File.Move(from, $"{basePath}.{i + 1}"); }
        }
        File.Move(basePath, basePath + ".1");
    }
}
