using System;
using System.IO;
using System.Linq;
using ProLeak.Core.Recording;
using Xunit;

namespace ProLeak.Python.Tests;

[Collection("python")]
public class WatchBridgeTests
{
    private readonly PythonFixture _f;

    public WatchBridgeTests(PythonFixture f) => _f = f;

    private string? AsCore(Func<string?> call) => _f.Main.Run(() => _f.Host.Run(() =>
    {
        using var caller = _f.Host.Caller.Enter(ProLeak.Core.Logging.LogHub.CoreSource);
        return call();
    }));

    private string Recording(string name)
    {
        Directory.CreateDirectory(_f.Runtime.Record.Folder);
        var path = Path.Combine(_f.Runtime.Record.Folder, name);
        var w = new DemoWriter(path, new DemoHeader { Map = "legiontd2", Queue = "Normal", GameVersion = "26.10", Slot = 1 }, background: false);
        w.Add(new DemoRecord { Kind = DemoKind.Server, Tick = 0, Tag = 2, Subject = 1, Payload = new byte[] { 1 } });
        w.Close(new DemoFooter { Result = "Won", Waves = 4 });
        return path;
    }

    [Fact]
    public void OnlyTheModsMenuWatches()
    {
        Recording("20261014-120000-a.ltd2demo");
        Assert.Throws<ArgumentException>(() => _f.Runtime.Bridge.Watch("20261014-120000-a.ltd2demo", false));
    }

    [Fact]
    public void ARecordingInTheFolderPlays()
    {
        var path = Recording("20261014-120000-b.ltd2demo");
        _f.Game.Recordings.Clear();
        Assert.Null(AsCore(() => _f.Runtime.Bridge.Watch("20261014-120000-b.ltd2demo", true)));
        Assert.Equal((path, true), _f.Game.Recordings.Single());
    }

    [Theory]
    [InlineData("../proleak.yml")]
    [InlineData("/etc/passwd")]
    [InlineData("sub/20261014-120000-b.ltd2demo")]
    [InlineData("20261014-120000-b.txt")]
    [InlineData("")]
    public void NothingOutsideTheRecordingsFolderPlays(string name)
    {
        _f.Game.Recordings.Clear();
        Assert.Contains("file name", AsCore(() => _f.Runtime.Bridge.Watch(name, false)));
        Assert.Empty(_f.Game.Recordings);
    }

    [Fact]
    public void TheCheckComesFromTheGameForARecordingInTheFolder()
    {
        Recording("20261014-120000-c.ltd2demo");
        Assert.Equal("{\"kind\":\"Same\",\"lines\":[]}", AsCore(() => _f.Runtime.Bridge.WatchCheck("20261014-120000-c.ltd2demo")));
        Assert.Equal("{\"kind\":\"Refused\",\"lines\":[\"This recording cannot be replayed because a recording is named by its file name.\"]}",
            AsCore(() => _f.Runtime.Bridge.WatchCheck("../proleak.yml")));
        Assert.Throws<ArgumentException>(() => _f.Main.Run(() => _f.Runtime.Bridge.WatchCheck("20261014-120000-c.ltd2demo")));
    }

    [Fact]
    public void AMissingRecordingIsNamed()
    {
        Assert.Contains("no recording 20991231-000000-z.ltd2demo", AsCore(() => _f.Runtime.Bridge.Watch("20991231-000000-z.ltd2demo", false)));
    }

    [Fact]
    public void TheListNamesEachRecordingsGame()
    {
        Recording("20261014-130000-c.ltd2demo");
        var json = AsCore(() => _f.Runtime.Bridge.RecordingsJson())!;
        Assert.Contains("\"file\":\"20261014-130000-c.ltd2demo\"", json);
        Assert.Contains("\"result\":\"Won\"", json);
    }
}
