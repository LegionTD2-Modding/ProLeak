using ProLeak.Core.Ui;
using Xunit;

namespace ProLeak.Core.Tests;

public class WaveVotesTests
{
    private readonly WaveVotes _votes = new();

    private void Say(int player, WaveSignal signal, int wave, int next = 5, bool sounded = false) =>
        _votes.Heard(player, WaveSignals.Line(signal, wave), next, sounded);

    private static WaveVotes.Lead Lead(int wave, WaveSignal signal, int votes) => new(wave, signal, votes);

    [Fact]
    public void TheWaveWithTheMostVotesLeadsAndTheNearestOnATie()
    {
        Say(1, WaveSignal.Send, 12);
        Say(2, WaveSignal.Send, 9);
        Assert.Equal(Lead(9, WaveSignal.Send, 1), _votes.Frame(5, false)!.Value.Now);
        Say(3, WaveSignal.Send, 12);
        Assert.Equal(Lead(12, WaveSignal.Send, 2), _votes.Frame(5, false)!.Value.Now);
    }

    [Fact]
    public void AWaveShowsTheSignalMostOfItsVotesSayAndTheLatestOnATie()
    {
        Say(1, WaveSignal.Send, 9);
        Say(2, WaveSignal.Expect, 9);
        Assert.Equal(Lead(9, WaveSignal.Expect, 2), _votes.Frame(5, false)!.Value.Now);
        Say(3, WaveSignal.Send, 9);
        Assert.Equal(Lead(9, WaveSignal.Send, 3), _votes.Frame(5, false)!.Value.Now);
    }

    [Fact]
    public void APlayersNextSignalOfAKindMovesTheirVoteAndAnotherOnTheWaveReplacesIt()
    {
        Say(1, WaveSignal.Send, 9);
        Say(1, WaveSignal.Send, 11);
        Assert.Equal(Lead(11, WaveSignal.Send, 1), _votes.Frame(5, false)!.Value.Now);
        Say(1, WaveSignal.Save, 11);
        Assert.Equal(Lead(11, WaveSignal.Save, 1), _votes.Frame(5, false)!.Value.Now);
        // Saving and sending on two waves are two votes.
        Say(1, WaveSignal.Send, 14);
        Assert.Null(_votes.Frame(5, false));
    }

    [Fact]
    public void AWavesVotesEndAsItsFightBegins()
    {
        Say(1, WaveSignal.Send, 6);
        Say(2, WaveSignal.Send, 6);
        Say(3, WaveSignal.Save, 10);
        Assert.Equal(6, _votes.Frame(5, true)!.Value.Now!.Value.Wave);
        var moved = _votes.Frame(7, true)!.Value;
        Assert.Equal(Lead(10, WaveSignal.Save, 1), moved.Now);
        Assert.Equal("ping1", moved.Sound);
        var gone = _votes.Frame(11, true)!.Value;
        Assert.Null(gone.Now);
        Assert.Null(gone.Sound);
        Assert.Null(_votes.Frame(11, true));
    }

    [Fact]
    public void AWaveFoughtTakesNoVote()
    {
        Say(1, WaveSignal.Send, 4);
        Say(1, WaveSignal.Send, 22);
        Assert.Null(_votes.Frame(5, false));
    }

    [Fact]
    public void TheLeadIsAnnouncedOnceWhenItsWaveIsBuiltFor()
    {
        Say(1, WaveSignal.Expect, 6);
        Assert.False(_votes.Frame(5, false)!.Value.Announce);
        // Wave 5 is being fought: wave 6 comes next, and is announced as its build phase begins.
        Assert.Null(_votes.Frame(6, true));
        var told = _votes.Frame(6, false)!.Value;
        Assert.True(told.Announce);
        Assert.Equal("ping-expecting-send", told.Sound);
        Assert.Null(_votes.Frame(6, false));
        Say(2, WaveSignal.Expect, 6, next: 6);
        Assert.False(_votes.Frame(6, false)!.Value.Announce);
        // Another signal leading on the same wave is told too.
        Say(1, WaveSignal.Send, 6, next: 6);
        Assert.True(_votes.Frame(6, false)!.Value.Announce);
    }

    [Fact]
    public void AMessageTheGameSoundsIsNotSoundedTwice()
    {
        Say(1, WaveSignal.Send, 9, sounded: true);
        Assert.Null(_votes.Frame(5, false)!.Value.Sound);
        Say(2, WaveSignal.Save, 8);
        Assert.Equal("ping1", _votes.Frame(5, false)!.Value.Sound);
        // A vote that moves nothing but the count plays nothing more.
        Say(3, WaveSignal.Save, 8);
        Assert.Null(_votes.Frame(5, false)!.Value.Sound);
        Say(4, WaveSignal.Send, 5);
        Say(5, WaveSignal.Send, 5);
        Say(6, WaveSignal.Send, 5);
        Assert.Equal("ping9", _votes.Frame(5, false)!.Value.Sound);
    }

    [Fact]
    public void ASuddenDeathVoteShowsOnTheLastWaveAndEndsWithIt()
    {
        Say(1, WaveSignal.Send, 21, next: 22);
        var lead = _votes.Frame(22, false)!.Value.Now!.Value;
        Assert.Equal((22, 21), (lead.Wave, lead.Icon));
        Assert.Null(_votes.Frame(23, true)!.Value.Now);
    }

    [Fact]
    public void LeavingTheGameForgetsEveryVote()
    {
        Say(1, WaveSignal.Send, 9);
        _votes.Frame(5, false);
        _votes.Left();
        Assert.Null(_votes.Leading);
        Assert.Null(_votes.Frame(1, false));
    }

    [Fact]
    public void NothingIsHeardBeforeTheGamesFirstWave()
    {
        Say(1, WaveSignal.Send, 9, next: 0);
        Assert.Null(_votes.Frame(0, false));
    }
}
