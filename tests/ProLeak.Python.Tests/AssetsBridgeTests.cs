using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ProLeak.Core.Events;
using ProLeak.Core.Gating;
using ProLeak.Core.Manifest;
using Python.Runtime;
using Xunit;

namespace ProLeak.Python.Tests;

// The game's assets as plugins play, place and replace them: every change held by one plugin,
// what players buy only on a local server, and everything given back when the plugin unloads.
[Collection("python")]
public class AssetsBridgeTests : IDisposable
{
    private const string Items = "{\"brute_warrior_item_id\":{\"itemclass\":\"fightercosmetic\",\"skinpath\":\"Skins/Characters/Mercenary/Brute/Brute_Warrior\"}}";
    private const string Effects = "{\"gold_coins_effect_id\":{\"pkfxpath\":\"Particles/VFX/Effects/GoldCoins.pkfx\"}}";
    private const string Projectiles = "{\"arrow_projectile_id\":{\"targeteffect\":\"\"}}";
    private const string Skin = "Skins/Characters/Mercenary/Brute/Brute_Warrior";

    private readonly PythonFixture _f;

    public AssetsBridgeTests(PythonFixture f)
    {
        _f = f;
        _f.Game.Placed.Clear();
        _f.Game.Tracks.Clear();
        _f.Game.Freed.Clear();
        _f.Game.Doodads.Clear();
        _f.Game.Added.Clear();
        _f.Game.Swaps.Clear();
        _f.Game.Effects.Clear();
        Data(true);
        Exec("import proleak._runtime as r\nr._as_seen = []");
    }

    public void Dispose()
    {
        _f.Game.Data.Clear();
        _f.Conn.Current = ConnectionSnapshot.Menu;
    }

    private void Data(bool loaded)
    {
        _f.Game.Data.Clear();
        if (!loaded) { return; }
        _f.Game.Data["items"] = Items;
        _f.Game.Data["effects"] = Effects;
        _f.Game.Data["projectiles"] = Projectiles;
    }

    private void Local()
    {
        var m = new ConnectionStateMachine();
        m.OnWelcome("Custom", true, "proleak-local:1");
        _f.Conn.Current = m.Current;
    }

    private void Ranked()
    {
        var m = new ConnectionStateMachine();
        m.OnWelcome("Normal", false, null);
        _f.Conn.Current = m.Current;
    }

    private void Exec(string code) => _f.Main.Run(() =>
    {
        using (Py.GIL()) { PythonEngine.Exec(code); }
    });

    private string Seen() => _f.Main.Run(() =>
    {
        using (Py.GIL()) { return PythonEngine.Eval("'|'.join(__import__('proleak._runtime').__dict__['_runtime']._as_seen)").ToString() ?? ""; }
    });

    private void Tick() => _f.Main.Run(() => _f.Runtime.Bridge.AssetsTick());

    // The game paths these tests name, which their plugins register unless told not to.
    private const string Used = "'Models/Characters/Mech/APS', 'Models/Characters/Mech/Zeus', 'Models/Characters/Mercenary/Brute', "
        + "'Particles/VFX/Buffs/X.pkfx', 'Particles/VFX/Effects/GoldCoins.pkfx', 'Particles/VFX/Environment/FallingSnow.pkfx', "
        + "'Sounds/Effects/X', 'Sounds/Music/LoadingScreen', 'Sounds/Music/Login', 'Sounds/Music/Menu', 'Sounds/Units/APS_Attack', "
        + "'Sounds/Units/Zeus_Attack', '" + Skin + "'";

