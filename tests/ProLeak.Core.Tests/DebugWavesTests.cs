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

    // -wave alone during a fight leaves the wave's units on the lanes, and the wave's end moves the
    // game one wave past a -wave sent before it: the wave is asked for as the next build phase begins.
    [Fact]
    public void DuringAFightAClickClearsTheLanesAndSetsTheWaveAsTheNextBuildPhaseBegins()
    {
        var waves = new DebugWaves();
        waves.Heard("debug", Enabled);
        waves.Fight(true);
        Assert.Equal(new[] { "-clear" }, waves.Commands(7, 3, fighting: true));
        Assert.Equal(7, waves.Shown(3));
        // The fight ends: the game's day turns to night, then the server moves the game one wave on.
        waves.Fight(false);
        Assert.Equal(7, waves.Shown(4));
        Assert.Equal("-wave 7", waves.BuildTimer(fighting: false));
        Assert.Null(waves.BuildTimer(fighting: false));
        Assert.Equal(7, waves.Shown(7));
        Assert.Null(waves.Pending);
        Assert.Equal(5, waves.Shown(5));
    }

    [Fact]
    public void TheCurrentWaveClickedDuringItsFightIsPlayedAgain()
    {
        var waves = new DebugWaves();
        waves.Heard("debug", Enabled);
        waves.Fight(true);
        Assert.Equal(new[] { "-clear" }, waves.Commands(3, 3, fighting: true));
        waves.Fight(false);
        Assert.Equal("-wave 3", waves.BuildTimer(fighting: false));
    }

    // Between a fight's end and the next build phase the game is no longer fighting, yet the wave's
    // end is still to come: the click waits for the build phase too.
    [Fact]
    public void AClickAfterTheFightEndsAndBeforeTheBuildPhaseWaitsForIt()
    {
        var waves = new DebugWaves();
        waves.Heard("debug", Enabled);
        waves.Fight(true);
        waves.Fight(false);
        Assert.Empty(waves.Commands(9, 3, fighting: false));
        Assert.Equal(9, waves.Shown(4));
        Assert.Equal("-wave 9", waves.BuildTimer(fighting: false));
        // In the build phase a click sets the wave at once.
        Assert.Equal(9, waves.Shown(9));
        Assert.Equal(new[] { "-wave 2" }, waves.Commands(2, 9, fighting: false));
    }

    [Fact]
    public void ALaterClickDuringTheFightTakesThePlaceOfTheFirst()
    {
        var waves = new DebugWaves();
        waves.Heard("debug", Enabled);
        waves.Fight(true);
        waves.Commands(7, 3, fighting: true);
        Assert.Equal(new[] { "-clear" }, waves.Commands(12, 3, fighting: true));
        waves.Fight(false);
        Assert.Equal("-wave 12", waves.BuildTimer(fighting: false));
    }

    [Fact]
    public void ABuildTimerDuringAFightOrWithNoWaveWaitingAsksForNothing()
    {
        var waves = new DebugWaves();
        waves.Heard("debug", Enabled);
        Assert.Null(waves.BuildTimer(fighting: false));
        waves.Fight(true);
        waves.Commands(7, 3, fighting: true);
        Assert.Null(waves.BuildTimer(fighting: true));
        Assert.Equal(4, new DebugWaves().Shown(4));
    }

    [Fact]
    public void LeavingTheGameForgetsTheWaveWaiting()
    {
        var waves = new DebugWaves();
        waves.Heard("debug", Enabled);
        waves.Fight(true);
        waves.Commands(7, 3, fighting: true);
        waves.Left();
        Assert.Null(waves.Pending);
        Assert.Equal(4, waves.Shown(4));
        Assert.Null(waves.BuildTimer(fighting: false));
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

    [Theory]
    [InlineData(0.125f, "-playback 0.125")]
    [InlineData(0.25f, "-playback 0.25")]
    [InlineData(0.5f, "-playback 0.5")]
    [InlineData(1f, "-playback 1.0")]
    [InlineData(8f, "-playback 8.0")]
    public void TheSpeedSliderSetsTheSpeedAsTheGamesPlusAndMinusWriteIt(float rate, string line)
    {
        var waves = new DebugWaves();
        waves.Heard("debug", Enabled);
        Assert.Equal(line, waves.Rate(rate));
    }

    [Fact]
    public void TheSpeedSliderSetsNothingWithoutDebugModeOrOffTheGamesSteps()
    {
        Assert.Null(new DebugWaves().Rate(2f));
        var waves = new DebugWaves();
        waves.Heard("debug", Enabled);
        Assert.Null(waves.Rate(3f));
        Assert.Null(waves.Rate(15f));
    }

    [Theory]
    [InlineData("start", "-start")]
    [InlineData("clear", "-clear")]
    [InlineData("help", "-help")]
    public void TheSandboxsButtonsSendTheGamesDebugCommands(string name, string line)
    {
        var waves = new DebugWaves();
        waves.Heard("debug", Enabled);
        Assert.Equal(line, waves.Command(name));
    }

    [Fact]
    public void TheSandboxsButtonsSendNothingWithoutDebugModeOrForAnotherName()
    {
        Assert.Null(new DebugWaves().Command("start"));
        var waves = new DebugWaves();
        waves.Heard("debug", Enabled);
        Assert.Null(waves.Command("gold 1000"));
        Assert.Null(waves.Command(null));
    }

    [Fact]
    public void TheSpeedSliderStepsFromAnEighthToEight() =>
        Assert.Equal(new[] { 0.125f, 0.25f, 0.5f, 1f, 2f, 4f, 8f }, DebugWaves.Rates);

}
