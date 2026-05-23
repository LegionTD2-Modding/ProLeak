using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using ProLeak.Core.Recording;
using Xunit;

namespace ProLeak.Core.Tests;

public class DemoShareTests
{
    // Slot 1 is the recorded player; 2 a teammate; 5 an opponent; 6 a bot.
    private static readonly DemoHeader Header = new()
    {
        Map = "legiontd2", Slot = 1,
        SlotIds = new[] { "", "AAAAAAAAAAAAAAA1", "BBBBBBBBBBBBBBB2", "", "", "CCCCCCCCCCCCCCC5", "_bot6", "", "" },
    };

    private static readonly string?[] Names = { null, "Me", "Mate", null, null, "Foe", "Bot Gold", null, null };

    [Fact]
    public void ByDefaultEveryIdGoesAndOnlyMyNameStays()
    {
        var plan = SharePlan.Of(Header, Names, ShareKeeps.Default);
        Assert.Equal(new[] { "AAAAAAAAAAAAAAA1", "BBBBBBBBBBBBBBB2", "CCCCCCCCCCCCCCC5" }, plan.Ids.Keys.OrderBy(k => k));
        Assert.Equal("0000000000000002", plan.Ids["BBBBBBBBBBBBBBB2"]);
        Assert.Equal(new Dictionary<string, string> { ["Mate"] = "Player 2", ["Foe"] = "Player 5" }, plan.Names);
    }

    [Fact]
    public void EachKindOfPlayerKeepsWhatIsTicked()
    {
        var plan = SharePlan.Of(Header, Names, ShareKeep.MyId | ShareKeep.AllyNames | ShareKeep.EnemyIds);
        Assert.Equal(new[] { "BBBBBBBBBBBBBBB2" }, plan.Ids.Keys);
        Assert.Equal(new[] { "Foe", "Me" }, plan.Names.Keys.OrderBy(k => k));
    }

    [Fact]
    public void BotsAreNoPeople()
    {
        var plan = SharePlan.Of(Header, Names, ShareKeep.None);
        Assert.DoesNotContain("_bot6", plan.Ids.Keys);
        Assert.DoesNotContain("Bot Gold", plan.Names.Keys);
    }

    [Fact]
    public void TheSettingsNamesReadBothWays()
    {
        var keep = ShareKeeps.Parse(new[] { "my_name", "enemy_ids", "everyone" }, out var unknown);
        Assert.Equal(ShareKeep.MyName | ShareKeep.EnemyIds, keep);
        Assert.Equal(new[] { "everyone" }, unknown);
        Assert.Equal(new[] { "my_name", "enemy_ids" }, ShareKeeps.Names(keep));
    }

    [Fact]
    public void AWholeStringIsSwappedForOneOfAnotherLength()
    {
        var payload = new byte[] { 9 }.Concat(WholeStrings.Encode("Mate")).Concat(new byte[] { 7 }).Concat(WholeStrings.Encode("Mates")).ToArray();
        var swapped = WholeStrings.Replace(payload, new[] { new KeyValuePair<string, string>("Mate", "Player 2") }, out var count);
        Assert.Equal(1, count);
        Assert.Equal(new byte[] { 9 }.Concat(WholeStrings.Encode("Player 2")).Concat(new byte[] { 7 }).Concat(WholeStrings.Encode("Mates")).ToArray(), swapped);
    }

    [Fact]
    public void APayloadShorterThanANameHoldsNoneOfIt()
    {
        Assert.False(WholeStrings.Contains(new byte[] { 1, 2 }, new[] { "Mate" }));
        Assert.True(WholeStrings.Contains(Encoding.UTF8.GetBytes("xMatex"), new[] { "Mate" }));
    }

    [Fact]
    public void AStringOfMoreThan127BytesKeepsItsLongLength()
    {
        var encoded = WholeStrings.Encode(new string('a', 200));
        Assert.Equal(new byte[] { 0xC8, 0x01 }, encoded.Take(2).ToArray());
        Assert.Equal(202, encoded.Length);
    }

    [Fact]
    public void ACopyReplacesTheIdsInItsHeaderAndMessagesAndLeavesOutDevLines()
    {
        var from = Temp();
        var w = new DemoWriter(from, Header, background: false);
        w.Add(new DemoRecord { Kind = DemoKind.Server, Tick = 1, Tag = 2, Subject = 3, Payload = WholeStrings.Encode("BBBBBBBBBBBBBBB2") });
        w.Add(new DemoRecord { Kind = DemoKind.Server, Tick = 2, Tag = 2, Subject = 4, Payload = new byte[] { 1, 2, 3 } });
        w.Add(new DemoRecord { Kind = DemoKind.Dev, Tick = 2, Dev = "{\"name\":\"Mate\"}" });
        w.Close(new DemoFooter { Result = "Won", Waves = 4 });
        var to = Temp();
        var result = DemoShare.Copy(from, to, SharePlan.Of(Header, Names, ShareKeeps.Default), _ => null);
        Assert.Equal((1, 0, 1), (result.Rewritten, result.StillNamed, result.DevLines));
        using var r = DemoReader.Open(File.OpenRead(to));
        Assert.Equal("0000000000000002", r.Header.SlotIds[2]);
        Assert.Equal("AAAAAAAAAAAAAAA1".Length, r.Header.SlotIds[1].Length);
        var records = r.Records().ToList();
        Assert.Equal(2, records.Count);
        Assert.Equal(WholeStrings.Encode("0000000000000002"), records[0].Payload);
        Assert.Equal(new byte[] { 1, 2, 3 }, records[1].Payload);
        Assert.Equal(("Won", 4), (r.Footer!.Result, r.Footer.Waves));
        Assert.False(File.Exists(to + ".part"));
    }

