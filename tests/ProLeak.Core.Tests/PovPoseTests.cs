using System;
using ProLeak.Core.World;
using Xunit;

namespace ProLeak.Core.Tests;

public class PovPoseTests
{
    private static void Near(float expected, float actual) => Assert.True(Math.Abs(expected - actual) < 1e-4, $"{expected} != {actual}");

    [Fact]
    public void NoOffsetSitsOnTheAnchor()
    {
        var (x, y, z) = PovPose.Position(1, 2, 3, 37, new PovOffset(0, 0, 0));
        Near(1, x);
        Near(2, y);
        Near(3, z);
    }

    [Fact]
    public void ForwardFollowsTheFacing()
    {
        var (x, _, z) = PovPose.Position(0, 0, 0, 0, new PovOffset(0, 0, 1));
        Near(0, x);
        Near(1, z);                                      // yaw 0 faces +z
        (x, _, z) = PovPose.Position(0, 0, 0, 90, new PovOffset(0, 0, 1));
        Near(1, x);                                      // yaw 90 faces +x
        Near(0, z);
    }

    [Fact]
    public void RightAndUpAreTheUnitsOwn()
    {
        var (x, y, z) = PovPose.Position(0, 0, 0, 90, new PovOffset(1, 2, 0));
        Near(0, x);
        Near(2, y);
        Near(-1, z);                                     // facing +x, the right hand points to -z
    }

    [Theory]
    [InlineData("{\"right\": 0.5, \"up\": -1, \"forward\": 2, \"pitch\": 10, \"show_unit\": true}", 0.5, -1, 2, 10, true)]
    [InlineData("{}", 0, 0, 0, 0, false)]
    public void ViewsParseFromJson(string json, double right, double up, double forward, double pitch, bool show)
    {
        var (view, error) = PovView.Parse(json);
        Assert.Null(error);
        Assert.Equal(new PovOffset(Convert.ToSingle(right), Convert.ToSingle(up), Convert.ToSingle(forward)), view!.Offset);
        Near(Convert.ToSingle(pitch), view.Pitch);
        Assert.Equal(show, view.ShowUnit);
    }

    [Theory]
    [InlineData("{\"right\": \"far\"}", "right")]
    [InlineData("{\"up\": 1e40}", "up")]
    [InlineData("{\"forward\": 51}", "forward")]
    [InlineData("{\"pitch\": 91}", "pitch")]
    [InlineData("{\"show_unit\": 3}", "show_unit")]
    [InlineData("{\"roll\": 1}", "roll")]
    [InlineData("[1]", "object")]
    public void BadViewsAreRefused(string json, string reason)
    {
        var (view, error) = PovView.Parse(json);
        Assert.Null(view);
        Assert.Contains(reason, error);
    }

    [Fact]
    public void AnOrbitSitsBehindItsAnchorAtTheDistance()
    {
        var (x, y, z) = PovPose.Orbit(1, 2, 3, 0, 0, 5);
        Near(1, x);
        Near(2, y);
        Near(-2, z);                                     // yaw 0 looks along +z, so the camera is at -z
        (x, y, z) = PovPose.Orbit(0, 0, 0, 90, 0, 5);
        Near(-5, x);
        Near(0, z);
    }

    [Fact]
    public void LookingDownRaisesTheOrbit()
    {
        var (x, y, z) = PovPose.Orbit(0, 0, 0, 0, 30, 2);
        Near(0, x);
        Near(1, y);                                      // sin 30 * 2
        Near(Convert.ToSingle(-Math.Sqrt(3)), z);
    }

    [Fact]
    public void TurningWrapsTheYawAndClampsPitchAndDistance()
    {
        var t = PovOrbit.Turn(350, 10, 5, 20, 0, 0);
        Near(10, t.Yaw);
        t = PovOrbit.Turn(0, 80, 5, 0, 30, 0);
        Near(PovOrbit.MaxPitch, t.Pitch);
        t = PovOrbit.Turn(0, 0, 5, 0, -200, 0);
        Near(PovOrbit.MinPitch, t.Pitch);
        t = PovOrbit.Turn(0, 0, 2, 0, 0, 10);
        Near(PovOrbit.MinDistance, t.Distance);         // the wheel forward comes closer
        t = PovOrbit.Turn(0, 0, 49, 0, 0, -10);
        Near(PovView.MaxDistance, t.Distance);
    }

    [Fact]
    public void AThirdPersonViewParses()
    {
        var (view, error) = PovView.Parse("{\"mode\": \"third\", \"distance\": 8, \"yaw\": 45, \"pitch\": 30, \"orbit\": false}");
        Assert.Null(error);
        Assert.Equal(PovMode.Third, view!.Mode);
        Near(8, view.Distance);
        Near(45, view.Yaw!.Value);
        Assert.False(view.Orbit);
        var (plain, _) = PovView.Parse("{\"mode\": \"third\"}");
        Assert.Equal((PovView.DefaultDistance, true), (plain!.Distance, plain.Orbit));
        Assert.Null(plain.Yaw);
        Assert.False(plain.MouseLook);
        Assert.Equal(PovMode.First, PovView.Parse("{}").View!.Mode);
        Assert.True(PovView.Parse("{\"mode\": \"third\", \"mouse_look\": true}").View!.MouseLook);
    }