    // A plugin whose main runs `main` with `assets` imported (after registering the paths the
    // tests name, unless `register` is false), each failure's message noted.
    private string Plugin(string stem, string main, Action<string>? files = null, bool register = true)
    {
        var id = PluginKit.UniqueId(stem);
        var body = string.Join("\n", ((register ? $"assets.register({Used})\n" : "") + main).Split('\n').Select(l => "    " + l));
        var dir = PluginKit.Write(_f.Runtime.Paths.Plugins, id,
            "import proleak._runtime as r\nfrom proleak import assets\ntry:\n" + body + "\n    r._as_seen.append('ok')\nexcept Exception as e:\n    r._as_seen.append(type(e).__name__ + ': ' + str(e))\n");
        File.WriteAllBytes(Path.Combine(dir, "theme.ogg"), new byte[] { 79, 103, 103, 83 });
        File.WriteAllBytes(Path.Combine(dir, "models.bundle"), new byte[] { 85, 110, 105, 116 });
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
        var a = Plugin("asa", "s = assets.load_sound('theme.ogg')\nassets.replace('Sounds/Music/Menu', s)\nassets.replace_ui_sound('Click', s)\nassets.add_music(s)");
        Assert.Equal("ok", Seen());
        var path = _f.Game.Placed["Sounds/Music/Menu"];
        Assert.StartsWith($"ProLeak/sounds/{a}/", path);
        Assert.Equal(path, _f.Game.Placed["ui:Click"]);
        Assert.Single(_f.Game.Tracks);
        Disable(a);
        Assert.Null(_f.Game.Placed["Sounds/Music/Menu"]);
        Assert.Null(_f.Game.Placed["ui:Click"]);
        Assert.Empty(_f.Game.Tracks);
        Assert.Single(_f.Game.Freed);
    }

    // What players buy is read with the game's data, so a plugin's first asset call does not pay for it.
    [Fact]
    public void WhatPlayersBuyIsReadBeforeTheFirstAssetCall()
    {
        _f.Game.Data["items"] = new string(Items.ToCharArray());
        _f.Main.Run(() => _f.Runtime.WarmAssets());
        Assert.Contains("effects", _f.Game.DataRead);
        _f.Game.DataRead.Clear();
        var a = Plugin("asw", "assets.replace('Models/Characters/Mech/APS', 'Models/Characters/Mech/Zeus')");
        Assert.Equal("ok", Seen());
        Assert.DoesNotContain("effects", _f.Game.DataRead);
        Disable(a);
    }

    [Fact]
    public void APluginRegistersTheGamesAssetsWhileItLoadsAndTheGameLoadsThemAheadUnderTheScreen()
    {
        _f.Game.Precached.Clear();
        _f.Game.Screened.Clear();
        var a = Plugin("asr", "assets.register('Sounds/Effects/GoldCoins', 'Particles/VFX/Environment/FallingSnow.pkfx')", register: false);
        Assert.Equal("ok", Seen());
        Assert.Equal(new[] { "Sounds/Effects/GoldCoins", "Particles/VFX/Environment/FallingSnow.pkfx" }, _f.Game.Precached);
        Assert.Equal(_f.Game.Precached, _f.Game.Screened);
        Disable(a);
    }

    // Registering, and loading the plugin's own files, happen as it loads; later they are refused.
    [Theory]
    [InlineData("assets.register('Sounds/Effects/GoldCoins')", "assets.register works while the plugin loads")]
    [InlineData("assets.load_sound('theme.ogg')", "assets.load_sound works while the plugin loads")]
    [InlineData("assets.load_bundle('models.bundle')", "assets.load_bundle works while the plugin loads")]
    public void AfterLoadingNothingMoreIsRegisteredOrLoaded(string call, string reason)
    {
        var a = Plugin("asq", "from proleak import timers\n"
            + $"def later():\n    try:\n        {call}\n        r._as_seen.append('late ok')\n    except Exception as e:\n        r._as_seen.append(str(e))\n"
            + "t = timers.on_frame(lambda: (t.cancel(), later()))", register: false);
        _f.Main.Run(() => _f.Runtime.Tick(1));
        Assert.Contains(reason, Seen());
        Disable(a);
    }

    [Theory]
    [InlineData("assets.play_sound('Sounds/Effects/X')")]
    [InlineData("assets.play_effect('Particles/VFX/Environment/FallingSnow.pkfx', 1, 2)")]
    [InlineData("assets.replace('Sounds/Music/Menu', 'Sounds/Music/Login')")]
    [InlineData("assets.place('Models/Characters/Mech/APS', 1, 2)")]
    [InlineData("assets.doodad('Trees/Pine').show_effect('Particles/VFX/Environment/FallingSnow.pkfx')")]
    [InlineData("assets.swap_effect('Particles/VFX/Effects/GoldCoins.pkfx', 'Particles/VFX/Environment/FallingSnow.pkfx')")]
    [InlineData("assets.replace_map('Models/Characters/Mech/APS')")]
    public void AGamePathThePluginDidNotRegisterIsRefused(string call)
    {
        var a = Plugin("asu", call, register: false);
        Assert.Contains("is not registered; register it with assets.register while the plugin loads", Seen());
        Disable(a);
    }

