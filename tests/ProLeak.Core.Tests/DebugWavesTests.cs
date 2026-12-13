using ProLeak.Core.Ui;
using Xunit;

namespace ProLeak.Core.Tests;

public class DebugWavesTests
{
    // Official 26.11 Sandbox (20261118-144821), at wave 1.
    private const string Enabled = "{\"apexId\":\"debug_mode_enabled\",\"customStringDynamicOverrides\":[]}";

    [Fact]
    public void TheDebugModeTextTurnsTheWavesOn()
    {
        var waves = new DebugWaves();
        Assert.False(waves.On);
        waves.Heard("debug", Enabled);
        Assert.True(waves.On);
    }

    [Fact]
    public void DebugModeAlreadyEnabledTurnsTheWavesOn()
    {
        var waves = new DebugWaves();
        waves.Heard("debug", "Debug mode already enabled|nType |c(ffcc00):-help|r for commands");
        Assert.True(waves.On);
    }

    [Theory]
    [InlineData("debug", "{\"apexId\":\"coop_mode\",\"customStringDynamicOverrides\":[]}")]
    [InlineData("", Enabled)]
    [InlineData("debug", "Command not allowed.")]
    [InlineData("debug", "{not json")]
    [InlineData(null, null)]
    public void OtherTextsLeaveTheWavesOff(string? header, string? content)
    {
        var waves = new DebugWaves();
        waves.Heard(header, content);
        Assert.False(waves.On);
    }

    [Fact]
    public void LeavingTheGameTurnsTheWavesOff()
    {
        var waves = new DebugWaves();
        waves.Heard("debug", Enabled);
        waves.Left();
        Assert.False(waves.On);
        Assert.Empty(waves.Commands(5, 3, fighting: false));
    }

    [Fact]
    public void DebugModeStaysOnWhileTheGameStartsAndGoesOnAndOffOnceItIsOver()
    {
        var waves = new DebugWaves();
        waves.Heard("debug", Enabled);
        foreach (var view in new[] { "pregame", "loading", "game", "options", null })
        {
            waves.Viewed(view);
            Assert.True(waves.On);
        }
        waves.Viewed("postgame");
        Assert.False(waves.On);
        waves.Heard("debug", Enabled);
        waves.Viewed("launcher");
        Assert.False(waves.On);
    }

    [Fact]
    public void AClickOnAWaveSetsThatWaveAndOnTheCurrentOneStartsIt()
    {
        var waves = new DebugWaves();
        waves.Heard("debug", Enabled);
        Assert.Equal(new[] { "-wave 7" }, waves.Commands(7, 3, fighting: false));
        Assert.Equal(new[] { "-wave 1" }, waves.Commands(1, 3, fighting: false));
        Assert.Equal(new[] { "-wave 21" }, waves.Commands(21, 3, fighting: false));
        Assert.Equal(new[] { "-start" }, waves.Commands(3, 3, fighting: false));
    }

    // -wave alone during a fight leaves the wave's units on the lanes.
    [Fact]
    public void DuringAFightAClickClearsTheLanesThenSetsTheWave()
    {
        var waves = new DebugWaves();
        waves.Heard("debug", Enabled);
        Assert.Equal(new[] { "-clear", "-wave 7" }, waves.Commands(7, 3, fighting: true));
        Assert.Equal(new[] { "-clear", "-wave 3" }, waves.Commands(3, 3, fighting: true));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(22)]
    [InlineData(-4)]
    public void AWaveTheGameHasNotSendsNothing(int clicked)
    {
        var waves = new DebugWaves();
        waves.Heard("debug", Enabled);
        Assert.Empty(waves.Commands(clicked, 3, fighting: false));
        Assert.Empty(waves.Commands(clicked, 3, fighting: true));
    }

    [Fact]
    public void WithoutDebugModeAClickSendsNothing()
    {
        Assert.Empty(new DebugWaves().Commands(7, 3, fighting: false));
        Assert.Empty(new DebugWaves().Commands(3, 3, fighting: false));
        Assert.Empty(new DebugWaves().Commands(7, 3, fighting: true));
        Assert.Null(new DebugWaves().Lock());
    }

    [Fact]
    public void ARightClickLocksTheWaveOrUnlocksIt()
    {
        var waves = new DebugWaves();
        waves.Heard("debug", Enabled);
        Assert.Equal("-lockwave", waves.Lock());
    }

    // The server's answers to -lockwave (SetupDebugCommands' lockwave).
    private const string LockOn = "{\"apexId\":\"lock_wave_on\",\"customStringDynamicOverrides\":[]}";
    private const string LockOff = "{\"apexId\":\"lock_wave_off\",\"customStringDynamicOverrides\":[]}";

    [Fact]
    public void TheServersLockLinesLockAndUnlockTheWave()
    {
        var waves = new DebugWaves();
        waves.Heard("debug", Enabled);
        waves.Wrote(LockOn);
        Assert.True(waves.Locked);
        waves.Wrote("{\"apexId\":\"coop_mode\",\"customStringDynamicOverrides\":[]}");
        waves.Wrote("Wave 7 locked");
        waves.Wrote(null);
        Assert.True(waves.Locked);
        waves.Wrote(LockOff);
        Assert.False(waves.Locked);
    }

    [Fact]
    public void WithoutDebugModeALockLineLocksNothing()
    {
        var waves = new DebugWaves();
        waves.Wrote(LockOn);
        Assert.False(waves.Locked);
    }

    [Fact]
    public void LeavingTheGameUnlocksTheWave()
    {
        var waves = new DebugWaves();
        waves.Heard("debug", Enabled);
        waves.Wrote(LockOn);
        waves.Left();
        Assert.False(waves.Locked);
    }
}
