using System.Linq;
using System.Text;
using ProLeak.Core.Streaming;
using Xunit;

namespace ProLeak.Core.Tests;

public class StreamQueueTests
{
    private static string Text(byte[] frame) => Encoding.UTF8.GetString(frame.Skip(2).ToArray());

    [Fact]
    public void MessagesComeOutInOrder()
    {
        var q = new ClientQueue(4);
        q.Add("{\"n\":1}");
        q.Add("{\"n\":2}");
        Assert.True(q.TryTake(out var a));
        Assert.True(q.TryTake(out var b));
        Assert.Equal("{\"n\":1}", Text(a));
        Assert.Equal("{\"n\":2}", Text(b));
        Assert.False(q.TryTake(out _));
    }

    [Fact]
    public void AFullQueueDropsAndReportsTheCountBeforeTheNextMessage()
    {
        var q = new ClientQueue(2);
        for (var i = 0; i < 5; i++) { q.Add($"{{\"n\":{i}}}"); }
        q.AddDropped(4);                                         // lost in the ring for everyone
        var texts = Enumerable.Range(0, 3).Select(_ => q.TryTake(out var f) ? Text(f) : null).ToList();
        Assert.Equal(new[] { "{\"type\":\"dropped\",\"count\":7}", "{\"n\":0}", "{\"n\":1}" }, texts);
        q.Add("{\"n\":9}");
        Assert.True(q.TryTake(out var next));
        Assert.Equal("{\"n\":9}", Text(next));
    }

    [Fact]
    public void ControlFramesJumpTheQueueAndAreNeverDropped()
    {
        var q = new ClientQueue(1);
        q.Add("{\"n\":1}");
        q.AddFrame(Frames.Control(Opcode.Pong, new byte[] { 7 }));
        Assert.True(q.TryTake(out var first));
        Assert.Equal(0x8A, first[0]);
    }
}
