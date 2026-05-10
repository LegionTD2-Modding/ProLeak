using System;
using System.IO;
using System.Linq;
using ProLeak.Core.Recording;
using Xunit;

namespace ProLeak.Core.Tests;

public class DemoFormatTests
{
    [Theory]
    [InlineData(0UL, 1)]
    [InlineData(127UL, 1)]
    [InlineData(128UL, 2)]
    [InlineData(ulong.MaxValue, 10)]
    public void AnUnsignedVarintRoundTripsInItsLength(ulong value, int bytes)
    {
        var s = new MemoryStream();
        Varint.Write(s, value);
        Assert.Equal(bytes, s.Length);
        s.Position = 0;
        Assert.Equal(value, Varint.Read(s));
    }

    [Theory]
    [InlineData(0L)]
    [InlineData(-1L)]
    [InlineData(63L)]
    [InlineData(-64L)]
    [InlineData(long.MinValue)]
    [InlineData(long.MaxValue)]
    public void ASignedVarintRoundTrips(long value)
    {
        var s = new MemoryStream();
        Varint.WriteSigned(s, value);
        s.Position = 0;
        Assert.Equal(value, Varint.ReadSigned(s));
    }

    [Fact]
    public void ACutVarintIsAnEndOfStream()
    {
        Assert.Throws<EndOfStreamException>(() => Varint.Read(new MemoryStream(new byte[] { 0x80 })));
    }

    [Fact]
    public void AVarintPastTenBytesIsRefused()
    {
        var bytes = Enumerable.Repeat<byte>(0x80, 11).ToArray();
        Assert.Throws<InvalidDataException>(() => Varint.Read(new MemoryStream(bytes)));
    }

    [Fact]
    public void TheCrcIsTheIeeeOne()
    {
        // The standard check value of CRC-32/ISO-HDLC.
        Assert.Equal(0xCBF43926u, Crc32.Of(System.Text.Encoding.ASCII.GetBytes("123456789")));
    }

    [Fact]
    public void TheHeaderRoundTripsThroughItsJson()
    {
        var h = new DemoHeader
        {
            GameVersion = "26.10", ProLeakVersion = "0.5.0", Map = "legiontd2_2v2", Queue = "Normal", Slot = 2,
            SlotIds = new[] { "_closed", "A", "B" }, Local = true, Dev = true, BuilderTypes = new[] { "x_unit_id" }, Seed = 7,
        };
        var back = DemoFormat.ParseHeader(DemoFormat.HeaderJson(h));
        Assert.Equal((1, "26.10", "0.5.0", "legiontd2_2v2", "Normal", 2, true, true, 7L),
            (back.Format, back.GameVersion, back.ProLeakVersion, back.Map, back.Queue, back.Slot, back.Local, back.Dev, back.Seed));
        Assert.Equal(h.SlotIds, back.SlotIds);
        Assert.Equal(h.BuilderTypes, back.BuilderTypes);
    }

    [Fact]
    public void AnOfficialGameHasNoSeed()
    {
        Assert.Null(DemoFormat.ParseHeader(DemoFormat.HeaderJson(new DemoHeader())).Seed);
    }

    [Fact]
    public void TheFooterRoundTrips()
    {
        var f = DemoFormat.ParseFooter(DemoFormat.FooterJson(new DemoFooter { Result = "Lost", Waves = 21, Records = 1234, Dropped = 2 }));
        Assert.Equal(("Lost", 21, 1234L, 2L), (f.Result, f.Waves, f.Records, f.Dropped));
    }

    [Fact]
    public void TheFooterKeepsEachPlayersRatingsAsTheLoadingScreenHadThem()
    {
        var ranks = new[]
        {
            new RecordedRank(1, elo: 1834, rating: 1834, peakLastSeason: 2012, showRanks: true),
            new RecordedRank(5, elo: null, rating: 1200, peakLastSeason: null, showRanks: false),
        };
        var back = DemoFormat.ParseFooter(DemoFormat.FooterJson(new DemoFooter { Result = "Won", Ranks = ranks })).Ranks;
        var expected = new (int, int?, int?, int?, bool?)[] { (1, 1834, 1834, 2012, true), (5, null, 1200, null, false) };
        Assert.Equal(expected, back.Select(r => (r.Slot, r.Elo, r.Rating, r.PeakLastSeason, r.ShowRanks)));
    }

    [Fact]
    public void AnOlderRecordingKnowsNoRanks() =>
        Assert.Empty(DemoFormat.ParseFooter("{\"result\":\"Won\",\"waves\":3}").Ranks);
}

