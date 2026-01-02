using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Threading;
using ProLeak.Core.Recording;
using Xunit;

namespace ProLeak.Core.Tests;

// What the disk and damaged files do to recordings: the game never waits on the disk, a failure
// is reported once and never thrown, and a file never makes the reader allocate past its claims.
public class DemoWriterFailureTests
{
    private static string TempFile() => Path.Combine(Path.GetTempPath(), "proleak-fail-" + Guid.NewGuid().ToString("N") + ".ltd2demo");

    private static DemoRecord Server(long tick) => new() { Kind = DemoKind.Server, Tick = tick, Tag = 2, Subject = 1, Payload = new byte[] { 1 } };

    // Accepts writes into memory, then fails when they would reach the disk: a full disk, as a
    // buffered file stream meets it.
    private sealed class FullDisk : MemoryStream
    {
        public override void Flush() => throw new IOException("No space left on device");

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            if (disposing) { throw new IOException("No space left on device"); }
        }
    }

    [Fact]
    public void AFullDiskAtTheEndIsReportedOnceAndNeverThrown()
    {
        var errors = new List<string>();
        var w = new DemoWriter(() => new FullDisk(), "full.ltd2demo", new DemoHeader(), background: false, onError: errors.Add);
        w.Add(Server(0));
        w.Close(new DemoFooter());
        Assert.Contains("No space left on device", w.Error);
        Assert.Single(errors);
    }

    [Fact]
    public void ClosingDoesNotWaitForASlowDisk()
    {
        var path = TempFile();
        using var gate = new ManualResetEventSlim(false);
        var w = new DemoWriter(() =>
        {
            gate.Wait();
            return new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.Read);
        }, path, new DemoHeader(), background: true);
        foreach (var t in Enumerable.Range(0, 1000)) { w.Add(Server(t)); }
        var clock = Stopwatch.StartNew();
        w.Close(new DemoFooter { Result = "Won" });
        Assert.True(clock.ElapsedMilliseconds < 1000, $"Close waited {clock.ElapsedMilliseconds} ms for the disk");
        gate.Set();
        Assert.True(w.Wait(TimeSpan.FromSeconds(10)));
        using var r = DemoReader.Open(File.OpenRead(path));
        Assert.Equal(1000, r.Records().Count());
        Assert.Equal(("Won", false), (r.Footer!.Result, r.Cut));
    }

    [Fact]
    public void AChunkThatInflatesPastItsLengthIsDamage()
    {
        // Claims 10 bytes of records; inflates to a million zero bytes, which read as 200 000
        // empty records of five bytes each.
        var file = new MemoryStream();
        file.Write(DemoFormat.Magic);
        file.Write(BitConverter.GetBytes(DemoFormat.Version));
        var header = Encoding.UTF8.GetBytes(DemoFormat.HeaderJson(new DemoHeader()));
        file.Write(BitConverter.GetBytes(header.Length));
        file.Write(header);
        var packed = new MemoryStream();
        using (var deflate = new DeflateStream(packed, CompressionLevel.Optimal, leaveOpen: true)) { deflate.Write(new byte[1_000_000]); }
        file.WriteByte(DemoFormat.ChunkMark);
        file.Write(BitConverter.GetBytes(Convert.ToUInt32(packed.Length)));
        file.Write(BitConverter.GetBytes(10u));
        file.Write(BitConverter.GetBytes(0L));
        file.Write(packed.ToArray());
        file.Position = 0;
        using var r = DemoReader.Open(file);
        Assert.Empty(r.Records());
        Assert.True(r.Cut);
    }

    [Fact]
    public void AChunkThatInflatesShortOfItsLengthIsDamage()
    {
        var path = TempFile();
        var w = new DemoWriter(path, new DemoHeader(), background: false);
        w.Add(Server(0));
        w.Close(new DemoFooter());
        var bytes = File.ReadAllBytes(path);
        using (var whole = DemoReader.Open(new MemoryStream(bytes))) { whole.Records().ToList(); }
        // The chunk's raw length sits after 'C' and its packed length: claim one byte more.
        var at = Convert.ToInt32(DemoReader.Open(new MemoryStream(bytes)) is { } probe ? Offset(probe) : 0);
        var raw = BitConverter.ToUInt32(bytes, at + 5);
        BitConverter.GetBytes(raw + 1).CopyTo(bytes, at + 5);
        using var r = DemoReader.Open(new MemoryStream(bytes));
        Assert.Empty(r.Records());
        Assert.True(r.Cut);
    }

    private static long Offset(DemoReader r)
    {
        r.Records().ToList();
        return r.Index[0].Offset;
    }

    [Fact]
    public void ARecordingCarriesItsMessagesFormatsAndTheOnesReadShort()
    {
        var path = TempFile();
        var s = new RecordingSession(dev: false, background: false) { Broken = () => new[] { "SetWaveNumberMessage" } };
        s.Welcome("game3", path, new DemoHeader { GameFiles = new Dictionary<string, string> { ["Natives.dll"] = "ab" } });
        s.Map("legiontd2");
        var wave = new ProLeak.Core.Drift.MessageFormat("SetWaveNumberMessage", 2, 37, "p1",
            new[] { new ProLeak.Core.Drift.ReadStep("R::ReadInt32():System.Int32", "waveNumber", "System.Int32", new long[0], null, "rp") },
            new Dictionary<string, string>());
        Assert.False(s.HasFormat("aag.SetWaveNumberMessage"));
        s.Format("aag.SetWaveNumberMessage", wave);
        Assert.True(s.HasFormat("aag.SetWaveNumberMessage"));
        s.Add("SetWaveNumberMessage", Server(1));
        s.End();
        using var r = DemoReader.Open(File.OpenRead(path));
        r.Records().ToList();
        Assert.Equal("ab", r.Header.GameFiles["Natives.dll"]);
        var f = r.Footer!.Messages["aag.SetWaveNumberMessage"];
        Assert.Equal(("SetWaveNumberMessage", "p1", "waveNumber", "rp"), (f.Name, f.Print, f.Read![0].Field, f.Read![0].ReaderPrint));
        Assert.Equal(new[] { "SetWaveNumberMessage" }, r.Footer.Broken);
    }

    [Fact]
    public void AnOlderFooterReadsWithoutFormats()
    {
        var footer = DemoFormat.ParseFooter("{\"result\":\"Won\",\"waves\":3,\"records\":10,\"dropped\":0}");
        Assert.Empty(footer.Messages);
        Assert.Empty(footer.Broken);
        Assert.Empty(DemoFormat.ParseHeader("{\"format\":1,\"game_version\":\"26.10\"}").GameFiles);
    }

    [Fact]
    public void ASkippedMessageCountsAsDropped()
    {
        var path = TempFile();
        var s = new RecordingSession(dev: false, background: false);
        s.Welcome("game1", path, new DemoHeader());
        s.Map("legiontd2");
        s.Add("A", Server(1));
        s.Skip();
        s.End();
        using var r = DemoReader.Open(File.OpenRead(path));
        r.Records().ToList();
        Assert.Equal((1L, 1L), (r.Footer!.Records, r.Footer.Dropped));
    }

    [Fact]
    public void AMessageSkippedBeforeTheMapIsKnownStillCounts()
    {
        var path = TempFile();
        var s = new RecordingSession(dev: false, background: false);
        s.Welcome("game2", path, new DemoHeader());
        s.Skip();
        s.End();
        using var r = DemoReader.Open(File.OpenRead(path));
        r.Records().ToList();
        Assert.Equal(1L, r.Footer!.Dropped);
    }

    [Fact]
    public void AFolderThatCannotBeWrittenIsLoggedOnce()
    {
        var warnings = new List<string>();
        var blocked = TempFile();
        Directory.CreateDirectory(blocked);
        var s = new RecordingSession(dev: false, background: false, warn: warnings.Add);
        s.Welcome("game3", blocked, new DemoHeader());
        s.Map("legiontd2");
        s.Add("A", Server(1));
        s.Add("B", Server(2));
        s.End();
        Assert.Single(warnings);
        Assert.Contains(blocked, warnings[0]);
        Assert.NotNull(s.LastError);
    }

    [Fact]
    public void AHealthyGameClearsTheLastGamesError()
    {
        var blocked = TempFile();
        Directory.CreateDirectory(blocked);
        var s = new RecordingSession(dev: false, background: false);
        s.Welcome("game4", blocked, new DemoHeader());
        s.Map("legiontd2");
        s.End();
        Assert.NotNull(s.LastError);
        s.Welcome("game5", TempFile(), new DemoHeader());
        s.Map("legiontd2");
        Assert.Null(s.LastError);
    }

    [Fact]
    public void EndingDoesNotWaitForTheDiskButWaitCan()
    {
        var path = TempFile();
        var s = new RecordingSession(dev: false, background: true);
        s.Welcome("game6", path, new DemoHeader());
        s.Map("legiontd2");
        s.Add("A", Server(1));
        s.End();
        Assert.True(s.Wait(TimeSpan.FromSeconds(10)));
        using var r = DemoReader.Open(File.OpenRead(path));
        Assert.Single(r.Records());
        Assert.False(r.Cut);
    }
}