    // A local game's file under its chain: a client message naming a teammate, then a wave's state.
    // `edit` changes the message after the chain was made.
    private static string Chained(bool edit)
    {
        var from = Temp();
        var w = new DemoWriter(from, Header, background: false, chain: GameChain.Start());
        w.Add(new DemoRecord { Kind = DemoKind.Client, Tick = 1, Tag = 2, Subject = 3, Payload = WholeStrings.Encode("BBBBBBBBBBBBBBB2") });
        w.Add(new DemoRecord { Kind = DemoKind.WaveState, Tick = 2, Payload = new byte[] { 1, 1, 0, 0, 0 } });
        w.Close(new DemoFooter());
        if (!edit) { return from; }
        List<DemoRecord> records;
        DemoFooter footer;
        using (var r = DemoReader.Open(File.OpenRead(from)))
        {
            records = r.Records().ToList();
            footer = r.Footer!;
        }
        var edited = Temp();
        var copy = new DemoWriter(edited, Header, background: false);
        foreach (var r in records)
        {
            if (r.Kind == DemoKind.Client) { r.Subject = 4; }
            copy.Add(r);
        }
        copy.Close(footer);
        return edited;
    }

    private static ChainCheck Shared(string from)
    {
        var to = Temp();
        DemoShare.Copy(from, to, SharePlan.Of(Header, Names, ShareKeeps.Default), _ => null);
        using var r = DemoReader.Open(File.OpenRead(to));
        var records = r.Records().ToList();
        Assert.NotEqual(WholeStrings.Encode("BBBBBBBBBBBBBBB2"), records[0].Payload);       // the name was replaced
        return GameChain.Check(r.Footer!.ChainSalt, r.Footer.ChainLinks, records);
    }

    [Fact]
    public void ACopyOfAnIntactLocalGameHoldsItsChainAndAnAlteredOneNone()
    {
        Assert.Equal((ChainStatus.Intact, 1), (Shared(Chained(false)).Status, Shared(Chained(false)).Wave));
        Assert.Equal(ChainStatus.NotVerified, Shared(Chained(true)).Status);
    }

    [Fact]
    public void ACopyOfALongGameKeepsEveryRecord()
    {
        // More records than a writer's queue holds: a long game's end screen comes last.
        const int count = 100_005;
        var from = Temp();
        var w = new DemoWriter(from, Header);
        for (var i = 0; i < count; i++) { w.AddWaiting(new DemoRecord { Kind = DemoKind.Server, Tick = i, Tag = 2, Subject = 4, Payload = new byte[] { 1 } }); }
        w.Close(new DemoFooter());
        w.Wait(System.Threading.Timeout.InfiniteTimeSpan);
        var to = Temp();
        DemoShare.Copy(from, to, SharePlan.Of(Header, Names, ShareKeeps.Default), _ => null);
        using var r = DemoReader.Open(File.OpenRead(to));
        Assert.Equal(count, r.Records().Count());
        Assert.Equal((count, 0L), (r.Footer!.Records, r.Footer.Dropped));
    }

    [Fact]
    public void ANameInsideATextNoRewriteReachesIsCounted()
    {
        var from = Temp();
        var w = new DemoWriter(from, Header, background: false);
        w.Add(new DemoRecord { Kind = DemoKind.Server, Tick = 1, Tag = 2, Subject = 3, Payload = WholeStrings.Encode("gg Foe") });
        w.Close(new DemoFooter());
        var result = DemoShare.Copy(from, Temp(), SharePlan.Of(Header, Names, ShareKeeps.Default), _ => null);
        Assert.Equal(1, result.StillNamed);
    }

    [Fact]
    public void AGivenRewriteIsUsedBeforeTheByteSwap()
    {
        var from = Temp();
        var w = new DemoWriter(from, Header, background: false);
        w.Add(new DemoRecord { Kind = DemoKind.Server, Tick = 1, Tag = 2, Subject = 3, Payload = WholeStrings.Encode("gg Foe") });
        w.Close(new DemoFooter());
        var to = Temp();
        var result = DemoShare.Copy(from, to, SharePlan.Of(Header, Names, ShareKeeps.Default), _ => WholeStrings.Encode("gg Player 5"));
        Assert.Equal(0, result.StillNamed);
        using var r = DemoReader.Open(File.OpenRead(to));
        Assert.Equal("gg Player 5", Encoding.UTF8.GetString(r.Records().Single().Payload!.Skip(1).ToArray()));
    }

    private static readonly IReadOnlyList<KeyValuePair<string, string>> Swaps = new[]
    {
        new KeyValuePair<string, string>("CCCCCCCCCCCCCCC5", "0000000000000005"), new KeyValuePair<string, string>("Ace", "Player 5"),
    };

    [Fact]
    public void AWholeTextThatIsANameOrAnIdIsReplaced()
    {
        Assert.Equal("Player 5", ShareText.Swap("Ace", Swaps));
        Assert.Equal("0000000000000005", ShareText.Swap("CCCCCCCCCCCCCCC5", Swaps));
    }

    [Fact]
    public void ANameInsideATextIsReplacedWhereItStandsAlone()
    {
        Assert.Equal("|c(ff0000):Player 5|r chose Element; gg Player 5!", ShareText.Swap("|c(ff0000):Ace|r chose Element; gg Ace!", Swaps));
    }

    [Fact]
    public void ANameInsideAWordIsLeft()
    {
        Assert.Equal("Space Race", ShareText.Swap("Space Race", Swaps));
        Assert.Equal("Aces high", ShareText.Swap("Aces high", Swaps));
    }

    private static string Temp() => Path.Combine(Path.GetTempPath(), "proleak-share-" + Guid.NewGuid().ToString("N") + ".ltd2demo");
}
