using ProLeak.Core.Ui;
using Xunit;

namespace ProLeak.Core.Tests;

public class FadeCurveTests
{
    [Theory]
    [InlineData(0f, 0f)]
    [InlineData(0.125f, 0.5f)]
    [InlineData(0.25f, 1f)]
    [InlineData(1f, 1f)]
    [InlineData(-1f, 0f)]
    public void AFadeGoesEvenlyFromItsStartToItsEndAndStaysThere(float elapsed, float alpha) =>
        Assert.Equal(alpha, FadeCurve.At(0f, 1f, elapsed, 0.25f), 3);

    [Fact]
    public void AFadeOutGoesDownAndAnInstantFadeIsAtItsEnd()
    {
        Assert.Equal(0.25f, FadeCurve.At(1f, 0f, 0.1875f, 0.25f), 3);
        Assert.Equal(1f, FadeCurve.At(0f, 1f, 0f, 0f), 3);
    }
}
