using System;
using Xunit;

namespace ProLeak.Python.Tests;

[Collection("python")]
public class UnitMenuBridgeTests : IDisposable
{
    private readonly PythonFixture _f;

    public UnitMenuBridgeTests(PythonFixture f) => _f = f;

    public void Dispose()
    {
        _f.Runtime.UnitMenu.Wanted = false;
        _f.Runtime.UnitMenu.Plain = false;
    }

    [Fact]
    public void EntriesTurnTheMenuOnAndOff()
    {
        _f.Main.Run(() => _f.Runtime.Bridge.SetUnitMenuWanted(true, false));
        Assert.Equal((true, false), (_f.Runtime.UnitMenu.Wanted, _f.Runtime.UnitMenu.Plain));
        _f.Main.Run(() => _f.Runtime.Bridge.SetUnitMenuWanted(false, false));
        Assert.False(_f.Runtime.UnitMenu.Wanted);
    }

    [Fact]
    public void OnlyTheMainThreadSetsTheMenu()
    {
        Assert.ThrowsAny<InvalidOperationException>(() => _f.Runtime.Bridge.SetUnitMenuWanted(true, true));
        Assert.False(_f.Runtime.UnitMenu.Wanted);
    }
}
