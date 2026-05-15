using System;
using System.IO;
using ProLeak.Game.LocalServer;
using ProLeak.Rules;
using ProLeak.Server;
using Xunit;

namespace ProLeak.Game.Tests;

// The tuning a local game reads from the map's rules: the stand-in rules DLLs carry the game's
// own field names (tests/Fixtures/RulesShared/Tuning.cs), off the 26.10 values.
public class ShippedTuningTests
{
    private static RuleSet Fixture(string name) => RuleSet.Read(Path.Combine(AppContext.BaseDirectory, name));

    [Fact]
    public void ValuesAreReadFromTheRules()
    {
        var o = new MatchOptions();
        var lines = ShippedTuning.Apply(o, Fixture("rules_a.dll"));
        Assert.Equal((2f, 0.5f), o.Hourglass2v2);
        Assert.Equal((2.68f, 0.44f), o.Hourglass4v4);
        Assert.Equal((1.5f, 120, false), (o.LeakBountyScaling4v4, o.SandboxSupplyCap, o.NoDoubleWorkers));
        Assert.Contains("LOCAL rules: SandboxSupplyCap is 120 (ProLeak was built with 100)", lines);
        Assert.DoesNotContain(lines, l => l.Contains("HourglassMultiplierToAttacker4v4"));
    }

    [Fact]
    public void AMissingRulesDllFallsBackWithALogLine()
    {
        var o = new MatchOptions();
        var line = Assert.Single(ShippedTuning.Apply(o, null, "legiontd2.zip has no server_triggers.dll"));
        Assert.Equal("LOCAL rules: no rules to read (legiontd2.zip has no server_triggers.dll); using the values ProLeak was built with", line);
        Assert.Equal((1.34f, 0.66f, 100), (o.Hourglass2v2.Attacker, o.Hourglass2v2.Other, o.SandboxSupplyCap));
    }

    [Fact]
    public void AMapZipWithoutRulesIsNamed()
    {
        var zip = Path.Combine(Path.GetTempPath(), "proleak-no-rules-" + Guid.NewGuid().ToString("N") + ".zip");
        using (var archive = System.IO.Compression.ZipFile.Open(zip, System.IO.Compression.ZipArchiveMode.Create)) { archive.CreateEntry("units.xml"); }
        try
        {
            Assert.Null(ShippedTuning.FromMap(zip, out var problem));
            Assert.EndsWith("has no server_triggers.dll", problem);
        }
        finally { File.Delete(zip); }
    }

    [Fact]
    public void AnUnreadableFieldFallsBackAndIsNamed()
    {
        var o = new MatchOptions();
        var lines = ShippedTuning.Apply(o, Fixture("rules_a.dll"));
        Assert.Equal(1.98f, o.Hourglass3v3.Attacker);
        Assert.Contains("LOCAL rules: HourglassMultiplierToAttacker3v3 unreadable (its start value is not a constant); using 1.98", lines);
    }

    [Fact]
    public void AWokenDormantKnobIsLogged()
    {
        Assert.Contains("LOCAL rules: PillageBossesEnabled is true upstream; ProLeak does not play it", ShippedTuning.Apply(new MatchOptions(), Fixture("rules_b.dll")));
        Assert.DoesNotContain(ShippedTuning.Apply(new MatchOptions(), Fixture("rules_a.dll")), l => l.Contains("PillageBossesEnabled"));
    }
}