    // A unit type's model is the game's preview of it: nothing to register.
    [Fact]
    public void AUnitTypesModelIsPlacedWithoutRegistering()
    {
        var a = Plugin("asw", "assets.place_unit('peewee_unit_id', 1, 2)", register: false);
        Assert.Equal("ok", Seen());
        Assert.Contains("unit:peewee_unit_id", _f.Game.Added.Values);
        Disable(a);
    }

    // A copy of a doodad of the map, and the plugin's own files, load nothing: no registering.
    [Fact]
    public void TheMapsDoodadsAndThePluginsOwnFilesNeedNoRegistering()
    {
        var a = Plugin("asv", "assets.place('Trees/Pine', 1, 2)\ns = assets.load_sound('theme.ogg')\nassets.play_sound(s)", register: false);
        Assert.Equal("ok", Seen());
        Disable(a);
    }

    [Theory]
    [InlineData("assets.register('ProLeak/sounds/x/1')", "load_sound and load_bundle load those")]
    [InlineData("assets.register('Sounds/../X')", "no path of the game's assets")]
    [InlineData("assets.register('Sounds/X.pkfx')", "no effect of the game")]
    public void ARegisteredPathIsOneOfTheGames(string call, string reason)
    {
        var a = Plugin("ast", call, register: false);
        Assert.Contains(reason, Seen());
        Disable(a);
    }

    [Fact]
    public void AUnitsOwnModelAndSoundAreOpenEverywhere()
    {
        Ranked();
        var a = Plugin("asb", "assets.replace('Models/Characters/Mech/APS', 'Models/Characters/Mech/Zeus')\nassets.replace('Sounds/Units/APS_Attack', 'Sounds/Units/Zeus_Attack')");
        Assert.Equal("ok", Seen());
        Assert.Equal("Models/Characters/Mech/Zeus", _f.Game.Placed["Models/Characters/Mech/APS"]);
        Disable(a);
    }

    [Fact]
    public void WhatPlayersBuyIsRefusedOutsideALocalServer()
    {
        Ranked();
        var a = Plugin("asc", $"assets.replace('Models/Characters/Mercenary/Brute', '{Skin}')");
        Assert.StartsWith("NotAllowedHere", Seen());
        Assert.False(_f.Game.Placed.ContainsKey("Models/Characters/Mercenary/Brute"));
        Disable(a);
    }

    [Fact]
    public void WhatPlayersBuyWorksOnALocalServerAndEndsAsThePlayerLeavesIt()
    {
        Local();
        var a = Plugin("asd", $"assets.replace('Models/Characters/Mercenary/Brute', '{Skin}')");
        Assert.Equal("ok", Seen());
        Assert.Equal(Skin, _f.Game.Placed["Models/Characters/Mercenary/Brute"]);
        Ranked();
        Tick();
        Assert.Null(_f.Game.Placed["Models/Characters/Mercenary/Brute"]);
        // Made in that game, it ended with it.
        Local();
        Tick();
        Assert.Null(_f.Game.Placed["Models/Characters/Mercenary/Brute"]);
        Disable(a);
    }

    [Fact]
    public void BeforeTheGamesDataLoadsAChangeWaitsForIt()
    {
        Data(false);
        var a = Plugin("ase", "assets.replace('Sounds/Music/LoadingScreen', 'Sounds/Music/Login')");
        Assert.Equal("ok", Seen());
        Assert.False(_f.Game.Placed.ContainsKey("Sounds/Music/LoadingScreen"));
        Data(true);
        Tick();
        Assert.Equal("Sounds/Music/Login", _f.Game.Placed["Sounds/Music/LoadingScreen"]);
        Disable(a);
    }

    [Fact]
    public void APathAnotherPluginChangedIsRefusedWithItsName()
    {
        var first = Plugin("asf", "assets.replace('Sounds/Music/Login', 'Sounds/Music/Menu')");
        Plugin("asg", "assets.replace('Sounds/Music/Login', 'Sounds/Music/Menu')");
        Assert.Equal($"ok|ValueError: Sounds/Music/Login is already changed by {first}", Seen());
        Disable(first);
    }

