using ProLeak.Core.Recording;
using Xunit;

namespace ProLeak.Core.Tests;

public class UnseenUnitsTests
{
    [Fact]
    public void AFighterTheGameDrawsIsSeen() =>
        Assert.False(UnseenUnits.Is(fighting: true, hidden: false, dead: false, drawn: true, modelled: true, active: true));

    [Fact]
    public void AFighterWithoutItsModelOrOffTheBoardIsUnseen()
    {
        Assert.True(UnseenUnits.Is(fighting: true, hidden: false, dead: false, drawn: false, modelled: true, active: true));
        Assert.True(UnseenUnits.Is(fighting: true, hidden: false, dead: false, drawn: true, modelled: false, active: true));
        Assert.True(UnseenUnits.Is(fighting: true, hidden: false, dead: false, drawn: true, modelled: true, active: false));
    }

    [Fact]
    public void AHiddenDeadOrIdleUnitIsLeftOut()
    {
        Assert.False(UnseenUnits.Is(fighting: true, hidden: true, dead: false, drawn: false, modelled: false, active: false));
        Assert.False(UnseenUnits.Is(fighting: true, hidden: false, dead: true, drawn: false, modelled: false, active: false));
        Assert.False(UnseenUnits.Is(fighting: false, hidden: false, dead: false, drawn: false, modelled: false, active: false));
    }

    [Fact]
    public void ATowerOnTheBoardWithoutItsModelInABuildPhaseIsUnseen()
    {
        Assert.True(UnseenUnits.Tower(building: true, hidden: false, dead: false, drawn: false, modelled: true, active: true));
        Assert.True(UnseenUnits.Tower(building: true, hidden: false, dead: false, drawn: true, modelled: false, active: true));
        Assert.False(UnseenUnits.Tower(building: true, hidden: false, dead: false, drawn: true, modelled: true, active: true));
        Assert.False(UnseenUnits.Tower(building: true, hidden: true, dead: false, drawn: false, modelled: false, active: true));
        Assert.False(UnseenUnits.Tower(building: false, hidden: false, dead: false, drawn: false, modelled: false, active: true));
        Assert.False(UnseenUnits.Tower(building: true, hidden: false, dead: false, drawn: false, modelled: false, active: false));
    }
}
