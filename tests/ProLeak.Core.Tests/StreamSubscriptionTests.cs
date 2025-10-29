using System.Linq;
using ProLeak.Core.Streaming;
using Xunit;

namespace ProLeak.Core.Tests;

public class StreamSubscriptionTests
{
    private static readonly string[] Known = { "wave.started", "wave.ended", "unit.built", "unit.died", "chat.received" };

    private static Subscription Sub(string json)
    {
        var (sub, error) = Subscription.Parse(json, Known);
        Assert.Null(error);
        return sub!;
    }

    [Fact]
    public void AStarCoversTheRestOfTheName()
    {
        var sub = Sub("{\"type\": \"subscribe\", \"events\": [\"wave.*\", \"unit.built\"]}");
        Assert.True(sub.Matches("wave.started"));
        Assert.True(sub.Matches("wave.ended"));
        Assert.True(sub.Matches("unit.built"));
        Assert.False(sub.Matches("unit.died"));
        Assert.False(sub.Log);
    }

    [Fact]
    public void AStarAloneTakesEveryCuratedEventButNoNetworkOne()
    {
        var sub = Sub("{\"type\": \"subscribe\", \"events\": [\"*\"], \"log\": true}");
        Assert.True(sub.Matches("chat.received"));
        Assert.False(sub.Matches("net.in.GameServerWelcomeMessage"));
        Assert.True(sub.Log);
    }

    [Fact]
    public void AnEmptySubscriptionStopsEverything()
    {
        var sub = Sub("{\"type\": \"subscribe\", \"events\": []}");
        Assert.False(sub.Matches("wave.started"));
        Assert.False(sub.Log);
    }

    [Theory]
    [InlineData("{\"type\": \"subscribe\", \"events\": [\"net.*\"]}", "network")]
    [InlineData("{\"type\": \"subscribe\", \"events\": [\"net.in.ChatMessage\"]}", "network")]
    [InlineData("{\"type\": \"subscribe\", \"events\": [\"nope.event\"]}", "no event")]
    [InlineData("{\"type\": \"subscribe\", \"events\": [\"zz.*\"]}", "no event")]
    [InlineData("{\"type\": \"subscribe\", \"events\": [\"wa*\"]}", "whole")]
    [InlineData("{\"type\": \"subscribe\", \"events\": \"wave.*\"}", "list")]
    [InlineData("{\"type\": \"subscribe\", \"events\": [], \"log\": \"yes\"}", "log")]
    [InlineData("{\"type\": \"other\"}", "type")]
    [InlineData("not json", "JSON")]
    public void BadRequestsAreRefused(string json, string reason)
    {
        var (sub, error) = Subscription.Parse(json, Known);
        Assert.Null(sub);
        Assert.Contains(reason, error);
    }

    [Fact]
    public void PatternsAreCappedAndDeduplicated()
    {
        var many = string.Join(", ", System.Linq.Enumerable.Repeat("\"wave.*\"", 500));
        Assert.NotNull(Subscription.Parse($"{{\"type\": \"subscribe\", \"events\": [{many}]}}", Known).Subscription);
        var distinct = System.Linq.Enumerable.Range(0, Subscription.MaxPatterns + 1).Select(i => $"\"wave.started.{i}\"");
        var (sub, error) = Subscription.Parse($"{{\"type\": \"subscribe\", \"events\": [{string.Join(", ", distinct)}]}}", Known);
        Assert.Null(sub);
        Assert.Contains($"at most {Subscription.MaxPatterns}", error);
    }

    [Fact]
    public void OnlyANonEmptySubscriptionCountsAsListening()
    {
        Assert.True(Subscription.None.IsEmpty);
        Assert.True(Sub("{\"type\": \"subscribe\", \"events\": []}").IsEmpty);
        Assert.False(Sub("{\"type\": \"subscribe\", \"events\": [], \"log\": true}").IsEmpty);
        Assert.False(Sub("{\"type\": \"subscribe\", \"events\": [\"unit.built\"]}").IsEmpty);
    }
}
