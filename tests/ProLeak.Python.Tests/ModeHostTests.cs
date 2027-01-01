using System;
using System.IO;
using System.Linq;
using ProLeak.Core.Gating;
using ProLeak.Server;
using Python.Runtime;
using Xunit;

namespace ProLeak.Python.Tests;

// Modes registered by plugins, started from the bridge (developer mode off), their server scope guarded.
[Collection("python")]
public class ModeHostTests
{
    private readonly PythonFixture _f;

    public ModeHostTests(PythonFixture f)
    {
        _f = f;
        _f.Game.ModePlayed = null;
        Exec("import proleak._runtime as r\nr._mode_seen = []");
    }

    private void Exec(string code) => _f.Main.Run(() =>
    {
        using (Py.GIL()) { PythonEngine.Exec(code); }
    });

    private string Seen() => _f.Main.Run(() =>
    {
        using (Py.GIL()) { return PythonEngine.Eval("','.join(__import__('proleak._runtime').__dict__['_runtime']._mode_seen)").ToString() ?? ""; }
    });

    private string? AsCore(Func<string?> call) => _f.Main.Run(() => _f.Host.Run(() =>
    {
        using var caller = _f.Host.Caller.Enter(ProLeak.Core.Logging.LogHub.CoreSource);
        return call();
    }));

    // A plugin whose main registers a mode and handlers through the bridge.
    private string Plugin(string stem, string main)
    {
        var id = PluginKit.UniqueId(stem);
        PluginKit.Write(_f.Runtime.Paths.Plugins, id, "import proleak._runtime as r\nb = r.bridge()\nseen = r._mode_seen\n" + main);
        _f.Main.Run(() => _f.Runtime.Plugins.DiscoverAndLoad());
        Assert.True(_f.Runtime.Plugins.IsRunning(id), string.Join("\n", _f.Errors.Select(e => e.Tb)));
        return id;
    }

    private void Disable(string id) => _f.Main.Run(() =>
    {
        _f.Runtime.Plugins.Request(ProLeak.Python.PluginRequestKind.Disable, id);
        _f.Runtime.Plugins.ProcessRequests();
    });

    // Plays the mode and runs the prepare step the game would, then the match to its start and a few ticks.
    private (MatchOptions Options, LocalMatch Match) Play(string mode, Action<MatchOptions>? tune = null)
    {
        var before = Seen().Length == 0 ? 0 : Seen().Split(',').Length;
        Assert.Null(AsCore(() => _f.Runtime.Bridge.ModePlay(mode)));
        // Its seats were read by running its setup once already: that run is not the game's.
        Exec($"import proleak._runtime as r\ndel r._mode_seen[{before}:]");
        var (_, prepare) = _f.Game.ModePlayed!.Value;
        // Lane 1's edges on the classic map: build areas sit on its squares.
        var o = new MatchOptions
        {
            PlayFabId = "ABCDEF0123456789", DisplayName = "Kidev", GameId = "abc123", RandomSeed = 1,
            LaneMinX = 8f, LaneMinZ = 77.5f, LaneMaxX = 17f, LaneMaxZ = 91.5f,
        };
        tune?.Invoke(o);
        Assert.Null(_f.Main.Run(() => prepare(o)));
        var m = _f.Main.Run(() => new LocalMatch(o));
        _f.Main.Run(() =>
        {
            m.Connected(1);
            m.Authenticate(1, o.PlayFabId, false);
            m.Tick(TimeSpan.FromSeconds(5));
            m.DoneLoading(1);
            m.FinishedLoading(1);
            m.TimeSynced(1);
            for (var ms = 5100; ms <= 6000; ms += 100) { m.Tick(TimeSpan.FromMilliseconds(ms)); }
        });
        return (o, m);
    }

    private void Ticks(LocalMatch m, int from, int to) => _f.Main.Run(() =>
    {
        for (var ms = from; ms <= to; ms += 100) { m.Tick(TimeSpan.FromMilliseconds(ms)); }
    });

    [Fact]
    public void AModeIsKnownByItsPluginAndName()
    {
        var a = Plugin("modea", "b.ModeRegister('rev', 'Reverse', 'A test mode.', 'legiontd2', 2, '', '', float('nan'), '', '', None)\n");
        var c = Plugin("modec", "b.ModeRegister('rev', 'Other reverse', 'A test mode.', 'legiontd2', 0, '', '', float('nan'), '', '', None)\n");
        var json = AsCore(() => _f.Runtime.Bridge.ModesJson())!;
        Assert.StartsWith("[{\"id\":\"proleak:classic\"", json);
        Assert.Contains($"\"id\":\"{a}:rev\",\"owner\":\"{a}\",\"name\":\"rev\",\"title\":\"Reverse\",\"map\":\"legiontd2\",\"players\":2", json);
        Assert.Contains($"\"id\":\"{c}:rev\"", json);
    }

