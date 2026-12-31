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
    public void TheCameraIsSetInOfficialGamesAsInLocalOnes()
    {
        foreach (var queue in new[] { "Normal", "MediumBots" })
        {
            Kind(queue);
            _f.Main.Run(() => _f.Runtime.Bridge.CameraSet("t.cam", "{\"yaw\": 45}"));
            Assert.Equal(45.0, _f.Game.CameraValues!["yaw"]);
        }
        Local();
        _f.Main.Run(() => _f.Runtime.Bridge.CameraSet("t.cam", "{\"yaw\": 90, \"fov\": 70.5}"));
        Assert.Equal(90.0, _f.Game.CameraValues!["yaw"]);
        Assert.Equal(70.5, _f.Game.CameraValues!["fov"]);
        _f.Conn.Current = ConnectionSnapshot.Menu;
    }

    [Fact]
    public void TheCameraIsInvertedInOfficialGamesAsInLocalOnes()
    {
        _f.Game.Inverted = null;
        Kind("Normal");
        _f.Main.Run(() => _f.Runtime.Bridge.CameraInvert("t.cam", true));
        Assert.True(_f.Game.Inverted);
        _f.Game.Inverted = null;
        Local();
        _f.Main.Run(() => _f.Runtime.Bridge.CameraInvert("t.cam", true));
        Assert.True(_f.Game.Inverted);
        _f.Main.Run(() => _f.Runtime.Bridge.CameraInvert("t.cam", false));
        Assert.False(_f.Game.Inverted);
        _f.Conn.Current = ConnectionSnapshot.Menu;
    }

    [Fact]
    public void TheCameraIsFocusedAndResetInOfficialGamesAsInLocalOnes()
    {
        _f.Game.CameraCalls = 0;
        foreach (var queue in new[] { "Normal", "MediumBots" })
        {
            Kind(queue);
            _f.Main.Run(() => _f.Runtime.Bridge.CameraFocus("t.cam", 3));
            _f.Main.Run(() => _f.Runtime.Bridge.CameraReset("t.cam"));
        }
        Local();
        _f.Main.Run(() => _f.Runtime.Bridge.CameraFocus("t.cam", 3));
        _f.Main.Run(() => _f.Runtime.Bridge.CameraReset("t.cam"));
        Assert.Equal(6, _f.Game.CameraCalls);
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

    private const string Halves = "[[0, 0, 0.5, 1], [0.5, 0, 0.5, 1]]";

    [Fact]
    public void ASplitThatFollowsTheMouseIsMadeAndItsPanesPointedInOfficialGames()
    {
        Kind("Normal");
        _f.Game.Looks.Clear();
        var token = _f.Main.Run(() => _f.Runtime.Bridge.Split("t.split", Halves, true));
        try
        {
            Assert.Equal((2, true), (_f.Game.Panes!.Count, _f.Game.FollowsMouse));
            _f.Main.Run(() => _f.Runtime.Bridge.PaneLook(token, 1, "{\"x\": 22, \"z\": 48}"));
            Assert.Equal(22f, _f.Game.Looks[1].X);
            _f.Main.Run(() => _f.Runtime.Bridge.PaneFit(token, 0, 0, 0, 10, 10));
            Assert.True(_f.Game.Looks.ContainsKey(0));
        }
        finally
        {
            _f.Runtime.Owners.ReleaseAll("t.split");
            _f.Conn.Current = ConnectionSnapshot.Menu;
        }
    }

    [Fact]
    public void APaneIsPointedInLocalGames()
    {
        Local();
        var token = _f.Main.Run(() => _f.Runtime.Bridge.Split("t.split", Halves));
        Assert.Equal(2, _f.Game.Panes!.Count);
        _f.Main.Run(() => _f.Runtime.Bridge.PaneLook(token, 1, "{\"x\": 22, \"z\": 48, \"zoom\": 23}"));
        Assert.Equal((22f, 23f), (_f.Game.Looks[1].X, _f.Game.Looks[1].Zoom!.Value));
        Assert.Throws<ArgumentException>(() => _f.Main.Run(() => _f.Runtime.Bridge.PaneLook(token, 2, "{\"x\": 1, \"z\": 1}")));
        _f.Main.Run(() => _f.Runtime.Bridge.Unsplit(token));
        Assert.Null(_f.Game.Panes);
        Assert.False(_f.Runtime.Bridge.SplitAlive(token));
        _f.Conn.Current = ConnectionSnapshot.Menu;
    }

    [Fact]
    public void ASplitIsMadeInAReplayWhoseServerIsNotLocal()
    {
        Kind("Normal");
        _f.Game.Replay = true;
        try
        {
            var token = _f.Main.Run(() => _f.Runtime.Bridge.Split("t.replay", Halves));
            Assert.True(_f.Runtime.Bridge.SplitAlive(token));
        }
        finally
        {
            _f.Game.Replay = false;
            _f.Runtime.Owners.ReleaseAll("t.replay");
            _f.Conn.Current = ConnectionSnapshot.Menu;
        }
    }

    [Fact]
    public void AUnitsReachIsReadAndABadPointOrUnitIsOutOfIt()
    {
        Kind("Normal");
        bool Reaches(int unit, double x) => _f.Main.Run(() => _f.Runtime.Bridge.UnitReaches(unit, x, 80));
        Assert.True(Reaches(7, 12));
        Assert.False(Reaches(7, 60));
        Assert.False(Reaches(7, double.NaN));
        Assert.False(Reaches(-1, 12));
        Assert.False(Reaches(70000, 12));
        _f.Conn.Current = ConnectionSnapshot.Menu;
    }

    [Fact]
    public void TheMouseIsReadInOfficialGames()
    {
        Kind("Normal");
        Assert.Contains("\"pane\": 1", _f.Main.Run(() => _f.Runtime.Bridge.MouseJson()));
        _f.Conn.Current = ConnectionSnapshot.Menu;
    }

    [Fact]
    public void AHeldKeyIsReadInOfficialGamesAndANumberIsRefused()
    {
        Kind("Normal");
        _f.Game.Held.Add("W");
        Assert.True(_f.Main.Run(() => _f.Runtime.Bridge.KeyHeld("W")));
        Assert.False(_f.Main.Run(() => _f.Runtime.Bridge.KeyHeld("Mouse0")));
        Assert.Throws<ArgumentException>(() => _f.Main.Run(() => _f.Runtime.Bridge.KeyHeld("NotAKey")));
        Assert.Throws<ArgumentException>(() => _f.Main.Run(() => _f.Runtime.Bridge.KeyHeld("8")));
        _f.Game.Held.Clear();
        _f.Conn.Current = ConnectionSnapshot.Menu;
    }

    [Fact]
    public void AUnitPanelIsKeptForItsPluginAndForgottenWithIt()
    {
        Kind("Normal");
        var token = _f.Main.Run(() => _f.Runtime.Bridge.UnitPanelTake("t.p", 31, false));
        Assert.NotEqual(0L, token);
        Assert.Single(_f.Game.Panels);
        _f.Main.Run(() => _f.Runtime.Bridge.UnitPanelTake("t.p", 32, true));
        Assert.Equal(new[] { false, true }, _f.Game.PanelsFollow);
        _f.Main.Run(() => _f.Runtime.Bridge.UnitPanelShow(token));
        Assert.Single(_f.Game.PanelsShown);
        Assert.Equal(0L, _f.Main.Run(() => _f.Runtime.Bridge.UnitPanelTake("t.p", 99, false)));
        Assert.Throws<ArgumentException>(() => _f.Main.Run(() => _f.Runtime.Bridge.UnitPanelTake("t.p", -1, false)));
        _f.Runtime.Owners.ReleaseAll("t.p");
        Assert.Empty(_f.Game.Panels);
        Assert.Throws<ArgumentException>(() => _f.Main.Run(() => _f.Runtime.Bridge.UnitPanelShow(token)));
        _f.Conn.Current = ConnectionSnapshot.Menu;
    }

    [Fact]
    public void AStandInIsHeldForItsPluginAndLetGoWithItOrItsToken()
    {
        Kind("Normal");
        Assert.Equal(new long[] { 0, -1 }, _f.Main.Run(() => _f.Runtime.Bridge.StandIn("t.p", 11)));
        Assert.Throws<ArgumentException>(() => _f.Main.Run(() => _f.Runtime.Bridge.StandIn("t.p", -1)));
        var stood = _f.Main.Run(() => _f.Runtime.Bridge.StandIn("t.p", 10));
        Assert.Equal(9L, stood[1]);
        _f.Main.Run(() => _f.Runtime.Bridge.StandIn("t.q", 10));
        Assert.Equal(new[] { "t.p", "t.q" }, _f.Game.StandIns.Where(s => s.Placed == 9).Select(s => s.Owner));
        _f.Main.Run(() => _f.Runtime.Bridge.Release(stood[0]));
        _f.Runtime.Owners.ReleaseAll("t.q");
        Assert.Empty(_f.Game.StandIns);
        _f.Conn.Current = ConnectionSnapshot.Menu;
    }

    [Fact]
    public void RightClickPingsStayOffWhileAnyPluginHoldsThemAndComeBackAfterTheLast()
    {
        Kind("Normal");
        var first = _f.Main.Run(() => _f.Runtime.Bridge.PingsHold("t.a"));
        _f.Main.Run(() => _f.Runtime.Bridge.PingsHold("t.b"));
        Assert.Equal(new[] { false }, _f.Game.RightClickPingsSet);
        _f.Runtime.Bridge.Release(first);
        Assert.Equal(new[] { false }, _f.Game.RightClickPingsSet);
        _f.Runtime.Owners.ReleaseAll("t.b");
        Assert.Equal(new[] { false, true }, _f.Game.RightClickPingsSet);
        _f.Game.RightClickPingsSet.Clear();
        _f.Conn.Current = ConnectionSnapshot.Menu;
    }

    [Fact]
    public void ARegionIsReadByItsNameOfLettersAndDigits()
    {
        Kind("Normal");
        Assert.Equal("[11.5, 97.5, 13.5, 99.5]", _f.Main.Run(() => _f.Runtime.Bridge.RegionJson("Spawn1")));
        Assert.Equal("null", _f.Main.Run(() => _f.Runtime.Bridge.RegionJson("Spawn9")));
        Assert.Throws<ArgumentException>(() => _f.Main.Run(() => _f.Runtime.Bridge.RegionJson("../Spawn1")));
        _f.Conn.Current = ConnectionSnapshot.Menu;
    }

    [Fact]
    public void APlayersTabBuildIsReadOnAnyServerForSlotsOneToEight()
    {
        Kind("Normal");
        var rows = _f.Main.Run(() => _f.Runtime.Bridge.TabBuildJson(5));
        Assert.Contains("peewee_unit_id", rows);
        Assert.Equal(5, _f.Game.TabBuildsRead.Last());
        Assert.Throws<ArgumentException>(() => _f.Main.Run(() => _f.Runtime.Bridge.TabBuildJson(9)));
        _f.Conn.Current = ConnectionSnapshot.Menu;
    }

    [Fact]
    public void OnePluginHoldsTheSplitUntilItUnloads()
    {
        Local();
        _f.Main.Run(() => _f.Runtime.Bridge.Split("t.one", Halves));
        Assert.Throws<ArgumentException>(() => _f.Main.Run(() => _f.Runtime.Bridge.Split("t.two", Halves)));
        _f.Runtime.Owners.ReleaseAll("t.one");
        Assert.Null(_f.Game.Panes);
        _f.Main.Run(() => _f.Runtime.Bridge.Split("t.two", Halves));
        _f.Runtime.Owners.ReleaseAll("t.two");
        _f.Conn.Current = ConnectionSnapshot.Menu;
    }

    [Fact]
    public void ASplitTheGameEndsIsNoLongerAlive()
    {
        Local();
        var token = _f.Main.Run(() => _f.Runtime.Bridge.Split("t.split", Halves));
        _f.Game.EndSplit();
        Assert.False(_f.Runtime.Bridge.SplitAlive(token));
        Assert.Throws<ArgumentException>(() => _f.Main.Run(() => _f.Runtime.Bridge.PaneLook(token, 0, "{\"x\": 1, \"z\": 1}")));
        _f.Conn.Current = ConnectionSnapshot.Menu;
    }

    [Fact]
    public void ASplitTheGameRefusesSaysWhy()
    {
        Local();
        _f.Game.SplitRefused = true;
        try
        {
            var e = Assert.Throws<InvalidOperationException>(() => _f.Main.Run(() => _f.Runtime.Bridge.Split("t.split", Halves)));
            Assert.Contains("overview", e.Message);
        }
        finally
        {
            _f.Game.SplitRefused = false;
            _f.Conn.Current = ConnectionSnapshot.Menu;
        }
    }
}
