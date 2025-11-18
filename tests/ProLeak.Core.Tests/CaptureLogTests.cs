using System;
using System.IO;
using System.Linq;
using ProLeak.Core.Logging;
using Xunit;

namespace ProLeak.Core.Tests;

public class CaptureLogTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "proleak-capture-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_dir)) { Directory.Delete(_dir, true); }
    }

    [Fact]
    public void LinesAreWrittenInOrderAndTheFileIsClosedOnStop()
    {
        var path = Path.Combine(_dir, "a.jsonl");
        var log = new CaptureLog(path, capacity: 100);
        for (var i = 0; i < 50; i++) { log.Add("{\"i\":" + i + "}"); }
        log.Stop();
        var lines = File.ReadAllLines(path);
        Assert.Equal(Enumerable.Range(0, 50).Select(i => "{\"i\":" + i + "}"), lines);
        log.Add("{\"late\":1}");                                 // after stop: ignored
        Assert.Equal(50, File.ReadAllLines(path).Length);
    }

    [Fact]
    public void AFullQueueDropsLinesAndSaysHowManyAtTheEnd()
    {
        var path = Path.Combine(_dir, "b.jsonl");
        var log = new CaptureLog(path, capacity: 10, background: false);
        for (var i = 0; i < 25; i++) { log.Add("{\"i\":" + i + "}"); }
        log.Stop();
        var lines = File.ReadAllLines(path);
        Assert.Equal(11, lines.Length);
        Assert.Equal("{\"dropped\":15}", lines[^1]);
    }
}
