using System;
using ProLeak.Core.Gating;
using Xunit;

namespace ProLeak.Python.Tests;

[Collection("python")]
public class ActionsSoundBridgeTests
{
    private readonly PythonFixture _f;
    public ActionsSoundBridgeTests(PythonFixture f) => _f = f;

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
    public void ChatSendRefusedInOfficialGamesAndAllowedInLocalOnes()
    {
        _f.Game.Sent.Clear();
        foreach (var queue in new[] { "Normal", "MediumBots" })
        {
            Kind(queue);
            Assert.Throws<NotAllowedHereException>(() => _f.Main.Run(() => _f.Runtime.Bridge.ChatSend("t.act", "gg")));
        }
        Assert.Empty(_f.Game.Sent);
        Local();
        _f.Main.Run(() => _f.Runtime.Bridge.ChatSend("t.act", "gg"));
        Assert.Equal(new[] { "gg" }, _f.Game.Sent);
        _f.Game.Sent.Clear();
        _f.Conn.Current = ConnectionSnapshot.Menu;
    }

    [Fact]
    public void ActionRefusedInOfficialGamesAndAllowedInLocalOnes()
    {
        const string args = "{\"unit\": 3, \"type\": \"gargoyle_unit_id\"}";
        foreach (var queue in new[] { "Normal", "MediumBots" })
        {
            Kind(queue);
            Assert.Throws<NotAllowedHereException>(() => _f.Main.Run(() => _f.Runtime.Bridge.Action("t.act", "train", args)));
            Assert.Null(_f.Game.LastAction);
        }
        Local();
        Assert.True(_f.Main.Run(() => _f.Runtime.Bridge.Action("t.act", "train", args)));
        Assert.Equal("train", _f.Game.LastAction!.Value.Name);
        Assert.Equal("gargoyle_unit_id", _f.Game.LastAction!.Value.Args["type"]);
        _f.Game.LastAction = null;
        _f.Conn.Current = ConnectionSnapshot.Menu;
    }

    [Fact]
    public void SoundPlaysInRanked()
    {
        Kind("Normal");
        _f.Main.Run(() => _f.Runtime.Bridge.Sound("ui", "click", 0, 0));
        Assert.Equal(("ui", "click"), _f.Game.LastSound);
        _f.Conn.Current = ConnectionSnapshot.Menu;
    }

    [Fact]
    public void UnitSoundsCarryTheirUnit()
    {
        _f.Main.Run(() => _f.Runtime.Bridge.SoundUnit("from", "Sounds/Units/Crab/What1", 7));
        Assert.Equal(("from", "Sounds/Units/Crab/What1"), _f.Game.LastSound);
        Assert.Equal(7, _f.Game.LastSoundUnit);
    }

    [Fact]
    public void SoundNamesComeAsAJsonList()
    {
        _f.Game.Sounds = new[] { "click", "goodjob" };
        Assert.Equal("[\"click\",\"goodjob\"]", _f.Main.Run(() => _f.Runtime.Bridge.SoundNames()));
    }
}
