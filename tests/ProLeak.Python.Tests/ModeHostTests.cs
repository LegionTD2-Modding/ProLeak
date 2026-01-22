using System;
using System.Linq;
using ProLeak.Core.Gating;
using ProLeak.Server;
using Python.Runtime;
using Xunit;

namespace ProLeak.Python.Tests;

// Modes registered by plugins, started from the bridge, their server scope guarded.
[Collection("python")]
public class ModeHostTests : IDisposable
{
    private readonly PythonFixture _f;

    public ModeHostTests(PythonFixture f)
    {
        _f = f;
        _f.Game.ModePlayed = null;
        _f.Runtime.Config.Dev = true;
        Exec("import proleak._runtime as r\nr._mode_seen = []");
    }

    public void Dispose() => _f.Runtime.Config.Dev = false;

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

    // Plays the mode and runs the prepare step the game would, then the match to its start and a few ticks.
    private (MatchOptions Options, LocalMatch Match) Play(string mode)
    {
        Assert.Null(AsCore(() => _f.Runtime.Bridge.ModePlay(mode)));
        var (_, prepare) = _f.Game.ModePlayed!.Value;
        var o = new MatchOptions { PlayFabId = "ABCDEF0123456789", DisplayName = "Kidev", GameId = "abc123", RandomSeed = 1 };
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
        var a = Plugin("modea", "b.ModeRegister('rev', 'Reverse', 'legiontd2', 2, None)\n");
        var c = Plugin("modec", "b.ModeRegister('rev', 'Other reverse', 'legiontd2', 0, None)\n");
        var json = AsCore(() => _f.Runtime.Bridge.ModesJson())!;
        Assert.StartsWith("[{\"id\":\"proleak:classic\"", json);
        Assert.Contains($"\"id\":\"{a}:rev\",\"owner\":\"{a}\",\"name\":\"rev\",\"title\":\"Reverse\",\"map\":\"legiontd2\",\"players\":2", json);
        Assert.Contains($"\"id\":\"{c}:rev\"", json);
    }

    [Fact]
    public void AModeIsRegisteredOnlyByAPluginForItself()
    {
        Assert.ThrowsAny<Exception>(() => _f.Main.Run(() => _f.Runtime.Bridge.ModeRegister("x", "X", "legiontd2", 0, null)));
    }

    [Fact]
    public void SetupRunsInServerScopeAndOnlyTheModesHandlersHearTheServer()
    {
        var a = Plugin("modeb", @"
def setup(game):
    seen.append('setup')
    b.ModeSetSystem('waves', False)
b.ModeRegister('rev', 'Reverse', 'legiontd2', 0, setup)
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
    public void ClientScopeCodeCannotReachTheServer()
    {
        var a = Plugin("modes", @"
import proleak
b.ModeRegister('rev', 'Reverse', 'legiontd2', 0, None)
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
b.ModeRegister('rev', 'Reverse', 'legiontd2', 0, None)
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
    }

    [Fact]
    public void AHandlerPastItsBudgetStopsTheMode()
    {
        var a = Plugin("modeslow", @"
import time
b.ModeRegister('rev', 'Reverse', 'legiontd2', 0, None)
def tick(ev):
    time.sleep(1)
b.ModeOn('game.tick', False, 0, tick)
");
        var (o, m) = Play($"{a}:rev");
        var clock = System.Diagnostics.Stopwatch.StartNew();
        Ticks(m, 6100, 6100);
        Assert.True(clock.ElapsedMilliseconds < 900);
        Assert.NotNull(o.Mode!.Fault);
    }

    [Fact]
    public void APluginsModeDrivesTheServerThroughProleakModes()
    {
        var a = Plugin("modeapi", @"
import proleak
from proleak import modes
@modes.mode('rich', title='Rich')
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
    public void ASetupThatFailsStartsNothing()
    {
        var a = Plugin("modebad", @"
def setup(game):
    raise ValueError('no lanes for you')
b.ModeRegister('rev', 'Reverse', 'legiontd2', 0, setup)
");
        Assert.Null(AsCore(() => _f.Runtime.Bridge.ModePlay($"{a}:rev")));
        var (_, prepare) = _f.Game.ModePlayed!.Value;
        var o = new MatchOptions();
        Assert.Contains("no lanes for you", _f.Main.Run(() => prepare(o)));
        Assert.Null(o.Mode);
    }

    [Fact]
    public void AnUnknownModeIsNamed()
    {
        Assert.Equal("there is no mode nobody:x", AsCore(() => _f.Runtime.Bridge.ModePlay("nobody:x")));
        Assert.Null(_f.Game.ModePlayed);
    }
}
