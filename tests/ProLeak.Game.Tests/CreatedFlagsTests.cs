using ProLeak.Game.LocalServer;
using Xunit;

namespace ProLeak.Game.Tests;

public class CreatedFlagsTests
{
    [Fact]
    public void ABuildingIsCreatedAGhostAsTheOfficialServersKingsAre()
    {
        // A king as recorded on the official server: Boss, Building, Ground and Ghost.
        Assert.Equal(0x401140L, CreatedFlags.Of(0x1140));
        // A fighter on the move (Boss, NonBuilding, Ground) stays as it is.
        Assert.Equal(0x1240L, CreatedFlags.Of(0x1240));
    }
}
