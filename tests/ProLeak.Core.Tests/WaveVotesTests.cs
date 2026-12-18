using System;
using ProLeak.Core.Ui;
using Xunit;

namespace ProLeak.Core.Tests;

public class WaveVotesTests
{
    private readonly WaveVotes _votes = new();

    private void Say(int player, WaveSignal signal, int wave, int next = 5, bool sounded = false) =>
        _votes.Heard(player, WaveSignals.Line(signal, wave), next, sounded);

    private static WaveVotes.Lead Lead(int wave, WaveSignal signal, int votes) => new(wave, signal, votes);

    // What the frame changed the leads to.
    private void Leads(params WaveVotes.Lead[] leads) => Assert.Equal(leads, _votes.Frame(5, false)!.Leads);

    [Fact]
    public void TheWaveWithTheMostVotesForASignalLeadsAndTheNearestOnATie()
    {
        Say(1, WaveSignal.Send, 12);
        Say(2, WaveSignal.Send, 9);
        Leads(Lead(9, WaveSignal.Send, 1));
        Say(3, WaveSignal.Send, 12);
        Leads(Lead(12, WaveSignal.Send, 2));
    }

    [Fact]
    public void EachSignalLeadsToItsOwnWaveHoweverManyVotesAnotherHas()
    {
        Say(1, WaveSignal.Send, 12);
        Say(2, WaveSignal.Send, 12);
        Say(1, WaveSignal.Save, 9);
        Say(1, WaveSignal.Expect, 10);
        Leads(Lead(9, WaveSignal.Save, 1), Lead(10, WaveSignal.Expect, 1), Lead(12, WaveSignal.Send, 2));
    }

    [Fact]
    public void SignalsOfSeveralPlayersOnOneWaveAllLeadThereTheMostVotedFirst()
    {
        Say(1, WaveSignal.Send, 9);
        Say(2, WaveSignal.Expect, 9);
        Leads(Lead(9, WaveSignal.Expect, 1), Lead(9, WaveSignal.Send, 1));
        Say(3, WaveSignal.Send, 9);
        Leads(Lead(9, WaveSignal.Send, 2), Lead(9, WaveSignal.Expect, 1));
    }

    [Fact]
    public void APlayersNextSignalOfAKindMovesTheirVoteAndAnotherOnTheWaveReplacesIt()
    {
        Say(1, WaveSignal.Send, 9);
        Say(1, WaveSignal.Send, 11);
        Leads(Lead(11, WaveSignal.Send, 1));
        Say(1, WaveSignal.Save, 11);
        Leads(Lead(11, WaveSignal.Save, 1));
        Say(1, WaveSignal.Send, 14);
        Leads(Lead(11, WaveSignal.Save, 1), Lead(14, WaveSignal.Send, 1));
    }

    [Fact]
    public void TheSameClickAgainIsNotAskedForAndAnotherOnTheWaveIs()
    {
        var now = TimeSpan.FromSeconds(10);
        Assert.True(_votes.Ask(1, WaveSignal.Send, 9, 5, now));
        // On its way to the server, then counted.
        Assert.False(_votes.Ask(1, WaveSignal.Send, 9, 5, now + TimeSpan.FromSeconds(0.5)));
        Say(1, WaveSignal.Send, 9);
        Assert.False(_votes.Ask(1, WaveSignal.Send, 9, 5, now + TimeSpan.FromSeconds(60)));
        // A teammate's vote for it is not the player's.
        Assert.True(_votes.Ask(2, WaveSignal.Send, 9, 5, now + TimeSpan.FromSeconds(61)));
        Assert.True(_votes.Ask(1, WaveSignal.Send, 10, 5, now + TimeSpan.FromSeconds(62)));
        Assert.True(_votes.Ask(1, WaveSignal.Save, 9, 5, now + TimeSpan.FromSeconds(63)));
        Say(1, WaveSignal.Save, 9);
        Assert.True(_votes.Ask(1, WaveSignal.Send, 9, 5, now + TimeSpan.FromSeconds(64)));
    }

    [Fact]
    public void ASignalTheGameDroppedCanBeAskedForAgain()
    {
        Assert.True(_votes.Ask(1, WaveSignal.Send, 9, 5, TimeSpan.FromSeconds(10)));
        Assert.True(_votes.Ask(1, WaveSignal.Send, 9, 5, TimeSpan.FromSeconds(11.5)));
    }

