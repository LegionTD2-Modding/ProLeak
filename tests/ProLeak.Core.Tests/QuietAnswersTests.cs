using ProLeak.Core.Ui;
using Xunit;

namespace ProLeak.Core.Tests;

public class QuietAnswersTests
{
    private readonly QuietAnswers _answers = new();

    [Fact]
    public void AnExpectedAnswerIsHiddenOnce()
    {
        _answers.Expect("Set wave to ");
        Assert.False(_answers.Takes(null));
        Assert.False(_answers.Takes("|c(8ff110):Set gold to 10000|r"));
        Assert.True(_answers.Takes("|c(8ff110):Set wave to 3|r"));
        Assert.False(_answers.Takes("|c(8ff110):Set wave to 3|r"));
    }

    [Fact]
    public void AnotherAmountIsThePlayersOwnCommand()
    {
        _answers.Expect("Set gold to 10000|r");
        Assert.False(_answers.Takes("|c(8ff110):Set gold to 100000|r"));
        Assert.True(_answers.Takes("|c(8ff110):Set gold to 10000|r"));
    }

    [Fact]
    public void AnAnswerIsExpectedForAShortTimeThatAPauseHolds()
    {
        _answers.Expect("Set wave to ");
        _answers.Pass(60, paused: true);
        _answers.Pass(QuietAnswers.Patience - 1, paused: false);
        Assert.True(_answers.Takes("|c(8ff110):Set wave to 3|r"));
        _answers.Expect("Set wave to ");
        _answers.Pass(QuietAnswers.Patience, paused: false);
        Assert.False(_answers.Takes("|c(8ff110):Set wave to 3|r"));
        _answers.Expect("Set wave to ");
        _answers.Forget();
        Assert.False(_answers.Takes("|c(8ff110):Set wave to 3|r"));
    }
}
