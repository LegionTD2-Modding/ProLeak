using System;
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
    }

    public void Dispose()
    {
        _f.Runtime.Config.Dev = false;
        _f.Runtime.Config.LocalGameElo = null;
        _f.Runtime.Config.LocalMap = null;
    }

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
        Assert.Null(_f.Game.LocalGameElo);
        _f.Runtime.Config.LocalGameElo = 2400;
        AsCore(() => _f.Runtime.Bridge.PlayLocally());
        Assert.Equal(2400, _f.Game.LocalGameElo);
    }

    [Fact]
    public void TheConfiguredMapReachesTheLocalGame()
    {
        _f.Runtime.Config.Dev = true;
        AsCore(() => _f.Runtime.Bridge.PlayLocally());
        Assert.Null(_f.Game.LocalMap);
        _f.Runtime.Config.LocalMap = "legiontd2_2v2";
        AsCore(() => _f.Runtime.Bridge.PlayLocally());
        Assert.Equal("legiontd2_2v2", _f.Game.LocalMap);
    }
}
