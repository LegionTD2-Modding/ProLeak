using System;
using System.Collections.Concurrent;
using System.IO;
using System.Text;
using System.Threading;

namespace ProLeak.Core.Logging;

/// <summary>
/// Lines written to a file, in order. With <c>background</c> a thread writes them as they come;
/// without it they are written at <see cref="Stop"/>. At most <c>capacity</c> lines wait; more
/// are dropped and counted; the count ends the file as <c>{"dropped":N}</c>, or goes into the
/// footer line <see cref="Stop"/> is given.
/// </summary>
public sealed class CaptureLog
{
    private readonly BlockingCollection<string> _lines;
    private readonly string _path;
    private readonly Thread? _writer;
    private StreamWriter? _file;
    private long _dropped;
    private int _stopped;

    public CaptureLog(string path, int capacity = 100_000, bool background = true)
    {
        _path = path;
        _lines = new BlockingCollection<string>(capacity);
        Directory.CreateDirectory(System.IO.Path.GetDirectoryName(System.IO.Path.GetFullPath(path))!);
        _file = new StreamWriter(path, append: false, new UTF8Encoding(false));
        if (background)
        {
            _writer = new Thread(Drain) { IsBackground = true, Name = "proleak-capture" };
            _writer.Start();
        }
    }

    public string FilePath => _path;

    /// <summary>Any thread. Ignored once stopped.</summary>
    public void Add(string line)
    {
        if (Volatile.Read(ref _stopped) != 0) { return; }
        if (!_lines.TryAdd(line)) { Interlocked.Increment(ref _dropped); }
    }

    /// <summary>
    /// Writes what is waiting, then <paramref name="footer"/> of the dropped count when given, else
    /// the dropped count if any, and closes the file.
    /// </summary>
    public void Stop(Func<long, string>? footer = null)
    {
        if (Interlocked.Exchange(ref _stopped, 1) != 0) { return; }
        _lines.CompleteAdding();
        if (_writer != null) { _writer.Join(); } else { Drain(); }
        var file = _file;
        _file = null;
        if (file == null) { return; }
        var dropped = Interlocked.Read(ref _dropped);
        if (footer != null) { file.WriteLine(footer(dropped)); }
        else if (dropped > 0) { file.WriteLine("{\"dropped\":" + dropped.ToString(System.Globalization.CultureInfo.InvariantCulture) + "}"); }
        file.Dispose();
    }

    private void Drain()
    {
        foreach (var line in _lines.GetConsumingEnumerable()) { _file?.WriteLine(line); }
    }
}
