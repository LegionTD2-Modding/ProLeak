using System.Linq;
using ProLeak.Core.Drift;
using Xunit;

namespace ProLeak.Core.Tests;

public class FeatureMapTests
{
    [Fact]
    public void TheLongestPrefixWins()
    {
        Assert.Equal(new[] { "actions.hire" }, FeatureMap.FeaturesOf("ProLeak.Game.GameServices::Hire"));
        Assert.Equal(new[] { "core" }, FeatureMap.FeaturesOf("ProLeak.Game.GameServices::SomethingElse"));
        Assert.Equal(new[] { "playback" }, FeatureMap.FeaturesOf("ProLeak.Game.Recording.PlaybackWelcome::Apply"));
        Assert.Equal(new[] { "recorder", "playback" }, FeatureMap.FeaturesOf("ProLeak.Game.Recording.WireBytes::Encode"));
        Assert.Contains("hook.unit.kill", FeatureMap.FeaturesOf("ProLeak.Game.Hooks.UnitHooks::Killed")!);
    }

    [Fact]
    public void RequestFactsServeRequestEdits()
    {
        Assert.Equal(new[] { "request-edits" }, FeatureMap.FeaturesOf("ProLeak.Game.Requests.ClientRequestFacts::SpellChoices"));
        Assert.Contains("request-edits", FeatureMap.AllFeatures);
    }

    [Fact]
    public void AUserNoRuleCoversHasNoFeatures()
    {
        Assert.Null(FeatureMap.FeaturesOf("ProLeak.Game.Elsewhere::Run"));
    }

    [Fact]
    public void ALambdaBelongsToTheMethodThatWroteIt()
    {
        Assert.Equal("ProLeak.Core.Tests.FeatureMapTests::Lambdas", SurfaceScan.UserOf(Closure().Method.DeclaringType!, Closure().Method));
        Assert.Equal("ProLeak.Core.Tests.FeatureMapTests::Lambdas", SurfaceScan.UserOf(typeof(FeatureMapTests), typeof(FeatureMapTests).GetMethod("Lambdas")!));
        Assert.Contains("world", FeatureMap.AllFeatures);
    }

    public System.Func<int> Lambdas()
    {
        var n = 3;
        return () => n + 1;
    }

    private System.Func<int> Closure() => Lambdas();
}
