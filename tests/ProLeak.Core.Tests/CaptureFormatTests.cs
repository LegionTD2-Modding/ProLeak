using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ProLeak.Core.Logging;
using Xunit;

namespace ProLeak.Core.Tests;

public class CaptureFormatTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "proleak-capture2-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_dir)) { Directory.Delete(_dir, true); }
    }

    private string NewPath() => Path.Combine(_dir, Guid.NewGuid().ToString("N") + ".jsonl");

    private static CaptureHeader Header() => new()
    {
        GameVersion = "26.10", Queue = "Custom", Slot = 1, SlotIds = new[] { "", "ABCDEF0123456789", "" },
        ProLeakVersion = "0.2.0", Local = false, BuilderTypes = new[] { "element_builder_unit_id", "forsaken_builder_unit_id" },
    };

    private static string Msg(long t, CaptureSide from, string name, string json = "{\"a\":1}") =>
        CaptureFormat.Message(t, frame: t / 16, tick: 1000 + t, from, tag: 2, subject: 74, name, json);

    private static CaptureReader Read(string path) => CaptureReader.Open(new StringReader(File.ReadAllText(path)));

    [Fact]
    public void AGameReadsBackWithItsHeaderLinesAndFooter()
    {
        var path = NewPath();
        var rec = new CaptureRecording(path, Header(), background: false);
        rec.Map("legiontd2");
        rec.Add(Msg(5, CaptureSide.Server, "MapMessage", "{\"mapName\":\"legiontd2\"}"));
        rec.Add(Msg(9, CaptureSide.Client, "SendGameChatMessage", "{\"message\":\"-builder 3\"}"));
        rec.Wave(1);
        rec.Wave(3);
        rec.Wave(2);
        rec.Result("Victory");
        rec.Close();

        var r = Read(path);
        Assert.Equal((2, "26.10", "legiontd2", "Custom", 1), (r.Header.Format, r.Header.GameVersion, r.Header.Map, r.Header.Queue, r.Header.Slot));
        Assert.Equal(new[] { "", "ABCDEF0123456789", "" }, r.Header.SlotIds);
        Assert.Equal("0.2.0", r.Header.ProLeakVersion);
        Assert.Equal(new[] { "element_builder_unit_id", "forsaken_builder_unit_id" }, r.Header.BuilderTypes);
        var lines = r.Lines().ToList();
        Assert.Equal(new[] { CaptureSide.Server, CaptureSide.Client }, lines.Select(l => l.From));
        Assert.Equal((9L, 0L, 1009L, 2, 74, "SendGameChatMessage"), (lines[1].T, lines[1].Frame, lines[1].Tick, lines[1].Tag, lines[1].Subject, lines[1].Name));
        Assert.Equal("-builder 3", lines[1].Message!["message"]);
        Assert.False(r.Cut);
        Assert.Equal(("Victory", 3, 0L), (r.Footer!.Result, r.Footer.Waves, r.Footer.Dropped));
    }

    [Fact]
    public void LinesBeforeTheMapWaitForTheHeader()
    {
        var path = NewPath();
        var rec = new CaptureRecording(path, Header(), background: false);
        rec.Add(Msg(1, CaptureSide.Server, "GameServerWelcomeMessage"));
        rec.Map("legiontd2");
        rec.Close();
        var r = Read(path);
        Assert.Equal("legiontd2", r.Header.Map);
        Assert.Equal("GameServerWelcomeMessage", Assert.Single(r.Lines()).Name);
    }

    [Fact]
    public void AGameWithoutAMapStillGetsItsHeaderAtTheEnd()
    {
        var path = NewPath();
        var rec = new CaptureRecording(path, Header(), background: false);
        rec.Add(Msg(1, CaptureSide.Server, "GameServerWelcomeMessage"));
        rec.Close();
        var r = Read(path);
        Assert.Equal("", r.Header.Map);
        Assert.Single(r.Lines());
        Assert.Equal("", r.Footer!.Result);
    }

    [Fact]
    public void TooManyLinesBeforeTheMapWriteTheHeaderWithoutIt()
    {
        var path = NewPath();
        var rec = new CaptureRecording(path, Header(), background: false);
        for (var i = 0; i < CaptureRecording.HeldLines + 5; i++) { rec.Add(Msg(i, CaptureSide.Server, "SyncTimeHeartbeatMessage")); }
        rec.Map("legiontd2");
        rec.Close();
        var r = Read(path);
        Assert.Equal("", r.Header.Map);
        Assert.Equal(CaptureRecording.HeldLines + 5, r.Lines().Count());
    }

    [Fact]
    public void DroppedLinesAreCountedInTheFooter()
    {
        var path = NewPath();
        var rec = new CaptureRecording(path, Header(), capacity: 4, background: false);
        rec.Map("legiontd2");                                   // the header takes one place
        for (var i = 0; i < 10; i++) { rec.Add(Msg(i, CaptureSide.Server, "UnitKeyframesBatchMessage")); }
        rec.Close();
        var r = Read(path);
        Assert.Equal(3, r.Lines().Count());
        Assert.Equal(7L, r.Footer!.Dropped);
    }

    [Fact]
    public void AFileWithoutItsFooterReadsAsCut()
    {
        var path = NewPath();
        var rec = new CaptureRecording(path, Header(), background: false);
        rec.Map("legiontd2");
        rec.Add(Msg(1, CaptureSide.Server, "MapMessage"));
        rec.Close();
        var text = File.ReadAllLines(path);
        var r = CaptureReader.Open(new StringReader(string.Join("\n", text.Take(text.Length - 1))));
        Assert.Single(r.Lines());
        Assert.True(r.Cut);
        Assert.Null(r.Footer);
    }

    [Fact]
    public void ALineThatIsNotJsonIsSkippedAndNamed()
    {
        var text = string.Join("\n",
            CaptureFormat.Header(Header()),
            Msg(1, CaptureSide.Server, "MapMessage"),
            "{\"t\":2,\"frame\":0,\"tick\":3,\"from\":\"server\",\"tag\":2,\"subj",
            Msg(3, CaptureSide.Client, "AckServerTimeMessage"),
            CaptureFormat.Footer(new CaptureFooter { Result = "", Waves = 0, Dropped = 0 }));
        var r = CaptureReader.Open(new StringReader(text));
        Assert.Equal(new[] { "MapMessage", "AckServerTimeMessage" }, r.Lines().Select(l => l.Name));
        Assert.Equal(new[] { 3 }, r.BadLines);
        Assert.False(r.Cut);
    }

    [Fact]
    public void AFileWithoutAFormat2HeaderIsRefused()
    {
        var v1 = "{\"t\":1,\"frame\":0,\"tag\":2,\"subject\":74,\"name\":\"MapMessage\",\"msg\":{}}";
        Assert.Contains("format 2", Assert.Throws<CaptureFormatException>(() => CaptureReader.Open(new StringReader(v1))).Message);
        Assert.Contains("empty", Assert.Throws<CaptureFormatException>(() => CaptureReader.Open(new StringReader(""))).Message);
        var v3 = CaptureFormat.Header(Header()).Replace("\"format\":2", "\"format\":3");
        Assert.Contains("format 3", Assert.Throws<CaptureFormatException>(() => CaptureReader.Open(new StringReader(v3))).Message);
    }

    [Fact]
    public void ALineAfterCloseIsIgnored()
    {
        var path = NewPath();
        var rec = new CaptureRecording(path, Header(), background: false);
        rec.Map("legiontd2");
        rec.Close();
        rec.Add(Msg(1, CaptureSide.Server, "MapMessage"));
        rec.Close();
        Assert.Empty(Read(path).Lines());
    }

    [Fact]
    public void TheMessageJsonIsKeptAsWritten()
    {
        var line = Msg(1, CaptureSide.Server, "ForceSyncUnitBatchMessage", "{\"units\":[{\"unit\":2,\"type\":\"crab_unit_id\"}]}");
        var r = CaptureReader.Open(new StringReader(CaptureFormat.Header(Header()) + "\n" + line));
        var units = Assert.IsAssignableFrom<IReadOnlyList<object?>>(r.Lines().Single().Message!["units"]);
        Assert.Equal("crab_unit_id", Assert.IsAssignableFrom<IReadOnlyDictionary<string, object?>>(units[0])["type"]);
    }
}

