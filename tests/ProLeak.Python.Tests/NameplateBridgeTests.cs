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

    [Fact]
    public void RestylingKeepsWhatIsNotGivenAndRefusesBadValues()
    {
        var token = _f.Main.Run(() => _f.Runtime.Bridge.Nameplate("t.np3", 7, "kidev", "", 1, false, 16));
        _f.Main.Run(() => _f.Runtime.Bridge.NameplateStyle(token, "{\"color\": \"#FF0000\", \"spacing\": -30}"));
        (long, string?, double?, double?) expected = (70L, "#ff0000", null, -30);
        Assert.Equal(expected, _f.Game.LastStyle);
        Assert.Throws<ArgumentException>(() => _f.Main.Run(() => _f.Runtime.Bridge.NameplateStyle(token, "{\"color\": \"red\"}")));
        Assert.Throws<ArgumentException>(() => _f.Main.Run(() => _f.Runtime.Bridge.NameplateStyle(token, "{\"size\": 0}")));
        _f.Runtime.Owners.ReleaseAll("t.np3");
        Assert.Throws<ArgumentException>(() => _f.Main.Run(() => _f.Runtime.Bridge.NameplateStyle(token, "{}")));
    }

    [Fact]
    public void ANameplateTheGameDropsIsForgottenAtOnce()
    {
        var token = _f.Main.Run(() => _f.Runtime.Bridge.Nameplate("t.np4", 7, "kidev", "", 1, false, 16));
        Assert.Equal(1, _f.Runtime.Owners.Count("t.np4"));
        Assert.True(_f.Runtime.Bridge.NameplateAlive(token));
        _f.Game.DropPlate(70);                                     // the unit died
        Assert.Equal(0, _f.Runtime.Owners.Count("t.np4"));
        Assert.False(_f.Runtime.Bridge.NameplateAlive(token));
        Assert.Throws<ArgumentException>(() => _f.Main.Run(() => _f.Runtime.Bridge.NameplateText(token, "late")));
    }
}