    [Fact]
    public void DoodadsNearAPointAreThoseWithinTheRadius()
    {
        var a = Plugin("asn", "r._as_seen.append(','.join(str(len(assets.doodads(near=(10, 20), radius=r_))) for r_ in (0.5, 30)) "
            + "+ ',' + str(len(assets.doodads(near=(40, 20), radius=29.9))) + ',' + str(len(assets.doodads())))");
        Assert.Equal("1,1,0,1|ok", Seen());
        Disable(a);
    }

    [Fact]
    public void ModelsDoodadsEffectsTheMapAndTheLightingGoBackOnUnload()
    {
        var a = Plugin("ash", "b = assets.load_bundle('models.bundle')\nd = assets.doodad('Trees/Pine')\nd.move(1, 2)\nd.resize(2)\n"
            + "assets.place(b.model('assets/tower.prefab'), 5, 6)\nassets.play_effect('Particles/VFX/Environment/FallingSnow.pkfx', 1, 2)\n"
            + "assets.swap_effect('Particles/VFX/Effects/GoldCoins.pkfx', 'Particles/VFX/Environment/FallingSnow.pkfx')\n"
            + "assets.replace_map(b.model('assets/tower.prefab'))\nassets.set_lighting('night', lock=True, intensity=2)");
        Assert.Equal("ok", Seen());
        Assert.Equal((1.0, 2.0, 2.0), (_f.Game.Doodads["Trees/Pine"]!.X, _f.Game.Doodads["Trees/Pine"]!.Z, _f.Game.Doodads["Trees/Pine"]!.Scale));
        Assert.StartsWith("bundle:", Assert.Single(_f.Game.Added).Value);
        Assert.Single(_f.Game.Effects);
        Assert.Equal("Particles/VFX/Environment/FallingSnow.pkfx", _f.Game.Swaps["Particles/VFX/Effects/GoldCoins.pkfx"]);
        Assert.StartsWith("bundle:", _f.Game.Map);
        Assert.Equal(("night", true, 2f), (_f.Game.Light!.Theme, _f.Game.Light.Lock, _f.Game.Light.Intensity));
        Disable(a);
        Assert.Null(_f.Game.Doodads["Trees/Pine"]);
        Assert.Empty(_f.Game.Added);
        Assert.Empty(_f.Game.Effects);
        Assert.Null(_f.Game.Swaps["Particles/VFX/Effects/GoldCoins.pkfx"]);
        Assert.Null(_f.Game.Map);
        Assert.Null(_f.Game.Light);
    }

    [Fact]
    public void ALaneShaderDrawsWithTheValuesItIsGivenAndStopsOnUnload()
    {
        var a = Plugin("asl", "b = assets.load_bundle('models.bundle')\ns = assets.lane_shader(3, b.model('assets/heat.mat'))\n"
            + "s.set('_Leak', 0.25)\ns.set('_Tint', (1, 0.5, 0))");
        Assert.Equal("ok", Seen());
        var (id, shader) = Assert.Single(_f.Game.LaneShaders);
        Assert.Equal(3, shader.Lane);
        Assert.StartsWith("bundle:", shader.Material);
        Assert.False(shader.Surface);
        Assert.Equal(new[] { 0.25f }, _f.Game.LaneValues[id]["_Leak"]);
        Assert.Equal(new[] { 1f, 0.5f, 0f }, _f.Game.LaneValues[id]["_Tint"]);
        Disable(a);
        Assert.Empty(_f.Game.LaneShaders);
    }

    [Fact]
    public void ALaneShaderGivesTheUnitsOfTheNamedTypesTheirValues()
    {
        var a = Plugin("asu", "b = assets.load_bundle('models.bundle')\ns = assets.lane_shader(3, b.model('assets/heat.mat'))\n"
            + "s.unit_values({'crab_unit_id': 2, 'mecha_unit_id': 0.5})");
        Assert.Equal("ok", Seen());
        var id = Assert.Single(_f.Game.LaneShaders).Key;
        Assert.Equal(new Dictionary<string, float> { ["crab_unit_id"] = 2f, ["mecha_unit_id"] = 0.5f }, _f.Game.LaneUnitValues[id]);
        Disable(a);
    }

