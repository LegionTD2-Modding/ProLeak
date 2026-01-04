using System;
using System.Collections.Generic;
using System.Linq;
using ProLeak.Core.Drift;
using ProLeak.Core.Recording;
using Xunit;

namespace ProLeak.Core.Tests;

public class ReplayCheckTests
{
    private const string Int = "aag.Natives.Lib.Networking.Common.INetworkReader::ReadInt32():System.Int32";
    private const string Str = "aag.Natives.Lib.Networking.Common.INetworkReader::ReadString():System.String";
    private const string Keyframes = "aag.Natives.Extensions::ReadUnitKeyframes(aag.Natives.Lib.Networking.Common.INetworkReader):X";
    private const string ManyIntsOk = "This recording can be replayed, but it cannot be assumed to be 100% matching the original game it recorded.";

    private static ReadStep S(string field, string reader = Int, string type = "System.Int32", string print = "r") =>
        new(reader, field, type, Array.Empty<long>(), null, print);

    private static MessageFormat F(string name, string print, params ReadStep[] read) => new(name, 2, 7, print, read, new Dictionary<string, string>());

    private static readonly IReadOnlyDictionary<string, string> Files = new Dictionary<string, string> { ["Natives.dll"] = "aa" };

    private static ReplayVerdict Check(MessageFormat recorded, MessageFormat? live, string version = "26.10a", IReadOnlyList<string>? broken = null,
        IReadOnlyDictionary<string, string>? files = null, bool footer = true, Func<string, SurfaceFile?>? history = null,
        Func<ReadStep, string?>? readerPrint = null)
    {
        var header = new DemoHeader { GameVersion = version, GameFiles = files ?? Files };
        var foot = footer ? new DemoFooter { Messages = new Dictionary<string, MessageFormat> { ["aag." + recorded.Name] = recorded }, Broken = broken ?? Array.Empty<string>() } : null;
        return ReplayCheck.Check(header, foot, new[] { (Convert.ToByte(2), Convert.ToUInt16(7)) }, history ?? (_ => null), "26.10b",
            new Dictionary<string, string> { ["Natives.dll"] = "bb" }, n => n == "aag." + recorded.Name ? live : null, readerPrint ?? (s => s.ReaderPrint));
    }

    [Fact]
    public void TheSameGamePlaysWithoutANotice()
    {
        var f = F("Wave", "p", S("n"));
        var v = ReplayCheck.Check(new DemoHeader { GameVersion = "26.10b", GameFiles = new Dictionary<string, string> { ["Natives.dll"] = "bb" } },
            new DemoFooter { Messages = new Dictionary<string, MessageFormat> { ["aag.Wave"] = f } }, new[] { (Convert.ToByte(2), Convert.ToUInt16(7)) },
            _ => null, "26.10b", new Dictionary<string, string> { ["Natives.dll"] = "bb" }, _ => f, s => s.ReaderPrint);
        Assert.Equal(ReplayKind.Same, v.Kind);
        Assert.Empty(v.Lines);
    }

    [Fact]
    public void AnUnchangedMessageOnAnotherVersionPlaysWithTheNotice()
    {
        var v = Check(F("Wave", "p", S("n")), F("Wave", "p", S("n")));
        Assert.Equal(ReplayKind.Translated, v.Kind);
        Assert.Equal(new[] { "The game version (26.10a) this was played on is not the version running (26.10b).", ManyIntsOk }, v.Lines);
        Assert.Empty(v.Translate);
    }

    [Fact]
    public void TheSameVersionWithOtherFilesSaysSo()
    {
        var v = Check(F("Wave", "p", S("n")), F("Wave", "p", S("n")), version: "26.10b");
        Assert.Equal("The game files differ from the ones this was played on.", v.Lines[0]);
        Assert.Equal(ReplayKind.Translated, v.Kind);
    }

    [Fact]
    public void ARemovedAnAddedAndAReorderedFieldAreConverted()
    {
        var v = Check(F("Wave", "old", S("a"), S("b"), S("gone")), F("Wave", "new", S("b"), S("a"), S("added")));
        Assert.Equal(ReplayKind.Translated, v.Kind);
        Assert.Equal(ManyIntsOk, v.Lines[1]);
        Assert.Equal("Converted: `Wave`.", v.Lines[2]);
        var t = v.Translate[(Convert.ToByte(2), Convert.ToUInt16(7))];
        Assert.Equal(("old", "new"), (t.Old.Print, t.Live.Print));
    }

    [Fact]
    public void AFieldThatChangedTypeIsRefused()
    {
        var v = Check(F("Wave", "old", S("a")), F("Wave", "new", S("a", Str, "System.String")));
        Assert.Equal(ReplayKind.Refused, v.Kind);
        Assert.Equal("This recording cannot be replayed because `Wave` changed in a way ProLeak cannot convert (`a` is now System.String).", v.Lines[1]);
    }

