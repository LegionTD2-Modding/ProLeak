using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using ProLeak.Core.Text;
using ProLeak.Core.Recording;
using ProLeak.Core.Config;
using ProLeak.Core.Ui;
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
        Assert.Throws<ArgumentException>(() => _f.Runtime.Bridge.Watch("20261014-120000-a.ltd2demo"));
    }

    [Fact]
    public void ARecordingInTheFolderPlays()
    {
        var path = Recording("20261014-120000-b.ltd2demo");
        _f.Game.Recordings.Clear();
        Assert.Null(AsCore(() => _f.Runtime.Bridge.Watch("20261014-120000-b.ltd2demo")));
        Assert.Equal(path, _f.Game.Recordings.Single());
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
        Assert.Contains("file name", AsCore(() => _f.Runtime.Bridge.Watch(name)));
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
        Assert.Contains("no recording 20991231-000000-z.ltd2demo", AsCore(() => _f.Runtime.Bridge.Watch("20991231-000000-z.ltd2demo")));
    }

    [Fact]
    public void TheListCarriesEachGamesCardWithTheGamesIcons()
    {
        Directory.CreateDirectory(_f.Runtime.Record.Folder);
        var path = Path.Combine(_f.Runtime.Record.Folder, "20261014-130500-k.ltd2demo");
        var w = new DemoWriter(path, new DemoHeader { Map = "legiontd2", Queue = "Normal", GameVersion = "26.10", Slot = 1 }, background: false);
        w.Add(new DemoRecord { Kind = DemoKind.Server, Tick = 0, Tag = 2, Subject = 1, Payload = new byte[] { 1 } });
        w.Close(new DemoFooter
        {
            Result = "Won", Waves = 9,
            Card = new RecordingCard { Value = 925, WaveUnit = "kobra_unit_id", Opening = new[] { ("seedling_unit_id", 2) }, LegionIcon = "icons/Items/MastermindVariant8.png",
                Build = new[] { ("holy_avenger_unit_id", 2) } },
        });
        var json = AsCore(() => _f.Runtime.Bridge.RecordingsJson(20))!;
        Assert.Contains("\"value\":925", json);
        Assert.Contains("\"wave_icon\":\"hud/img/icons/kobra_unit_id.png\"", json);
        Assert.Contains("\"opening\":[{\"icon\":\"hud/img/icons/seedling_unit_id.png\",\"count\":2}]", json);
        Assert.Contains("\"legion_icon\":\"hud/img/icons/Items/MastermindVariant8.png\"", json);
        Assert.Contains("{\"icon\":\"hud/img/icons/holy_avenger_unit_id.png\",\"count\":2}", json);
    }

    // Each listed recording names the game version it was played on and whether it plays here.
    [Fact]
    public void AListedRecordingNamesItsGameVersionAndWhetherItPlaysHere()
    {
        Recording("20261014-120000-v.ltd2demo");
        var json = AsCore(() => _f.Runtime.Bridge.RecordingsJson(200))!;
        Assert.Contains("\"file\":\"20261014-120000-v.ltd2demo\"", json);
        Assert.Contains("\"version\":\"26.10\",\"replay\":\"current\"", json);
    }

    [Fact]
    public void OnlyTheModsMenuSetsTheReplayCatchUpAndOnlyToALevel()
    {
        Assert.Throws<ArgumentException>(() => _f.Runtime.Bridge.SetReplayCatchUp("fast"));
        Assert.Contains("not a catch-up level", AsCore(() => _f.Runtime.Bridge.SetReplayCatchUp("Fast")));
        Assert.Equal(CatchUp.Fastest, _f.Runtime.Config.ReplayCatchUp);
        try
        {
            Assert.Null(AsCore(() => _f.Runtime.Bridge.SetReplayCatchUp("smooth")));
            Assert.Equal(CatchUp.Smooth, _f.Runtime.Config.ReplayCatchUp);
        }
        finally { AsCore(() => _f.Runtime.Bridge.SetReplayCatchUp("fastest")); }
    }

    // The Mods menu's slider sets the game menu's opacity, saves it and tells the game's page; a
    // plugin cannot, and neither can a value outside 0 to 100.
    [Fact]
    public void OnlyTheModsMenuSetsTheGameMenuOpacityAndThePageHearsIt()
    {
        Assert.Throws<ArgumentException>(() => _f.Runtime.Bridge.SetGameMenuOpacity(40));
        Assert.Equal(CoreConfig.DefaultGameMenuOpacity, _f.Runtime.Config.GameMenuOpacity);
        Assert.Throws<ArgumentOutOfRangeException>(() => AsCore(() => { _f.Runtime.Bridge.SetGameMenuOpacity(101); return null; }));
        try
        {
            _f.Game.UiSent.Clear();
            AsCore(() => { _f.Runtime.Bridge.SetGameMenuOpacity(65); return null; });
            Assert.Equal(65, _f.Runtime.Config.GameMenuOpacity);
            Assert.Equal(65, CoreConfig.Load(_f.Runtime.Paths.CoreConfigPath).GameMenuOpacity);
            Assert.Contains(GameMenuBackdrop.Message(65), _f.Game.UiSent);
        }
        finally { AsCore(() => { _f.Runtime.Bridge.SetGameMenuOpacity(CoreConfig.DefaultGameMenuOpacity); return null; }); }
    }

    // The Mods menu's toggle turns the sandbox's free purchases off and saves it. A plugin cannot.
    [Fact]
    public void OnlyTheModsMenuSetsTheSandboxRefunds()
    {
        Assert.Throws<ArgumentException>(() => _f.Runtime.Bridge.SetSandboxRefunds(false));
        Assert.True(_f.Runtime.Config.SandboxRefunds);
        try
        {
            AsCore(() => { _f.Runtime.Bridge.SetSandboxRefunds(false); return null; });
            Assert.False(CoreConfig.Load(_f.Runtime.Paths.CoreConfigPath).SandboxRefunds);
        }
        finally { AsCore(() => { _f.Runtime.Bridge.SetSandboxRefunds(true); return null; }); }
    }

    // The Mods menu's toggle swaps Ctrl's part in the tooltips, saves it and tells the game's page;
    // a plugin cannot.
    [Fact]
    public void OnlyTheModsMenuSetsTheDetailedTooltipsAndThePageHearsIt()
    {
        Assert.Throws<ArgumentException>(() => _f.Runtime.Bridge.SetDetailedTooltips(true));
        Assert.False(_f.Runtime.Config.DetailedTooltips);
        try
        {
            _f.Game.UiSent.Clear();
            AsCore(() => { _f.Runtime.Bridge.SetDetailedTooltips(true); return null; });
            Assert.True(CoreConfig.Load(_f.Runtime.Paths.CoreConfigPath).DetailedTooltips);
            Assert.Contains(DetailedTooltips.Message(true), _f.Game.UiSent);
        }
        finally { AsCore(() => { _f.Runtime.Bridge.SetDetailedTooltips(false); return null; }); }
    }

    // The Mods menu's slider sets every plugin's slow call limit and saves it; a plugin cannot.
    [Fact]
    public void OnlyTheModsMenuSetsThePluginsTimeLimit()
    {
        Assert.Throws<ArgumentException>(() => _f.Runtime.Bridge.SetPluginHandlerMs(80));
        Assert.Throws<ArgumentOutOfRangeException>(() => AsCore(() => { _f.Runtime.Bridge.SetPluginHandlerMs(5); return null; }));
        try
        {
            AsCore(() => { _f.Runtime.Bridge.SetPluginHandlerMs(80); return null; });
            Assert.Equal(80, CoreConfig.Load(_f.Runtime.Paths.CoreConfigPath).PluginHandlerMs);
            Assert.Equal(80, _f.Runtime.Config.BudgetFor("some.plugin").HandlerMs);
            Assert.Equal(Budget.LeastStopMs, _f.Runtime.Bridge.HandlerStopMs("some.plugin"));
        }
        finally { AsCore(() => { _f.Runtime.Bridge.SetPluginHandlerMs(Budget.Default.HandlerMs); return null; }); }
    }

    [Fact]
    public void OnlyTheModsMenuBindsAKeyToAModifierAndOnlyAKeyThatIsNoModifier()
    {
        var applied = new List<IDictionary<string, string>>();
        _f.Runtime.ModifierKeysChanged = binds => applied.Add(new Dictionary<string, string>(binds));
        Assert.Throws<ArgumentException>(() => _f.Runtime.Bridge.SetModifierKey("shift", "Mouse0"));
        Assert.Equal("Mouse9 is no key", AsCore(() => _f.Runtime.Bridge.SetModifierKey("shift", "Mouse9")));
        Assert.Equal("a key acts as shift, ctrl or alt", AsCore(() => _f.Runtime.Bridge.SetModifierKey("meta", "Mouse0")));
        Assert.Empty(_f.Runtime.Config.ModifierKeys);
        Assert.Empty(applied);
        try
        {
            Assert.Null(AsCore(() => _f.Runtime.Bridge.SetModifierKey("shift", "Mouse0")));
            Assert.Equal("Mouse0", _f.Runtime.Config.ModifierKeys["shift"]);
            Assert.Equal("Mouse0", Assert.Single(applied)["shift"]);
            Assert.Null(AsCore(() => _f.Runtime.Bridge.SetModifierKey("shift", null)));
            Assert.Empty(_f.Runtime.Config.ModifierKeys);
        }
        finally { AsCore(() => _f.Runtime.Bridge.SetModifierKey("shift", null)); }
    }

    [Fact]
    public void OnlyTheModsMenuMovesTheOldRecordingsAndTheGameBeingRecordedStays()
    {
        Assert.Throws<ArgumentException>(() => _f.Runtime.Bridge.MoveOldRecordings());
        Assert.Empty(_f.Game.Moved);
        var path = Path.Combine(_f.Runtime.Record.Folder, "20261014-120000-now.ltd2demo");
        _f.Runtime.Record.CurrentFile = () => path;
        try
        {
            Assert.Null(AsCore(() => _f.Runtime.Bridge.MoveOldRecordings()));
            var moved = _f.Game.Moved.Single();
            Assert.Equal(_f.Runtime.Record.Folder, moved.Folder);
            Assert.Equal(path, moved.Current);
        }
        finally
        {
            _f.Runtime.Record.CurrentFile = null;
            _f.Game.Moved.Clear();
        }
    }

    [Fact]
    public void OnlyTheModsMenuSetsAReplaySettingAndOnlyToAValueItTakes()
    {
        Assert.Throws<ArgumentException>(() => _f.Runtime.Bridge.SetReplayView("replay_autotab_icons", "over"));
        Assert.Contains("expected over, alone or ground", AsCore(() => _f.Runtime.Bridge.SetReplayView("replay_autotab_icons", "Alone")));
        Assert.Contains("not a replay setting", AsCore(() => _f.Runtime.Bridge.SetReplayView("replay_catch_up", "fast")));
        Assert.Equal(AutotabIcons.Alone, _f.Runtime.Config.ReplayAutotabIcons);
        try
        {
            Assert.Null(AsCore(() => _f.Runtime.Bridge.SetReplayView("replay_autotab_icons", "over")));
            Assert.Equal(AutotabIcons.Over, _f.Runtime.Config.ReplayAutotabIcons);
            Assert.Null(AsCore(() => _f.Runtime.Bridge.SetReplayView("replay_start_timeline", "false")));
            Assert.False(_f.Runtime.Config.ReplayStartTimeline);
        }
        finally
        {
            AsCore(() => _f.Runtime.Bridge.SetReplayView("replay_autotab_icons", "alone"));
            AsCore(() => _f.Runtime.Bridge.SetReplayView("replay_start_timeline", "true"));
        }
    }

    // The Mods page lists a page of recordings and offers the rest: the bridge gives as many as
    // asked for and how many there are.
    [Fact]
    public void TheListGivesAsManyRecordingsAsAskedAndHowManyThereAre()
    {
        // Newer than every other test's, which share the folder.
        for (var i = 0; i < 25; i++) { Recording($"20271014-13{i:D2}00-p.ltd2demo"); }
        var all = Directory.GetFiles(_f.Runtime.Record.Folder, "*.ltd2demo").Length;
        var listing = Assert.IsAssignableFrom<IReadOnlyDictionary<string, object?>>(JsonTree.Parse(AsCore(() => _f.Runtime.Bridge.RecordingsJson(20))!));
        Assert.Equal(all.ToString(System.Globalization.CultureInfo.InvariantCulture), JsonTree.Str(listing, "total"));
        var listed = Assert.IsAssignableFrom<IReadOnlyList<object?>>(listing["recordings"]);
        Assert.Equal(20, listed.Count);
        Assert.Equal("20271014-132400-p.ltd2demo", JsonTree.Str(Assert.IsAssignableFrom<IReadOnlyDictionary<string, object?>>(listed[0]), "file"));
        Assert.Equal(20, _f.Runtime.Bridge.RecordingsPageSize);
        // A later page starts past the newest it skips.
        var second = Assert.IsAssignableFrom<IReadOnlyDictionary<string, object?>>(JsonTree.Parse(AsCore(() => _f.Runtime.Bridge.RecordingsJson(3, 20))!));
        var page = Assert.IsAssignableFrom<IReadOnlyList<object?>>(second["recordings"]);
        Assert.Equal(new[] { "20271014-130400-p.ltd2demo", "20271014-130300-p.ltd2demo", "20271014-130200-p.ltd2demo" },
            page.Select(r => JsonTree.Str(Assert.IsAssignableFrom<IReadOnlyDictionary<string, object?>>(r), "file")));
        // The other tests look for their own among the newest.
        foreach (var file in Directory.GetFiles(_f.Runtime.Record.Folder, "20271014-*")) { File.Delete(file); }
    }

    // The next page lists within a handler's budget, as the first page: a listing reads the page
    // after it ahead.
    [Fact]
    public async System.Threading.Tasks.Task AListingReadsTheNextPageAhead()
    {
        // Newer than every other test's, which share the folder.
        var paths = Enumerable.Range(0, 45).Select(i => Recording($"20281014-13{i:D2}00-r.ltd2demo")).OrderByDescending(p => p, StringComparer.Ordinal).ToList();
        AsCore(() => _f.Runtime.Bridge.RecordingsJson(20));
        await _f.Runtime.Bridge.RecordingsReadAhead.WaitAsync(TimeSpan.FromSeconds(10));
        Assert.All(paths.Take(40), p => Assert.True(RecordingList.IsRead(p), p));
        Assert.False(RecordingList.IsRead(paths[44]));
        foreach (var file in Directory.GetFiles(_f.Runtime.Record.Folder, "20281014-*")) { File.Delete(file); }
    }

    // A search or filter of the list looks at every recording: the index names each with what they
    // look at, newest first.
    [Fact]
    public void TheIndexNamesEveryRecordingWithWhatASearchLooksAt()
    {
        Assert.Throws<ArgumentException>(() => _f.Runtime.Bridge.RecordingIndexJson());
        // Newer than every other test's, which share the folder.
        Recording("20291014-130000-x.ltd2demo");
        Recording("20291014-140000-x.ltd2demo");
        var index = Assert.IsAssignableFrom<IReadOnlyList<object?>>(JsonTree.Parse(AsCore(() => _f.Runtime.Bridge.RecordingIndexJson())!));
        Assert.Equal(Directory.GetFiles(_f.Runtime.Record.Folder, "*.ltd2demo").Length, index.Count);
        var first = Assert.IsAssignableFrom<IReadOnlyDictionary<string, object?>>(index[0]);
        Assert.Equal("20291014-140000-x.ltd2demo", JsonTree.Str(first, "file"));
        Assert.Equal(("Normal", "Won", "26.10", "legiontd2"), (JsonTree.Str(first, "queue"), JsonTree.Str(first, "result"), JsonTree.Str(first, "version"), JsonTree.Str(first, "map")));
        foreach (var file in Directory.GetFiles(_f.Runtime.Record.Folder, "20291014-*")) { File.Delete(file); }
    }

    // A page of a searched list: the recordings it names, in its order, and nothing outside the folder.
    [Fact]
    public void NamedRecordingsListInTheirOrderAndOnlyFromTheFolder()
    {
        Assert.Throws<ArgumentException>(() => _f.Runtime.Bridge.RecordingsNamedJson("[]"));
        Recording("20261014-150500-n.ltd2demo");
        Recording("20261014-150600-n.ltd2demo");
        var json = AsCore(() => _f.Runtime.Bridge.RecordingsNamedJson(
            "[\"20261014-150500-n.ltd2demo\",\"../20261014-150600-n.ltd2demo\",\"none.ltd2demo\",\"20261014-150600-n.ltd2demo\"]"))!;
        var listing = Assert.IsAssignableFrom<IReadOnlyDictionary<string, object?>>(JsonTree.Parse(json));
        var listed = Assert.IsAssignableFrom<IReadOnlyList<object?>>(listing["recordings"]);
        Assert.Equal(new[] { "20261014-150500-n.ltd2demo", "20261014-150600-n.ltd2demo" },
            listed.Select(r => JsonTree.Str(Assert.IsAssignableFrom<IReadOnlyDictionary<string, object?>>(r), "file")));
        Assert.Contains("\"replay\":\"current\"", json);
        // At most a page of them.
        Assert.ThrowsAny<Exception>(() => AsCore(() => _f.Runtime.Bridge.RecordingsNamedJson("[" + string.Join(",", Enumerable.Repeat("\"a.ltd2demo\"", 21)) + "]")));
    }

    [Fact]
    public void TheListNamesEachRecordingsGame()
    {
        Recording("20261014-130000-c.ltd2demo");
        var json = AsCore(() => _f.Runtime.Bridge.RecordingsJson(20))!;
        Assert.Contains("\"file\":\"20261014-130000-c.ltd2demo\"", json);
        Assert.Contains("\"result\":\"Won\"", json);
    }

    [Fact]
    public void ARecordingIsDeletedByItsName()
    {
        var path = Recording("20261014-140000-d.ltd2demo");
        Assert.Null(AsCore(() => _f.Runtime.Bridge.DeleteRecording("20261014-140000-d.ltd2demo")));
        Assert.False(File.Exists(path));
    }

    [Theory]
    [InlineData("../proleak.yml")]
    [InlineData("sub/20261014-140000-e.ltd2demo")]
    [InlineData("20261014-140000-e.txt")]
    public void NothingOutsideTheRecordingsFolderIsDeleted(string name)
    {
        Directory.CreateDirectory(Path.Combine(_f.Runtime.Record.Folder, "sub"));
        var outside = Path.Combine(_f.Runtime.Record.Folder, name);
        File.WriteAllText(outside, "x");
        Assert.Contains("file name", AsCore(() => _f.Runtime.Bridge.DeleteRecording(name)));
        Assert.True(File.Exists(outside));
    }

    [Fact]
    public void TheRecordingBeingWrittenIsKept()
    {
        var path = Recording("20261014-140000-f.ltd2demo");
        _f.Runtime.Record.CurrentFile = () => path;
        try
        {
            Assert.Contains("this game is being recorded to it", AsCore(() => _f.Runtime.Bridge.DeleteRecording("20261014-140000-f.ltd2demo")));
            Assert.True(File.Exists(path));
        }
        finally { _f.Runtime.Record.CurrentFile = null; }
    }

    [Fact]
    public void TheRecordingPlayingIsKept()
    {
        var path = Recording("20261014-140000-g.ltd2demo");
        _f.Game.Watching = path;
        try
        {
            Assert.Contains("it is playing", AsCore(() => _f.Runtime.Bridge.DeleteRecording("20261014-140000-g.ltd2demo")));
            Assert.True(File.Exists(path));
        }
        finally { _f.Game.Watching = null; }
    }

    [Fact]
    public void OnlyTheModsMenuDeletes()
    {
        var path = Recording("20261014-140000-h.ltd2demo");
        Assert.Throws<ArgumentException>(() => _f.Main.Run(() => _f.Runtime.Bridge.DeleteRecording("20261014-140000-h.ltd2demo")));
        Assert.True(File.Exists(path));
    }

    [Fact]
    public void ARecordingIsSharedByItsNameWithWhatTheTabKeeps()
    {
        Recording("20261014-150000-a.ltd2demo");
        _f.Game.Shared.Clear();
        Assert.Null(AsCore(() => _f.Runtime.Bridge.SetShareKeep("[\"my_name\", \"ally_names\"]")));
        try
        {
            Assert.Null(AsCore(() => _f.Runtime.Bridge.ShareRecording("20261014-150000-a.ltd2demo")));
            var shared = Assert.Single(_f.Game.Shared);
            Assert.Equal("20261014-150000-a.ltd2demo", Path.GetFileName(shared.Path));
            Assert.Equal(ProLeak.Core.Recording.ShareKeep.MyName | ProLeak.Core.Recording.ShareKeep.AllyNames, shared.Keep);
            Assert.Contains("\"share_keep\":[\"my_name\",\"ally_names\"]", _f.Runtime.Bridge.RecordStatusJson());
        }
        finally { AsCore(() => _f.Runtime.Bridge.SetShareKeep("[\"my_name\"]")); }
    }

    [Fact]
    public void ImportCopiesIntoTheRecordingsFolderAndTheModsMenuHearsOnceItIsIn()
    {
        _f.Game.Imports.Clear();
        Assert.Null(AsCore(() => _f.Runtime.Bridge.ImportRecording()));
        Assert.Equal(_f.Runtime.Record.Folder, Assert.Single(_f.Game.Imports));
        Assert.False(_f.Runtime.Bridge.ImportedNow());
        _f.Game.Imported!();
        Assert.True(_f.Runtime.Bridge.ImportedNow());
        Assert.False(_f.Runtime.Bridge.ImportedNow());
    }

    [Fact]
    public void OnlyTheModsMenuImports()
    {
        _f.Game.Imports.Clear();
        Assert.Throws<ArgumentException>(() => _f.Main.Run(() => _f.Runtime.Bridge.ImportRecording()));
        Assert.Empty(_f.Game.Imports);
    }

    [Theory]
    [InlineData("../proleak.yml")]
    [InlineData("20261014-150000-b.txt")]
    public void NothingOutsideTheRecordingsFolderIsShared(string name)
    {
        File.WriteAllText(Path.Combine(_f.Runtime.Record.Folder, name), "x");
        _f.Game.Shared.Clear();
        Assert.Contains("file name", AsCore(() => _f.Runtime.Bridge.ShareRecording(name)));
        Assert.Empty(_f.Game.Shared);
    }

    [Fact]
    public void TheRecordingBeingWrittenIsNotShared()
    {
        var path = Recording("20261014-150000-c.ltd2demo");
        _f.Runtime.Record.CurrentFile = () => path;
        _f.Game.Shared.Clear();
        try
        {
            Assert.Contains("still being recorded", AsCore(() => _f.Runtime.Bridge.ShareRecording("20261014-150000-c.ltd2demo")));
            Assert.Empty(_f.Game.Shared);
        }
        finally { _f.Runtime.Record.CurrentFile = null; }
    }

    [Fact]
    public void AnUnknownKeepIsRefusedAndTheSettingStays()
    {
        Assert.Contains("everyone is none of", AsCore(() => _f.Runtime.Bridge.SetShareKeep("[\"everyone\"]")));
        Assert.Equal(ProLeak.Core.Recording.ShareKeep.MyName, _f.Runtime.Record.ShareKeep);
    }

    [Fact]
    public void OnlyTheModsMenuShares()
    {
        Recording("20261014-150000-d.ltd2demo");
        Assert.Throws<ArgumentException>(() => _f.Main.Run(() => _f.Runtime.Bridge.ShareRecording("20261014-150000-d.ltd2demo")));
        Assert.Throws<ArgumentException>(() => _f.Main.Run(() => _f.Runtime.Bridge.SetShareKeep("[]")));
    }

    [Fact]
    public void RecordingsListAndPlayWithRecordingOff()
    {
        _f.Runtime.Record.Set(false);
        Recording("20261014-150000-i.ltd2demo");
        Assert.Contains("20261014-150000-i.ltd2demo", AsCore(() => _f.Runtime.Bridge.RecordingsJson(20)));
        _f.Game.Recordings.Clear();
        Assert.Null(AsCore(() => _f.Runtime.Bridge.Watch("20261014-150000-i.ltd2demo")));
        Assert.Single(_f.Game.Recordings);
    }
}
