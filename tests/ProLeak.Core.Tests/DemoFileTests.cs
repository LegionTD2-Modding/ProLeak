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
        var later = Enum.ToObject(typeof(DemoKind), 4) is DemoKind k ? k : DemoKind.Server;
        var path = Write(new[] { Server(0, 1), new DemoRecord { Kind = later, Tick = 1, Payload = new byte[] { 9, 9 } }, Server(2, 2) });
        using var r = DemoReader.Open(File.OpenRead(path));
        Assert.Equal(new long[] { 0, 2 }, r.Records().Select(x => x.Tick));
    }

    private static byte[] OneChunk()
    {
        var bytes = File.ReadAllBytes(Write(Game(5, 10)));
        return bytes;
    }

    private static DemoReader ReadAll(byte[] bytes)
    {
        var r = DemoReader.Open(new MemoryStream(bytes));
        r.Records().ToList();
        return r;
    }

    // The trailer's CRC recomputed, as a file changed on purpose would carry it.
    private static void Reseal(byte[] bytes) => BitConverter.GetBytes(Crc32.Of(bytes.Take(bytes.Length - 20).ToArray())).CopyTo(bytes, bytes.Length - 12);

    [Fact]
    public void AWholeFileHasNoProblem()
    {
        using var r = ReadAll(OneChunk());
        Assert.Null(r.Problem);
        Assert.False(r.Cut);
    }

    [Fact]
    public void ATrailerThatPointsAwayFromTheIndexIsNotWhole()
    {
        // A reader that seeks from the end finds the index through this offset.
        var bytes = OneChunk();
        var at = BitConverter.ToInt64(bytes, bytes.Length - 20);
        BitConverter.GetBytes(at + 1).CopyTo(bytes, bytes.Length - 20);
        using var r = ReadAll(bytes);
        Assert.True(r.Cut);
        Assert.Contains("index", r.Problem);
    }

    [Fact]
    public void AnIndexThatDisagreesWithTheChunksIsNotWhole()
    {
        var bytes = OneChunk();
        var at = Convert.ToInt32(BitConverter.ToInt64(bytes, bytes.Length - 20));
        bytes[at + 2] ^= 0x01;                                // the first chunk's first tick
        Reseal(bytes);
        using var r = ReadAll(bytes);
        Assert.True(r.Cut);
        Assert.Contains("index", r.Problem);
    }

    [Fact]
    public void BytesAfterTheEndAreNotWhole()
    {
        var bytes = OneChunk().Concat(new byte[] { 1, 2, 3 }).ToArray();
        using var r = ReadAll(bytes);
        Assert.True(r.Cut);
        Assert.Contains("after its end", r.Problem);
    }

    [Fact]
    public void ACutFileSaysWhy()
    {
        var bytes = OneChunk();
        using var r = ReadAll(bytes.Take(bytes.Length - 5).ToArray());
        Assert.True(r.Cut);
        Assert.Contains("ends", r.Problem);
    }
}

