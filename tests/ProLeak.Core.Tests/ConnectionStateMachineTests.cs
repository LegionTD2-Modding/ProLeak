using ProLeak.Core.Gating;
using Xunit;

namespace ProLeak.Core.Tests;

public class ConnectionStateMachineTests
{
    private static ServerKind Kind(ConnectionStateMachine m) => QueueKindTable.Classify(m.Current);

    [Fact]
    public void StartsInMenu() => Assert.Equal(ServerKind.Menu, Kind(new ConnectionStateMachine()));

    [Fact]
    public void FullGameCycle()
    {
        var m = new ConnectionStateMachine();
        m.OnGameServerReady();
        Assert.Equal(ServerKind.Unknown, Kind(m));
        m.OnWelcome("Normal", false, null);
        Assert.Equal(ServerKind.OfficialRanked, Kind(m));
        m.OnDisconnected();
        Assert.Equal(ServerKind.Unknown, Kind(m));
        m.OnConnectionEstablished();
        Assert.Equal(ServerKind.Menu, Kind(m));
    }

    [Fact]
    public void DisconnectResetsToUnknownEvenFromLocal()
    {
        var m = new ConnectionStateMachine();
        m.OnGameServerReady();
        m.OnWelcome("Custom", true, "proleak-local:1");
        Assert.Equal(ServerKind.Local, Kind(m));
        m.OnDisconnected();
        Assert.Equal(ServerKind.Unknown, Kind(m));
    }

    [Fact]
    public void ReconnectToGameServerStaysUnknownUntilWelcome()
    {
        var m = new ConnectionStateMachine();
        m.OnGameServerReady();
        m.OnWelcome("Normal", false, null);
        m.OnDisconnected();
        m.OnGameServerReady();
        m.OnConnectionEstablished();
        Assert.Equal(ServerKind.Unknown, Kind(m));
        m.OnWelcome("Normal", false, null);
        Assert.Equal(ServerKind.OfficialRanked, Kind(m));
    }

    [Fact]
    public void WelcomeWithoutReadyIsStillClassified()
    {
        var m = new ConnectionStateMachine();
        m.OnWelcome("MediumBots", false, null);
        Assert.Equal(ServerKind.OfficialCasual, Kind(m));
    }
}
