using System;
using System.IO;
using System.Linq;
using ProLeak.Core.Manifest;
using Python.Runtime;
using Xunit;

namespace ProLeak.Python.Tests;

// A plugin's own sounds in place of the game's: loaded from its folder, held one plugin at a
// time, and given back when the plugin lets go or unloads.
[Collection("python")]
public class CosmeticsBridgeTests
{
    private readonly PythonFixture _f;

    public CosmeticsBridgeTests(PythonFixture f)
    {
        _f = f;
        _f.Game.Placed.Clear();
        _f.Game.Tracks.Clear();
        _f.Game.Freed.Clear();
        Exec("import proleak._runtime as r\nr._cos_seen = []");
    }

    private void Exec(string code) => _f.Main.Run(() =>
    {
        using (Py.GIL()) { PythonEngine.Exec(code); }
    });

    private string Seen() => _f.Main.Run(() =>
    {
        using (Py.GIL()) { return PythonEngine.Eval("'|'.join(__import__('proleak._runtime').__dict__['_runtime']._cos_seen)").ToString() ?? ""; }
    });

    // A plugin whose main runs `main` with `cosmetics` imported, each failure's message noted.
    private string Plugin(string stem, string main, Action<string>? files = null)
    {
        var id = PluginKit.UniqueId(stem);
        var body = string.Join("\n", main.Split('\n').Select(l => "    " + l));
        var dir = PluginKit.Write(_f.Runtime.Paths.Plugins, id,
            "import proleak._runtime as r\nfrom proleak import cosmetics\ntry:\n" + body + "\n    r._cos_seen.append('ok')\nexcept Exception as e:\n    r._cos_seen.append(str(e))\n");
        File.WriteAllBytes(Path.Combine(dir, "theme.ogg"), new byte[] { 79, 103, 103, 83 });
        files?.Invoke(dir);
        _f.Main.Run(() => _f.Runtime.Plugins.DiscoverAndLoad());
        return id;
    }

    private void Disable(string id) => _f.Main.Run(() =>
    {
        _f.Runtime.Plugins.Request(PluginRequestKind.Disable, id);
        _f.Runtime.Plugins.ProcessRequests();
    });

    [Fact]
    public void APluginsSoundTakesTheGamesPlaceAndTheGameGetsItBackOnUnload()
    {
        var a = Plugin("cosa", "s = cosmetics.load_sound('theme.ogg')\ncosmetics.replace_sound('Sounds/Music/Menu', s)\ncosmetics.replace_ui_sound('Click', s)\ncosmetics.add_music(s)");
        Assert.Equal("ok", Seen());
        Assert.EndsWith(Path.Combine(a, "theme.ogg"), _f.Game.SoundFiles.Last());
        var sound = _f.Game.Placed["Sounds/Music/Menu"];
        Assert.NotNull(sound);
        Assert.Equal(sound, _f.Game.Placed["ui:Click"]);
        Assert.Equal(new[] { sound!.Value }, _f.Game.Tracks);
        Disable(a);
        Assert.Null(_f.Game.Placed["Sounds/Music/Menu"]);
        Assert.Null(_f.Game.Placed["ui:Click"]);
        Assert.Empty(_f.Game.Tracks);
        Assert.Equal(new[] { sound.Value }, _f.Game.Freed);
    }

    [Fact]
    public void AUnitsSoundAndAnotherPluginsReplacementAreRefusedWithTheReason()
    {
        Plugin("cosb", "cosmetics.replace_sound('Sounds/Units/Pyro/Attack1', cosmetics.load_sound('theme.ogg'))");
        Assert.Contains("unit's sound", Seen());
        Exec("import proleak._runtime as r\nr._cos_seen = []");
        var first = Plugin("cosc", "cosmetics.replace_sound('Sounds/Music/Login', cosmetics.load_sound('theme.ogg'))");
        Plugin("cosd", "cosmetics.replace_sound('Sounds/Music/Login', cosmetics.load_sound('theme.ogg'))");
        Assert.Equal($"ok|Sounds/Music/Login is already replaced by {first}", Seen());
        Disable(first);
    }

    [Fact]
    public void RestoringGivesTheSoundBackAndASoundOfAnotherPluginCannotBeUsed()
    {
        var a = Plugin("cose", "s = cosmetics.load_sound('theme.ogg')\ncosmetics.replace_sound('Sounds/Effects/GoldCoins', s)\n"
            + "r._cos_seen.append(','.join(cosmetics.replaced()))\ncosmetics.restore_sound('Sounds/Effects/GoldCoins')\nr._cos_sound = s");
        Assert.Equal("Sounds/Effects/GoldCoins|ok", Seen());
        Assert.Null(_f.Game.Placed["Sounds/Effects/GoldCoins"]);
        Exec("import proleak._runtime as r\nr._cos_seen = []");
        Plugin("cosf", "cosmetics.replace_sound('Sounds/Effects/Hit', r._cos_sound)");
        Assert.Contains("this plugin has no sound", Seen());
        Disable(a);
    }

    [Theory]
    [InlineData("../outside.ogg", "inside the plugin folder")]
    [InlineData("missing.ogg", "there is no file")]
    [InlineData("theme.mp3", "WAV or OGG")]
    [InlineData("big.ogg", "32 MB")]
    public void ASoundIsAWavOrOggFileInThePluginFolder(string file, string reason)
    {
        var a = Plugin("cosg", $"cosmetics.load_sound('{file}')", dir =>
        {
            File.WriteAllBytes(Path.Combine(dir, "theme.mp3"), new byte[] { 1 });
            using var big = File.Create(Path.Combine(dir, "big.ogg"));
            big.SetLength(33L * 1024 * 1024);
        });
        Assert.Contains(reason, Seen());
        Disable(a);
    }
}