    [Fact]
    public void ASuddenDeathsVoteIsKnownByTheLastWavesIcon()
    {
        Say(1, WaveSignal.Send, 21, next: 22);
        Assert.False(_votes.Ask(1, WaveSignal.Send, 21, 22, TimeSpan.FromSeconds(10)));
        Assert.True(_votes.Ask(1, WaveSignal.Send, 21, 23, TimeSpan.FromSeconds(10)));
    }

    [Fact]
    public void AWavesVotesEndAsItsFightBegins()
    {
        Say(1, WaveSignal.Send, 6);
        Say(2, WaveSignal.Send, 6);
        Say(3, WaveSignal.Save, 10);
        Say(4, WaveSignal.Send, 12);
        Assert.Equal(new[] { Lead(6, WaveSignal.Send, 2), Lead(10, WaveSignal.Save, 1) }, _votes.Frame(5, true)!.Leads);
        var moved = _votes.Frame(7, true)!;
        Assert.Equal(new[] { Lead(10, WaveSignal.Save, 1), Lead(12, WaveSignal.Send, 1) }, moved.Leads);
        Assert.Equal(new[] { "ping1" }, moved.Sounds);
        var gone = _votes.Frame(13, true)!;
        Assert.Empty(gone.Leads);
        Assert.Empty(gone.Sounds);
        Assert.Null(_votes.Frame(13, true));
    }

    [Fact]
    public void AWaveFoughtTakesNoVote()
    {
        Say(1, WaveSignal.Send, 4);
        Say(1, WaveSignal.Send, 22);
        Assert.Null(_votes.Frame(5, false));
    }

    [Fact]
    public void ALeadIsAnnouncedOnceWhenItsWaveIsBuiltFor()
    {
        Say(1, WaveSignal.Expect, 6);
        Assert.Empty(_votes.Frame(5, false)!.Announce);
        // Wave 5 is being fought: wave 6 comes next, and is announced as its build phase begins.
        Assert.Null(_votes.Frame(6, true));
        var told = _votes.Frame(6, false)!;
        Assert.Equal(new[] { WaveSignal.Expect }, told.Announce);
        Assert.Equal(new[] { "ping-expecting-send" }, told.Sounds);
        Assert.Null(_votes.Frame(6, false));
        Say(2, WaveSignal.Expect, 6, next: 6);
        Assert.Empty(_votes.Frame(6, false)!.Announce);
        // Another signal on the same wave is told too, and alone.
        Say(1, WaveSignal.Send, 6, next: 6);
        Assert.Equal(new[] { WaveSignal.Send }, _votes.Frame(6, false)!.Announce);
    }

    [Fact]
    public void AMessageTheGameSoundsIsNotSoundedTwice()
    {
        Say(1, WaveSignal.Send, 9, sounded: true);
        Assert.Empty(_votes.Frame(5, false)!.Sounds);
        Say(2, WaveSignal.Save, 8);
        Assert.Equal(new[] { "ping1" }, _votes.Frame(5, false)!.Sounds);
        // A vote that moves nothing but the count plays nothing more.
        Say(3, WaveSignal.Save, 8);
        Assert.Empty(_votes.Frame(5, false)!.Sounds);
        Say(4, WaveSignal.Send, 5);
        Assert.Equal(new[] { "ping9" }, _votes.Frame(5, false)!.Sounds);
        // One signal the game sounds leaves the others theirs.
        Say(5, WaveSignal.Save, 6, sounded: true);
        Say(6, WaveSignal.Save, 6);
        Say(7, WaveSignal.Save, 6);
        Say(5, WaveSignal.Expect, 7);
        Assert.Equal(new[] { "ping-expecting-send" }, _votes.Frame(5, false)!.Sounds);
    }

    [Fact]
    public void ASuddenDeathVoteShowsOnTheLastWaveAndEndsWithIt()
    {
        Say(1, WaveSignal.Send, 21, next: 22);
        var lead = Assert.Single(_votes.Frame(22, false)!.Leads);
        Assert.Equal((22, 21), (lead.Wave, lead.Icon));
        Assert.Empty(_votes.Frame(23, true)!.Leads);
    }

    [Fact]
    public void LeavingTheGameForgetsEveryVote()
    {
        Say(1, WaveSignal.Send, 9);
        _votes.Frame(5, false);
        _votes.Left();
        Assert.Empty(_votes.Leading);
        Assert.Null(_votes.Frame(1, false));
        Assert.True(_votes.Ask(1, WaveSignal.Send, 9, 5, TimeSpan.FromSeconds(10)));
    }

    [Fact]
    public void NothingIsHeardBeforeTheGamesFirstWave()
    {
        Say(1, WaveSignal.Send, 9, next: 0);
        Assert.Null(_votes.Frame(0, false));
    }
}
