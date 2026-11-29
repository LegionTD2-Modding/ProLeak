using System;
using System.Collections.Generic;
using System.Linq;
using ProLeak.Core.Recording;
using Xunit;

namespace ProLeak.Core.Tests;

// The other team's towers and the wave's sends, shown to a spectator from the start of each build phase.
public class OpenBoardTests
{
    // Waves 1 to 3: the build phase starts, the wave starts (record ticks of an official 4v4 game).
    private static readonly BoardWave[] Waves =
    {
        new(1, 1300, 28500), new(2, 64100, 89000), new(3, 114600, 140400),
    };

    private static BoardFighter Fighter(long tick, short tower, string type, int owner = 5, int record = 0, int index = 0) =>
        new(tick, tower, owner, type, record, index);

    private static string Shown(BoardStep s) => $"{s.Tick} {s.Kind} {s.Tower} {s.Record}/{s.Index}";

    // What stands and what is sent, leaving out each tower's wave (locked, hidden, back).
    private static string[] Placed(IEnumerable<BoardStep> steps) => steps
        .Where(s => s.Kind is BoardStepKind.ShowTower or BoardStepKind.HideTower or BoardStepKind.Resend).Select(Shown).ToArray();

    [Fact]
    public void AnOpponentsTowerStandsFromTheBuildPhaseOfTheWaveItFightsIn()
    {
        var fighters = new[] { Fighter(30000, 143, "green_devil_unit_id", record: 7, index: 2), Fighter(30100, 140, "sand_badger_unit_id", owner: 2) };
        var steps = OpenBoard.Plan(Waves.Take(1).ToList(), fighters, new (short, int)[] { (140, 2) }, Array.Empty<(long, short)>(), Array.Empty<(long, int)>());
        // The recorded team's tower (140) is in the recording already.
        Assert.Equal(new[] { "1300 ShowTower 143 7/2" }, Placed(steps));
    }

    [Fact]
    public void AnUpgradedTowerShowsAgainAndAnUnchangedOneIsNotSentTwice()
    {
        var fighters = new[]
        {
            Fighter(30000, 143, "green_devil_unit_id"), Fighter(30000, 144, "berserker_unit_id", owner: 6),
            Fighter(90500, 143, "green_devil_unit_id"), Fighter(90500, 144, "harpy_unit_id", owner: 6, record: 9),
        };
        var steps = OpenBoard.Plan(Waves.Take(2).ToList(), fighters, Array.Empty<(short, int)>(), Array.Empty<(long, short)>(), Array.Empty<(long, int)>());
        Assert.Equal(new[] { "1300 ShowTower 143 0/0", "1300 ShowTower 144 0/0", "64100 ShowTower 144 9/0" }, Placed(steps));
    }

    [Fact]
    public void ASoldTowerIsGoneFromTheNextBuildPhase()
    {
        var fighters = new[]
        {
            Fighter(30000, 143, "green_devil_unit_id"), Fighter(30000, 150, "gargoyle_unit_id"),
            Fighter(90500, 143, "green_devil_unit_id"),
        };
        var steps = OpenBoard.Plan(Waves.Take(2).ToList(), fighters, Array.Empty<(short, int)>(), Array.Empty<(long, short)>(), Array.Empty<(long, int)>());
        Assert.Equal(new[] { "1300 ShowTower 143 0/0", "1300 ShowTower 150 0/0", "64100 HideTower 150 -1/-1" }, Placed(steps));
    }

    [Fact]
    public void AWaveTheRecordingNeverReachedLeavesTheTowersStanding()
    {
        // The game was left during wave 3's build phase: nothing tells what its towers were.
        var fighters = new[] { Fighter(30000, 143, "green_devil_unit_id"), Fighter(90500, 143, "green_devil_unit_id") };
        var steps = OpenBoard.Plan(Waves, fighters, Array.Empty<(short, int)>(), Array.Empty<(long, short)>(), Array.Empty<(long, int)>());
        Assert.Equal(new[] { "1300 ShowTower 143 0/0" }, Placed(steps));
    }

    [Fact]
    public void AWavesMercenariesAndKingUpgradesShowAtItsBuildPhase()
    {
        var mercs = new (long, int)[] { (29900, 40), (90200, 80), (90300, 81), (141800, 120) };
        var steps = OpenBoard.Plan(Waves.Take(2).ToList(), new[] { Fighter(30000, 143, "green_devil_unit_id"), Fighter(90500, 143, "green_devil_unit_id") },
            Array.Empty<(short, int)>(), Array.Empty<(long, short)>(), mercs);
        // A tick after the build phase begins: the game files the sends under the wave it is at.
        Assert.Equal(new[] { "1300 ShowTower 143 0/0", "1301 Resend -1 40/-1", "64101 Resend -1 80/-1" }, Placed(steps));
    }

