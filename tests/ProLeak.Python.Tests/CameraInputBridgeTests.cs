using System.Linq;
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

    private const string Half = "{\"x\": 20, \"z\": 80, \"area\": [0.5, 0, 0.5, 1]}";

    [Fact]
    public void AViewIsRefusedInOfficialGamesAndAddedInLocalOnes()
    {
        Kind("Normal");
        Assert.Throws<NotAllowedHereException>(() => _f.Main.Run(() => _f.Runtime.Bridge.ViewAdd("t.view", Half)));
        Assert.Empty(_f.Game.Views);
        Local();
        var token = _f.Main.Run(() => _f.Runtime.Bridge.ViewAdd("t.view", Half));
        Assert.Single(_f.Game.Views);
        _f.Main.Run(() => _f.Runtime.Bridge.ViewSet(token, "{\"y\": 50}"));
        Assert.Equal((20f, 50f), (_f.Game.Views.Values.Single().X, _f.Game.Views.Values.Single().Y));
        _f.Main.Run(() => _f.Runtime.Bridge.ViewRemove(token));
        Assert.Empty(_f.Game.Views);
        Assert.False(_f.Runtime.Bridge.ViewAlive(token));
        _f.Conn.Current = ConnectionSnapshot.Menu;
    }

    [Fact]
    public void AViewIsAddedInAReplayWhoseServerIsNotLocal()
    {
        Kind("Normal");
        _f.Game.Replay = true;
        try
        {
            var token = _f.Main.Run(() => _f.Runtime.Bridge.ViewAdd("t.replay", Half));
            _f.Main.Run(() => _f.Runtime.Bridge.MainArea("t.replay", "[0, 0, 0.5, 1]"));
            Assert.True(_f.Runtime.Bridge.ViewAlive(token));
        }
        finally
        {
            _f.Game.Replay = false;
            _f.Runtime.Owners.ReleaseAll("t.replay");
            _f.Conn.Current = ConnectionSnapshot.Menu;
        }
    }

    [Fact]
    public void AtMostFourViewsShowAndAPluginUnloadingTakesItsOwnAway()
    {
        Local();
        for (var i = 0; i < ProLeak.Core.World.ScreenView.Most; i++) { _f.Main.Run(() => _f.Runtime.Bridge.ViewAdd("t.view4", Half)); }
        Assert.Throws<InvalidOperationException>(() => _f.Main.Run(() => _f.Runtime.Bridge.ViewAdd("t.view5", Half)));
        _f.Runtime.Owners.ReleaseAll("t.view4");
        Assert.Empty(_f.Game.Views);
        _f.Conn.Current = ConnectionSnapshot.Menu;
    }

    [Fact]
    public void AViewTheGameEndsIsNoLongerAlive()
    {
        Local();
        var token = _f.Main.Run(() => _f.Runtime.Bridge.ViewAdd("t.view", Half));
        _f.Game.DropView(_f.Game.Views.Keys.Single());
        Assert.False(_f.Runtime.Bridge.ViewAlive(token));
        Assert.Throws<ArgumentException>(() => _f.Main.Run(() => _f.Runtime.Bridge.ViewSet(token, "{\"y\": 50}")));
        _f.Conn.Current = ConnectionSnapshot.Menu;
    }

    [Fact]
    public void OnePluginHoldsTheGameCameraAreaUntilItUnloads()
    {
        Local();
        _f.Main.Run(() => _f.Runtime.Bridge.MainArea("t.area", "[0, 0, 0.5, 1]"));
        Assert.Equal(0.5f, _f.Game.Main!.Value.Width);
        Assert.Throws<ArgumentException>(() => _f.Main.Run(() => _f.Runtime.Bridge.MainArea("t.other", "[0, 0, 1, 1]")));
        _f.Runtime.Owners.ReleaseAll("t.area");
        Assert.Null(_f.Game.Main);
        _f.Main.Run(() => _f.Runtime.Bridge.MainArea("t.other", "[0, 0, 1, 0.5]"));
        _f.Runtime.Owners.ReleaseAll("t.other");
        _f.Conn.Current = ConnectionSnapshot.Menu;
    }
}