public class RecordingListTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "proleak-list-" + Guid.NewGuid().ToString("N"));

    public RecordingListTests() => Directory.CreateDirectory(_dir);

    public void Dispose() => Directory.Delete(_dir, true);

    private string Write(string name, string map, string result, bool cut = false, int formats = 0)
    {
        var path = Path.Combine(_dir, name);
        var w = new DemoWriter(path, new DemoHeader { Map = map, Queue = "Normal", GameVersion = "26.10" }, background: false);
        for (var i = 0; i < 300; i++) { w.Add(new DemoRecord { Kind = DemoKind.Server, Tick = i * 100, Tag = 2, Subject = 1, Payload = new byte[] { 1 } }); }
        w.Close(new DemoFooter
        {
            Result = result, Waves = 7,
            Messages = Enumerable.Range(0, formats).ToDictionary(i => $"Message{i}Message",
                i => new ProLeak.Core.Drift.MessageFormat($"Message{i}Message", 2, Convert.ToUInt16(i), new string('a', 64), null, new Dictionary<string, string>())),
        });
        if (cut)
        {
            var bytes = File.ReadAllBytes(path);
            File.WriteAllBytes(path, bytes.Take(bytes.Length - 30).ToArray());
        }
        return path;
    }

    [Fact]
    public void ARecordingsSummaryReadsItsHeadAndEnd()
    {
        var s = RecordingList.Summarise(Write("20261014-200000-a.ltd2demo", "legiontd2", "Won"));
        Assert.Equal(("legiontd2", "Normal", "Won", 7, false), (s.Header.Map, s.Header.Queue, s.Footer!.Result, s.Footer.Waves, s.Cut));
    }

    [Fact]
    public void AFooterCarryingEveryMessageFormatIsRead()
    {
        // A whole game's footer lists a few hundred message formats: well over 64 KB.
        var path = Write("20261014-200000-f.ltd2demo", "legiontd2", "Won", formats: 1000);
        var s = RecordingList.Summarise(path);
        Assert.False(s.Cut);
        Assert.Equal("Won", s.Footer!.Result);
    }

    [Fact]
    public void TheListLeavesTheMessageFormatsUnread()
    {
        // The Mods page lists recordings within a handler's budget: the formats are for Watch.
        var s = RecordingList.Summarise(Write("20261014-200000-g.ltd2demo", "legiontd2", "Won", formats: 1000));
        Assert.Equal(("Won", 7), (s.Footer!.Result, s.Footer.Waves));
        Assert.Empty(s.Footer.Messages);
    }

    [Fact]
    public void AnUnchangedRecordingIsReadOnce()
    {
        var path = Write("20261014-200000-h.ltd2demo", "legiontd2", "Won");
        var first = RecordingList.Summarise(path);
        Assert.Same(first, RecordingList.Summarise(path));
        // Rewritten: read again.
        Write("20261014-200000-h.ltd2demo", "legiontd2", "Lost");
        File.SetLastWriteTimeUtc(path, DateTime.UtcNow.AddMinutes(1));
        Assert.Equal("Lost", RecordingList.Summarise(path).Footer!.Result);
    }

    [Fact]
    public void ACutRecordingHasNoFooter()
    {
        var s = RecordingList.Summarise(Write("20261014-200000-b.ltd2demo", "legiontd2", "Won", cut: true));
        Assert.True(s.Cut);
        Assert.Null(s.Footer);
    }

    [Fact]
    public void TheListIsNewestFirstAndSkipsWhatIsNoRecording()
    {
        Write("20261014-100000-a.ltd2demo", "legiontd2", "Lost");
        Write("20261014-200000-b.ltd2demo", "legiontd2_2v2", "Won");
        File.WriteAllText(Path.Combine(_dir, "20261014-300000-c.ltd2demo"), "not a recording");
        File.WriteAllText(Path.Combine(_dir, "notes.txt"), "x");
        var list = RecordingList.Of(_dir, 10);
        Assert.Equal(new[] { "20261014-200000-b.ltd2demo", "20261014-100000-a.ltd2demo" }, list.Select(s => Path.GetFileName(s.Path)));
    }

    [Fact]
    public void AFolderThatDoesNotExistListsNothing()
    {
        Assert.Empty(RecordingList.Of(Path.Combine(_dir, "none"), 10));
    }
}

public class FooterSummaryTests
{
    [Theory]
    [InlineData("{\"messages\":{\"A\":{\"x\":\"}{,\\\"\"}},\"result\":\"Won\",\"waves\":3}")]
    [InlineData("{\"result\":\"Won\",\"waves\":3,\"messages\":{\"A\":[1,{\"b\":\"]\"}]}}")]
    [InlineData("{\"result\":\"Won\",\"messages\":{},\"waves\":3}")]
    [InlineData("{\"result\":\"Won\",\"waves\":3}")]
    public void TheSummaryKeepsEveryOtherFieldWhereverTheFormatsSit(string json)
    {
        var f = DemoFormat.ParseFooterSummary(json);
        Assert.Equal(("Won", 3), (f.Result, f.Waves));
        Assert.Empty(f.Messages);
    }

