using System;
using System.IO;
using ProLeak.Core.Recording;
using Xunit;

namespace ProLeak.Core.Tests;

public class RecordingImportTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "proleak-import-" + Guid.NewGuid().ToString("N"));
    private static readonly DateTime Now = new(2026, 10, 27, 9, 30, 5);

    private string Folder => Path.Combine(_root, "recordings");

    private string Recording(string name, int ticks = 2)
    {
        Directory.CreateDirectory(Path.Combine(_root, "from"));
        var path = Path.Combine(_root, "from", name);
        var w = new DemoWriter(path, new DemoHeader { Map = "legiontd2", GameVersion = "26.10a" }, background: false);
        for (var t = 0; t < ticks; t++) { w.Add(new DemoRecord { Kind = DemoKind.Server, Tick = t * 1000, Tag = 2, Subject = 5, Payload = new byte[10] }); }
        w.Close(new DemoFooter { Result = "Won", Waves = 1 });
        return path;
    }

    public void Dispose()
    {
        if (Directory.Exists(_root)) { Directory.Delete(_root, true); }
    }

    [Fact]
    public void ARecordingKeepsItsOwnNameAndAnotherNameBecomesTheTimeOfImport()
    {
        var own = RecordingImport.Copy(Recording("20261020-225150-192c64b8c268.ltd2demo"), Folder, Now);
        Assert.Equal("20261020-225150-192c64b8c268.ltd2demo", own.Name);
        var other = RecordingImport.Copy(Recording("my game.ltd2demo"), Folder, Now);
        Assert.Equal("20261027-093005-imported.ltd2demo", other.Name);
        Assert.True(File.Exists(Path.Combine(Folder, other.Name!)));
        Assert.Empty(Directory.GetFiles(Folder, "*.importing"));
    }

    [Fact]
    public void TheSameFileTwiceIsLeftAsItIsAndAnotherOfTheSameNameGetsANumber()
    {
        var path = Recording("20261020-225150-abc.ltd2demo");
        Assert.False(RecordingImport.Copy(path, Folder, Now).Already);
        var again = RecordingImport.Copy(path, Folder, Now);
        Assert.True(again.Already);
        Assert.Equal("20261020-225150-abc.ltd2demo", again.Name);
        var different = Recording("20261020-225150-abc.ltd2demo", ticks: 3);
        Assert.Equal("20261020-225150-abc-2.ltd2demo", RecordingImport.Copy(different, Folder, Now).Name);
    }

    [Fact]
    public void AFileThatIsNoRecordingStaysOut()
    {
        Directory.CreateDirectory(_root);
        var junk = Path.Combine(_root, "20261020-225150-abc.ltd2demo");
        File.WriteAllText(junk, "not a recording at all");
        var result = RecordingImport.Copy(junk, Folder, Now);
        Assert.Null(result.Name);
        Assert.Equal("not a ProLeak recording", result.Problem);
        Assert.False(Directory.Exists(Folder) && Directory.GetFiles(Folder).Length > 0);
        var empty = RecordingImport.Copy(Recording("20261020-225150-empty.ltd2demo", ticks: 0), Folder, Now);
        Assert.StartsWith("it holds no part of a game", empty.Problem);
    }

    [Fact]
    public void ARecordingAlreadyInTheFolderIsNotImported()
    {
        Directory.CreateDirectory(Folder);
        var inside = Path.Combine(Folder, "20261020-225150-abc.ltd2demo");
        File.Copy(Recording("20261020-225150-abc.ltd2demo"), inside);
        Assert.Equal("it is already in your recordings", RecordingImport.Copy(inside, Folder, Now).Problem);
    }
}