    // The bridge itself, past the Python side's own check.
    [Theory]
    [InlineData("Crab Unit=1")]
    [InlineData("crab_unit_id")]
    [InlineData("crab_unit_id=nan")]
    [InlineData("=1")]
    public void ALaneShaderRefusesAValueForSomethingThatIsNoUnitType(string pairs)
    {
        var a = Plugin("asv", "b = assets.load_bundle('models.bundle')\ns = assets.lane_shader(3, b.model('assets/heat.mat'))\n"
            + $"r.bridge().AssetLaneShaderUnitValues(s._handle, '{pairs}')");
        Assert.Contains("LaneShader.unit_values: a unit type such as crab_unit_id and a finite number for each", Seen());
        Assert.False(_f.Game.LaneUnitValues.ContainsKey(Assert.Single(_f.Game.LaneShaders).Key));
        Disable(a);
    }

    [Fact]
    public void ALaneShaderDrawsOnTheSurfaceWithADisplayThatShowsItsKeptState()
    {
        var a = Plugin("ass", "b = assets.load_bundle('models.bundle')\n"
            + "s = assets.lane_shader(2, b.model('assets/heat.mat'), display=b.model('assets/hole.mat'), feedback=True, surface=True)\n"
            + "t = assets.lane_shader(3, b.model('assets/hole.mat'), surface=True)");
        Assert.Equal("ok", Seen());
        Assert.Equal(new[] { true, true }, _f.Game.LaneShaders.Values.Select(s => s.Surface));
        Disable(a);
    }

    [Fact]
    public void ALaneShaderOnTheSurfaceStandsAsHighOverTheLaneAsItIsLifted()
    {
        var a = Plugin("asl2", "b = assets.load_bundle('models.bundle')\n"
            + "t = assets.lane_shader(3, b.model('assets/hole.mat'), surface=True, lift=0.12)");
        Assert.Equal("ok", Seen());
        Assert.Equal(0.12f, Assert.Single(_f.Game.LaneShaders).Value.Lift, 4);
        Disable(a);
    }

    // Leaving a game takes everything changed in it along, so the next game starts from the
    // game's own; a change made in the menu stays.
    [Fact]
    public void WhatAPluginChangesInAGameEndsWithIt()
    {
        Tick();
        var a = Plugin("asg", "assets.doodad('Trees/Pine').move(3, 4)");
        var b = "";
        try
        {
            Local();
            Tick();
            b = Plugin("asi", "assets.place('Models/Characters/Mech/APS', 5, 6)\nassets.play_effect('Particles/VFX/Environment/FallingSnow.pkfx', 1, 2)\n"
                + "assets.set_lighting('night')\nassets.swap_effect('Particles/VFX/Effects/GoldCoins.pkfx', 'Particles/VFX/Environment/FallingSnow.pkfx')\n"
                + "assets.replace('Sounds/Music/Menu', 'Sounds/Music/Login')");
            Assert.Equal("ok|ok", Seen());
            Tick();
            Assert.Single(_f.Game.Added);
            Assert.Single(_f.Game.Effects);
            Assert.NotNull(_f.Game.Light);
            _f.Conn.Current = ConnectionSnapshot.Menu;
            Tick();
            Assert.Empty(_f.Game.Added);
            Assert.Empty(_f.Game.Effects);
            Assert.Null(_f.Game.Light);
            Assert.Null(_f.Game.Swaps["Particles/VFX/Effects/GoldCoins.pkfx"]);
            Assert.Null(_f.Game.Placed["Sounds/Music/Menu"]);
            Assert.Equal(3.0, _f.Game.Doodads["Trees/Pine"]!.X);
        }
        finally
        {
            Disable(a);
            if (b.Length > 0) { Disable(b); }
        }
    }

    [Fact]
    public void AnEffectOnAUnitFollowsItAndABundlesSceneTakesTheMapsPlace()
    {
        var a = Plugin("asj", "b = assets.load_bundle('models.bundle')\nassets.play_effect('Particles/VFX/Buffs/X.pkfx', unit=12)\n"
            + "assets.replace_map(b.model('assets/scenes/arena.unity'))");
        Assert.Equal("ok", Seen());
        Assert.Equal(12, _f.Game.EffectUnits[Assert.Single(_f.Game.Effects).Key]);
        Assert.EndsWith(":assets/scenes/arena.unity", _f.Game.Map);
        Disable(a);
        Assert.Empty(_f.Game.Effects);
        Assert.Null(_f.Game.Map);
    }

