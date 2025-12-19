using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ProLeak.Core.Recording;
using Xunit;

namespace ProLeak.Core.Tests;

public class DemoFileTests
{
    private static string TempFile() => Path.Combine(Path.GetTempPath(), "proleak-demo-" + Guid.NewGuid().ToString("N") + ".ltd2demo");

    private static DemoRecord Server(long tick, ushort subject, params byte[] payload) =>
        new() { Kind = DemoKind.Server, Tick = tick, Tag = 2, Subject = subject, Payload = payload };

    private static List<DemoRecord> Game(int count, long step) =>
        Enumerable.Range(0, count).Select(i => Server(i * step, Convert.ToUInt16(i % 300), Convert.ToByte(i % 256), 1, 2, 3)).ToList();

    private static string Write(IEnumerable<DemoRecord> records, DemoHeader? header = null)
    {
        var path = TempFile();
        var w = new DemoWriter(path, header ?? new DemoHeader { Map = "legiontd2" }, background: false);
        foreach (var r in records) { w.Add(r); }
        w.Close(new DemoFooter { Result = "Won", Waves = 3 });
        return path;
    }

    [Fact]
    public void RecordsComeBackInOrderWithTheirBytes()
    {
        var game = Game(5000, 37);
        game.Add(new DemoRecord { Kind = DemoKind.Client, Tick = 5000 * 37, Tag = 1, Subject = 9, Payload = new byte[] { 7 } });
        game.Add(new DemoRecord { Kind = DemoKind.Dev, Tick = 5000 * 37, Dev = "{\"t\":1}" });
        var path = Write(game);
        using var r = DemoReader.Open(File.OpenRead(path));
        var back = r.Records().ToList();
        Assert.Equal(game.Select(g => (g.Kind, g.Tick, g.Tag, g.Subject, Convert.ToBase64String(g.Payload ?? Array.Empty<byte>()), g.Dev)),
            back.Select(g => (g.Kind, g.Tick, g.Tag, g.Subject, Convert.ToBase64String(g.Payload ?? Array.Empty<byte>()), g.Dev)));
        Assert.Equal("legiontd2", r.Header.Map);
        Assert.False(r.Cut);
        Assert.True(r.ChecksumOk);
        Assert.Equal(("Won", 3, 5002L, 0L), (r.Footer!.Result, r.Footer.Waves, r.Footer.Records, r.Footer.Dropped));
    }

    [Fact]
    public void ChunksCloseEveryTenSecondsOfTicks()
    {
        var path = Write(Game(100, 1000));                     // 0 to 99 s
        using var r = DemoReader.Open(File.OpenRead(path));
        r.Records().ToList();
        Assert.Equal(new long[] { 0, 10000, 20000, 30000, 40000, 50000, 60000, 70000, 80000, 90000 }, r.Index.Select(i => i.FirstTick));
        Assert.All(r.Index, i => Assert.Equal(10, i.Records));
    }

    [Fact]
    public void TicksMayGoBackInsideAChunk()
    {
        // The client's clock estimate can step back a little.
        var path = Write(new[] { Server(500, 1), Server(480, 2), Server(510, 3) });
        using var r = DemoReader.Open(File.OpenRead(path));
        Assert.Equal(new long[] { 500, 480, 510 }, r.Records().Select(x => x.Tick));
    }

    [Fact]
    public void ACutFileYieldsItsWholeChunksAndIsCut()
    {
        var path = Write(Game(100, 1000));
        var bytes = File.ReadAllBytes(path);
        using var full = DemoReader.Open(new MemoryStream(bytes));
        full.Records().ToList();
        var thirdChunk = full.Index[2].Offset;
        // Cut in the middle of the third chunk: the first two come back whole.
        using var r = DemoReader.Open(new MemoryStream(bytes.Take(Convert.ToInt32(thirdChunk) + 7).ToArray()));
        Assert.Equal(20, r.Records().Count());
        Assert.True(r.Cut);
        Assert.Null(r.Footer);
    }

    [Fact]
    public void AChangedByteFailsTheChecksum()
    {
        var path = Write(Game(50, 100));
        var bytes = File.ReadAllBytes(path);
        // The map's name in the header JSON: still a readable header, but not the bytes written.
        var at = System.Text.Encoding.ASCII.GetString(bytes).IndexOf("legiontd2", StringComparison.Ordinal);
        bytes[at] = Convert.ToByte('m');
        using var r = DemoReader.Open(new MemoryStream(bytes));
        r.Records().ToList();
        Assert.False(r.ChecksumOk);
    }

    [Fact]
    public void ANewerFormatIsRefusedWithItsVersion()
    {
        var bytes = File.ReadAllBytes(Write(Game(1, 1)));
        bytes[8] = 2;                                          // the u16 version after the magic
        var e = Assert.Throws<DemoFormatException>(() => DemoReader.Open(new MemoryStream(bytes)));
        Assert.Contains("format 2", e.Message);
    }

    [Fact]
    public void AFileThatIsNoRecordingIsRefused()
    {
        Assert.Throws<DemoFormatException>(() => DemoReader.Open(new MemoryStream(System.Text.Encoding.ASCII.GetBytes("{\"header\":{}}\n"))));
    }

    [Fact]
    public void AFullQueueDropsAndCountsInTheFooter()
    {
        var path = TempFile();
        var w = new DemoWriter(path, new DemoHeader(), capacity: 10, background: false);
        foreach (var rec in Game(15, 1)) { w.Add(rec); }
        w.Close(new DemoFooter());
        using var r = DemoReader.Open(File.OpenRead(path));
        Assert.Equal(10, r.Records().Count());
        Assert.Equal((10L, 5L), (r.Footer!.Records, r.Footer.Dropped));
    }

    [Fact]
    public void AWriteFailureStopsTheFileAndReportsIt()
    {
        // A folder where the file should be: opening it fails, the writer reports and drops.
        var path = TempFile();
        Directory.CreateDirectory(path);
        var w = new DemoWriter(path, new DemoHeader(), background: false);
        w.Add(Server(0, 1));
        w.Close(new DemoFooter());
        Assert.NotNull(w.Error);
        Assert.Equal(1, w.Dropped);
    }

    [Fact]
    public void TheBackgroundWriterWritesTheSameFile()
    {
        var path = TempFile();
        var w = new DemoWriter(path, new DemoHeader(), background: true);
        foreach (var rec in Game(3000, 7)) { w.Add(rec); }
        w.Close(new DemoFooter());
        Assert.True(w.Wait(TimeSpan.FromSeconds(10)));
        using var r = DemoReader.Open(File.OpenRead(path));
        Assert.Equal(3000, r.Records().Count());
        Assert.True(r.ChecksumOk);
    }

    [Fact]
    public void AReaderSkipsAKindItDoesNotKnow()
    {
        // A later version may add kinds 4 to 15, each with a length; this one skips them.
        var later = Enum.ToObject(typeof(DemoKind), 3) is DemoKind k ? k : DemoKind.Server;
        var path = Write(new[] { Server(0, 1), new DemoRecord { Kind = later, Tick = 1, Payload = new byte[] { 9, 9 } }, Server(2, 2) });
        using var r = DemoReader.Open(File.OpenRead(path));
        Assert.Equal(new long[] { 0, 2 }, r.Records().Select(x => x.Tick));
    }
}
