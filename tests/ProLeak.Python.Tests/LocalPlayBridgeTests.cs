using System;
using ProLeak.Core.Config;
using Xunit;

namespace ProLeak.Python.Tests;

[Collection("python")]
public class LocalPlayBridgeTests : IDisposable
{
    private readonly PythonFixture _f;

    public LocalPlayBridgeTests(PythonFixture f)
    {
        _f = f;
        _f.Game.LocalPlays = 0;
        _f.Game.Local = null;
    }

    public void Dispose()
    {
        _f.Runtime.Config.Dev = false;
        _f.Runtime.Config.LocalGameElo = null;
        _f.Runtime.Config.LocalMap = null;
        _f.Runtime.Config.LocalAutoPick = null;
        LocalChoice.Parse(Plain).Choice!.ApplyTo(_f.Runtime.Config);
    }

    private const string Plain = "{\"teams\":null,\"cheats\":false,\"special_mode\":null,\"arcade_modes\":[],\"gold_rush\":false,\"income_and_chill\":false}";

    private string? AsCore(Func<string?> call) => _f.Main.Run(() => _f.Host.Run(() =>
    {
        using var caller = _f.Host.Caller.Enter(ProLeak.Core.Logging.LogHub.CoreSource);
        return call();
    }));

    [Fact]
    public void OnlyTheModsMenuStartsALocalGame()
    {
        _f.Runtime.Config.Dev = true;
        Assert.Throws<ArgumentException>(() => _f.Runtime.Bridge.PlayLocally());
        Assert.Equal(0, _f.Game.LocalPlays);
        Assert.Null(AsCore(() => _f.Runtime.Bridge.PlayLocally()));
        Assert.Equal(1, _f.Game.LocalPlays);
    }

    [Fact]
    public void LocalGamesNeedDevModeWhileTheyAreBeingBuilt()
    {
        _f.Runtime.Config.Dev = false;
        Assert.Contains("dev", AsCore(() => _f.Runtime.Bridge.PlayLocally()));
        Assert.Equal(0, _f.Game.LocalPlays);
    }

    [Fact]
    public void TheConfiguredGameEloReachesTheLocalGame()
    {
        _f.Runtime.Config.Dev = true;
        AsCore(() => _f.Runtime.Bridge.PlayLocally());
        Assert.Null(_f.Game.Local?.GameElo);
        _f.Runtime.Config.LocalGameElo = 2400;
        AsCore(() => _f.Runtime.Bridge.PlayLocally());
        Assert.Equal(2400, _f.Game.Local?.GameElo);
    }

    [Fact]
    public void TheConfiguredMapReachesTheLocalGame()
    {
        _f.Runtime.Config.Dev = true;
        AsCore(() => _f.Runtime.Bridge.PlayLocally());
        Assert.Null(_f.Game.Local?.Map);
        _f.Runtime.Config.LocalMap = "legiontd2_2v2";
        AsCore(() => _f.Runtime.Bridge.PlayLocally());
        Assert.Equal("legiontd2_2v2", _f.Game.Local?.Map);
    }

    [Fact]
    public void TheConfiguredAutoPickReachesTheLocalGame()
    {
        _f.Runtime.Config.Dev = true;
        _f.Runtime.Config.LocalAutoPick = "random:random";
        _f.Runtime.Config.LocalAutoPickSeconds = 15;
        AsCore(() => _f.Runtime.Bridge.PlayLocally());
        Assert.Equal(("random:random", 15), (_f.Game.Local?.AutoPick, _f.Game.Local?.AutoPickSeconds));
    }

    [Fact]
    public void TheLegionTd2CardsChoicePlaysAndIsKeptForTheNextGame()
    {
        _f.Runtime.Config.Dev = true;
        const string choice = "{\"teams\":2,\"cheats\":true,\"special_mode\":\"giga_mercs\",\"arcade_modes\":[\"fog\",\"x2\"],"
            + "\"gold_rush\":false,\"income_and_chill\":true}";
        Assert.Throws<ArgumentException>(() => _f.Runtime.Bridge.PlayClassic(choice));
        Assert.Equal(0, _f.Game.LocalPlays);
        Assert.Null(AsCore(() => _f.Runtime.Bridge.PlayClassic(choice)));
        var local = _f.Game.Local!;
        Assert.Equal((2, true, "giga_mercs", true, false), (local.Teams, local.Sandbox, local.SpecialMode, local.IncomeAndChill, local.GoldRush));
        Assert.Equal(new[] { "fog", "x2" }, local.ArcadeModes);
        var saved = CoreConfig.Load(_f.Runtime.Paths.CoreConfigPath);
        Assert.Equal((2, true, "giga_mercs"), (saved.LocalTeams, saved.LocalSandbox, saved.LocalSpecialMode));
        Assert.Equal(new[] { "fog", "x2" }, saved.LocalArcadeModes);
        // The card opens on it next time.
        Assert.Contains("\"special_mode\":\"giga_mercs\"", _f.Runtime.Bridge.ModesJson());
    }

    [Fact]
    public void AChoiceTheConfigWouldRefuseNeitherPlaysNorIsKept()
    {
        _f.Runtime.Config.Dev = true;
        var problem = AsCore(() => _f.Runtime.Bridge.PlayClassic(Plain.Replace("\"special_mode\":null", "\"special_mode\":\"turbo\"")));
        Assert.Contains("special_mode", problem);
        Assert.Equal(0, _f.Game.LocalPlays);
        Assert.Null(_f.Runtime.Config.LocalSpecialMode);
    }
}