public class CaptureSessionTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "proleak-session-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_dir)) { Directory.Delete(_dir, true); }
    }

    private static string Line(string name) => CaptureFormat.Message(0, 0, 0, CaptureSide.Server, 2, 0, name, "{}");

    private static CaptureReader Read(string path) => CaptureReader.Open(new StringReader(File.ReadAllText(path)));

    [Fact]
    public void LinesOutsideAGameAreNotRecorded()
    {
        var s = new CaptureSession(background: false);
        s.Add(Line("MenuMessage"));
        Assert.Null(s.FilePath);
        var path = Path.Combine(_dir, "a.jsonl");
        s.Welcome(path, new CaptureHeader { GameVersion = "26.10" });
        s.Add(Line("GameServerWelcomeMessage"));
        s.End();
        s.Add(Line("AfterTheGameMessage"));
        Assert.Equal(new[] { "GameServerWelcomeMessage" }, Read(path).Lines().Select(l => l.Name));
    }

    [Fact]
    public void ANewWelcomeClosesTheLastGameWithItsFooter()
    {
        var s = new CaptureSession(background: false);
        var first = Path.Combine(_dir, "1.jsonl");
        var second = Path.Combine(_dir, "2.jsonl");
        s.Welcome(first, new CaptureHeader());
        s.Map("legiontd2");
        s.Wave(4);
        s.Result("Defeat");
        s.Welcome(second, new CaptureHeader());
        Assert.Equal(second, s.FilePath);
        s.Wave(1);
        s.End();
        var r = Read(first);
        r.Lines().ToList();
        Assert.Equal(("legiontd2", "Defeat", 4), (r.Header.Map, r.Footer!.Result, r.Footer.Waves));
        var r2 = Read(second);
        r2.Lines().ToList();
        Assert.Equal(("", 1), (r2.Footer!.Result, r2.Footer.Waves));
        Assert.Null(s.FilePath);
    }
}