    [Fact]
    public void AKeyNamedInsideAValueIsLeftAlone()
    {
        var f = DemoFormat.ParseFooterSummary("{\"result\":\"messages\",\"waves\":2,\"broken\":[\"messages\"]}");
        Assert.Equal(("messages", 2, "messages"), (f.Result, f.Waves, f.Broken.Single()));
    }
}

public class RecordingCardTests
{
    private static RecordingCard Card() => new()
    {
        Value = 925, Workers = 13, Income = 148, LeakFirst = 3, LeakSecond = 0, WaveUnit = "kobra_unit_id",
        Opening = new[] { ("seedling_unit_id", 2) }, LegionIcon = "icons/Items/MastermindVariant8.png", SpellIcon = "", Build = new[] { ("holy_avenger_unit_id", 2), ("seedling_unit_id", 1) },
    };

    [Fact]
    public void TheFooterCarriesTheGamesCardForTheList()
    {
        var json = DemoFormat.FooterJson(new DemoFooter { Result = "Won", Waves = 9, Card = Card() });
        var card = DemoFormat.ParseFooterSummary(json).Card!;
        Assert.Equal((925, 13, 148, 3, 0), (card.Value, card.Workers, card.Income, card.LeakFirst, card.LeakSecond));
        Assert.Equal(("kobra_unit_id", "icons/Items/MastermindVariant8.png"), (card.WaveUnit, card.LegionIcon));
        Assert.Equal(new[] { ("seedling_unit_id", 2) }, card.Opening);
        Assert.Equal(new[] { ("holy_avenger_unit_id", 2), ("seedling_unit_id", 1) }, card.Build);
    }

    [Fact]
    public void UnitsAreCountedByTypeTheMostValuableInTotalFirst()
    {
        var values = new Dictionary<string, int> { ["seedling_unit_id"] = 15, ["holy_avenger_unit_id"] = 300, ["fire_lord_unit_id"] = 200, ["a_unit_id"] = 200 };
        var fighters = new[] { "seedling_unit_id", "fire_lord_unit_id", "seedling_unit_id", "", "holy_avenger_unit_id", "a_unit_id", "seedling_unit_id" };
        Assert.Equal(new[] { ("holy_avenger_unit_id", 1), ("a_unit_id", 1), ("fire_lord_unit_id", 1), ("seedling_unit_id", 3) },
            RecordingCard.Counted(fighters, t => values[t]));
    }

    [Fact]
    public void AFooterWithoutACardHasNone()
    {
        Assert.Null(DemoFormat.ParseFooterSummary(DemoFormat.FooterJson(new DemoFooter { Result = "Won", Waves = 9 })).Card);
    }
}

public class DemoHeaderModeTests
{
    [Fact]
    public void TheHeaderNamesTheModeAndItsVersion()
    {
        var h = DemoFormat.ParseHeader(DemoFormat.HeaderJson(new DemoHeader { Map = "legiontd2", Mode = "kidev.reverse:rev", ModeVersion = "1.2.0" }));
        Assert.Equal(("kidev.reverse:rev", "1.2.0"), (h.Mode, h.ModeVersion));
    }

    [Fact]
    public void AnOfficialGamesHeaderHasNoMode()
    {
        var h = DemoFormat.ParseHeader(DemoFormat.HeaderJson(new DemoHeader { Map = "legiontd2" }));
        Assert.Equal(("", ""), (h.Mode, h.ModeVersion));
        Assert.Equal("", DemoFormat.ParseHeader("{\"format\":1,\"map\":\"legiontd2\"}").Mode);
    }
}
