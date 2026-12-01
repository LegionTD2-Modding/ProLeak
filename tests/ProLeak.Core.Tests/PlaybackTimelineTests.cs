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

    // A build phase's keyframe stands a second into it, once its start has settled: the server
    // sends the towers' flags for the build start (hidden, then shown) up to a record late, and a
    // board made at the build start itself gets them after it, which hides the towers again.
    [Fact]
    public void EachPhasesKeyframeIsItsStartOrASecondIntoABuildPhaseAndAJumpStartsFromTheOneBeforeIt()
    {
        Assert.Equal(new long[] { 50800, 127800, 179900, 203800, 270500, 295400 }, PlaybackTimeline.Keyframes(Waves, First, Last));
        Assert.Equal(179900, PlaybackTimeline.KeyframeBefore(Waves, 190000, First, Last));
        Assert.Equal(203800, PlaybackTimeline.KeyframeBefore(Waves, 203800, First, Last));
        // Before the first phase, from the first.
        Assert.Equal(50800, PlaybackTimeline.KeyframeBefore(Waves, 1000, First, Last));
        Assert.Null(PlaybackTimeline.KeyframeBefore(System.Array.Empty<BoardWave>(), 1000, First, Last));
    }

    // A point in a build phase's first second lands at its keyframe; any other point stays.
    [Fact]
    public void APointInABuildPhasesFirstSecondLandsAtItsKeyframe()
    {
        Assert.Equal(179900, PlaybackTimeline.Landing(Waves, 178900, First, Last));
        Assert.Equal(179900, PlaybackTimeline.Landing(Waves, 179500, First, Last));
        Assert.Equal(190000, PlaybackTimeline.Landing(Waves, 190000, First, Last));
        Assert.Equal(203800, PlaybackTimeline.Landing(Waves, 203800, First, Last));
        // Before the first phase: its keyframe.
        Assert.Equal(50800, PlaybackTimeline.Landing(Waves, 1000, First, Last));
        // A recording ending within the second lands at its end.
        Assert.Equal(270000, PlaybackTimeline.Landing(Waves, 269600, First, 270000));
        Assert.Equal(1000, PlaybackTimeline.Landing(System.Array.Empty<BoardWave>(), 1000, First, Last));
    }

    [Fact]
    public void TheLastFightIsTheLastOneTheRecordingReached()
    {
        Assert.Equal(2, PlaybackTimeline.LastFightRound(Waves, First, Last));
        // Ended in wave 3's build phase: the last fight is wave 2's, the second round.
        Assert.Equal(1, PlaybackTimeline.LastFightRound(Waves, First, 280000));
        Assert.Null(PlaybackTimeline.LastFightRound(Waves, First, 100000));
    }

    // From wave 21 the game plays wave 21 again until a king falls, each round with a build phase
    // and a fight of its own (an official 4v4 game, record ticks).
    private static readonly BoardWave[] Repeated = { new(20, 1908500, 1951300), new(21, 1986400, 2030300), new(21, 2108000, 2132700) };
    private const long RepeatedLast = 2150000;

    [Fact]
    public void Wave21sRoundsAreEachAPhasePairOfTheirOwn()
    {
        Assert.Equal(new[] { "20b1908500", "20f1951300", "21b1986400", "21f2030300", "21b2108000", "21f2132700" },
            PlaybackTimeline.Marks(Repeated, First, RepeatedLast).Select(m => $"{m.Wave}{(m.Fight ? "f" : "b")}{m.Tick}"));
        // The middle of the first round's build phase jumps from its keyframe, short of its fight.
        Assert.Equal(1987400, PlaybackTimeline.KeyframeBefore(Repeated, 2010000, First, RepeatedLast));
        Assert.False(PlaybackTimeline.At(Repeated, 2010000, First, RepeatedLast)!.Fight);
        Assert.True(PlaybackTimeline.At(Repeated, 2060000, First, RepeatedLast)!.Fight);
        // The second round's build phase, and its fight.
        Assert.Equal(2109000, PlaybackTimeline.KeyframeBefore(Repeated, 2120000, First, RepeatedLast));
        Assert.Equal(2108000, PlaybackTimeline.Next(Repeated, 2060000, First, RepeatedLast));
        Assert.Equal(1986400, PlaybackTimeline.Previous(Repeated, 2120000, First, RepeatedLast));
        Assert.Equal(2132700, PlaybackTimeline.OtherPhase(Repeated, 2120000, First, RepeatedLast));
        Assert.Equal(2108000, PlaybackTimeline.OtherPhase(Repeated, 2140000, First, RepeatedLast));
        Assert.Equal((2030300L, 2108000L), PlaybackTimeline.Fight(Repeated, 1, First, RepeatedLast));
        Assert.Equal((2132700L, RepeatedLast), PlaybackTimeline.Fight(Repeated, 2, First, RepeatedLast));
        Assert.Equal(2, PlaybackTimeline.LastFightRound(Repeated, First, RepeatedLast));
        Assert.Equal(2, PlaybackTimeline.At(Repeated, 2140000, First, RepeatedLast)!.Round);
    }

    // The game's header counts on through the sudden deaths (wave 22, 23), as the timeline names them.
    [Fact]
    public void ARoundOfWave21AfterTheFirstIsNamedAsTheHeaderCountsIt()
    {
        var waves = Repeated.Concat(new[] { new BoardWave(21, 2200000, 2230000) }).ToArray();
        Assert.Equal(new[] { 20, 20, 21, 21, 22, 22, 23, 23 }, PlaybackTimeline.Marks(waves, First, 2240000).Select(m => m.Named));
        Assert.Equal(new[] { 20, 20, 21, 21, 21, 21, 21, 21 }, PlaybackTimeline.Marks(waves, First, 2240000).Select(m => m.Wave));
        // Another wave played again (a local game's -wave) keeps its number.
        var local = new[] { new BoardWave(5, 1000, 2000), new BoardWave(5, 3000, 4000) };
        Assert.Equal(new[] { 5, 5, 5, 5 }, PlaybackTimeline.Marks(local, 0, 5000).Select(m => m.Named));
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
        Assert.Equal((127800L, 178900L), PlaybackTimeline.Fight(Waves, 0, First, Last));
        Assert.Equal((295400L, Last), PlaybackTimeline.Fight(Waves, 2, First, Last));
        Assert.Null(PlaybackTimeline.Fight(Waves, 2, First, 290000));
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
