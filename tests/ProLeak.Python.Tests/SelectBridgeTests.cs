using System;
using ProLeak.Core.Gating;
using Xunit;

namespace ProLeak.Python.Tests;

[Collection("python")]
public class SelectBridgeTests : IDisposable
{
    private readonly PythonFixture _f;

    public SelectBridgeTests(PythonFixture f)
    {
        _f = f;
        _f.Game.Selection.Clear();
    }

    public void Dispose()
    {
        _f.Game.Selection.Clear();
        _f.Conn.Current = ConnectionSnapshot.Menu;
    }

    private void Kind(string queue)
    {
        var m = new ConnectionStateMachine();
        m.OnWelcome(queue, false, null);
        _f.Conn.Current = m.Current;
    }

    [Fact]
    public void UnitsAreSelectedInOfficialGamesAsAClickSelectsThem()
    {
        Kind("Normal");
        Assert.Equal("[3,7]", _f.Main.Run(() => _f.Runtime.Bridge.SelectJson("[3, 7, 12]", false)));
        Assert.Equal(new short[] { 3, 7 }, _f.Game.Selection);
        _f.Main.Run(() => _f.Runtime.Bridge.Deselect("[3]"));
        Assert.Equal(new short[] { 7 }, _f.Game.Selection);
        _f.Main.Run(() => _f.Runtime.Bridge.Deselect(null));
        Assert.Empty(_f.Game.Selection);
    }

    [Fact]
    public void AnIdThatNamesNoUnitIsRefused()
    {
        foreach (var bad in new[] { "[-1]", "[40000]", "[\"x\"]", "{}" })
        {
            Assert.Throws<ArgumentException>(() => _f.Main.Run(() => _f.Runtime.Bridge.SelectJson(bad, false)));
        }
        Assert.Empty(_f.Game.Selection);
    }
}
