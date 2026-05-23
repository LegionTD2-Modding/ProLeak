using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ProLeak.Core.Recording;
using Xunit;

namespace ProLeak.Core.Tests;

public class RecordingSessionTests
{
    private static string TempFile() => Path.Combine(Path.GetTempPath(), "proleak-session-" + Guid.NewGuid().ToString("N") + ".ltd2demo");

    private static DemoRecord Msg(long tick, DemoKind kind = DemoKind.Server) =>
        new() { Kind = kind, Tick = tick, Tag = kind == DemoKind.Server ? Convert.ToByte(2) : Convert.ToByte(1), Subject = 4, Payload = new byte[] { 1 } };

    private static DemoReader Read(string path) => DemoReader.Open(new MemoryStream(File.ReadAllBytes(path)));

    [Fact]
    public void AGameRunsFromItsWelcomeToItsQuit()
    {
        var s = new RecordingSession(dev: false, background: false);
        var path = TempFile();
        s.Add("SomethingBefore", Msg(1));
        s.Welcome("game1", path, new DemoHeader { Queue = "Normal" });
        s.Add("A", Msg(10));
        s.Map("legiontd2");
        s.Wave(4);
        s.Result("Won");
        s.Add("VoluntarilyQuitMessage", Msg(20, DemoKind.Client));
        s.Add("After", Msg(30));
        Assert.Null(s.FilePath);
        using var r = Read(path);
        Assert.Equal(new long[] { 10, 20 }, r.Records().Select(x => x.Tick));
        Assert.Equal(("legiontd2", "Normal"), (r.Header.Map, r.Header.Queue));
        Assert.Equal(("Won", 4), (r.Footer!.Result, r.Footer.Waves));
    }

    [Fact]
    public void ALocalGameKeepsItsWaveStatesUnderAChainAndAnOfficialOneNone()
    {
        foreach (var local in new[] { true, false })
        {
            var s = new RecordingSession(dev: false, background: false);
            var path = TempFile();
            s.Welcome("game1s" + local, path, new DemoHeader { Local = local });
            s.Add("A", Msg(10, DemoKind.Client));
            s.WaveState(1, 20, new byte[] { 1, 1, 0, 0, 0 });
            s.Add("B", Msg(30));
            s.End();
            using var r = Read(path);
            var records = r.Records().ToList();
            Assert.Equal(local, records.Any(x => x.Kind == DemoKind.WaveState));
            var check = GameChain.Check(r.Footer!.ChainSalt, r.Footer.ChainLinks, records);
            Assert.Equal(local ? (ChainStatus.Intact, 1) : (ChainStatus.NotVerified, 0), (check.Status, check.Wave));
            Assert.Equal(local ? 1 : 0, r.Footer.Waves);
        }
    }

    [Fact]
    public void TheGamesCardIsWrittenWithItsEnd()
    {
        var s = new RecordingSession(dev: false, background: false);
        var path = TempFile();
        s.Welcome("game1c", path, new DemoHeader());
        s.Add("A", Msg(10));
        s.Card(new RecordingCard { Value = 925, WaveUnit = "kobra_unit_id" });
        s.End();
        using var r = Read(path);
        r.Records().ToList();
        Assert.Equal((925, "kobra_unit_id"), (r.Footer!.Card!.Value, r.Footer.Card.WaveUnit));
    }

    [Fact]
    public void ThePlayersRanksAreWrittenWithTheEnd()
    {
        var s = new RecordingSession(dev: false, background: false);
        var path = TempFile();
        s.Welcome("game1r", path, new DemoHeader());
        s.Add("A", Msg(10));
        s.Ranks(new[] { new RecordedRank(3, 1702, 1702, 1890, true) });
        s.End();
        using var r = Read(path);
        r.Records().ToList();
        Assert.Equal((3, 1890), (r.Footer!.Ranks.Single().Slot, r.Footer.Ranks.Single().PeakLastSeason!.Value));
    }

    [Fact]
    public void TheLoginServerEndsTheGameBeforeItsLine()
    {
        var s = new RecordingSession(dev: false, background: false);
        var path = TempFile();
        s.Welcome("game2", path, new DemoHeader());
        s.Add("A", Msg(10));
        s.Add("ClientConnectedToLoginMessage", Msg(11));
        using var r = Read(path);
        Assert.Equal(new long[] { 10 }, r.Records().Select(x => x.Tick));
    }

    [Fact]
    public void ANewWelcomeClosesTheLastGame()
    {
        var s = new RecordingSession(dev: false, background: false);
        var first = TempFile();
        var second = TempFile();
        s.Welcome("game3", first, new DemoHeader());
        s.Add("A", Msg(1));
        s.Welcome("game4", second, new DemoHeader());
        using var r = Read(first);
        r.Records().ToList();
        Assert.False(r.Cut);
        Assert.Equal(second, s.FilePath);
    }

    [Fact]
    public void TheSessionTicketIsNeverWritten()
    {
        foreach (var dev in new[] { false, true })
        {
            var s = new RecordingSession(dev, background: false);
            var path = TempFile();
            s.Welcome("game5", path, new DemoHeader());
            s.Add("AuthenticateSessionTicketMessage",
                new DemoRecord { Kind = DemoKind.Client, Tick = 5, Tag = 0, Subject = 3, Payload = System.Text.Encoding.UTF8.GetBytes("SECRET-TICKET") },
                () => "{\"name\":\"AuthenticateSessionTicketMessage\",\"msg\":{}}");
            s.End();
            Assert.DoesNotContain("SECRET-TICKET", System.Text.Encoding.UTF8.GetString(DeflateAll(path)));
            using var r = Read(path);
            Assert.Empty(r.Records());
        }
    }

