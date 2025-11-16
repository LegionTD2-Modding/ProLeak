using System.Collections.Generic;
using System.Linq;
using ProLeak.Core.Curated;
using ProLeak.Core.Events;
using Xunit;

namespace ProLeak.Core.Tests;

// The game server sends the wave number again (after loading, after a builder is picked);
// wave.started is for a new number only.
[Collection("curated state")]
public class WaveStartedTests
{
    private static bool Starts(int wave) => CuratedEvents.Mappings.Single(m => m.Event == "wave.started")
        .Applies(new DictionaryPayload(new Dictionary<string, object?> { ["waveNumber"] = wave }));

    private static void GameStarts() => CuratedEvents.Mappings.Single(m => m.Event == "game.started")
        .Applies(new DictionaryPayload(new Dictionary<string, object?> { ["tick"] = 0L, ["missionId"] = "" }));

    [Fact]
    public void ARepeatedWaveNumberIsNotANewWave()
    {
        GameStarts();
        Assert.True(Starts(1));
        Assert.False(Starts(1));
        Assert.True(Starts(2));
        Assert.False(Starts(2));
    }

    [Fact]
    public void ANewGameStartsAtItsFirstWaveAgain()
    {
        GameStarts();
        Assert.True(Starts(1));
        GameStarts();
        Assert.True(Starts(1));
    }

    [Fact]
    public void WaveZeroIsNoWave()
    {
        GameStarts();
        Assert.False(Starts(0));
        Assert.True(Starts(1));
    }
}
