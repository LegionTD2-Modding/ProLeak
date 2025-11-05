using System;
using System.IO;
using Xunit;

namespace ProLeak.Python.Tests;

[Collection("python")]
public class UnitMenuBridgeTests : IDisposable
{
    private readonly PythonFixture _f;

    public UnitMenuBridgeTests(PythonFixture f) => _f = f;

    public void Dispose()
    {
        _f.Runtime.Config.UnitMenuAlt = false;
        _f.Runtime.UnitMenu.RequireAlt = false;
        _f.Runtime.UnitMenu.Wanted = false;
    }

    private T AsCore<T>(Func<T> call) => _f.Main.Run(() => _f.Host.Run(() =>
    {
        using var caller = _f.Host.Caller.Enter(ProLeak.Core.Logging.LogHub.CoreSource);
        return call();
    }));

    [Fact]
    public void OnlyTheModsMenuSetsAltAndTheChoiceIsSaved()
    {
        Assert.Throws<ArgumentException>(() => _f.Runtime.Bridge.SetUnitMenuAlt(true));
        Assert.False(_f.Runtime.UnitMenu.RequireAlt);
        AsCore(() => { _f.Runtime.Bridge.SetUnitMenuAlt(true); return 0; });
        Assert.True(_f.Runtime.UnitMenu.RequireAlt);
        Assert.True(_f.Runtime.Bridge.UnitMenuAlt());
        Assert.Contains("unit_menu_alt: true", File.ReadAllText(_f.Runtime.Paths.CoreConfigPath));
    }

    [Fact]
    public void EntriesTurnTheMenuOnAndOff()
    {
        _f.Main.Run(() => _f.Runtime.Bridge.SetUnitMenuWanted(true));
        Assert.True(_f.Runtime.UnitMenu.Wanted);
        _f.Main.Run(() => _f.Runtime.Bridge.SetUnitMenuWanted(false));
        Assert.False(_f.Runtime.UnitMenu.Wanted);
    }
}
