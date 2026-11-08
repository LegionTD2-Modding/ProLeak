using System;
using ProLeak.Core.Gating;
using Xunit;

namespace ProLeak.Python.Tests;

[Collection("python")]
public class PovBridgeTests : IDisposable
{
    private readonly PythonFixture _f;

    public PovBridgeTests(PythonFixture f)
    {
        _f = f;
        Local();
    }

    public void Dispose()
    {
        foreach (var owner in new[] { "t.pov", "t.pov2" }) { _f.Runtime.Owners.ReleaseAll(owner); }
        _f.Conn.Current = ConnectionSnapshot.Menu;
    }

    private void Kind(string queue)
    {
        var m = new ConnectionStateMachine();
        m.OnWelcome(queue, false, null);
        _f.Conn.Current = m.Current;
    }

    private void Local()
    {
        var m = new ConnectionStateMachine();
        m.OnWelcome("Custom", true, "proleak-local:1");
        _f.Conn.Current = m.Current;
    }

    private long Pov(string owner, int unit, string json = "{}") => _f.Main.Run(() => _f.Runtime.Bridge.Pov(owner, unit, json));

    [Fact]
    public void AViewWorksInOfficialGamesAsInLocalOnes()
    {
        foreach (var queue in new[] { "Normal", "MediumBots", "Custom" })
        {
            Kind(queue);
            var held = Pov("t.pov", 7);
            Assert.True(_f.Runtime.Bridge.PovAlive(held));
            _f.Main.Run(() => _f.Runtime.Bridge.PovEnd(held));
        }
        Local();
        var token = Pov("t.pov", 7, "{\"forward\": 0.5, \"show_unit\": true}");
        Assert.True(_f.Runtime.Bridge.PovAlive(token));
        Assert.Equal(0.5f, _f.Game.PovView!.Offset.Forward);
        Assert.True(_f.Game.PovView.ShowUnit);
    }

    [Fact]
    public void AMissingUnitOrABadViewIsRefused()
    {
        Assert.Throws<ArgumentException>(() => Pov("t.pov", 3));
        Assert.Throws<ArgumentException>(() => Pov("t.pov", 7, "{\"pitch\": 200}"));
        Assert.Equal(0, _f.Runtime.Owners.Count("t.pov"));
    }

    [Fact]
    public void OnePluginHoldsTheViewAtATime()
    {
        var first = Pov("t.pov", 7);
        var refused = Assert.Throws<ArgumentException>(() => Pov("t.pov2", 7));
        Assert.Contains("t.pov", refused.Message);
        var again = Pov("t.pov", 7);                            // the holder may move to another unit
        Assert.False(_f.Runtime.Bridge.PovAlive(first));
        Assert.True(_f.Runtime.Bridge.PovAlive(again));
        Assert.Equal(1, _f.Runtime.Owners.Count("t.pov"));
        _f.Main.Run(() => _f.Runtime.Bridge.PovEnd(again));
        Assert.True(_f.Runtime.Bridge.PovAlive(Pov("t.pov2", 7)));  // free once ended
    }

    [Fact]
    public void UnloadingThePluginEndsItsView()
    {
        var token = Pov("t.pov", 7);
        var handle = _f.Game.PovHandle;
        _f.Runtime.Owners.ReleaseAll("t.pov");
        Assert.Contains(handle, _f.Game.PovsEnded);
        Assert.False(_f.Runtime.Bridge.PovAlive(token));
        Assert.Throws<ArgumentException>(() => _f.Main.Run(() => _f.Runtime.Bridge.PovSet(token, "{}")));
    }

    [Fact]
    public void AViewTheGameEndsIsForgottenAtOnce()
    {
        var token = Pov("t.pov", 7);
        _f.Game.DropPov(_f.Game.PovHandle);                     // the unit died
        Assert.False(_f.Runtime.Bridge.PovAlive(token));
        Assert.Equal(0, _f.Runtime.Owners.Count("t.pov"));
        Assert.True(_f.Runtime.Bridge.PovAlive(Pov("t.pov2", 7)));
    }

    [Fact]
    public void TheViewCanChangeWhileItLasts()
    {
        var token = Pov("t.pov", 7);
        _f.Main.Run(() => _f.Runtime.Bridge.PovSet(token, "{\"up\": -0.25, \"pitch\": 15}"));
        Assert.Equal(-0.25f, _f.Game.PovView!.Offset.Up);
        Assert.Equal(15f, _f.Game.PovView.Pitch);
        Assert.Throws<ArgumentException>(() => _f.Main.Run(() => _f.Runtime.Bridge.PovSet(token, "{\"up\": 99}")));
        Assert.Contains("\"anchor\":\"head\"", _f.Runtime.Bridge.PovJson(token));
    }

    [Fact]
    public void ThePluginHoldingAViewEndsItWithoutItsToken()
    {
        Assert.False(_f.Main.Run(() => _f.Runtime.Bridge.PovEndHeld("t.pov")));
        var token = Pov("t.pov", 7);
        Assert.False(_f.Main.Run(() => _f.Runtime.Bridge.PovEndHeld("t.pov2")));
        Assert.True(_f.Runtime.Bridge.PovAlive(token));
        Assert.True(_f.Main.Run(() => _f.Runtime.Bridge.PovEndHeld("t.pov")));
        Assert.False(_f.Runtime.Bridge.PovAlive(token));
        Assert.Equal(0, _f.Runtime.Owners.Count("t.pov"));
    }
}
