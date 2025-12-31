using System.Collections.Generic;
using ProLeak.Core.Drift;
using Xunit;

namespace ProLeak.Core.Tests;

public class AdvancedCheckTests
{
    private static readonly IReadOnlyDictionary<string, string> Recorded = new Dictionary<string, string> { ["Assets.Api.UnitApi"] = "aa" };

    private static FeatureStates States(bool filesDiffer) => new(new DriftReport("26.10a", "26.10b", filesDiffer, new List<DriftItem>()), id => new[] { id });

    [Fact]
    public void AChangedTypeIsRefusedUntilAdvancedIsForced()
    {
        var states = States(true);
        Assert.Contains("Assets.Api.UnitApi", AdvancedCheck.Refusal(states, "Assets.Api.UnitApi", () => "bb", () => Recorded));
        Assert.Null(states.Force("advanced"));
        Assert.True(states.IsForced("advanced"));
        Assert.Null(AdvancedCheck.Refusal(states, "Assets.Api.UnitApi", () => "bb", () => Recorded));
    }

    [Fact]
    public void AnUnchangedOrUnrecordedTypeOrAnUnchangedGamePasses()
    {
        var states = States(true);
        Assert.Null(AdvancedCheck.Refusal(states, "Assets.Api.UnitApi", () => "aa", () => Recorded));
        Assert.Null(AdvancedCheck.Refusal(states, "UnityEngine.Vector3", () => "zz", () => Recorded));
        var asked = false;
        Assert.Null(AdvancedCheck.Refusal(States(false), "Assets.Api.UnitApi", () => "bb", () =>
        {
            asked = true;
            return Recorded;
        }));
        Assert.False(asked);
    }
}
