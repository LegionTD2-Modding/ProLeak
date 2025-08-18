using ProLeak.Core.Net;
using Xunit;

namespace ProLeak.Core.Tests;

public class MessageTableTests
{
    [Fact]
    public void ParsesRowsAndSkipsCommentsAndBlankLines()
    {
        var t = MessageTable.Parse("# class\ttag\tsubject\na.B\t1\t11\n\nc.D\t0\t300\n");
        Assert.Equal(((byte)1, (ushort)11), t["a.B"]);
        Assert.Equal(((byte)0, (ushort)300), t["c.D"]);
        Assert.Equal(2, t.Count);
    }

    [Theory]
    [InlineData("a.B\t1\n")]
    [InlineData("a.B\tx\t1\n")]
    [InlineData("a.B\t1\t70000\n")]
    public void RefusesMalformedRows(string tsv) =>
        Assert.Throws<System.FormatException>(() => MessageTable.Parse(tsv));

    [Fact]
    public void EmbeddedTableHasTheChatMessage()
    {
        var t = MessageTable.Embedded();
        Assert.Equal(((byte)1, (ushort)11), t["aag.Natives.Lib.Networking.Messages.SendGameChatMessage"]);
    }
}
