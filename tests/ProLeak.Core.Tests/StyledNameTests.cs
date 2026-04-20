using ProLeak.Core.World;
using Xunit;

namespace ProLeak.Core.Tests;

public class StyledNameTests
{
    [Theory]
    [InlineData("|flag(fr)Kidev", "Kidev")]
    [InlineData("|c(ff0303):Kidev|r", "Kidev")]
    [InlineData("|img(icons/Mastermind.png) Bot|n", "Bot")]
    [InlineData("<span class='x'>Ann</span>", "Ann")]
    [InlineData("Plain (Q)", "Plain (Q)")]
    [InlineData(null, "")]
    public void TheNameStaysAndTheMarkupGoes(string? styled, string name)
    {
        Assert.Equal(name, StyledName.Plain(styled));
    }
}