    [Fact]
    public void ATowerSharingANumberWithAnotherPlayersUnitIsStillShown()
    {
        // Unit 130 was the recorded player's own unit earlier; the opponent's gargoyle tower took the number later.
        var fighters = new[] { Fighter(30000, 143, "green_devil_unit_id"), Fighter(90500, 130, "gargoyle_unit_id"), Fighter(90500, 143, "green_devil_unit_id") };
        var steps = OpenBoard.Plan(Waves.Take(2).ToList(), fighters, new (short, int)[] { (130, 1) }, Array.Empty<(long, short)>(), Array.Empty<(long, int)>());
        Assert.Contains("64100 ShowTower 130 0/0", steps.Select(Shown));
    }

    [Fact]
    public void ATowerShowsOnlyOnceItsNumbersLastUnitIsGone()
    {
        // The crab that last held number 130 is hidden after the build phase began.
        var fighters = new[] { Fighter(30000, 143, "green_devil_unit_id"), Fighter(90500, 130, "gargoyle_unit_id"), Fighter(90500, 143, "green_devil_unit_id") };
        var mentions = new (long, short)[] { (31100, 130), (63000, 130), (64400, 130), (95000, 130) };
        var steps = OpenBoard.Plan(Waves.Take(2).ToList(), fighters, Array.Empty<(short, int)>(), mentions, Array.Empty<(long, int)>());
        Assert.Contains("64401 ShowTower 130 0/0", steps.Select(Shown));
        Assert.Equal(steps.Select(st => st.Tick).OrderBy(t => t), steps.Select(st => st.Tick));
    }

    [Fact]
    public void ATowerHidesWhileItsFighterFightsAndShowsAgainAtTheNextBuildPhase()
    {
        // As the recorded team's towers: no orders from the wave's start, hidden once the fighter is out.
        var fighters = new[] { Fighter(30000, 143, "green_devil_unit_id", record: 7, index: 2), Fighter(90500, 143, "green_devil_unit_id", record: 9) };
        var steps = OpenBoard.Plan(Waves.Take(2).ToList(), fighters, Array.Empty<(short, int)>(), Array.Empty<(long, short)>(), Array.Empty<(long, int)>());
        Assert.Equal(new[]
        {
            "1300 ShowTower 143 7/2", "28500 LockTower 143 7/2", "30000 TowerFights 143 7/2",
            "64100 TowerReturns 143 7/2", "89000 LockTower 143 9/0", "90500 TowerFights 143 9/0",
        }, steps.Select(Shown));
    }

    [Fact]
    public void AnUpgradedTowerIsShownAsItsNewTypeRatherThanReturned()
    {
        var fighters = new[] { Fighter(30000, 144, "berserker_unit_id"), Fighter(90500, 144, "harpy_unit_id", record: 9) };
        var steps = OpenBoard.Plan(Waves.Take(2).ToList(), fighters, Array.Empty<(short, int)>(), Array.Empty<(long, short)>(), Array.Empty<(long, int)>());
        Assert.DoesNotContain(steps, s => s.Kind == BoardStepKind.TowerReturns);
        Assert.Contains("64100 ShowTower 144 9/0", steps.Select(Shown));
    }

    [Fact]
    public void ASoldTowerDoesNotReturn()
    {
        var fighters = new[] { Fighter(30000, 150, "gargoyle_unit_id"), Fighter(90500, 143, "green_devil_unit_id") };
        var steps = OpenBoard.Plan(Waves.Take(2).ToList(), fighters, Array.Empty<(short, int)>(), Array.Empty<(long, short)>(), Array.Empty<(long, int)>());
        Assert.DoesNotContain(steps, s => s.Kind == BoardStepKind.TowerReturns);
        Assert.Contains("64100 HideTower 150 -1/-1", steps.Select(Shown));
    }

    [Fact]
    public void EachPlayersOpeningIsTheirFightersOfWaveOneOnceTheyAllAppeared()
    {
        var fighters = new[]
        {
            Fighter(30000, 143, "green_devil_unit_id"), Fighter(30100, 140, "sand_badger_unit_id", owner: 2),
            Fighter(30200, 145, "green_devil_unit_id"), Fighter(30300, 146, "gargoyle_unit_id"),
            Fighter(90500, 147, "harpy_unit_id"),
        };
        var openings = OpenBoard.Openings(Waves.Take(2).ToList(), fighters);
        // Both teams: the recorded player's team was never sent its openings either.
        Assert.Equal(new[] { "30300 2 sand_badger_unit_id", "30300 5 green_devil_unit_id,green_devil_unit_id,gargoyle_unit_id" },
            openings.Select(o => $"{o.Tick} {o.Player} {string.Join(",", o.UnitTypes)}"));
    }

