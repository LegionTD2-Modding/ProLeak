using System;
using Xunit;

namespace ProLeak.Python.Tests;

[Collection("python")]
public class GroundMarkBridgeTests
{
    private readonly PythonFixture _f;
    public GroundMarkBridgeTests(PythonFixture f) => _f = f;

    private long Text(string owner, double width = 4) =>
        _f.Main.Run(() => _f.Runtime.Bridge.GroundMark(owner, "text", 1, 2, width, 1, 1, "{\"text\":\"hi\",\"color\":\"#FFD700\"}"));

    [Fact]
    public void AMarkGoesToTheGameCheckedAndWithThePlugin()
    {
        var token = Text("t.gm1");
        var mark = Assert.Single(_f.Game.GroundMarks, m => m.Value.Owner == "t.gm1").Value;
        Assert.Equal("#ffd700", mark.Data["color"]);
        Assert.True(_f.Runtime.Bridge.GroundMarkAlive(token));
        _f.Main.Run(() => _f.Runtime.Bridge.GroundMarkMove(token, 5, 6));
        var moved = Assert.Single(_f.Game.GroundMarks, m => m.Value.Owner == "t.gm1").Value;
        Assert.Equal((5.0, 6.0), (moved.X, moved.Z));
        _f.Runtime.Owners.ReleaseAll("t.gm1");
        Assert.DoesNotContain(_f.Game.GroundMarks, m => m.Value.Owner == "t.gm1");
        Assert.False(_f.Runtime.Bridge.GroundMarkAlive(token));
        Assert.Throws<ArgumentException>(() => _f.Main.Run(() => _f.Runtime.Bridge.GroundMarkMove(token, 0, 0)));
    }

    [Fact]
    public void AMarkTheGameTakesAwayIsForgottenAtOnce()
    {
        var token = Text("t.gm2");
        Assert.Equal(1, _f.Runtime.Owners.Count("t.gm2"));
        _f.Game.LeaveGame();
        Assert.Equal(0, _f.Runtime.Owners.Count("t.gm2"));
        Assert.False(_f.Runtime.Bridge.GroundMarkAlive(token));
    }

    [Fact]
    public void AMarkOutsideAGameOrOfABadPlaceOrDataIsRefused()
    {
        Assert.Throws<ArgumentException>(() => Text("t.gm3", width: 0));
        Assert.Throws<ArgumentException>(() => _f.Main.Run(() => _f.Runtime.Bridge.GroundMark("t.gm3", "text", 0, 0, 1, 1, 1, "{\"text\":\"x\",\"color\":\"red\"}")));
        Assert.Throws<ArgumentException>(() => _f.Main.Run(() => _f.Runtime.Bridge.GroundMark("t.gm3", "image", 0, 0, 1, 1, 1, "{\"file\":\"../x.png\"}")));
        _f.Game.InGame = false;
        try { Assert.Throws<ArgumentException>(() => Text("t.gm3")); }
        finally { _f.Game.InGame = true; }
        Assert.Equal(0, _f.Runtime.Owners.Count("t.gm3"));
        var ok = Text("t.gm3");
        Assert.True(_f.Runtime.Bridge.GroundMarkAlive(ok));
        _f.Runtime.Owners.ReleaseAll("t.gm3");
    }
}
