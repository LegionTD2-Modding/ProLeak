using ProLeak.Core.Ui;
using Xunit;

namespace ProLeak.Core.Tests;

public class SandboxFundsTests
{
    private readonly SandboxFunds _funds = new();

    [Fact]
    public void APurchaseIsPaidBackOnceItSettles()
    {
        Assert.Empty(_funds.Pass(10, false, 50, 50));
        _funds.Bought();
        Assert.Empty(_funds.Pass(0.4, false, 9900, 10000));
        Assert.Equal(new[] { "-gold 10000" }, _funds.Pass(0.2, false, 9900, 10000));
        Assert.Empty(_funds.Pass(0.2, false, 9900, 10000));
        Assert.Empty(_funds.Pass(5, false, 10000, 10000));
        Assert.Empty(_funds.Pass(5, false, 100, 100));
    }

    [Fact]
    public void ARunOfPurchasesIsPaidBackOnceAfterTheLast()
    {
        for (var i = 1; i <= 8; i++)
        {
            _funds.Bought();
            Assert.Empty(_funds.Pass(0.3, false, 10000 - 100 * i, 10000 - 20 * i));
        }
        Assert.Equal(new[] { "-gold 10000", "-mythium 10000" }, _funds.Pass(0.3, false, 9200, 9840));
    }

    [Fact]
    public void APriceTakenLateIsStillPaidBack()
    {
        _funds.Bought();
        Assert.Empty(_funds.Pass(1, false, 10000, 10000));
        Assert.Equal(new[] { "-mythium 10000" }, _funds.Pass(0.5, false, 10000, 9980));
    }

    [Fact]
    public void MoreThanTheLevelStays()
    {
        _funds.Bought();
        Assert.Empty(_funds.Pass(1, false, 19900, 10000));
    }

    [Fact]
    public void APauseHoldsTheRefundAndLeavingDropsIt()
    {
        _funds.Bought();
        Assert.Empty(_funds.Pass(60, true, 9900, 10000));
        Assert.Single(_funds.Pass(0.5, false, 9900, 10000));
        _funds.Bought();
        _funds.Forget();
        Assert.Empty(_funds.Pass(1, false, 9900, 10000));
    }

    [Fact]
    public void OnlyTheClientsOwnFirstSendModeOfAGameIsSave()
    {
        Assert.True(_funds.StartsSaving(picked: false));
        Assert.False(_funds.StartsSaving(picked: false));
        Assert.False(_funds.StartsSaving(picked: true));
        _funds.Forget();
        Assert.False(_funds.StartsSaving(picked: true));
        _funds.Forget();
        Assert.True(_funds.StartsSaving(picked: false));
    }
}