    [Fact]
    public void ARecordingThatNeverSawWaveOneHasNoOpenings()
    {
        Assert.Empty(OpenBoard.Openings(Array.Empty<BoardWave>(), new[] { Fighter(30000, 143, "green_devil_unit_id") }));
    }

    [Fact]
    public void AMiniAndWumboGameStartsAtWaveThreeAndTakesItsOpeningThere()
    {
        // Wave 1's timer is set, then wave 3's build phase begins before it would start (an official game).
        var waves = new[] { new BoardWave(1, 4700, 95000), new BoardWave(3, 5400, 50400), new BoardWave(4, 81300, 108200) };
        Assert.Equal(new[] { 3, 4 }, OpenBoard.Fought(waves).Select(w => w.Number));
        var openings = OpenBoard.Openings(waves, new[] { Fighter(51000, 8, "deepcoiler_unit_id") });
        Assert.Equal("51000 5 deepcoiler_unit_id", openings.Select(o => $"{o.Tick} {o.Player} {string.Join(",", o.UnitTypes)}").Single());
    }

    [Fact]
    public void TheOtherTeamsUnitsHiddenAsAFightEndsAreHiddenAtTheNextBuildPhaseAndTheLastAtItsTick()
    {
        // As a 4v4 recording has it: each fight's hides about 2.5 s before the next build phase.
        var waves = new[] { new BoardWave(1, 10250, 127800), new BoardWave(2, 178900, 203800), new BoardWave(3, 269500, 295400) };
        var steps = OpenBoard.HoldHides(waves, new (long, short)[] { (176400, 162), (266900, 70), (373600, 81) });
        Assert.Equal(new (long, short)[] { (178900, 162), (269500, 70), (373600, 81) }, steps.Select(s => (s.Tick, s.Tower)).ToArray());
        Assert.All(steps, s => Assert.Equal(BoardStepKind.HideTower, s.Kind));
    }

    [Fact]
    public void AHeldHideGoesBeforeATowerShownAtTheSameTick()
    {
        // The fighter 70 hid at the fight's end; the other team's tower shown at the build start reuses its number.
        var plan = new[] { new BoardStep(269500, BoardStepKind.ShowTower, 70, 0, 0), new BoardStep(269600, BoardStepKind.LockTower, 70, 0, 0) };
        var hides = new[] { new BoardStep(269500, BoardStepKind.HideTower, 70, -1, -1), new BoardStep(373600, BoardStepKind.HideTower, 81, -1, -1) };
        Assert.Equal(new[] { BoardStepKind.HideTower, BoardStepKind.ShowTower, BoardStepKind.LockTower, BoardStepKind.HideTower },
            OpenBoard.Steps(plan, hides).Select(s => s.Kind));
    }

    // The wave number and wave timer messages of an official 4v4 game from wave 20 (record ticks):
    // wave 21 comes back for a second round once its first fight is over.
    private static readonly (long, bool, long)[] Messages =
    {
        (1908500, false, 20), (1908500, true, 1951300), (1986400, false, 21), (1986400, true, 2030300),
        (2108000, false, 21), (2108000, true, 2132700),
    };

    [Fact]
    public void EachBuildPhaseIsARoundEvenWhenItsWaveNumberRepeats() =>
        Assert.Equal(new[] { "20:1908500-1951300", "21:1986400-2030300", "21:2108000-2132700" },
            OpenBoard.Rounds(Messages).Select(w => $"{w.Number}:{w.BuildStart}-{w.WaveStart}"));

    // The game may send a wave's number again within its build phase, and set its timer again
    // before the wave starts: the round keeps its build phase, its last number set before the
    // timer, and its last timer.
    [Fact]
    public void ANumberOrTimerSetAgainBeforeTheWaveStartsStaysInItsRound() =>
        Assert.Equal(new[] { "5:900-9000" }, OpenBoard.Rounds(new (long, bool, long)[]
        {
            (800, false, 5), (900, false, 5), (1000, true, 8000), (1200, false, 5), (3000, true, 9000), (4000, false, 5),
        }).Select(w => $"{w.Number}:{w.BuildStart}-{w.WaveStart}"));

    [Fact]
    public void NumbersBelowTheFirstWaveAndTimersBeforeAnyWaveMakeNoRound() =>
        Assert.Empty(OpenBoard.Rounds(new (long, bool, long)[] { (100, true, 5000), (200, false, 0), (300, true, 6000) }));

    // The end screen keys its waves by number: a repeated wave spans its rounds, from the first
    // build phase to the last fight's start.
    [Fact]
    public void ByNumberARepeatedWaveSpansItsRounds() =>
        Assert.Equal(new[] { "20:1908500-1951300", "21:1986400-2132700" },
            OpenBoard.ByNumber(OpenBoard.Rounds(Messages)).Select(w => $"{w.Number}:{w.BuildStart}-{w.WaveStart}"));
}
