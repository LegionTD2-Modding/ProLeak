using System;
using System.IO;
using ProLeak.Core.Config;
using ProLeak.Python;
using Xunit;

namespace ProLeak.Python.Tests;

public class RecordControlTests
{
    private static (RecordControl Control, string Path) Make(bool on = false)
    {
        var path = Path.Combine(Path.GetTempPath(), "proleak-record-" + Guid.NewGuid().ToString("N") + ".yml");
        return (new RecordControl(new CoreConfig { Record = on }, path, "/game/ProLeak/recordings"), path);
    }

    [Fact]
    public void TurningRecordOnSavesIt()
    {
        var (c, path) = Make();
        c.Set(true);
        Assert.True(c.On);
        Assert.True(CoreConfig.Load(path).Record);
    }

    [Fact]
    public void TurningRecordOnMidGameStartsAtTheNextWelcome()
    {
        var (c, _) = Make();
        Assert.False(c.Arm("game1"));          // the game in progress started with it off
        c.Set(true);
        Assert.False(c.Armed);                 // still off for this game
        Assert.True(c.Arm("game2"));           // the next game records
    }

    [Fact]
    public void TurningRecordOffMidGameStopsAtTheNextWelcome()
    {
        var (c, _) = Make(on: true);
        Assert.True(c.Arm("game1"));
        c.Set(false);
        Assert.True(c.Armed);                  // this game's file is finished, not cut
        Assert.False(c.Arm("game2"));
    }

    [Fact]
    public void TheStatusNamesTheFolderTheCurrentFileAndWhatASharedCopyKeeps()
    {
        var (c, _) = Make(on: true);
        c.CurrentFile = () => "/game/ProLeak/recordings/x.ltd2demo";
        Assert.Equal("{\"on\":true,\"folder\":\"/game/ProLeak/recordings\",\"file\":\"/game/ProLeak/recordings/x.ltd2demo\",\"error\":null,"
            + "\"share_keep\":[\"my_name\"]}", c.StatusJson());
    }

    [Fact]
    public void TheStatusCarriesTheRecordersError()
    {
        var (c, _) = Make(on: true);
        c.LastError = () => "the disk is full";
        Assert.Contains("\"error\":\"the disk is full\"", c.StatusJson());
    }

    [Fact]
    public void AGameIsArmedOnceByItsId()
    {
        var (c, _) = Make();
        Assert.False(c.Arm("game1"));
        c.Set(true);
        Assert.False(c.Arm("game1"));          // the same game welcomed again: still not recording
        Assert.True(c.Arm("game2"));
        c.Set(false);
        Assert.True(c.Arm("game2"));           // and a recorded game keeps recording
        Assert.False(c.Arm("game3"));
    }
}
