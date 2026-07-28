using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using ProLeak.Core.Logging;
using ProLeak.Core.Text;
using Xunit;

namespace ProLeak.Core.Tests;

public sealed class DebugGamesTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "proleak-debug-" + Guid.NewGuid().ToString("N"));
    private string Captures => Path.Combine(_root, "captures");
    private string Recordings => Path.Combine(_root, "recordings");

    public DebugGamesTests()
    {
        Directory.CreateDirectory(Captures);
        Directory.CreateDirectory(Recordings);
    }

    public void Dispose() => Directory.Delete(_root, recursive: true);

    private string Capture(string name, bool local, string body = "")
    {
        var path = Path.Combine(Captures, name + DebugGames.Extension);
        var header = CaptureFormat.Header(new CaptureHeader
        {
            GameVersion = "26.10a", Map = "legiontd2", Queue = "Normal", Slot = 3, SlotIds = new[] { "_closed", "A1B2C3D4E5F60718" },
            ProLeakVersion = "0.9.0", Local = local,
        });
        File.WriteAllText(path, header + "\n" + body);
        return path;
    }

    [Fact]
    public void OnlyFinishedOfficialGamesAreShared()
    {
        var official = Capture("20261105-100000-a", local: false);
        Capture("20261105-110000-b", local: true);
        var current = Capture("20261105-120000-c", local: false);
        File.WriteAllText(Path.Combine(Captures, "notes.jsonl"), "not a capture");
        Assert.Equal(new[] { official }, DebugGames.Official(Captures, current));
        var usage = DebugGames.Usage(Captures, current);
        Assert.Equal(4, usage.Games);
        Assert.Equal(1, usage.Official);
        Assert.Equal(Directory.GetFiles(Captures).Sum(f => new FileInfo(f).Length), usage.Bytes);
    }

    [Fact]
    public void ACountReadsOnlyTheHeadersItHasNotRead()
    {
        var official = Capture("20261105-100000-a", local: false);
        var headers = new CaptureHeaders();
        Assert.Equal(1, DebugGames.Usage(Captures, null, headers).Official);
        // A header known stays known: the file now reads as no capture, yet it still counts.
        var written = File.GetLastWriteTimeUtc(official);
        var size = new FileInfo(official).Length;
        File.WriteAllText(official, new string('x', Convert.ToInt32(size)));
        File.SetLastWriteTimeUtc(official, written);
        Assert.Equal(1, DebugGames.Usage(Captures, null, headers).Official);
        Assert.Equal(0, DebugGames.Usage(Captures, null).Official);
        // A file changed, or gone, is read again or forgotten.
        File.SetLastWriteTimeUtc(official, written.AddSeconds(1));
        Assert.Equal(0, DebugGames.Usage(Captures, null, headers).Official);
        File.Delete(official);
        DebugGames.Usage(Captures, null, headers);
        Assert.Equal(0, headers.Count);
    }

    [Fact]
    public void ClearingKeepsTheGameBeingCapturedAndEveryRecording()
    {
        Capture("20261105-100000-a", local: false);
        var current = Capture("20261105-120000-c", local: false);
        var recording = Path.Combine(Recordings, "20261105-100000-a.ltd2demo");
        File.WriteAllText(recording, "a recording");
        Assert.Equal(1, DebugGames.Clear(Captures, current));
        Assert.True(File.Exists(current));
        Assert.True(File.Exists(recording));
        Assert.Equal(0, DebugGames.Clear(Path.Combine(_root, "none"), null));
    }

    [Fact]
    public void TheZipHoldsEachGameWhole()
    {
        var a = Capture("20261105-100000-a", local: false, "{\"t\":1}\n");
        var to = Path.Combine(_root, "games.zip");
        Assert.Equal(1, DebugGames.Zip(new[] { a }, to));
        using var zip = ZipFile.OpenRead(to);
        var entry = Assert.Single(zip.Entries);
        Assert.Equal(Path.GetFileName(a), entry.Name);
        using var text = new StreamReader(entry.Open());
        Assert.Equal(File.ReadAllText(a), text.ReadToEnd());
        Assert.False(File.Exists(to + ".part"));
    }

    [Fact]
    public void TheReportNamesNoPlayerAndCountsWhatWasCompared()
    {
        var header = new CaptureHeader { GameVersion = "26.10a", Map = "legiontd2", Queue = "Normal", Slot = 3, SlotIds = new[] { "_closed", "A1B2C3D4E5F60718" }, ProLeakVersion = "0.9.0" };
        var games = new List<Dictionary<string, object?>>
        {
            DebugReport.Game("/x/20261105-100000-a.jsonl", header, new CaptureFooter { Result = "Won", Waves = 14 },
                new Dictionary<string, object?> { ["matches"] = false, ["areas"] = new List<object?>() }, null),
            DebugReport.Game("/x/20261105-110000-b.jsonl", header, null, null, "recorded on game 26.09"),
        };
        var json = DebugReport.Compose("0.9.1", "26.10a", new DateTime(2026, 11, 5, 10, 0, 0, DateTimeKind.Utc), games);
        Assert.DoesNotContain("A1B2C3D4E5F60718", json);
        Assert.DoesNotContain("/x/", json);
        var root = Assert.IsAssignableFrom<IReadOnlyDictionary<string, object?>>(JsonTree.Parse(json));
        Assert.Equal("2", JsonTree.Str(root, "games"));
        Assert.Equal("1", JsonTree.Str(root, "compared"));
        Assert.Equal("1", JsonTree.Str(root, "skipped"));
        Assert.Equal("0", JsonTree.Str(root, "matching"));
        Assert.Equal("2026-11-05T10:00:00Z", JsonTree.Str(root, "made"));
        var first = Assert.IsAssignableFrom<IReadOnlyDictionary<string, object?>>(Assert.IsAssignableFrom<IReadOnlyList<object?>>(root["reports"])[0]);
        Assert.Equal("3", JsonTree.Str(first, "slot"));
    }

    [Fact]
    public void AFinishedGamesFooterIsReadACutOneHasNone()
    {
        var done = Capture("20261105-100000-a", local: false, "{\"t\":1,\"name\":\"X\"}\n{\"footer\":{\"result\":\"Won\",\"waves\":14,\"dropped\":0}}\n");
        var footer = DebugGames.Footer(done);
        Assert.NotNull(footer);
        Assert.Equal(("Won", 14), (footer!.Result, footer.Waves));
        Assert.Null(DebugGames.Footer(Capture("20261105-110000-b", local: false, "{\"t\":1}\n")));
    }
}
