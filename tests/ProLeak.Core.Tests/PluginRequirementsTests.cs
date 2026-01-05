using System.Collections.Generic;
using ProLeak.Core.Drift;
using ProLeak.Core.Manifest;
using Xunit;

namespace ProLeak.Core.Tests;

// What a plugin needs comes from its imports (proleak._needs); here, whether it runs on this game.
public class PluginRequirementsTests
{
    private static readonly HashSet<string> Known = new() { "unit.died", "actions.hire", "actions.train", "world" };

    private static FeatureStates States(params DriftItem[] items) => new(new DriftReport("26.10a", "26.10b", true, items), id => new[] { id });

    private static readonly DriftItem HireChanged = new("HudApi::TryHireUnit", "method", ItemStatus.Changed, "its code or signature changed", new[] { "actions.hire" });

    [Fact]
    public void ANeedThatChangedMakesThePluginUnavailableNamingItsImport()
    {
        var r = PluginRequirements.Check(new[] { ("actions.hire", "proleak.actions") }, Known.Contains, States(HireChanged));
        Assert.Equal((RefusalKind.GameChanged, "proleak.actions needs actions.hire, which changed in game 26.10b"), (r!.Kind, r.Reason));
    }

    [Fact]
    public void APluginThatDoesNotNeedWhatChangedRuns()
    {
        Assert.Null(PluginRequirements.Check(new[] { ("actions.train", "proleak.actions.train") }, Known.Contains, States(HireChanged)));
    }

    [Fact]
    public void AMissingNeedSaysSoAndForcingLetsItRun()
    {
        var states = States(new DriftItem("UnitApi::Gone", "method", ItemStatus.Missing, "no longer exists", new[] { "world" }), HireChanged);
        Assert.Equal("proleak.game needs world, which is missing in game 26.10b",
            PluginRequirements.Check(new[] { ("world", "proleak.game") }, Known.Contains, states)!.Reason);
        Assert.Null(states.Force("actions.hire"));
        Assert.Null(PluginRequirements.Check(new[] { ("actions.hire", "proleak.actions") }, Known.Contains, states));
    }

    [Fact]
    public void NamesProLeakDoesNotKnowAreLeftToFailWhenUsed()
    {
        Assert.Null(PluginRequirements.Check(new[] { ("unit.dead", "on('unit.dead')") }, Known.Contains, States(HireChanged)));
        Assert.Null(PluginRequirements.Check(new[] { ("actions.hire", "proleak.actions") }, Known.Contains, null));
    }
}
