using System;
using System.Linq;
using ProLeak.Core.Lobby;
using Python.Runtime;
using Xunit;

namespace ProLeak.Python.Tests;

// The seats a mode gives the lobby, read by running its setup on a game that never starts.
[Collection("python")]
public class ModeSeatsTests
{
    private readonly PythonFixture _f;

    public ModeSeatsTests(PythonFixture f)
    {
        _f = f;
        _f.Main.Run(() =>
        {
            using (Py.GIL()) { PythonEngine.Exec("import proleak._runtime as r\nr._mode_seen = []"); }
        });
    }

    private string Plugin(string stem, string main)
    {
        var id = PluginKit.UniqueId(stem);
        PluginKit.Write(_f.Runtime.Paths.Plugins, id, "import proleak._runtime as r\nfrom proleak import modes\nb = r.bridge()\nseen = r._mode_seen\n" + main);
        _f.Main.Run(() => _f.Runtime.Plugins.DiscoverAndLoad());
        Assert.True(_f.Runtime.Plugins.IsRunning(id), string.Join("\n", _f.Errors.Select(e => e.Tb)));
        return id;
    }

    private ModeSeats? Seats(string id, string name) =>
        _f.Main.Run(() => _f.Runtime.Bridge.GameModes.Seats(_f.Runtime.Bridge.GameModes.Catalog.Find($"{id}:{name}", null)!));

    private int SetupRuns() => _f.Main.Run(() =>
    {
        using (Py.GIL()) { return PythonEngine.Eval("len(__import__('proleak._runtime').__dict__['_runtime']._mode_seen)").As<int>(); }
    });

    [Fact]
    public void AOnePlayerModeSeatsOne()
    {
        var id = Plugin("seatsolo", @"
@modes.mode('solo', title='Solo', subtitle='One lane.', map='legiontd2_2v2')
def setup(game):
    game.lanes[1].human()
    game.lanes[5].bot(modes.bots.basic())
");
        var s = Seats(id, "solo")!;
        Assert.Equal((1, 0, 0, 0), (s.RedHuman, s.RedOpen, s.BlueHuman, s.BlueOpen));
        Assert.Equal((1, 1), (s.Min, s.Max));
    }

    [Fact]
    public void OpenLanesWidenWhatAModeTakes()
    {
        var id = Plugin("seatcrew", @"
@modes.mode('crew', title='Crew', subtitle='Up to four.', map='legiontd2_2v2')
def setup(game):
    game.lanes[1].human()
    for slot in (2, 3, 4):
        game.lanes[slot].open()
    for slot in (5, 6, 7, 8):
        game.lanes[slot].bot(modes.bots.basic())
");
        var s = Seats(id, "crew")!;
        Assert.Equal((1, 3, 0, 0), (s.RedHuman, s.RedOpen, s.BlueHuman, s.BlueOpen));
        Assert.Equal((1, 4), (s.Min, s.Max));
    }

    [Fact]
    public void AModeOfOpenLanesPlaysAloneOrWithEveryoneOnOneTeam()
    {
        var id = Plugin("seatopen", @"
@modes.mode('open', title='Open', subtitle='Any seat.', map='legiontd2_2v2')
def setup(game):
    for slot in (1, 2, 5, 6):
        game.lanes[slot].open(modes.bots.basic())
");
        var s = Seats(id, "open")!;
        Assert.Equal((0, 2, 0, 2), (s.RedHuman, s.RedOpen, s.BlueHuman, s.BlueOpen));
        Assert.Equal((1, 4), (s.Min, s.Max));
    }

    [Fact]
    public void ASetupThatRaisesGivesNoSeatsAndTheRunningModeStays()
    {
        var id = Plugin("seatbroken", @"
@modes.mode('broken', title='Broken', subtitle='It raises.')
def setup(game):
    raise RuntimeError('no')
");
        Assert.Null(Seats(id, "broken"));
        Assert.Null(_f.Runtime.Bridge.GameModes.Running);
    }

    [Fact]
    public void SeatsAreReadOnceForEachRegisteredMode()
    {
        var id = Plugin("seatonce", @"
@modes.mode('once', title='Once', subtitle='Counted.')
def setup(game):
    seen.append('setup')
    game.lanes[1].human()
");
        Seats(id, "once");
        Seats(id, "once");
        Assert.Equal(1, SetupRuns());
    }

    private string? PlayAsCore(string mode) => _f.Main.Run(() => _f.Host.Run(() =>
    {
        using var caller = _f.Host.Caller.Enter(ProLeak.Core.Logging.LogHub.CoreSource);
        return _f.Runtime.Bridge.ModePlay(mode);
    }));

    [Fact]
    public void AModeTheLobbyCannotPlayIsRefusedWithItsCardsReason()
    {
        var id = Plugin("seatplay", @"
@modes.mode('alone', title='Alone', subtitle='One lane.')
def setup(game):
    game.lanes[1].human()
");
        var two = new LobbyView(9000, 1, LobbyRole.Leader, InvitePolicy.Leader, new[]
        {
            new LobbyMember(1, "Lea", "LLLLLLLLLLLLLLLL", Team.None, MemberState.Menu, Array.Empty<PluginHeld>(), true, "0.7.0", true),
            new LobbyMember(2, "Ann", "AAAAAAAAAAAAAAAA", Team.None, MemberState.Menu, Array.Empty<PluginHeld>(), false, "0.7.0", true),
        }, "", "", false, false, null);
        _f.Game.ModePlayed = null;
        _f.Runtime.Bridge.GameModes.LobbyView = () => two;
        try
        {
            Assert.Equal("Alone is for 1 player. The lobby has 2.", PlayAsCore($"{id}:alone"));
            Assert.Null(_f.Game.ModePlayed);
        }
        finally { _f.Runtime.Bridge.GameModes.LobbyView = () => LobbyView.None; }
        Assert.Null(PlayAsCore($"{id}:alone"));
        Assert.NotNull(_f.Game.ModePlayed);
    }

    [Fact]
    public void TheCardsCarryTheirLobbyState()
    {
        var id = Plugin("seatcard", @"
@modes.mode('one', title='One', subtitle='Alone.')
def setup(game):
    game.lanes[1].human()
");
        var json = _f.Main.Run(() => _f.Host.Run(() =>
        {
            using var caller = _f.Host.Caller.Enter(ProLeak.Core.Logging.LogHub.CoreSource);
            return _f.Runtime.Bridge.ModesJson();
        }));
        Assert.Contains($"\"id\":\"{id}:one\"", json);
        Assert.Contains("\"card\":{\"enabled\":true,\"reason\":\"\",\"ask_install\":[],\"leader_updates\":false}", json);
    }
}
