using System.Collections.Generic;
using ProLeak.Core.Drift;
using ProLeak.Core.Manifest;
using Xunit;

namespace ProLeak.Core.Tests;

public class PluginRequirementsTests
{
    private static readonly HashSet<string> Known = new() { "unit.died", "actions.hire", "world" };

    private static FeatureStates States(params DriftItem[] items) => new(new DriftReport("26.10a", "26.10b", true, items), id => new[] { id });

    [Fact]
    public void AnUnknownNameRefusesThePlugin()
    {
        var r = PluginRequirements.Check(new[] { "unit.dead" }, Known.Contains, States());
        Assert.Equal(RefusalKind.UnknownRequirement, r!.Kind);
        Assert.Contains("unit.dead", r.Reason);
    }

    [Fact]
    public void AChangedOrMissingRequirementMakesItUnavailableUntilForced()
    {
        var states = States(new DriftItem("UnitApi::KillUnit", "method", ItemStatus.Changed, "its code or signature changed", new[] { "unit.died" }),
            new DriftItem("UnitApi::Gone", "method", ItemStatus.Missing, "no longer exists", new[] { "world" }));
        var changed = PluginRequirements.Check(new[] { "unit.died" }, Known.Contains, states);
        Assert.Equal((RefusalKind.GameChanged, "needs unit.died, which changed in game 26.10b"), (changed!.Kind, changed.Reason));
        Assert.Equal("needs world, which is missing in game 26.10b", PluginRequirements.Check(new[] { "world" }, Known.Contains, states)!.Reason);
        Assert.Null(states.Force("unit.died"));
        Assert.Null(PluginRequirements.Check(new[] { "unit.died", "actions.hire" }, Known.Contains, states));
    }

    [Fact]
    public void NoRequirementsOrNoDriftPass()
    {
        Assert.Null(PluginRequirements.Check(new string[0], Known.Contains, States()));
        Assert.Null(PluginRequirements.Check(new[] { "unit.died" }, Known.Contains, null));
    }

    [Fact]
    public void RequiresIsReadFromPluginYml()
    {
        var r = ManifestParser.Parse("id: a.b\nname: A\nversion: 1.0.0\nauthor: me\nproleak: '>=0.1'\nentry: main.py\nrequires: [unit.died, actions.hire]\n", "a.b");
        Assert.Equal(new[] { "unit.died", "actions.hire" }, r.Manifest!.Requires);
        Assert.Contains(ManifestParser.Parse("id: a.b\nname: A\nversion: 1.0.0\nauthor: me\nproleak: '>=0.1'\nentry: main.py\nrequires: unit.died\n", "a.b").Errors,
            e => e.Field == "requires");
    }
}
