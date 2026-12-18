using System.Collections.Generic;
using System.Linq;
using ProLeak.Core.Ui;
using Xunit;

namespace ProLeak.Core.Tests;

public class TypeChartTests
{
    private static string Text(IEnumerable<(string Type, int Percent)> row) => string.Join(" ", row.Select(r => r.Type + r.Percent));

    [Fact]
    public void TheAttacksAgainstArcaneStandBestFirst()
    {
        var chart = new Dictionary<string, float> { ["Pierce"] = 1.15f, ["Impact"] = 1.15f, ["Magic"] = 0.75f, ["Pure"] = 1f };
        Assert.Equal("Impact15 Pierce15 Pure0 Magic-25", Text(TypeChart.Against(t => chart[t])));
    }

    [Fact]
    public void TheArmorsUnderImpactStandTheLeastHurtFirst()
    {
        var chart = new Dictionary<string, float> { ["Immaterial"] = 1f, ["Swift"] = 0.8f, ["Natural"] = 0.9f, ["Arcane"] = 1.15f, ["Fortified"] = 1.15f };
        Assert.Equal("Swift20 Natural10 Immaterial0 Fortified-15 Arcane-15", Text(TypeChart.Under(t => chart[t])));
    }
}
