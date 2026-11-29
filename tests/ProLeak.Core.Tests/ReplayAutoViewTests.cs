using ProLeak.Core.Recording;
using Xunit;

namespace ProLeak.Core.Tests;

public class ReplayAutoViewTests
{
    private static readonly (bool, bool) Overview = (true, false);
    private static readonly (bool, bool) FromAbove = (true, true);
    private static readonly (bool, bool) Standard = (false, false);

    private static TimelineMark Build(int wave, int? round = null) => new(0, wave, fight: false, round ?? wave, wave);
    private static TimelineMark Fight(int wave, int? round = null) => new(0, wave, fight: true, round ?? wave, wave);

    private static ReplayAutoView Views(ReplayStartView start, PhaseView build, PhaseView fight) => new(() => (start, build, fight));

    // The first build phase (players still connecting) shows the start view; each later build phase
    // and fight the view its setting names; Keep leaves the view as it is.
    [Fact]
    public void TheFirstBuildPhaseShowsTheStartViewAndEachLaterPhaseItsOwn()
    {
        var v = Views(ReplayStartView.Standard, PhaseView.TopDown, PhaseView.Keep);
        Assert.Equal(Standard, v.Tick(Build(1), first: true, loading: false));
        Assert.Null(v.Tick(Build(1), first: true, loading: false));
        Assert.Null(v.Tick(Fight(1), first: false, loading: false));
        Assert.Equal(FromAbove, v.Tick(Build(2), first: false, loading: false));
        Assert.Null(v.Tick(Build(2), first: false, loading: false));
    }

    // A replay whose start view is its build phases' view simply shows that view from the start.
    [Fact]
    public void AStartViewThatIsTheBuildViewHoldsThroughEveryBuildPhase()
    {
        var v = Views(ReplayStartView.Overview, PhaseView.Overview, PhaseView.TopDown);
        Assert.Equal(Overview, v.Tick(Build(1), first: true, loading: false));
        Assert.Equal(FromAbove, v.Tick(Fight(1), first: false, loading: false));
        Assert.Equal(Overview, v.Tick(Build(2), first: false, loading: false));
    }

    // From wave 21 the game plays wave 21 again, round after round: a jump from one round's fight
    // to the next's lands in a phase of its own, whose view applies.
    [Fact]
    public void EachRoundOfARepeatedWaveIsAPhaseOfItsOwn()
    {
        var v = Views(ReplayStartView.Standard, PhaseView.TopDown, PhaseView.Overview);
        v.Tick(Build(1), first: true, loading: false);
        Assert.Equal(Overview, v.Tick(Fight(21, round: 20), first: false, loading: false));
        Assert.Null(v.Tick(Fight(21, round: 21), first: false, loading: true));
        Assert.Equal(Overview, v.Tick(Fight(21, round: 21), first: false, loading: false));
    }

    // A jump switches nothing on its way: once landed, the view the phases it went through would
    // have left, the arrival's own when it names one.
    [Fact]
    public void AJumpSetsOnlyTheViewOfWhereItLands()
    {
        var v = Views(ReplayStartView.Standard, PhaseView.Keep, PhaseView.Overview);
        v.Tick(Build(1), first: true, loading: false);
        Assert.Null(v.Tick(Fight(1), first: false, loading: true));
        Assert.Null(v.Tick(Build(2), first: false, loading: true));
        Assert.Null(v.Tick(Fight(3), first: false, loading: true));
        Assert.Null(v.Tick(Build(4), first: false, loading: true));
        Assert.Equal(Overview, v.Tick(Build(4), first: false, loading: false));
        // Back into a build phase that keeps the view: nothing changes.
        Assert.Null(v.Tick(Build(2), first: false, loading: true));
        Assert.Null(v.Tick(Build(2), first: false, loading: false));
        // Back to the start: its view.
        Assert.Null(v.Tick(Build(1), first: true, loading: true));
        Assert.Equal(Standard, v.Tick(Build(1), first: true, loading: false));
    }

    // -autoview: off, no phase switches the view; on again, the setting of the phase playing applies
    // at once, which Keep makes nothing.
    [Fact]
    public void AutoviewOffSwitchesNothingAndOnAgainAppliesThePhasesSetting()
    {
        var v = Views(ReplayStartView.Overview, PhaseView.TopDown, PhaseView.Keep);
        v.Tick(Build(1), first: true, loading: false);
        Assert.Null(v.Toggle(Build(1), first: true));
        Assert.False(v.On);
        Assert.Null(v.Tick(Fight(1), first: false, loading: false));
        Assert.Null(v.Tick(Build(2), first: false, loading: false));
        Assert.Equal(FromAbove, v.Toggle(Build(2), first: false));
        Assert.True(v.On);
        v.Toggle(Fight(2), first: false);
        Assert.Null(v.Toggle(Fight(2), first: false));
        // A new replay: on again, from its first phase.
        v.Toggle(Fight(2), first: false);
        v.Start();
        Assert.True(v.On);
        Assert.Equal(Overview, v.Tick(Build(1), first: true, loading: false));
    }

    // Every setting Keep: the start view once, then nothing, -autoview included.
    [Fact]
    public void WithEveryPhaseKeepingTheViewOnlyTheStartSetsIt()
    {
        var v = Views(ReplayStartView.Standard, PhaseView.Keep, PhaseView.Keep);
        Assert.Equal(Standard, v.Tick(Build(1), first: true, loading: false));
        Assert.Null(v.Tick(Fight(1), first: false, loading: false));
        Assert.Null(v.Tick(Build(2), first: false, loading: false));
        v.Toggle(Build(2), first: false);
        Assert.Null(v.Toggle(Build(2), first: false));
    }
}
