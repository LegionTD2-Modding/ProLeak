using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ProLeak.Core.Recording;
using Xunit;

namespace ProLeak.Core.Tests;

// A local game's recording carries a chain over its wave states and the client's messages: an
// intact file checks, an edited one fails from the wave edited, and a game without one is not verified.
public class GameChainTests
{
    private static DemoRecord Client(long tick, byte b) => new() { Kind = DemoKind.Client, Tick = tick, Tag = 2, Subject = 40, Payload = new[] { b } };

    private static DemoRecord Server(long tick) => new() { Kind = DemoKind.Server, Tick = tick, Tag = 2, Subject = 7, Payload = new byte[] { 9 } };

    private static DemoRecord State(long tick, int wave) => new() { Kind = DemoKind.WaveState, Tick = tick, Payload = new byte[] { 1, Convert.ToByte(wave), 0, 0, 0 } };

    // Two waves: a message in each, server messages around them, and one after the last state.
    private static List<DemoRecord> Game() => new()
    {
        Server(100), Client(200, 1), Server(300), State(400, 1), Client(500, 2), State(600, 2), Client(700, 3), Server(800),
    };

    private static (DemoFooter Footer, List<DemoRecord> Records) Written(IEnumerable<DemoRecord> records, GameChain? chain, Action<DemoWriter>? before = null)
    {
        var path = Path.Combine(Path.GetTempPath(), "proleak-chain-" + Guid.NewGuid().ToString("N") + ".ltd2demo");
        try
        {
            var w = new DemoWriter(path, new DemoHeader { Map = "legiontd2", Local = chain != null }, background: false, chain: chain);
            before?.Invoke(w);
            foreach (var r in records) { w.Add(r); }
            w.Close(new DemoFooter { Result = "Won", Waves = 2 });
            using var reader = DemoReader.Open(File.OpenRead(path));
            var back = reader.Records().ToList();
            return (reader.Footer!, back);
        }
        finally { File.Delete(path); }
    }

    private static ChainCheck Check(DemoFooter f, IEnumerable<DemoRecord> records) => GameChain.Check(f.ChainSalt, f.ChainLinks, records);

    [Fact]
    public void AnIntactRecordingChecksOverEveryWaveThatEnded()
    {
        var (footer, records) = Written(Game(), GameChain.Start());
        Assert.Equal(GameChain.SaltBytes, footer.ChainSalt!.Length);
        Assert.Equal(2, footer.ChainLinks.Count);
        Assert.Equal(DemoKind.WaveState, records[3].Kind);
        var check = Check(footer, records);
        Assert.Equal((ChainStatus.Intact, 2), (check.Status, check.Wave));
    }

    [Fact]
    public void AnEditedMessageOrStateFailsFromItsWave()
    {
        var (footer, records) = Written(Game(), GameChain.Start());
        var message = records.Select(r => r.Kind == DemoKind.Client && r.Tick == 500 ? Client(500, 99) : r).ToList();
        Assert.Equal((ChainStatus.Altered, 2), (Check(footer, message).Status, Check(footer, message).Wave));
        var state = records.Select(r => r.Kind == DemoKind.WaveState && r.Tick == 400 ? new DemoRecord { Kind = DemoKind.WaveState, Tick = 400, Payload = new byte[] { 1, 1, 0, 0, 1 } } : r).ToList();
        Assert.Equal((ChainStatus.Altered, 1), (Check(footer, state).Status, Check(footer, state).Wave));
        // A wave's state taken out, or the links cut short, no longer match either.
        Assert.Equal(ChainStatus.Altered, Check(footer, records.Where(r => r.Tick != 600)).Status);
        Assert.Equal(ChainStatus.Altered, GameChain.Check(footer.ChainSalt, footer.ChainLinks.Take(1).ToList(), records).Status);
        // What follows the last state (the game's unfinished wave) is outside the chain.
        Assert.Equal(ChainStatus.Intact, Check(footer, records.Where(r => r.Tick != 700)).Status);
    }

    [Fact]
    public void AGameWithoutAChainOrWithARecordLeftOutIsNotVerified()
    {
        var (official, records) = Written(Game(), null);
        Assert.Null(official.ChainSalt);
        Assert.Equal(ChainStatus.NotVerified, Check(official, records).Status);
        var (dropped, kept) = Written(Game(), GameChain.Start(), w => w.Drop());
        Assert.Null(dropped.ChainSalt);
        Assert.Equal(ChainStatus.NotVerified, Check(dropped, kept).Status);
    }

    [Fact]
    public void ALinkIsTheHashOfItsPartsEachWithItsLength()
    {
        var salt = new byte[GameChain.SaltBytes];
        // Moving a byte from the state into a message changes the link.
        var a = GameChain.Link(salt, new byte[] { 1, 2 }, new[] { new byte[] { 3 } });
        var b = GameChain.Link(salt, new byte[] { 1 }, new[] { new byte[] { 2, 3 } });
        Assert.NotEqual(a, b);
        Assert.Equal(32, a.Length);
        Assert.Equal(a, GameChain.Link(salt, new byte[] { 1, 2 }, new[] { new byte[] { 3 } }));
        Assert.Throws<ArgumentException>(() => new GameChain(new byte[5]));
    }
}