    [Fact]
    public void LocalTeamsSeatsThePlainGameAndLeavesAModesLanesToItsSetup()
    {
        var a = Plugin("modeteams", "b.ModeRegister('duo', 'Duo', 'Two a side.', 'legiontd2_2v2', 0, '', '', float('nan'), '', '', None)\n");
        _f.Runtime.Config.LocalTeams = 4;
        try
        {
            Assert.Null(AsCore(() => _f.Runtime.Bridge.ModePlay($"{a}:duo")));
            Assert.Null(_f.Game.Local!.Teams);
            Assert.Null(AsCore(() => _f.Runtime.Bridge.PlayLocally()));
            Assert.Equal(4, _f.Game.Local!.Teams);
        }
        finally { _f.Runtime.Config.LocalTeams = null; }
    }

    [Fact]
    public void AModePlaysANormalGameWhenLocalGamesHaveCheats()
    {
        var a = Plugin("modesandbox", "b.ModeRegister('plain', 'Plain', 'Normal.', 'legiontd2', 0, '', '', float('nan'), '', '', None)\n");
        _f.Runtime.Config.LocalSandbox = true;
        try
        {
            Assert.Null(AsCore(() => _f.Runtime.Bridge.ModePlay($"{a}:plain")));
            Assert.False(_f.Game.Local!.Sandbox);
            // The plain local game keeps its sandbox.
            Assert.Null(AsCore(() => _f.Runtime.Bridge.PlayLocally()));
            Assert.True(_f.Game.Local!.Sandbox);
        }
        finally { _f.Runtime.Config.LocalSandbox = false; }
    }

    [Fact]
    public void ACardCarriesItsTooltipHueAndInfoAndTakesTheHelmetWithoutAPicture()
    {
        var a = Plugin("modecard", "b.ModeRegister('rev', 'Reverse', 'A test mode.', 'legiontd2', 0, '', 'Two lanes.', 120.0, 'Rules', 'Attack it.', None)\n"
            + "b.ModeRegister('plain', 'Plain', 'As it is.', 'legiontd2', 0, '', '', float('nan'), '', '', None)\n");
        var json = AsCore(() => _f.Runtime.Bridge.ModesJson())!;
        Assert.Contains($"\"id\":\"{a}:rev\",\"owner\":\"{a}\",\"name\":\"rev\",\"title\":\"Reverse\",\"map\":\"legiontd2\",\"players\":0,"
            + "\"subtitle\":\"A test mode.\",\"image\":\"../../proleak/mode-card.gif\",\"tooltip\":\"Two lanes.\",\"hue\":120,\"info\":\"Rules\",\"info_popup\":\"Attack it.\"", json);
        Assert.Contains("\"title\":\"Plain\",\"map\":\"legiontd2\",\"players\":0,\"subtitle\":\"As it is.\",\"image\":\"../../proleak/mode-card.gif\",\"tooltip\":\"\",\"hue\":null", json);
    }

    [Theory]
    [InlineData("'Rules', ''", "info link needs the info_popup")]
    [InlineData("'', 'Attack it.'", "info_popup needs the info link")]
    public void AnInfoLinkAndItsPopupComeTogether(string info, string reason)
    {
        Assert.Contains(reason, RegisterCard($"'', float('nan'), {info}"));
        Assert.Equal("ok", RegisterCard("'', float('nan'), 'Rules', 'Attack it.'"));
    }

    [Theory]
    [InlineData("-1.0")]
    [InlineData("360.5")]
    public void AHueIsZeroTo360Degrees(string hue)
    {
        Assert.Contains("hue is 0 to 360 degrees", RegisterCard($"'', {hue}, '', ''"));
        Assert.Equal("ok", RegisterCard("'', 360.0, '', ''"));
    }

    // A plugin registering a mode whose card has these tooltip, hue, info and popup; its error, or "ok".
    private string RegisterCard(string extras)
    {
        var id = PluginKit.UniqueId("card");
        PluginKit.Write(_f.Runtime.Paths.Plugins, id, "import proleak._runtime as r\nb = r.bridge()\ntry:\n" +
            $"    b.ModeRegister('m', 'Card', 'A card.', 'legiontd2', 0, '', {extras}, None)\n    r._mode_seen.append('ok')\n" +
            "except Exception as e:\n    r._mode_seen.append(str(e))\n");
        Exec("import proleak._runtime as r\nr._mode_seen = []");
        _f.Main.Run(() => _f.Runtime.Plugins.DiscoverAndLoad());
        return Seen();
    }

    [Fact]
    public void AModeIsRegisteredOnlyByAPluginForItself()
    {
        Assert.ThrowsAny<Exception>(() => _f.Main.Run(() => _f.Runtime.Bridge.ModeRegister("x", "X", "A test mode.", "legiontd2", 0, "", "", double.NaN, "", "", null)));
    }

