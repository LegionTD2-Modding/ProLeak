using System;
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
    public void WorldMessagesGoFirstAndAFloodOfOthersCannotCrowdThemOut()
    {
        var q = new ClientQueue(3);
        for (var i = 0; i < 10; i++) { q.Add($"{{\"log\":{i}}}"); }
        Assert.True(q.AddWorld(Frames.Text("{\"type\":\"world.update\"}")));
        var texts = Enumerable.Range(0, 3).Select(_ => q.TryTake(out var f) ? Text(f) : null).ToList();
        Assert.Equal(new[] { "{\"type\":\"dropped\",\"count\":7}", "{\"type\":\"world.update\"}", "{\"log\":0}" }, texts);
    }

    [Fact]
    public void APongJumpsTheQueue()
    {
        var q = new ClientQueue(1);
        q.Add("{\"n\":1}");
        q.AddPong(new byte[] { 7 });
        Assert.True(q.TryTake(out var first));
        Assert.Equal(new byte[] { 0x8A, 1, 7 }, first);
    }

    [Fact]
    public void APingFloodLeavesOnePongWaiting()
    {
        var q = new ClientQueue(4);
        for (var i = 0; i < 100_000; i++) { q.AddPong(new byte[] { Convert.ToByte(i % 256) }); }
        Assert.True(q.TryTake(out var pong));
        Assert.Equal(new byte[] { 0x8A, 1, Convert.ToByte(99_999 % 256) }, pong);   // the latest ping is answered
        Assert.False(q.TryTake(out _));
    }

    [Fact]
    public void TheCloseFrameGoesAfterWhatIsWaiting()
    {
        var q = new ClientQueue(4);
        q.Add("{\"type\":\"error\"}");
        q.AddClose();
        q.AddClose();                                            // asked twice, sent once
        Assert.True(q.TryTake(out var error));
        Assert.Equal("{\"type\":\"error\"}", Text(error));
        Assert.True(q.TryTake(out var close));
        Assert.Equal(new byte[] { 0x88, 0 }, close);
        Assert.False(q.TryTake(out _));
        q.Add("{\"n\":1}");                                     // nothing goes after the close
        Assert.False(q.TryTake(out _));
    }

    [Fact]
    public void TheByteBudgetDropsLikeTheMessageLimit()
    {
        var q = new ClientQueue(100, maxBytes: 1000);
        var big = Frames.Text(new string('x', 600));
        q.Add(big);
        q.Add(big);                                              // over 1000 bytes: dropped
        Assert.True(q.TryTake(out var report));                  // the loss is reported first
        Assert.Contains("\"dropped\",\"count\":1", Encoding.UTF8.GetString(report));
        Assert.True(q.TryTake(out var first));
        Assert.Equal(big, first);
        q.Add(big);                                              // room again once taken
        Assert.True(q.TryTake(out _));
    }
}
