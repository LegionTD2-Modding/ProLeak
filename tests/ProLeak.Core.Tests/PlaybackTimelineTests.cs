using System.Linq;
using ProLeak.Core.Recording;
using Xunit;

namespace ProLeak.Core.Tests;

public class PlaybackTimelineTests
{
    // An official game's first waves (record ticks); the recording ends during wave 3's fight.
    private static readonly BoardWave[] Waves = { new(1, 49800, 127800), new(2, 178900, 203800), new(3, 269500, 295400) };
    private const long First = 42300;
    private const long Last = 300000;

    [Fact]
    public void EachPhasesStartIsAKeyframeAndAJumpStartsFromTheOneBeforeIt()
    {
        Assert.Equal(new long[] { 49800, 127800, 178900, 203800, 269500, 295400 }, PlaybackTimeline.Keyframes(Waves, First, Last));
        Assert.Equal(178900, PlaybackTimeline.KeyframeBefore(Waves, 190000, First, Last));
        Assert.Equal(203800, PlaybackTimeline.KeyframeBefore(Waves, 203800, First, Last));
        // Before the first phase, from the first.
        Assert.Equal(49800, PlaybackTimeline.KeyframeBefore(Waves, 1000, First, Last));
        Assert.Null(PlaybackTimeline.KeyframeBefore(System.Array.Empty<BoardWave>(), 1000, First, Last));
    }

    [Fact]
    public void TheLastFightIsTheLastOneTheRecordingReached()
    {
        Assert.Equal(3, PlaybackTimeline.LastFight(Waves, First, Last));
        // Ended in wave 3's build phase: the last fight is wave 2's.
        Assert.Equal(2, PlaybackTimeline.LastFight(Waves, First, 280000));
        Assert.Null(PlaybackTimeline.LastFight(Waves, First, 100000));
    }

    [Fact]
    public void TheTimelineMarksEachBuildPhaseAndFight()
    {
        Assert.Equal(new[] { "1b49800", "1f127800", "2b178900", "2f203800", "3b269500", "3f295400" },
            PlaybackTimeline.Marks(Waves, First, Last).Select(m => $"{m.Wave}{(m.Fight ? "f" : "b")}{m.Tick}"));
        // What the recording never reached is left out.
        Assert.Equal(5, PlaybackTimeline.Marks(Waves, First, 290000).Count);
    }

    [Fact]
    public void NextAndPreviousGoToABuildPhase()
    {
        Assert.Equal(178900, PlaybackTimeline.Next(Waves, 60000, First, Last));   // in wave 1's build: wave 2's
        Assert.Equal(178900, PlaybackTimeline.Next(Waves, 150000, First, Last));  // in wave 1's fight: wave 2's build too
        Assert.Equal(49800, PlaybackTimeline.Previous(Waves, 250000, First, Last));
        Assert.Equal(178900, PlaybackTimeline.Previous(Waves, 270000, First, Last));
    }

    [Fact]
    public void NeitherGoesPastTheWavesTheRecordingHolds()
    {
        Assert.Null(PlaybackTimeline.Previous(Waves, 60000, First, Last));
        Assert.Null(PlaybackTimeline.Next(Waves, 296000, First, Last));
        // Before the first build phase's countdown, playback is in it.
        Assert.Equal(178900, PlaybackTimeline.Next(Waves, 43000, First, Last));
        Assert.Null(PlaybackTimeline.Previous(Waves, 43000, First, Last));
    }

    [Fact]
    public void AMiniAndWumboGameStartsAtWaveThree()
    {
        var waves = new[] { new BoardWave(1, 4700, 95000), new BoardWave(3, 5400, 50400), new BoardWave(4, 81300, 108200) };
        Assert.Null(PlaybackTimeline.Previous(waves, 20000, 5400, 200000));
        Assert.Equal(81300, PlaybackTimeline.Next(waves, 20000, 5400, 200000));
    }
    [Fact]
    public void ThePhaseButtonGoesToTheWavesOtherPhase()
    {
        Assert.Equal(127800, PlaybackTimeline.OtherPhase(Waves, 60000, First, Last));
        Assert.Equal(49800, PlaybackTimeline.OtherPhase(Waves, 150000, First, Last));
        Assert.Equal(2, PlaybackTimeline.At(Waves, 200000, First, Last)!.Wave);
        // Wave 3's fight lies past a recording that ends at 290000.
        Assert.Null(PlaybackTimeline.OtherPhase(Waves, 280000, First, 290000));
    }

    [Fact]
    public void AWavesFightRunsToTheNextBuildPhaseOrTheRecordingsEnd()
    {
        Assert.Equal((127800L, 178900L), PlaybackTimeline.Fight(Waves, 1, First, Last));
        Assert.Equal((295400L, Last), PlaybackTimeline.Fight(Waves, 3, First, Last));
        Assert.Null(PlaybackTimeline.Fight(Waves, 3, First, 290000));
    }
}

public class PlaybackRestartTests
{
    [Theory]
    [InlineData("game", 100, PlaybackRestart.Step.Wait)]
    [InlineData("loading", 100, PlaybackRestart.Step.Wait)]
    [InlineData(null, 100, PlaybackRestart.Step.Wait)]
    [InlineData("launcher", 100, PlaybackRestart.Step.Join)]
    [InlineData("postgame", 0, PlaybackRestart.Step.Join)]
    [InlineData("game", 30000, PlaybackRestart.Step.GiveUp)]
    public void TheReplayIsJoinedAgainOnceTheGameIsBackInItsMenus(string? view, long waited, PlaybackRestart.Step step) =>
        Assert.Equal(step, PlaybackRestart.Next(view, waited));

}