    [Fact]
    public void AChatCommandATimerAndATaskCallAsTheirPlugin()
    {
        var a = Plugin("ask", "from proleak import chat, tasks, timers\n"
            + "@chat.command('snow')\ndef snow(cmd):\n    assets.play_effect('Particles/VFX/Environment/FallingSnow.pkfx', 1, 2)\n    r._as_seen.append('chat')\n"
            + "t = timers.on_frame(lambda: (t.cancel(), assets.doodad('Trees/Pine').hide(), r._as_seen.append('timer')))\n"
            + "tasks.call_soon_main(lambda: (assets.set_lighting('night'), r._as_seen.append('task')))");
        _f.Main.Run(() => _f.Bus.Pre("chat.send", new DictionaryPayload(new Dictionary<string, object?> { ["text"] = "!snow", ["all_chat"] = false }), 1));
        _f.Main.Run(() => _f.Runtime.Tick(1));
        Assert.Equal("ok|chat|task|timer", Seen());
        Assert.Single(_f.Game.Effects);
        Assert.Equal(false, _f.Game.Doodads["Trees/Pine"]!.Visible);
        Assert.Equal("night", _f.Game.Light?.Theme);
        Disable(a);
    }

    [Fact]
    public void APluginsCodeCannotCallAsAnotherPluginOrAsTheCore()
    {
        var a = Plugin("asl", "b = r.bridge()\nassert b.EnterPlugin('other.plugin') is None\nassert b.EnterPlugin('core') is None\nassets.set_lighting('night')");
        Assert.Equal("ok", Seen());
        Assert.Equal("night", _f.Game.Light?.Theme);
        var b = Plugin("asm", "assets.set_lighting('day')");
        Assert.Contains("ValueError", Seen());
        Disable(a);
        Disable(b);
    }

    [Theory]
    [InlineData("assets.doodad('Trees/Pine').resize(11)", "scale is above 0 and at most 10")]
    [InlineData("assets.play_effect('Sounds/Effects/X', 1, 2)", "no effect of the game")]
    [InlineData("assets.replace('Sounds/../Units/X', 'Sounds/Music/Menu')", "no path of the game's assets")]
    [InlineData("assets.place('bundle:999:x', 1, 2)", "this plugin has no bundle 999")]
    [InlineData("assets.set_lighting('dusk')", "theme is day or night or fade")]
    [InlineData("assets.lane_shader(9, 'bundle:1:x.mat')", "lanes are 1 to 8")]
    [InlineData("assets.lane_shader(1, 'Materials/Lane')", "comes from one of the plugin's bundles")]
    [InlineData("assets.lane_shader(1, 'bundle:1:x.mat', size=(8, 8))", "16 to 2048 pixels")]
    [InlineData("assets.lane_shader(1, 'bundle:1:x.mat', feedback=True, surface=True)", "needs a display to show it")]
    [InlineData("r.bridge().AssetLaneShader(1, 'bundle:1:x.mat', None, False, False, 512, 1024, 0.1)", "lift is 0 to 2 map units, and only on the surface")]
    [InlineData("r.bridge().AssetLaneShader(1, 'bundle:1:x.mat', None, False, True, 512, 1024, 2.5)", "lift is 0 to 2 map units, and only on the surface")]
    [InlineData("r.bridge().AssetLaneShader(1, 'bundle:1:x.mat', None, False, True, 512, 1024, float('nan'))", "lift is 0 to 2 map units, and only on the surface")]
    [InlineData("assets.load_sound('theme.mp3')", "WAV or OGG")]
    [InlineData("assets.doodads(near=(10, 20), radius=0)", "radius must be a positive distance")]
    [InlineData("assets.doodads(near=(10, float('nan')), radius=5)", "near must be a map point")]
    public void OddValuesAreRefusedWithTheReason(string call, string reason)
    {
        var a = Plugin("asi", call, dir => File.WriteAllBytes(Path.Combine(dir, "theme.mp3"), new byte[] { 1 }));
        Assert.Contains(reason, Seen());
        Disable(a);
    }
}
