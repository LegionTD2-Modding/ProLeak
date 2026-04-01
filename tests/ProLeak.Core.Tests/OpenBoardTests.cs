using System;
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

    [Fact]
    public void AnOpponentsTowerStandsFromTheBuildPhaseOfTheWaveItFightsIn()
    {
        var fighters = new[] { Fighter(30000, 143, "green_devil_unit_id", record: 7, index: 2), Fighter(30100, 140, "sand_badger_unit_id", owner: 2) };
        var steps = OpenBoard.Plan(Waves.Take(1).ToList(), fighters, new (short, int)[] { (140, 2) }, Array.Empty<(long, short)>(), Array.Empty<(long, int)>());
        // The recorded team's tower (140) is in the recording already.
        Assert.Equal(new[] { "1300 ShowTower 143 7/2" }, steps.Select(Shown));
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
        Assert.Equal(new[] { "1300 ShowTower 143 0/0", "1300 ShowTower 144 0/0", "64100 ShowTower 144 9/0" }, steps.Select(Shown));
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
        Assert.Equal(new[] { "1300 ShowTower 143 0/0", "1300 ShowTower 150 0/0", "64100 HideTower 150 -1/-1" }, steps.Select(Shown));
    }

    [Fact]
    public void AWaveTheRecordingNeverReachedLeavesTheTowersStanding()
    {
        // The game was left during wave 3's build phase: nothing tells what its towers were.
        var fighters = new[] { Fighter(30000, 143, "green_devil_unit_id"), Fighter(90500, 143, "green_devil_unit_id") };
        var steps = OpenBoard.Plan(Waves, fighters, Array.Empty<(short, int)>(), Array.Empty<(long, short)>(), Array.Empty<(long, int)>());
        Assert.Equal(new[] { "1300 ShowTower 143 0/0" }, steps.Select(Shown));
    }

    [Fact]
    public void AWavesMercenariesAndKingUpgradesShowAtItsBuildPhase()
    {
        var mercs = new (long, int)[] { (29900, 40), (90200, 80), (90300, 81), (141800, 120) };
        var steps = OpenBoard.Plan(Waves.Take(2).ToList(), new[] { Fighter(30000, 143, "green_devil_unit_id"), Fighter(90500, 143, "green_devil_unit_id") },
            Array.Empty<(short, int)>(), Array.Empty<(long, short)>(), mercs);
        Assert.Equal(new[] { "1300 ShowTower 143 0/0", "1300 Resend -1 40/-1", "64100 Resend -1 80/-1" }, steps.Select(Shown));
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
}