public class AuthenticateSessionTicketMessage
{
    public string playFabId = "ABCDEF0123456789";
    public string sessionTicket = "TICKET-SECRET";
}

public class RenamedLogin
{
    public string ticket = "TICKET-SECRET";
}

public class MapMessage
{
    public string mapName = "legiontd2";
}

public class CaptureWithholdingTests
{
    [Fact]
    public void TheSessionTicketMessageIsWithheld()
    {
        var line = CaptureFormat.Message(1, 0, 0, CaptureSide.Client, 1, 3, new AuthenticateSessionTicketMessage());
        Assert.DoesNotContain("TICKET-SECRET", line);
        var r = CaptureReader.Open(new StringReader(CaptureFormat.Header(new CaptureHeader()) + "\n" + line));
        var read = Assert.Single(r.Lines());
        Assert.Equal("AuthenticateSessionTicketMessage", read.Name);
        Assert.Empty(read.Message!);
    }

    [Fact]
    public void EveryClientHandshakeMessageIsWithheldWhateverItsName()
    {
        // The handshake tag carries the client's credentials; a renamed message stays withheld.
        var line = CaptureFormat.Message(1, 0, 0, CaptureSide.Client, 0, 3, new RenamedLogin());
        Assert.DoesNotContain("TICKET-SECRET", line);
    }

    [Fact]
    public void TheServersHandshakeMessagesAreWrittenWhole()
    {
        var line = CaptureFormat.Message(1, 0, 0, CaptureSide.Server, 0, 1, new MapMessage());
        Assert.Contains("legiontd2", line);
    }

    [Fact]
    public void OtherMessagesAreWrittenWhole()
    {
        var line = CaptureFormat.Message(1, 0, 0, CaptureSide.Server, 2, 74, new MapMessage());
        var r = CaptureReader.Open(new StringReader(CaptureFormat.Header(new CaptureHeader()) + "\n" + line));
        var read = Assert.Single(r.Lines());
        Assert.Equal(("MapMessage", "legiontd2"), (read.Name, read.Message!["mapName"]));
    }
}

public class CaptureGameEndTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "proleak-gameend-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_dir)) { Directory.Delete(_dir, true); }
    }

    private static string Line(string name) => CaptureFormat.Message(0, 0, 0, CaptureSide.Server, 2, 0, name, "{}");

    private List<string> Names(string path)
    {
        var r = CaptureReader.Open(new StringReader(File.ReadAllText(path)));
        var names = r.Lines().Select(l => l.Name).ToList();
        Assert.False(r.Cut);
        return names;
    }

    [Fact]
    public void QuittingEndsTheGameAfterTheQuitIsRecorded()
    {
        var s = new CaptureSession(background: false);
        var path = Path.Combine(_dir, "q.jsonl");
        s.Welcome(path, new CaptureHeader());
        s.Add("SyncTimeHeartbeatMessage", Line("SyncTimeHeartbeatMessage"));
        s.Add("VoluntarilyQuitMessage", Line("VoluntarilyQuitMessage"));
        s.Add("ClientLoginHandshakeMessage", Line("ClientLoginHandshakeMessage"));
        Assert.Null(s.FilePath);
        Assert.Equal(new[] { "SyncTimeHeartbeatMessage", "VoluntarilyQuitMessage" }, Names(path));
    }

    [Fact]
    public void ReachingTheLoginServerEndsTheGameBeforeItsLine()
    {
        var s = new CaptureSession(background: false);
        var path = Path.Combine(_dir, "l.jsonl");
        s.Welcome(path, new CaptureHeader());
        s.Add("SyncTimeHeartbeatMessage", Line("SyncTimeHeartbeatMessage"));
        s.Add("ClientConnectedToLoginMessage", Line("ClientConnectedToLoginMessage"));
        s.Add("RefreshChatRoomSubscribersMessage", Line("RefreshChatRoomSubscribersMessage"));
        Assert.Equal(new[] { "SyncTimeHeartbeatMessage" }, Names(path));
    }

    [Fact]
    public void OtherMessagesKeepTheGameOpen()
    {
        var s = new CaptureSession(background: false);
        var path = Path.Combine(_dir, "o.jsonl");
        s.Welcome(path, new CaptureHeader());
        s.Add("SendGameChatMessage", Line("SendGameChatMessage"));
        Assert.Equal(path, s.FilePath);
        s.End();
    }
}
