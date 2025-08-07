using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using ProLeak.Core.Logging;
using Xunit;

namespace ProLeak.Core.Tests;

public class LoggingTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "proleak-log-" + Guid.NewGuid().ToString("N"));
    public LoggingTests() => Directory.CreateDirectory(_dir);
    public void Dispose() => Directory.Delete(_dir, true);

    private sealed class Throwing : ILogSink
    {
        public void Write(in LogRecord r) => throw new IOException("disk full");
    }

    [Fact]
    public void FileSinkWritesOneFilePerSource()
    {
        var hub = new LogHub();
        using var sink = new RotatingFileSink(_dir);
        hub.AddSink(sink);
        hub.Log("core", LogLevel.Info, "hello");
        hub.Log("kidev.a", LogLevel.Warning, "careful");
        sink.Flush();
        Assert.Contains("hello", File.ReadAllText(Path.Combine(_dir, "core.log")));
        Assert.Contains("WARNING careful", File.ReadAllText(Path.Combine(_dir, "kidev.a.log")));
    }

    [Fact]
    public void FileSinkRotatesAndKeepsThree()
    {
        using var sink = new RotatingFileSink(_dir, maxBytes: 200, keep: 3);
        for (var i = 0; i < 100; i++)
        {
            sink.Write(new LogRecord(DateTime.UtcNow, "p", LogLevel.Info, new string('x', 50)));
        }
        sink.Flush();
        var files = Directory.GetFiles(_dir).Select(Path.GetFileName).OrderBy(f => f).ToArray();
        Assert.Equal(new[] { "p.log", "p.log.1", "p.log.2", "p.log.3" }, files);
        Assert.True(new FileInfo(Path.Combine(_dir, "p.log")).Length <= 200 + 120);
    }

    [Fact]
    public void RingKeepsTheLastNAndFiltersBySource()
    {
        var ring = new MemoryRingSink(capacity: 3);
        for (var i = 0; i < 5; i++) { ring.Write(new LogRecord(DateTime.UtcNow, i % 2 == 0 ? "a" : "b", LogLevel.Info, i.ToString())); }
        Assert.Equal(new[] { "2", "3", "4" }, ring.Snapshot().Select(r => r.Message));
        Assert.Equal(new[] { "2", "4" }, ring.Snapshot("a").Select(r => r.Message));
    }

    [Fact]
    public void ThrowingSinkDoesNotStopOthers()
    {
        var hub = new LogHub();
        var ring = new MemoryRingSink();
        hub.AddSink(new Throwing());
        hub.AddSink(ring);
        hub.Log("core", LogLevel.Error, "still here");
        Assert.Single(ring.Snapshot());
    }

    [Fact]
    public void ConcurrentLoggingLosesNothing()
    {
        var hub = new LogHub();
        var ring = new MemoryRingSink(capacity: 10000);
        hub.AddSink(ring);
        Parallel.For(0, 8, t => { for (var i = 0; i < 500; i++) { hub.Log("p" + t, LogLevel.Debug, "m"); } });
        Assert.Equal(4000, ring.Snapshot().Count);
    }

    [Fact]
    public void SourceNamesCannotEscapeTheLogDirectory()
    {
        using var sink = new RotatingFileSink(_dir);
        sink.Write(new LogRecord(DateTime.UtcNow, "../evil", LogLevel.Info, "x"));
        sink.Flush();
        Assert.False(File.Exists(Path.Combine(_dir, "..", "evil.log")));
        Assert.Single(Directory.GetFiles(_dir));
    }
}
