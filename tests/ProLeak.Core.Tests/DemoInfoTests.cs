using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ProLeak.Core.Recording;
using Xunit;

namespace ProLeak.Core.Tests;

public class DemoInfoTests
{
    [Fact]
    public void TheSummaryNamesMessagesAndSaysWhenAFileIsCut()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".ltd2demo");
        var w = new DemoWriter(path, new DemoHeader { Map = "legiontd2", GameVersion = "26.10" }, background: false);
        w.Add(new DemoRecord { Kind = DemoKind.Server, Tick = 0, Tag = 2, Subject = 5, Payload = new byte[100] });
        w.Add(new DemoRecord { Kind = DemoKind.Server, Tick = 60000, Tag = 2, Subject = 5, Payload = new byte[100] });
        w.Close(new DemoFooter { Result = "Won", Waves = 1 });
        var names = new Dictionary<(int, int), string> { [(2, 5)] = "SetWaveNumberMessage" };
        using (var r = DemoReader.Open(File.OpenRead(path)))
        {
            var text = DemoSummary.Of(r, names, new FileInfo(path).Length);
            Assert.Contains("map legiontd2", text);
            Assert.Contains("SetWaveNumberMessage 2 records, 200 bytes", text);
            Assert.Contains("result Won, waves 1", text);
            Assert.Contains("checksum ok", text);
            Assert.Contains("not verified", text);
        }
        var bytes = File.ReadAllBytes(path);
        using (var cut = DemoReader.Open(new MemoryStream(bytes.Take(bytes.Length - 30).ToArray())))
        {
            Assert.Contains("cut", DemoSummary.Of(cut, names, bytes.Length - 30));
        }
    }

    [Fact]
    public void TheSummarySaysWhetherALocalGamesChainHolds()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".ltd2demo");
        var w = new DemoWriter(path, new DemoHeader { Map = "legiontd2", Local = true }, background: false, chain: GameChain.Start());
        w.Add(new DemoRecord { Kind = DemoKind.Client, Tick = 10, Tag = 2, Subject = 40, Payload = new byte[] { 1 } });
        w.Add(new DemoRecord { Kind = DemoKind.WaveState, Tick = 20, Payload = new byte[] { 1, 1, 0, 0, 0 } });
        w.Close(new DemoFooter { Result = "Won", Waves = 1 });
        using var r = DemoReader.Open(File.OpenRead(path));
        var text = DemoSummary.Of(r, new Dictionary<(int, int), string>(), new FileInfo(path).Length);
        Assert.Contains("chain intact over 1 wave", text);
        Assert.Contains("wave states 1", text);
        File.Delete(path);
    }
}
