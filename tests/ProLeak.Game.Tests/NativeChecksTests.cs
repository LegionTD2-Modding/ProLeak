using System;
using System.Linq;
using ProLeak.Game.LocalServer;
using Xunit;

namespace ProLeak.Game.Tests;

public class NativeChecksTests
{
    private static readonly string[] Keys = Enumerable.Range(1, 30).Select(i => "k" + i).ToArray();

    [Fact]
    public void EqualValuesLogOnlyTheSummary() =>
        Assert.Equal(new[] { "LOCAL native check same: 0/30 differ" }, NativeChecks.Compare("same", Keys, k => 1f, k => 1.00001f, 0.0001f));

    [Fact]
    public void MismatchesAreListedUpToTen()
    {
        var lines = NativeChecks.Compare("off", Keys, k => 1f, k => 2f, 0.0001f);
        Assert.Equal(11, lines.Count);
        Assert.Equal("LOCAL native check off: k1 port 1 game 2", lines[0]);
        Assert.Equal("LOCAL native check off: 30/30 differ", lines[^1]);
    }

    [Fact]
    public void AThrowingNativeCountsAsAMismatch()
    {
        var lines = NativeChecks.Compare("throws", new[] { "a" }, k => 1f, k => throw new InvalidOperationException("no map"), 0.0001f);
        Assert.Equal(new[] { "LOCAL native check throws: a port 1 game InvalidOperationException: no map", "LOCAL native check throws: 1/1 differ" }, lines);
    }

    [Fact]
    public void TheAutopickCasesAreOffersOfTenFromThePool()
    {
        var pool = Enumerable.Range(0, 25).Select(i => "f" + i.ToString("D2")).ToList();
        var (offers, keys) = NativeChecks.AutoPickCases(pool, 13, 28);
        Assert.Equal(13, offers.Count);
        Assert.All(offers, o => Assert.Equal(10, o.Distinct().Count()));
        Assert.All(offers.SelectMany(o => o), f => Assert.Contains(f, pool));
        Assert.Equal(13 * 28, keys.Count);
        Assert.StartsWith("0:f00,f01,f02,f03,f04,f05", keys[0]);
    }

    [Fact]
    public void APoolTooSmallForAnOfferGivesNoCases() =>
        Assert.Empty(NativeChecks.AutoPickCases(Enumerable.Range(0, 9).Select(i => "f" + i).ToList(), 13, 28).Keys);

    [Fact]
    public void AnOfferOfEightHasTwentyEightSixes()
    {
        var sixes = NativeChecks.Sixes(Enumerable.Range(0, 8).Select(i => "u" + i).ToList()).ToList();
        Assert.Equal(28, sixes.Count);
        Assert.All(sixes, s => Assert.Equal(6, s.Distinct().Count()));
    }
}
