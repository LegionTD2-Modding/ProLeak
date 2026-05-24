using System;
using System.Collections.Generic;
using System.Linq;
using ProLeak.Core.Net;
using Xunit;

namespace ProLeak.Core.Tests;

// The game's TCP stream cut into its messages, as a relay reads it.
public class DarkRiftFramesTests
{
    // A message as the game's TransmissionProtocol.EncodeMessage writes it.
    private static byte[] Frame(byte tag, ushort subject, params byte[] data)
    {
        var body = new List<byte> { 1, 7, 0, 0, 0, 0, tag };
        body.AddRange(BitConverter.GetBytes(subject));
        body.AddRange(data);
        var frame = new List<byte>(DarkRiftFrames.Marker);
        frame.AddRange(BitConverter.GetBytes(Convert.ToUInt32(body.Count)));
        frame.AddRange(body);
        return frame.ToArray();
    }

    [Fact]
    public void MessagesComeOutWholeHoweverTheBytesArrive()
    {
        var stream = Frame(2, 300, 9, 8, 7).Concat(Frame(0, 3)).Concat(Frame(1, 65000, 1)).ToArray();
        var frames = new DarkRiftFrames();
        var got = new List<DarkRiftFrame>();
        foreach (var b in stream)
        {
            frames.Feed(new[] { b }, 1);
            while (frames.Next() is { } f) { got.Add(f); }
        }
        Assert.Equal(new[] { (2, 300), (0, 3), (1, 65000) }, got.Select(f => (Convert.ToInt32(f.Tag), Convert.ToInt32(f.Subject))));
        Assert.Equal(new byte[] { 9, 8, 7 }, got[0].Data.ToArray());
        Assert.Equal(stream, got.SelectMany(f => f.Bytes));                      // passed on byte for byte
        Assert.Null(frames.Error);
    }

    [Fact]
    public void BytesThatAreNoMessageOrAMessageTooLargeEndTheStream()
    {
        var junk = new DarkRiftFrames();
        junk.Feed(new byte[] { 1, 2, 3, 4, 5, 6, 7, 8, 9 }, 9);
        Assert.Null(junk.Next());
        Assert.NotNull(junk.Error);
        var huge = new DarkRiftFrames();
        var head = DarkRiftFrames.Marker.Concat(BitConverter.GetBytes(Convert.ToUInt32(DarkRiftFrames.MostBytes + 1))).ToArray();
        huge.Feed(head, head.Length);
        Assert.Null(huge.Next());
        Assert.Contains("bytes", huge.Error);
        // Once unreadable, it stays so.
        var good = Frame(2, 1);
        huge.Feed(good, good.Length);
        Assert.Null(huge.Next());
    }
}
