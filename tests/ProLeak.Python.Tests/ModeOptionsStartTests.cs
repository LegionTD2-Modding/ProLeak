using System;
using System.IO;
using System.Linq;
using ProLeak.Core.Lobby;
using ProLeak.Core.Text;
using ProLeak.Server;
using Python.Runtime;
using Xunit;

namespace ProLeak.Python.Tests;

// A mode's options: the card carries them with the values saved, Play starts the game with the
// values chosen (saved for the next game), and the seat function, the setup and the map read them.
[Collection("python")]
public sealed class ModeOptionsStartTests : IDisposable
{
    private readonly PythonFixture _f;

    public ModeOptionsStartTests(PythonFixture f)
    {
        _f = f;
        _f.Game.ModePlayed = null;
        _f.Main.Run(() =>
        {
            using (Py.GIL()) { PythonEngine.Exec("import proleak._runtime as r\nr._mode_seen = []"); }
        });
    }

    public void Dispose() => _f.Runtime.Bridge.GameModes.LobbyView = () => LobbyView.None;

    private const string Options = "options=[modes.option('game', 'versus', choices=['survival', 'versus']), modes.option('wave_seconds', 30, min=5, max=300)]";

    private string Plugin(string stem, string main)
    {
        var id = PluginKit.UniqueId(stem);
        PluginKit.Write(_f.Runtime.Paths.Plugins, id, "import proleak._runtime as r\nfrom proleak import modes\nseen = r._mode_seen\n" + main);
        _f.Main.Run(() => _f.Runtime.Plugins.DiscoverAndLoad());
        Assert.True(_f.Runtime.Plugins.IsRunning(id), string.Join("\n", _f.Errors.Select(e => e.Tb)));
        return id;
    }

    private string Seen() => _f.Main.Run(() =>
    {
        using (Py.GIL()) { return PythonEngine.Eval("','.join(__import__('proleak._runtime').__dict__['_runtime']._mode_seen)").ToString() ?? ""; }
    });

    private string? Play(string mode, string? options) => _f.Main.Run(() => _f.Host.Run(() =>
    {
        using var caller = _f.Host.Caller.Enter(ProLeak.Core.Logging.LogHub.CoreSource);
        return _f.Runtime.Bridge.ModePlay(mode, options);
    }));

    private string? Prepare(MatchOptions o) => _f.Main.Run(() => _f.Game.ModePlayed!.Value.Prepare(o));

    private System.Collections.Generic.IReadOnlyDictionary<string, object?> Card(string id) => _f.Main.Run(() =>
        (JsonTree.Parse(_f.Runtime.Bridge.ModesJson()) as System.Collections.Generic.IReadOnlyList<object?>)!
        .Cast<System.Collections.Generic.IReadOnlyDictionary<string, object?>>().Single(m => m["id"] as string == id));

    [Fact]
    public void TheSetupAndTheSeatFunctionReadTheValuesChosen()
    {
        var id = Plugin("optread", $@"
def seat(lobby):
    seen.append('seat ' + lobby.options['game'])
    return {{1: lobby.players[0]}}

@modes.mode('opts', title='Opts', subtitle='Options.', seat=seat, {Options})
def setup(game):
    seen.append('setup ' + game.options['game'] + ' ' + str(game.options['wave_seconds']))
");
        Assert.Null(Play($"{id}:opts", "{\"game\": \"survival\", \"wave_seconds\": 45}"));
        Assert.Null(Prepare(new MatchOptions()));
        Assert.EndsWith("seat survival,setup survival 45", Seen());
    }

    [Fact]
    public void TheValuesChosenAreSavedForTheNextGameAndTheCard()
    {
        var id = Plugin("optsave", $@"
@modes.mode('opts', title='Opts', subtitle='Options.', {Options})
def setup(game):
    game.lanes[1].human()
    seen.append(str(game.options['wave_seconds']))
");
        Assert.Null(Play($"{id}:opts", "{\"game\": \"survival\", \"wave_seconds\": 45}"));
        Assert.True(File.Exists(Path.Combine(_f.Runtime.Paths.Config, id + ".mode.opts.yml")));
        Assert.Null(Play($"{id}:opts", null));
        Assert.Null(Prepare(new MatchOptions()));
        Assert.EndsWith("45", Seen());
        var rows = (Card($"{id}:opts")["options"] as System.Collections.Generic.IReadOnlyList<object?>)!;
        var wave = rows.Cast<System.Collections.Generic.IReadOnlyDictionary<string, object?>>().Single(r => r["key"] as string == "wave_seconds");
        Assert.Equal("45", wave["value"]);
    }

    [Fact]
    public void AValueOutOfRangeIsRefusedWithTheReason()
    {
        var id = Plugin("optbad", $@"
@modes.mode('opts', title='Opts', subtitle='Options.', {Options})
def setup(game):
    game.lanes[1].human()
");
        Assert.Contains("wave_seconds", Play($"{id}:opts", "{\"game\": \"survival\", \"wave_seconds\": 2}"));
        Assert.Null(_f.Game.ModePlayed);
    }

    [Fact]
    public void TheMapFunctionPicksTheMapFromTheValues()
    {
        var id = Plugin("optmap", @"
@modes.mode('opts', title='Opts', subtitle='Options.', map=lambda o: 'legiontd2' if o['map'] == '4v4' else 'legiontd2_2v2',
            options=[modes.option('map', '2v2', choices=['2v2', '4v4'])])
def setup(game):
    game.lanes[1].human()
");
        Assert.Null(Play($"{id}:opts", "{\"map\": \"4v4\"}"));
        Assert.Equal("legiontd2", _f.Game.Local!.Map);
        Assert.Null(Play($"{id}:opts", "{\"map\": \"2v2\"}"));
        Assert.Equal("legiontd2_2v2", _f.Game.Local!.Map);
    }

    [Fact]
    public void AModeWithoutOptionsHasNoOptionsOnItsCard()
    {
        var id = Plugin("optnone", @"
@modes.mode('plain', title='Plain', subtitle='Plain.')
def setup(game):
    game.lanes[1].human()
");
        Assert.Null(Card($"{id}:plain")["options"]);
    }
}
