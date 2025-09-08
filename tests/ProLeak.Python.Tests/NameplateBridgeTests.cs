using System;
using Xunit;

namespace ProLeak.Python.Tests;

[Collection("python")]
public class NameplateBridgeTests
{
    private readonly PythonFixture _f;
    public NameplateBridgeTests(PythonFixture f) => _f = f;

    [Fact]
    public void NameplateOnAMissingUnitIsRefused() =>
        Assert.Throws<ArgumentException>(() => _f.Main.Run(() => _f.Runtime.Bridge.Nameplate("t.np", 3, "x", "", 1, false, 0)));

    [Fact]
    public void ReleasingTheOwnerRemovesTheGameObjectAndForgetsTheToken()
    {
        var token = _f.Main.Run(() => _f.Runtime.Bridge.Nameplate("t.np2", 7, "kidev", "#33ff33", 1, false, 0));
        _f.Runtime.Owners.ReleaseAll("t.np2");
        Assert.Contains(70L, _f.Game.PlatesRemoved);
        Assert.Throws<ArgumentException>(() => _f.Main.Run(() => _f.Runtime.Bridge.NameplateText(token, "late")));
    }
}
