using System;
using ProLeak.Core.Gating;
using Xunit;

namespace ProLeak.Python.Tests;

[Collection("python")]
public class CameraInputBridgeTests
{
    private readonly PythonFixture _f;
    public CameraInputBridgeTests(PythonFixture f) => _f = f;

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

    [Fact]
    public void CameraSetRefusedInOfficialGamesAndAllowedInLocalOnes()
    {
        foreach (var queue in new[] { "Normal", "MediumBots" })
        {
            Kind(queue);
            Assert.Throws<NotAllowedHereException>(() => _f.Main.Run(() => _f.Runtime.Bridge.CameraSet("t.cam", "{\"yaw\": 90}")));
        }
        Local();
        _f.Main.Run(() => _f.Runtime.Bridge.CameraSet("t.cam", "{\"yaw\": 90, \"fov\": 70.5}"));
        Assert.Equal(90.0, _f.Game.CameraValues!["yaw"]);
        Assert.Equal(70.5, _f.Game.CameraValues!["fov"]);
        _f.Conn.Current = ConnectionSnapshot.Menu;
    }

    [Fact]
    public void CameraFocusAndResetRefusedInOfficialGamesAndAllowedInLocalOnes()
    {
        foreach (var queue in new[] { "Normal", "MediumBots" })
        {
            Kind(queue);
            Assert.Throws<NotAllowedHereException>(() => _f.Main.Run(() => _f.Runtime.Bridge.CameraFocus("t.cam", 3)));
            Assert.Throws<NotAllowedHereException>(() => _f.Main.Run(() => _f.Runtime.Bridge.CameraReset("t.cam")));
        }
        Assert.Equal(0, _f.Game.CameraCalls);
        Local();
        _f.Main.Run(() => _f.Runtime.Bridge.CameraFocus("t.cam", 3));
        _f.Main.Run(() => _f.Runtime.Bridge.CameraReset("t.cam"));
        Assert.Equal(2, _f.Game.CameraCalls);
        _f.Game.CameraCalls = 0;
        _f.Conn.Current = ConnectionSnapshot.Menu;
    }

    [Fact]
    public void KeyWatchRefusesUnknownKeysAndReleasesOnUnload()
    {
        Assert.Throws<ArgumentException>(() => _f.Main.Run(() => _f.Runtime.Bridge.KeyWatch("t.key", "NotAKey")));
        _f.Main.Run(() => _f.Runtime.Bridge.KeyWatch("t.key", "F8"));
        Assert.Contains("F8", _f.Game.Watched);
        _f.Runtime.Owners.ReleaseAll("t.key");
        Assert.DoesNotContain("F8", _f.Game.Watched);
    }

    [Fact]
    public void KeyWatchRefusesNumbersThatWouldNameAnotherKey()
    {
        // KeyCode 8 is Backspace: a number must not slip through as a key name.
        Assert.Throws<ArgumentException>(() => _f.Main.Run(() => _f.Runtime.Bridge.KeyWatch("t.key2", "8")));
        Assert.DoesNotContain("8", _f.Game.Watched);
        _f.Main.Run(() => _f.Runtime.Bridge.KeyWatch("t.key2", "F8"));
        _f.Runtime.Owners.ReleaseAll("t.key2");
    }

    [Fact]
    public void TheOverviewIsAllowedInAnOfficialGameAndSaysWhyWhenItCannotBeHad()
    {
        Kind("Normal");
        _f.Main.Run(() => _f.Runtime.Bridge.CameraOverview("t.cam", true));
        Assert.True(_f.Main.Run(() => _f.Runtime.Bridge.CameraOverviewOn()));
        _f.Game.OverviewRefused = "no stream camera";
        var e = Assert.Throws<InvalidOperationException>(() => _f.Main.Run(() => _f.Runtime.Bridge.CameraOverview("t.cam", false)));
        Assert.Contains("no stream camera", e.Message);
        _f.Game.OverviewRefused = null;
        _f.Main.Run(() => _f.Runtime.Bridge.CameraOverview("t.cam", false));
        Assert.False(_f.Game.Overview);
        _f.Conn.Current = ConnectionSnapshot.Menu;
    }
}