    [Fact]
    public void DevModeAddsTheDecodedLineAfterEachMessage()
    {
        var s = new RecordingSession(dev: true, background: false);
        var path = TempFile();
        s.Welcome("game6", path, new DemoHeader());
        s.Add("A", Msg(10), () => "{\"name\":\"A\"}");
        s.End();
        using var r = Read(path);
        var back = r.Records().ToList();
        Assert.Equal(new[] { DemoKind.Server, DemoKind.Dev }, back.Select(x => x.Kind));
        Assert.Equal("{\"name\":\"A\"}", back[1].Dev);
    }

    [Fact]
    public void APlayerBuildNeverAsksForTheDecodedLine()
    {
        var s = new RecordingSession(dev: false, background: false);
        s.Welcome("game7", TempFile(), new DemoHeader());
        s.Add("A", Msg(10), () => throw new InvalidOperationException("decoded outside dev mode"));
        s.End();
    }

    [Fact]
    public void TheFileNameHasTheTimeAndTheGame()
    {
        Assert.Equal("20261014-213005-abc123.ltd2demo", RecordingSession.FileName(new DateTime(2026, 10, 14, 21, 30, 5), "abc123"));
    }

    [Fact]
    public void AReconnectToTheSameGameContinuesItsFile()
    {
        var s = new RecordingSession(dev: false, background: false);
        var path = TempFile();
        s.Welcome("g", path, new DemoHeader());
        s.Map("legiontd2");
        s.Add("A", Msg(10));
        // The connection drops and the client joins the same game again.
        s.Welcome("g", TempFile(), new DemoHeader());
        s.Add("B", Msg(20));
        Assert.Equal((path, "g"), (s.FilePath, s.GameId));
        s.End();
        Assert.Null(s.GameId);
        using var r = Read(path);
        Assert.Equal(new long[] { 10, 20 }, r.Records().Select(x => x.Tick));
        Assert.False(r.Cut);
    }

    [Fact]
    public void NoClientHandshakeMessageIsEverWritten()
    {
        // Whatever its name: the handshake tag is where the client's credentials travel.
        foreach (var dev in new[] { false, true })
        {
            var s = new RecordingSession(dev, background: false);
            var path = TempFile();
            s.Welcome("g", path, new DemoHeader());
            s.Add("SomeRenamedLoginMessage",
                new DemoRecord { Kind = DemoKind.Client, Tick = 5, Tag = 0, Subject = 42, Payload = System.Text.Encoding.UTF8.GetBytes("SECRET") },
                () => "{\"secret\":\"SECRET\"}");
            s.End();
            using var r = Read(path);
            Assert.Empty(r.Records());
        }
    }

    [Fact]
    public void TheServersHandshakeMessagesAreKept()
    {
        // The welcome is a handshake message from the server; playback needs it.
        var s = new RecordingSession(dev: false, background: false);
        var path = TempFile();
        s.Welcome("g", path, new DemoHeader());
        s.Add("GameServerWelcomeMessage", new DemoRecord { Kind = DemoKind.Server, Tick = 1, Tag = 0, Subject = 1, Payload = new byte[] { 1 } });
        s.End();
        using var r = Read(path);
        Assert.Single(r.Records());
    }

    // Every chunk's raw bytes, for searching the file's content.
    private static byte[] DeflateAll(string path)
    {
        using var r = Read(path);
        var all = new MemoryStream();
        var header = System.Text.Encoding.UTF8.GetBytes(DemoFormat.HeaderJson(r.Header));
        all.Write(header, 0, header.Length);
        foreach (var rec in r.Records())
        {
            var p = rec.Payload ?? System.Text.Encoding.UTF8.GetBytes(rec.Dev ?? "");
            all.Write(p, 0, p.Length);
        }
        return all.ToArray();
    }
}

// The player hears once the game is saved whole, or that it could not be.
public class RecordingSavedTests
{
    private static string TempFile() => Path.Combine(Path.GetTempPath(), "proleak-saved-" + Guid.NewGuid().ToString("N") + ".ltd2demo");

    private static DemoRecord Msg(long tick) => new() { Kind = DemoKind.Server, Tick = tick, Tag = 2, Subject = 4, Payload = new byte[] { 1 } };

    [Fact]
    public void AGameSavedWholeIsAnnouncedOnceWithItsFile()
    {
        var saved = new List<RecordingSaved>();
        var s = new RecordingSession(dev: false, background: true);
        s.Saved += saved.Add;
        var path = TempFile();
        s.Welcome("g", path, new DemoHeader());
        s.Map("legiontd2");
        s.Add("A", Msg(1));
        s.Wave(3);
        s.End();
        Assert.True(s.Wait(TimeSpan.FromSeconds(10)));
        var one = Assert.Single(saved);
        Assert.Equal((path, 1L, 3), (one.Path, one.Records, one.Waves));
        Assert.Null(one.Error);
    }

    [Fact]
    public void AGameThatCouldNotBeSavedSaysWhy()
    {
        var saved = new List<RecordingSaved>();
        var blocked = TempFile();
        Directory.CreateDirectory(blocked);
        var s = new RecordingSession(dev: false, background: false);
        s.Saved += saved.Add;
        s.Welcome("g", blocked, new DemoHeader());
        s.End();
        Assert.NotNull(Assert.Single(saved).Error);
    }
}
