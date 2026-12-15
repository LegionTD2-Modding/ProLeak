using ProLeak.Core.Ui;
using Xunit;

namespace ProLeak.Core.Tests;

public class HiddenPartsTests
{
    private const string Lane = HiddenParts.LaneMercenaries;

    [Fact]
    public void APartStaysHiddenWhileAnyPluginHidesIt()
    {
        var hidden = new HiddenParts();
        Assert.False(hidden.Hides(Lane));
        hidden.Heard("{\"op\":\"hud.hide\",\"id\":\"a.b/hide\",\"parts\":[\"lane_mercenaries\",\"ready_button\"]}");
        hidden.Heard("{\"op\":\"hud.hide\",\"id\":\"c.d/hide\",\"parts\":[\"lane_mercenaries\"]}");
        Assert.True(hidden.Hides(Lane));
        hidden.Heard("{\"op\":\"hud.hide\",\"id\":\"a.b/hide\",\"parts\":[\"ready_button\"]}");
        Assert.True(hidden.Hides(Lane));
        hidden.Heard("{\"op\":\"hud.hide\",\"id\":\"c.d/hide\",\"parts\":[]}");
        Assert.False(hidden.Hides(Lane));
        Assert.True(hidden.Hides("ready_button"));
    }

    [Fact]
    public void OtherMessagesAndLeavingTheGameLeaveNothingHidden()
    {
        var hidden = new HiddenParts();
        hidden.Heard("{\"op\":\"hud.ready\",\"id\":\"a.b/ready\",\"text\":\"lane_mercenaries\"}");
        hidden.Heard("not json");
        Assert.False(hidden.Hides(Lane));
        hidden.Heard("{\"op\":\"hud.hide\",\"id\":\"a.b/hide\",\"parts\":[\"lane_mercenaries\"]}");
        hidden.Clear();
        Assert.False(hidden.Hides(Lane));
    }
}
