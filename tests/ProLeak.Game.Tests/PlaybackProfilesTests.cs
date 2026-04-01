using ProLeak.Game.Recording;
using Xunit;

namespace ProLeak.Game.Tests;

public class PlaybackProfilesTests
{

    [Fact]
    public void ARecordedPlayerIsHeldBackUntilPlaybackEnds()
    {
        try
        {
            Assert.False(RecordedPlayers.IsShown("RECORDED00000001"));
            RecordedPlayers.Remember(new RecordedProfile("RECORDED00000001", "Recorded", "", 0, 0f));
            Assert.True(RecordedPlayers.IsShown("RECORDED00000001"));
            Assert.False(RecordedPlayers.IsShown("SOMEONE000000001"));
            Assert.False(RecordedPlayers.IsShown(null));
            Assert.Equal("Recorded", RecordedPlayers.Of("RECORDED00000001")!.Name);
        }
        finally { RecordedPlayers.Forget(); }
        Assert.False(RecordedPlayers.IsShown("RECORDED00000001"));
    }
}