    [Fact]
    public void AMouseLookViewTakesTheControlsOnlyWhileNoMenuChatOrPopupIsOpen()
    {
        Assert.True(PovCapture.Holds(mouseLook: true, menu: false, chat: false, popup: ""));
        Assert.False(PovCapture.Holds(mouseLook: false, menu: false, chat: false, popup: ""));
        Assert.False(PovCapture.Holds(mouseLook: true, menu: true, chat: false, popup: ""));
        Assert.False(PovCapture.Holds(mouseLook: true, menu: false, chat: true, popup: ""));
        Assert.False(PovCapture.Holds(mouseLook: true, menu: false, chat: false, popup: "confirm"));
    }

    [Fact]
    public void AViewCanHoldTheGamesHotkeysAloneWhileNoMenuChatOrPopupIsOpen()
    {
        Assert.True(PovView.Parse("{}").View!.GameKeys);
        var keysHeld = PovView.Parse("{\"mode\": \"third\", \"game_keys\": false}").View!;
        Assert.False(keysHeld.GameKeys);
        Assert.False(keysHeld.MouseLook);
        Assert.True(PovCapture.HoldsKeys(mouseLook: false, gameKeys: false, menu: false, chat: false, popup: ""));
        Assert.True(PovCapture.HoldsKeys(mouseLook: true, gameKeys: true, menu: false, chat: false, popup: ""));
        Assert.False(PovCapture.HoldsKeys(mouseLook: false, gameKeys: true, menu: false, chat: false, popup: ""));
        Assert.False(PovCapture.HoldsKeys(mouseLook: false, gameKeys: false, menu: true, chat: false, popup: ""));
        Assert.False(PovCapture.HoldsKeys(mouseLook: false, gameKeys: false, menu: false, chat: true, popup: ""));
        Assert.False(PovCapture.HoldsKeys(mouseLook: false, gameKeys: false, menu: false, chat: false, popup: "confirm"));
        // The clicks stay the game's: the player selects with them.
        Assert.False(PovCapture.Holds(mouseLook: false, menu: false, chat: false, popup: ""));
    }

    [Theory]
    [InlineData("{\"game_keys\": false}", "third")]
    [InlineData("{\"mode\": \"third\", \"game_keys\": \"no\"}", "game_keys")]
    [InlineData("{\"mode\": \"side\"}", "mode")]
    [InlineData("{\"mode\": \"third\", \"distance\": 0.5}", "distance")]
    [InlineData("{\"mode\": \"third\", \"distance\": 51}", "distance")]
    [InlineData("{\"mode\": \"third\", \"yaw\": 400}", "yaw")]
    [InlineData("{\"mode\": \"third\", \"orbit\": 1}", "orbit")]
    [InlineData("{\"distance\": 5}", "third")]
    [InlineData("{\"orbit\": true}", "third")]
    [InlineData("{\"mouse_look\": true}", "third")]
    [InlineData("{\"mode\": \"third\", \"mouse_look\": \"yes\"}", "mouse_look")]
    public void BadThirdPersonViewsAreRefused(string json, string reason)
    {
        var (view, error) = PovView.Parse(json);
        Assert.Null(view);
        Assert.Contains(reason, error);
    }

    [Fact]
    public void LookingAroundStaysInsideTheCone()
    {
        var (yaw, pitch) = PovLook.Turn(0, 0, 30, -10, 90, 90);
        Near(30, yaw);
        Near(-10, pitch);
        (yaw, pitch) = PovLook.Turn(40, 40, 30, 30, 90, 90);
        Near(45, yaw);                                   // half of the 90 degree range each way
        Near(45, pitch);
        (yaw, pitch) = PovLook.Turn(0, 0, -100, -100, 60, 0);
        Near(-30, yaw);
        Near(0, pitch);                                  // a range of 0 turns that axis off
    }

    [Fact]
    public void AFirstPersonViewTakesLookRanges()
    {
        var (view, error) = PovView.Parse("{\"look_h\": 90, \"look_v\": 60}");
        Assert.Null(error);
        Assert.Equal((90f, 60f), (view!.LookH, view.LookV));
        Assert.Equal((0f, 0f), (PovView.Parse("{}").View!.LookH, PovView.Parse("{}").View!.LookV));
    }

    [Theory]
    [InlineData("{\"look_h\": 181}", "look_h")]
    [InlineData("{\"look_v\": -1}", "look_v")]
    [InlineData("{\"mode\": \"third\", \"look_h\": 90}", "first person")]
    public void BadLookRangesAreRefused(string json, string reason)
    {
        var (view, error) = PovView.Parse(json);
        Assert.Null(view);
        Assert.Contains(reason, error);
    }
}
