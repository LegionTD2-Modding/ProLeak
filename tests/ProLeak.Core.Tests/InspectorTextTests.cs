using ProLeak.Core.Ui;
using Xunit;

namespace ProLeak.Core.Tests;

public class InspectorTextTests
{
    [Fact]
    public void ThePanelListsEachPropertyWithItsValueInOrder()
    {
        var text = InspectorText.Panel(new[] { ("Unit", "12 (crab_unit_id)"), ("Patience", "3"), ("Hp/Mana: ", "90 / 0") });
        Assert.Equal("Unit: 12 (crab_unit_id)\nPatience: 3\nHp/Mana: 90 / 0", text);
    }

    [Fact]
    public void TheLegendNamesEachMarkInItsColour()
    {
        var text = InspectorText.Legend(new[] { ("Server Position", "00FF00"), ("Attack Target", "00FFFF") });
        Assert.Equal("<color=#00FF00>Server Position</color>\n<color=#00FFFF>Attack Target</color>", text);
    }

    [Fact]
    public void NoRowsMakeAnEmptyPanel()
    {
        Assert.Equal("", InspectorText.Panel(System.Array.Empty<(string, string)>()));
    }
}

public class InspectorPanelsTests
{
    [Fact]
    public void ThePanelsOpenAsTheInspectorShows()
    {
        var panels = new InspectorPanels();
        Assert.Equal(InspectorPanelChange.None, panels.Step(false));
        Assert.Equal(InspectorPanelChange.Open, panels.Step(true));
    }

    [Fact]
    public void ThePanelsStayAsTheBackquoteKeyLeftThemWhileTheInspectorShows()
    {
        var panels = new InspectorPanels();
        panels.Step(true);
        Assert.Equal(InspectorPanelChange.None, panels.Step(true));
        Assert.Equal(InspectorPanelChange.None, panels.Step(true));
    }

    [Fact]
    public void ThePanelsCloseAsTheInspectorHidesAndOpenAgainOnTheNextShow()
    {
        var panels = new InspectorPanels();
        panels.Step(true);
        Assert.Equal(InspectorPanelChange.Close, panels.Step(false));
        Assert.Equal(InspectorPanelChange.None, panels.Step(false));
        Assert.Equal(InspectorPanelChange.Open, panels.Step(true));
    }

    [Fact]
    public void ThePanelsOpenAgainInTheNextGameOnceTheLastOneClosedThem()
    {
        var panels = new InspectorPanels();
        panels.Step(true);
        panels.Closed();
        Assert.Equal(InspectorPanelChange.Open, panels.Step(true));
    }
}
