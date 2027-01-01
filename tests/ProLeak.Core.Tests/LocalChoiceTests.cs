using System.Linq;
using ProLeak.Core.Config;
using Xunit;

namespace ProLeak.Core.Tests;

public class LocalChoiceTests
{
    private const string Full = "{\"teams\":4,\"cheats\":true,\"experimental\":[\"shared_luck\"],\"special_mode\":\"leak_2_win\",\"arcade_modes\":[\"chaos\"],\"gold_rush\":true,\"income_and_chill\":false}";

    [Fact]
    public void AChoiceSetsTheLocalKeysAndReadsBackFromThem()
    {
        var (choice, error) = LocalChoice.Parse(Full);
        Assert.Null(error);
        var c = new CoreConfig();
        c.LocalArcadeModes.Add("fog");
        c.LocalExperimental.Add("random_spawns");
        choice!.ApplyTo(c);
        Assert.Equal((4, true, "leak_2_win", true, false), (c.LocalTeams, c.LocalSandbox, c.LocalSpecialMode, c.LocalGoldRush, c.LocalIncomeAndChill));
        Assert.Equal(new[] { "shared_luck" }, c.LocalExperimental);
        Assert.Equal(new[] { "chaos" }, c.LocalArcadeModes);
        var card = LocalChoice.Of(c).ToCard();
        Assert.Equal(4, card["teams"]);
        Assert.Equal(new[] { "shared_luck" }, card["experimental"] as System.Collections.Generic.IEnumerable<string>);
        Assert.Equal(CoreConfig.LocalExperimentalNames, card["experimental_names"] as System.Collections.Generic.IEnumerable<string>);
        Assert.Equal(CoreConfig.LocalSpecialModes, card["special_modes"] as System.Collections.Generic.IEnumerable<string>);
    }

    [Fact]
    public void ThePlayerAloneIsNoTeams()
    {
        var (choice, _) = LocalChoice.Parse(Full.Replace("\"teams\":4", "\"teams\":null"));
        Assert.Null(choice!.Teams);
    }

    [Theory]
    [InlineData("\"teams\":4", "\"teams\":5", "teams")]
    [InlineData("\"teams\":4", "\"teams\":\"2v2\"", "teams")]
    [InlineData("\"leak_2_win\"", "\"turbo\"", "special_mode")]
    [InlineData("[\"chaos\"]", "[\"chaos\",\"chaos\"]", "arcade_modes")]
    [InlineData("[\"chaos\"]", "[\"wallhack\"]", "arcade_modes")]
    [InlineData("\"cheats\":true", "\"cheats\":1", "cheats")]
    [InlineData("[\"shared_luck\"]", "true", "experimental")]
    [InlineData("[\"shared_luck\"]", "[\"shared_luck\",\"shared_luck\"]", "experimental")]
    [InlineData("[\"shared_luck\"]", "[\"wallhack\"]", "experimental")]
    [InlineData(",\"income_and_chill\":false", "", "income_and_chill")]
    [InlineData("\"cheats\":true", "\"cheats\":true,\"map\":\"x\"", "map")]
    public void AValueTheConfigWouldRefuseRefusesTheChoice(string from, string to, string named)
    {
        var (choice, error) = LocalChoice.Parse(Full.Replace(from, to));
        Assert.Null(choice);
        Assert.Contains(named, error);
    }

    [Fact]
    public void OnlyAnObjectIsAChoice()
    {
        Assert.NotNull(LocalChoice.Parse("[]").Error);
        Assert.NotNull(LocalChoice.Parse("not json").Error);
    }
}
