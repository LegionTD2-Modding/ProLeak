using ProLeak.Core.Ui;
using Xunit;

namespace ProLeak.Core.Tests;

public class ChatGateTests
{
    [Fact]
    public void AHiddenChatTakesNoLine() => Assert.False(ChatGate.Writes(muted: true, reply: false));

    [Fact]
    public void AHiddenChatStillTakesACommandsAnswerAndAShownChatTakesEverything()
    {
        Assert.True(ChatGate.Writes(muted: true, reply: true));
        Assert.True(ChatGate.Writes(muted: false, reply: false));
    }
}