    [Fact]
    public void AComplexFormatThatChangedIsRefused()
    {
        var v = Check(F("Welcome", "old", S("a")), new MessageFormat("Welcome", 2, 7, "new", null, new Dictionary<string, string>()));
        Assert.Contains("(its format has branches or loops)", v.Lines[1]);
    }

    [Fact]
    public void AnElementReadDifferentlyIsRefused()
    {
        var v = Check(F("Batch", "old", S("k", Keyframes, "X", "e1")), F("Batch", "new", S("k", Keyframes, "X", "e2")));
        Assert.Contains("(`k` is read differently)", v.Lines[1]);
    }

    [Fact]
    public void ANewFieldWithoutADefaultIsRefused()
    {
        var v = Check(F("Batch", "old", S("a")), F("Batch", "new", S("a"), S("k", Keyframes, "X", "e1")));
        Assert.Contains("(`k` is new and has no default)", v.Lines[1]);
    }

    [Fact]
    public void ARemovedFieldThisGameCannotReadIsRefused()
    {
        var v = Check(F("Batch", "old", S("a"), S("k", Keyframes, "X", "e1")), F("Batch", "new", S("a")), readerPrint: s => s.Reader == Keyframes ? null : s.ReaderPrint);
        Assert.Contains("(`k` was removed and cannot be skipped)", v.Lines[1]);
    }

    [Fact]
    public void AMessageReadShortWhenRecordedIsRefusedEvenOnTheSameGame()
    {
        var f = F("Wave", "p", S("n"));
        var v = Check(f, f, broken: new[] { "Wave" });
        Assert.Equal(ReplayKind.Refused, v.Kind);
        Assert.Contains("`Wave` did not read back when it was recorded", v.Lines.Last());
        var own = ReplayCheck.Check(new DemoHeader { GameVersion = "26.10b" },
            new DemoFooter { Messages = new Dictionary<string, MessageFormat> { ["aag.Wave"] = f }, Broken = new[] { "Wave" } },
            new[] { (Convert.ToByte(2), Convert.ToUInt16(7)) }, _ => null, "26.10b", new Dictionary<string, string>(), _ => f, s => s.ReaderPrint);
        Assert.Equal(new[] { "This recording cannot be replayed because `Wave` did not read back when it was recorded." }, own.Lines);
    }

    [Fact]
    public void AMessageThatNoLongerExistsIsRefused()
    {
        Assert.Contains("`Wave` no longer exists in this game", Check(F("Wave", "p", S("n")), null).Lines[1]);
    }

    [Fact]
    public void WithoutFormatsTheVersionsSnapshotIsUsedOrTheRecordingIsRefused()
    {
        var f = F("Wave", "p", S("n"));
        var none = Check(f, f, footer: false);
        Assert.Equal("This recording cannot be replayed because there is no record of the message formats of game 26.10a.", none.Lines[1]);
        var snapshot = new SurfaceFile("26.10a", messages: new Dictionary<string, MessageFormat> { ["aag.Wave"] = f });
        Assert.Equal(ReplayKind.Translated, Check(f, f, footer: false, history: v => v == "26.10a" ? snapshot : null).Kind);
    }
}

public class ReplayAgainstTests
{
    [Fact]
    public void ARecordingIsCheckedAgainstAVersionsRecordedFormats()
    {
        var old = new MessageFormat("Wave", 2, 7, "old", new[] { new ReadStep("R::ReadInt32():System.Int32", "n", "System.Int32", Array.Empty<long>(), null, "r") },
            new Dictionary<string, string>());
        var now = new MessageFormat("Wave", 2, 7, "new", new[]
        {
            new ReadStep("R::ReadInt32():System.Int32", "n", "System.Int32", Array.Empty<long>(), null, "r"),
            new ReadStep("aag.Natives.Lib.Networking.Common.INetworkReader::ReadInt32():System.Int32", "m", "System.Int32", Array.Empty<long>(), null, "p"),
        }, new Dictionary<string, string>());
        var against = new SurfaceFile("26.10b", new Dictionary<string, string> { ["Natives.dll"] = "bb" },
            messages: new Dictionary<string, MessageFormat> { ["aag.Wave"] = now });
        var v = ReplayCheck.Against(new DemoHeader { GameVersion = "26.10a" }, new DemoFooter { Messages = new Dictionary<string, MessageFormat> { ["aag.Wave"] = old } },
            new[] { (Convert.ToByte(2), Convert.ToUInt16(7)) }, against);
        Assert.Equal(ReplayKind.Translated, v.Kind);
        Assert.Equal("Converted: `Wave`.", v.Lines.Last());
    }
}
