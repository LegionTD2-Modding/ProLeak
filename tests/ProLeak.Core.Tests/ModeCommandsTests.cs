using System;
using ProLeak.Core.Modes;
using Xunit;

namespace ProLeak.Core.Tests;

public class ModeCommandsTests
{
    [Fact]
    public void TheCheatsWaitForDebugAndEveryCommandIsOnUntilTheModeSaysOtherwise()
    {
        var commands = new ModeCommands();
        Assert.Equal(CheatRule.Debug, commands.Rule);
        Assert.Null(commands.Allowed);
        Assert.All(ModeCommands.Names, name => Assert.True(commands.IsOn(name)));
    }

    [Fact]
    public void ACommandIsSwitchedOffAndBackOn()
    {
        var commands = new ModeCommands();
        commands.Switch("gold", false);
        Assert.False(commands.IsOn("gold"));
        Assert.True(commands.IsOn("wave"));
        commands.Switch("gold", true);
        Assert.True(commands.IsOn("gold"));
    }

    [Fact]
    public void AnUnknownCommandIsRefusedByName()
    {
        var commands = new ModeCommands();
        Assert.Contains("teleport", Assert.Throws<ArgumentException>(() => commands.Switch("teleport", false)).Message);
        Assert.Throws<ArgumentException>(() => commands.IsOn("-gold"));
    }

    [Fact]
    public void EveryCheatIsACommand() => Assert.All(ModeCommands.Cheats, cheat => Assert.Contains(cheat, ModeCommands.Names));
}
