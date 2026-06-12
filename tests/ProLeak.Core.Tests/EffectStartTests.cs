using ProLeak.Core.GameAssets;
using Xunit;

namespace ProLeak.Core.Tests;

public class EffectStartTests
{
    [Fact]
    public void AnEffectOnAUnitWhoseModelIsNotBuiltYetWaitsForIt()
    {
        Assert.Equal(EffectStart.Step.Wait, EffectStart.Decide(unitExists: true, modelShown: false, waited: 0f));
        Assert.Equal(EffectStart.Step.Start, EffectStart.Decide(unitExists: true, modelShown: true, waited: 0.2f));
    }

    [Fact]
    public void AnEffectOnAUnitGoneOrNeverShownIsDropped()
    {
        Assert.Equal(EffectStart.Step.Drop, EffectStart.Decide(unitExists: false, modelShown: false, waited: 0f));
        Assert.Equal(EffectStart.Step.Drop, EffectStart.Decide(unitExists: true, modelShown: false, waited: EffectStart.MostWait));
    }
}