    [Fact]
    public void SetupRunsInServerScopeAndOnlyTheModesHandlersHearTheServer()
    {
        var a = Plugin("modeb", @"
def setup(game):
    seen.append('setup')
    b.ModeSetSystem('waves', False)
b.ModeRegister('rev', 'Reverse', 'A test mode.', 'legiontd2', 0, '', '', float('nan'), '', '', setup)
def tick(ev):
    if 'tick-a' not in seen:
        seen.append('tick-a')
b.ModeOn('game.tick', False, 0, tick)
");
        Plugin("other", @"
def tick(ev):
    seen.append('tick-other')
b.ModeOn('game.tick', False, 0, tick)
");
        var (o, m) = Play($"{a}:rev");
        Ticks(m, 6100, 6300);
        Assert.Equal("setup,tick-a", Seen());
        Assert.False(o.Mode!.Systems.Waves);
        Assert.Equal($"{a}:rev", o.Mode.Id);
    }

    [Fact]
    public void OnlyModesThatAskAreRecordedAndTheGameItselfAlwaysIs()
    {
        var a = Plugin("moder", @"
b.ModeRegister('quiet', 'Quiet', 'Not recorded.', 'legiontd2', 0, '', '', float('nan'), '', '', None)
b.ModeRegister('kept', 'Kept', 'Recorded.', 'legiontd2', 0, '', '', float('nan'), '', '', None, '[]', True)
");
        Assert.False(_f.Runtime.Bridge.ModeRecords($"{a}:quiet"));
        Assert.True(_f.Runtime.Bridge.ModeRecords($"{a}:kept"));
        Assert.True(_f.Runtime.Bridge.ModeRecords(ProLeak.Python.Modes.ModeCatalog.ClassicId));
        Assert.True(_f.Runtime.Bridge.ModeRecords(null));
    }

    [Fact]
    public void OnlyTheRunningModesPluginTellsItsServer()
    {
        var a = Plugin("modet", @"
def heard(ev):
    seen.append(ev.message + ':' + str(ev.data['gold']))
b.ModeRegister('rev', 'Reverse', 'A test mode.', 'legiontd2', 0, '', '', float('nan'), '', '', None)
b.ModeOn('mode.message', False, 0, heard)
");
        var (_, m) = Play($"{a}:rev");
        using (var modes = System.Text.Json.JsonDocument.Parse(AsCore(() => _f.Runtime.Bridge.ModesJson())!))
        {
            var playing = modes.RootElement.EnumerateArray().Where(e => e.GetProperty("playing").GetBoolean()).Select(e => e.GetProperty("id").GetString());
            Assert.Equal(new[] { $"{a}:rev" }, playing);
        }
        Assert.Throws<ArgumentException>(() => _f.Main.Run(() => _f.Runtime.Bridge.ModeTell("someone.else", "boost", "{}")));
        _f.Main.Run(() => _f.Runtime.Bridge.ModeTell(a, "boost", "{\"gold\": 5}"));
        Ticks(m, 6100, 6300);
        Assert.Equal("boost:5", Seen());
    }

    private string[] PlayingIds()
    {
        using var modes = System.Text.Json.JsonDocument.Parse(AsCore(() => _f.Runtime.Bridge.ModesJson())!);
        return modes.RootElement.EnumerateArray().Where(e => e.GetProperty("playing").GetBoolean()).Select(e => e.GetProperty("id").GetString()!).ToArray();
    }

    // A mode game left, the next game (an official one, or the plain local game) plays no mode:
    // the mode's client code reads modes.playing as False there.
    [Fact]
    public void AModeStopsPlayingWhenItsLocalGameEnds()
    {
        var a = Plugin("modeend", @"
b.ModeRegister('rev', 'Reverse', 'A test mode.', 'legiontd2', 0, '', '', float('nan'), '', '', None)
");
        Play($"{a}:rev");
        Assert.Equal(new[] { $"{a}:rev" }, PlayingIds());
        _f.Main.Run(() => _f.Runtime.Bridge.LocalGameEnded());
        Assert.Empty(PlayingIds());
    }

    [Fact]
    public void ClientScopeCodeCannotReachTheServer()
    {
        var a = Plugin("modes", @"
import proleak
b.ModeRegister('rev', 'Reverse', 'A test mode.', 'legiontd2', 0, '', '', float('nan'), '', '', None)
@proleak.on('test.tick')
def client(ev):
    try:
        b.ModeSetSystem('waves', False)
        seen.append('client:ok')
    except Exception as e:
        seen.append('client:' + type(e).__name__)
");
        _f.Main.Run(() => _f.Bus.Post("test.tick", new ProLeak.Core.Events.DictionaryPayload(new System.Collections.Generic.Dictionary<string, object?> { ["n"] = 1 }), 1));
        var (o, _) = Play($"{a}:rev");
        _f.Main.Run(() => _f.Bus.Post("test.tick", new ProLeak.Core.Events.DictionaryPayload(new System.Collections.Generic.Dictionary<string, object?> { ["n"] = 2 }), 2));
        Assert.Equal("client:NotAllowedHereException,client:NotAllowedHereException", Seen());
        Assert.True(o.Mode!.Systems.Waves);
        Assert.Throws<NotAllowedHereException>(() => _f.Main.Run(() => o.Mode.Game!.Players));
    }

    [Fact]
    public void TurningTheModesPluginOffStopsTheMode()
    {
        var a = Plugin("modeoff", @"
b.ModeRegister('rev', 'Reverse', 'A test mode.', 'legiontd2', 0, '', '', float('nan'), '', '', None)
def tick(ev):
    seen.append('tick')
b.ModeOn('game.tick', False, 0, tick)
");
        var (o, m) = Play($"{a}:rev");
        _f.Main.Run(() =>
        {
            _f.Runtime.Plugins.Request(PluginRequestKind.Disable, a);
            _f.Runtime.Plugins.ProcessRequests();
        });
        var before = Seen().Split(',').Length;
        Ticks(m, 6100, 6500);
        Assert.Equal("the mode's plugin was turned off", o.Mode!.Fault);
        Assert.Equal(before, Seen().Split(',').Length);
        Assert.Contains(_f.Ring.Snapshot(a), r => r.Level == ProLeak.Core.Logging.LogLevel.Warning && r.Message == $"the mode {a}:rev stopped: the mode's plugin was turned off");
    }

    [Fact]
    public void AModeStoppedByAnErrorLogsWhereItWas()
    {
        var a = Plugin("modetrace", @"
b.ModeRegister('rev', 'Reverse', 'A test mode.', 'legiontd2', 0, '', '', float('nan'), '', '', None)
def deep_inside():
    raise ValueError('no such step')
def tick(ev):
    deep_inside()
b.ModeOn('game.tick', False, 0, tick)
");
        var (o, m) = Play($"{a}:rev");
        Ticks(m, 6100, 6300);
        Assert.Contains("no such step", o.Mode!.Fault);
        Assert.Contains(_f.Ring.Snapshot(a), r => r.Message.StartsWith($"the mode {a}:rev stopped: ") && r.Message.Contains("deep_inside"));
    }

    // Runs the test with every plugin's handler budget at `ms`, as plugin_handler_ms sets it.
    private void WithHandlerBudget(int ms, Action test)
    {
        var was = _f.Runtime.Config.PluginHandlerMs;
        _f.Runtime.Config.PluginHandlerMs = ms;
        try { test(); }
        finally { _f.Runtime.Config.PluginHandlerMs = was; }
    }

    // A mode whose game.tick handlers each run `ms` once, in the first tick they hear.
    private string Busy(string stem, int handlers, int ms) => Plugin(stem, $@"
import time
b.ModeRegister('rev', 'Reverse', 'A test mode.', 'legiontd2', 0, '', '', float('nan'), '', '', None)
def busy(ev):
    if len(seen) < {handlers}:
        seen.append('busy')
        began = time.perf_counter()
        while time.perf_counter() - began < {ms / 1000.0}:
            pass
for _ in range({handlers}):
    b.ModeOn('game.tick', False, 0, busy)
");

    [Fact]
    public void ASlowTickWarnsInTheLogAndTheModeGoesOn() => WithHandlerBudget(100, () =>
    {
        var a = Busy("modehitch", 3, 40);
        var (o, m) = Play($"{a}:rev");
        Ticks(m, 6100, 6300);
        Assert.Null(o.Mode!.Fault);
        Assert.Contains(_f.Ring.Snapshot(a), r => r.Level == ProLeak.Core.Logging.LogLevel.Warning && r.Message.StartsWith($"the mode {a}:rev ran ")
            && r.Message.Contains("past its 100 ms (its game.tick handler ran last;"));
    });

    [Fact]
    public void ATickWithinThePluginsHandlerBudgetIsNotSlow() => WithHandlerBudget(100, () =>
    {
        var a = Busy("modesteady", 1, 40);
        var (o, m) = Play($"{a}:rev");
        Ticks(m, 6100, 6300);
        Assert.Null(o.Mode!.Fault);
        Assert.Equal(100, o.Mode.TickBudgetMs);
        Assert.DoesNotContain(_f.Ring.Snapshot(a), r => r.Message.StartsWith($"the mode {a}:rev ran "));
    });

    [Fact]
    public void OneHandlerCallPastThePluginsHandlerBudgetOnlyWarns() => WithHandlerBudget(100, () =>
    {
        var a = Busy("modelong", 1, 150);
        var (o, m) = Play($"{a}:rev");
        Ticks(m, 6100, 6300);
        Assert.Null(o.Mode!.Fault);
        Assert.Contains(_f.Ring.Snapshot(a), r => r.Level == ProLeak.Core.Logging.LogLevel.Warning && r.Message.StartsWith($"the mode {a}:rev ran ")
            && r.Message.Contains("past its 100 ms (its game.tick handler ran last;"));
    });

    [Fact]
    public void AHandlerPastTheModesLimitForOneTickIsCutAndStopsTheMode()
    {
        var a = Busy("modeslow", 1, 20000);
        var clock = System.Diagnostics.Stopwatch.StartNew();
        var (o, m) = Play($"{a}:rev");
        Ticks(m, 6100, 6100);
        Assert.Equal($"its game.tick handler failed: {a} ran past its time budget", o.Mode!.Fault);
        Assert.InRange(clock.ElapsedMilliseconds, ModeRuntime.HangMs - 50, 2 * ModeRuntime.HangMs);
    }

    [Fact]
    public void APluginsModeDrivesTheServerThroughProleakModes()
    {
        var a = Plugin("modeapi", @"
import proleak
from proleak import modes
@modes.mode('rich', title='Rich', subtitle='Everyone is rich.')
def setup(game):
    game.waves.enabled = False
    game.economy.income = lambda player, default: 77
@modes.on('game.tick')
def tick(ev):
    if 'paid' not in seen:
        ev.game.players[0].gold += 5
        seen.append('paid')
@proleak.on('test.tick')
def client(ev):
    try:
        modes.game()
    except proleak.errors.NotAllowedHere:
        seen.append('client refused')
");
        var (o, m) = Play($"{a}:rich");
        Ticks(m, 6100, 6300);
        _f.Main.Run(() => _f.Bus.Post("test.tick", new ProLeak.Core.Events.DictionaryPayload(new System.Collections.Generic.Dictionary<string, object?> { ["n"] = 3 }), 3));
        Assert.Equal("paid,client refused", Seen());
        Assert.False(o.Mode!.Systems.Waves);
        Assert.Equal(77, o.Mode.Policies.Income!(1, 0));
        Assert.Null(o.Mode.Fault);
    }

    [Fact]
    public void AModeDividesAFlexibleBotsAreasAsTheGameStarts()
    {
        var a = Plugin("modebotareas", """
            from proleak import modes
            @modes.mode("split", title="Split", subtitle="Test mode.")
            def setup(game):
                game.lanes[1].human()
                game.lanes[2].bot(modes.bots.flexible())
                game.lanes[2].build_areas([modes.Area((28, 77.5, 37, 91.5))])
            @modes.on("game.started")
            def started(ev):
                bot = ev.game.bot(2)
                bot.areas = [(0, 0.75)]
                seen.append("areas:%s" % bot.areas)
                bot.areas = []
                seen.append("own:%s" % bot.areas)
            """);
        ProLeak.Server.Data.RegionInfo Region(float left) => new("Lane", left, 77.5f, left + 9f, 91.5f);
        var (o, _) = Play($"{a}:split", o => o.Lanes = new[] { 8f, 28f }.Select((x, i) => new LaneOption(i + 1, Region(x), Region(x), Region(x), null)).ToList());
        Assert.Null(o.Mode!.Fault);
        Assert.Equal("areas:[(0, 0.75)],own:[]", Seen());
    }

    [Fact]
    public void AModeSetsTheGamesOwnModesInItsSetup()
    {
        var a = Plugin("official", @"
from proleak import modes
@modes.mode('arcade', title='Arcade', subtitle='Twice the waves.')
def setup(game):
    game.special_mode = 'superhero'
    game.arcade_modes = ['fog', 'x2']
    seen.append(game.special_mode + ':' + '+'.join(game.arcade_modes))
    try:
        game.arcade_modes = ['x3']
    except ValueError as e:
        seen.append('refused')
");
        var (o, _) = Play($"{a}:arcade");
        Assert.Equal("superhero:x2+fog,refused", Seen());
        Assert.Equal((8, ArcadeModes.X2 | ArcadeModes.Fog), (o.SpecialMode, o.ArcadeModes));
    }

    [Fact]
    public void AModeSetsItsKingsFacingInItsSetup()
    {
        var a = Plugin("facing", @"
from proleak import modes
@modes.mode('facing', title='Facing', subtitle='Up the corridor.')
def setup(game):
    game.king_facing('west', 90)
    try:
        game.king_facing('north', 90)
    except ValueError:
        seen.append('refused')
");
        var (o, _) = Play($"{a}:facing");
        Assert.Equal("refused", Seen());
        Assert.Equal(90f, o.KingFacing[true]);
        Assert.False(o.KingFacing.ContainsKey(false));
    }

    [Fact]
    public void AModeGivesALaneABuildAreaAndChecksIt()
    {
        var a = Plugin("area", @"
from proleak import modes
@modes.mode('area', title='Area', subtitle='Build elsewhere.')
def setup(game):
    game.lanes[1].build_area(modes.Region('guard', (17, 45.5, 28, 56.5)), pull=(22.5, 60), leash=4)
    game.lanes[2].build_area((17, 45.5, 28, 56.5))
    for bad in (lambda: game.lanes[1].build_area((17, 45.5, 28)), lambda: game.lanes[1].build_area((17.2, 45.5, 28, 56.5)),
                lambda: game.lanes[1].build_area((17, 46, 28, 57)), lambda: game.lanes[1].leaks_at('Nowhere')):
        try:
            bad()
        except ValueError:
            seen.append('refused')
");
        var (o, _) = Play($"{a}:area");
        Assert.Equal("refused,refused,refused,refused", Seen());
        var guard = o.BuildAreas[1];
        Assert.Equal((17f, 45.5f, 28f, 56.5f, 22.5f, 60f), (guard.Area.MinX, guard.Area.MinZ, guard.Area.MaxX, guard.Area.MaxZ, guard.PullX, guard.PullZ));
        Assert.Equal(4f, guard.Leash);
        var plain = o.BuildAreas[2];
        Assert.Equal((22.5f, 56.5f), (plain.PullX, plain.PullZ));
        Assert.Null(plain.Leash);
    }

    [Fact]
    public void AModeMovesABuildAreaAndSetsASearchRangeWhileTheGameRuns()
    {
        var a = Plugin("moving", @"
from proleak import modes
@modes.mode('moving', title='Moving', subtitle='Build elsewhere later.')
def setup(game):
    game.lanes[1].build_area((17, 45.5, 28, 56.5))
    game.lanes[2].build_area((17, 45.5, 28, 56.5))
    game.lanes[2].build_area(None)
    game.lanes[2].leaks_at(None)
@modes.on('game.started')
def started(ev):
    game = ev.game
    game.lanes[1].build_area((18, 51.5, 27, 62.5), leash=2)
    # This map's crab has no combat row: it searches nowhere and takes no range.
    unit = game.spawn('crab_unit_id', 11, 20, 40)
    seen.append(f'{unit.search_range:g}')
    try:
        unit.search_range = 3
    except Exception as e:
        seen.append('no targets' if 'takes no targets' in str(e) else str(e))
    for bad in (lambda: setattr(unit, 'search_range', -1), lambda: game.lanes[1].build_area((18, 51.5, 27, 62))):
        try:
            bad()
        except ValueError:
            seen.append('refused')
");
        var (o, m) = Play($"{a}:moving");
        Ticks(m, 5100, 8000);
        Assert.Null(m.ModeFault);
        Assert.Equal("0,no targets,refused,refused", Seen());
        var moved = o.BuildAreas[1];
        Assert.Equal((18f, 51.5f, 27f, 62.5f), (moved.Area.MinX, moved.Area.MinZ, moved.Area.MaxX, moved.Area.MaxZ));
        Assert.Equal(2f, moved.Leash);
        Assert.False(o.BuildAreas.ContainsKey(2));
        Assert.False(o.LeakRegions.ContainsKey(2));
    }

    [Fact]
    public void AModePlaysEffectsAndAnimationsAndSetsAUnitsMostMana()
    {
        var a = Plugin("show", @"
from proleak import modes
@modes.mode('show', title='Show', subtitle='Effects.')
def setup(game):
    pass
@modes.on('game.started')
def started(ev):
    game = ev.game
    game.effect('teleport_effect_id', 20, 40)
    unit = game.spawn('crab_unit_id', 11, 20, 40)
    unit.max_mana = 12
    unit.mana = 30
    unit.animate('Spell')
    seen.append(f'{unit.max_mana:g}:{unit.mana:g}')
    for bad in (lambda: game.effect('Particles/VFX/Teleport.pkfx', 20, 40), lambda: unit.animate('Dance')):
        try:
            bad()
        except ValueError:
            seen.append('refused')
");
        var (_, m) = Play($"{a}:show");
        Ticks(m, 5100, 8000);
        Assert.Equal("12:12,refused,refused", Seen());
    }

    [Fact]
    public void AModeSetsAWeeklyChallengeInItsSetup()
    {
        var a = Plugin("weekly", @"
from proleak import modes
@modes.mode('weekly', title='Weekly', subtitle='Beat it.')
def setup(game):
    try:
        game.challenge = '{""leakPercent"": 3}'
    except ValueError:
        seen.append('refused')
    game.challenge = '{""displayName"": ""Rival"", ""leakPercent"": 30, ""towerBuild"": {""Towers"": [], ""Gold"": 10, ""Wave"": 4}}'
    seen.append(str('Rival' in game.challenge))
");
        var (o, _) = Play($"{a}:weekly");
        Assert.Equal("refused,True", Seen());
        Assert.Equal(4, ChallengeBuild.Parse(o.Challenge!).Wave);
    }

    // A plugin registering one mode with this subtitle and image; the error it got, or "ok".
    // `manifest` adds lines to its plugin.yml.
    private string Register(string subtitle, string image, Action<string>? files = null, string? manifest = null)
    {
        var id = PluginKit.UniqueId("card");
        var dir = PluginKit.Write(_f.Runtime.Paths.Plugins, id, "import proleak._runtime as r\nb = r.bridge()\ntry:\n" +
            $"    b.ModeRegister('m', 'Card', {Quoted(subtitle)}, 'legiontd2', 0, {Quoted(image)}, '', float('nan'), '', '', None)\n    r._mode_seen.append('ok')\n" +
            "except Exception as e:\n    r._mode_seen.append(str(e))\n", manifest);
        files?.Invoke(dir);
        Exec("import proleak._runtime as r\nr._mode_seen = []");
        _f.Main.Run(() => _f.Runtime.Plugins.DiscoverAndLoad());
        return Seen();
    }

    private static string Quoted(string s) => "'" + s.Replace("'", "\\'") + "'";

    [Fact]
    public void AModeNeedsATitleAndASubtitle()
    {
        Assert.Contains("a mode needs a title and a subtitle", Register("", ""));
    }

    [Theory]
    [InlineData("../outside.png", "inside its plugin folder")]
    [InlineData("missing.png", "there is no file")]
    [InlineData("card.gif", "PNG or JPG")]
    [InlineData("big.png", "2 MB")]
    public void AModeImageIsAPictureInItsPluginFolder(string image, string reason)
    {
        Assert.Contains(reason, Register("A card.", image, dir =>
        {
            File.WriteAllBytes(Path.Combine(dir, "card.gif"), new byte[] { 1 });
            File.WriteAllBytes(Path.Combine(dir, "big.png"), new byte[2 * 1024 * 1024 + 1]);
        }));
    }

    [Fact]
    public void AModesImageIsSharedWithTheGameAndOtherwiseItIsTheHelmet()
    {
        Assert.Equal("ok", Register("A card.", "art/card.png", dir =>
        {
            Directory.CreateDirectory(Path.Combine(dir, "art"));
            File.WriteAllBytes(Path.Combine(dir, "art", "card.png"), new byte[] { 137, 80, 78, 71 });
        }));
        var (owner, path) = _f.Game.SharedImages.Last();
        Assert.EndsWith(Path.Combine("art", "card.png"), path);
        var json = AsCore(() => _f.Runtime.Bridge.ModesJson())!;
        Assert.Contains($"\"subtitle\":\"A card.\",\"image\":\"../../proleak/modes/{owner}/card.png\"", json);
        Assert.Equal("ok", Register("Plain.", ""));
        Assert.Contains("\"subtitle\":\"Plain.\",\"image\":\"../../proleak/mode-card.gif\"", AsCore(() => _f.Runtime.Bridge.ModesJson())!);
        Assert.Contains("\"id\":\"proleak:classic\",\"owner\":\"proleak\",\"name\":\"classic\",\"title\":\"ProLeak Local\"", json);
    }

    [Fact]
    public void AModeWithoutAnImageShowsTheCardItsPluginGives()
    {
        static void Pictures(string dir)
        {
            File.WriteAllBytes(Path.Combine(dir, "card.png"), new byte[] { 137, 80, 78, 71 });
            File.WriteAllBytes(Path.Combine(dir, "own.png"), new byte[] { 137, 80, 78, 71 });
        }
        Assert.Equal("ok", Register("From the manifest.", "", Pictures, "card: card.png\n"));
        var (owner, path) = _f.Game.SharedImages.Last();
        Assert.EndsWith(Path.DirectorySeparatorChar + "card.png", path);
        Assert.Contains($"\"subtitle\":\"From the manifest.\",\"image\":\"../../proleak/modes/{owner}/card.png\"", AsCore(() => _f.Runtime.Bridge.ModesJson())!);
        // The mode's own image wins over the plugin's card.
        Assert.Equal("ok", Register("Its own.", "own.png", Pictures, "card: card.png\n"));
        Assert.EndsWith(Path.DirectorySeparatorChar + "own.png", _f.Game.SharedImages.Last().Path);
    }

    [Fact]
    public void APluginCardThatIsMissingRefusesItsModes()
    {
        Assert.Contains("there is no file card.png", Register("No file.", "", null, "card: card.png\n"));
    }

    [Fact]
    public void PoliciesAnsweringWithListsAndNumbersAreReadSafely()
    {
        // The server asks policies on its own thread, holding no Python lock: each answer must be
        // read and let go under the lock (a list answer let go without it crashed the game).
        var a = Plugin("modelist", @"
from proleak import modes
@modes.mode('lists', title='Lists', subtitle='Policies answering with lists.')
def setup(game):
    game.waves.units = lambda wave, lane: ['crab_unit_id'] * 3 if lane == 1 else None
    game.economy.income = lambda player, default: 7
    game.mercenaries.delivery = lambda player, lane: 6
");
        var (o, _) = Play($"{a}:lists");
        for (var i = 0; i < 2000; i++)
        {
            Assert.Equal(3, o.Mode!.Policies.WaveUnits!(1, 1)!.Count);
            Assert.Null(o.Mode.Policies.WaveUnits!(1, 2));
            Assert.Equal(7, o.Mode.Policies.Income!(1, 0));
            Assert.Equal(6, o.Mode.Policies.Delivery!(1, 2));
        }
        GC.Collect();
        GC.WaitForPendingFinalizers();
        Assert.Equal(3, o.Mode!.Policies.WaveUnits!(1, 1)!.Count);
    }

    [Fact]
    public void ASetupThatFailsStartsNothing()
    {
        var a = Plugin("modebad", @"
def setup(game):
    raise ValueError('no lanes for you')
b.ModeRegister('rev', 'Reverse', 'A test mode.', 'legiontd2', 0, '', '', float('nan'), '', '', setup)
");
        Assert.Contains("no lanes for you", AsCore(() => _f.Runtime.Bridge.ModePlay($"{a}:rev")));
        Assert.Null(_f.Game.ModePlayed);
        Assert.Null(_f.Runtime.Bridge.GameModes.Running);
    }

    [Fact]
    public void AModeNamingNoMapPlaysLocalMapOrTheOneItsLanesCallForWithTheLocalOptions()
    {
        var a = Plugin("modemap", "b.ModeRegister('any', 'Any', 'A test mode.', '', 0, '', '', float('nan'), '', '', None)\n"
            + "b.ModeRegister('two', 'Two', 'A test mode.', 'legiontd2_2v2', 0, '', '', float('nan'), '', '', None)\n");
        var c = _f.Runtime.Config;
        try
        {
            c.LocalSeasonal = c.LocalShowAllReady = c.LocalMaphackShowsKing = true;
            c.LocalSeed = 77;
            c.LocalExperimental.Add(ProLeak.Core.Config.CoreConfig.SharedLuck);
            Assert.Null(AsCore(() => _f.Runtime.Bridge.ModePlay($"{a}:any")));
            Assert.Null(_f.Game.Local!.Map);
            Assert.True(_f.Game.Local.Seasonal && _f.Game.Local.ShowAllReady && _f.Game.Local.MaphackShowsKing);
            // A mode plays from the seed set, and without the experimental features.
            Assert.Equal(77, _f.Game.Local.Seed);
            Assert.Empty(_f.Game.Local.Experimental);
            c.LocalMap = "legiontd2";
            Assert.Null(AsCore(() => _f.Runtime.Bridge.ModePlay($"{a}:any")));
            Assert.Equal("legiontd2", _f.Game.Local!.Map);
            Assert.Null(AsCore(() => _f.Runtime.Bridge.ModePlay($"{a}:two")));
            Assert.Equal("legiontd2_2v2", _f.Game.Local!.Map);
        }
        finally
        {
            c.LocalSeasonal = c.LocalShowAllReady = c.LocalMaphackShowsKing = false;
            c.LocalSeed = null;
            c.LocalExperimental.Clear();
            c.LocalMap = null;
        }
    }

    // A mode's own assets load as its server starts, and its plugin may use them while it plays.
    [Fact]
    public void AModesAssetsLoadAsItsServerStartsAndServeItsPluginWhileItPlays()
    {
        const string Snow = "Particles/VFX/Environment/FallingSnow.pkfx";
        string Snowing(string stem, string register) => Plugin(stem, register + "from proleak import assets, timers\n"
            + $"def snow():\n    arm()\n    try:\n        assets.play_effect('{Snow}', 1, 2)\n        seen.append('snow')\n"
            + "    except Exception as e:\n        seen.append('refused' if 'not registered' in str(e) else str(e))\n"
            + "def arm():\n    global t\n    t = timers.on_frame(lambda: (t.cancel(), snow()))\narm()\n");
        var a = Snowing("modefx", $"b.ModeRegister('fx', 'Fx', 'A test mode.', '', 0, '', '', float('nan'), '', '', None, '[\"{Snow}\"]')\n");
        var other = Snowing("modefy", "");
        try
        {
            _f.Game.Precached.Clear();
            _f.Game.Screened.Clear();
            _f.Main.Run(() => _f.Runtime.Tick(1));
            Assert.Equal("refused,refused", Seen());
            Play($"{a}:fx");
            // A mode's assets load while its server starts, behind the game's loading screen.
            Assert.Equal(new[] { Snow }, _f.Game.Precached);
            Assert.Empty(_f.Game.Screened);
            var local = new ConnectionStateMachine();
            local.OnWelcome("Custom", true, "proleak-local:1");
            _f.Conn.Current = local.Current;
            _f.Main.Run(() => _f.Runtime.Tick(2));
            Assert.Equal("refused,refused,snow,refused", Seen());
        }
        finally
        {
            _f.Conn.Current = ConnectionSnapshot.Menu;
            Disable(a);
            Disable(other);
        }
    }

    [Fact]
    public void AnUnknownModeIsNamed()
    {
        Assert.Equal("there is no mode nobody:x", AsCore(() => _f.Runtime.Bridge.ModePlay("nobody:x")));
        Assert.Null(_f.Game.ModePlayed);
    }
}
