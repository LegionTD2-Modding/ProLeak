using System;
using System.Collections.Generic;
using System.Text;

namespace ProLeak.Core.Net;

/// <summary>One message of the game's network stream, whole: its bytes as they travel, and its tag and subject.</summary>
public sealed class DarkRiftFrame
{
    public DarkRiftFrame(byte[] bytes, byte tag, ushort subject)
    {
        Bytes = bytes;
        Tag = tag;
        Subject = subject;
    }

    /// <summary>The frame as it travels: its pre-header, header and data.</summary>
    public byte[] Bytes { get; }
    public byte Tag { get; }
    public ushort Subject { get; }

    /// <summary>The message's own data, after its header.</summary>
    public ArraySegment<byte> Data => new(Bytes, DarkRiftFrames.DataOffset, Bytes.Length - DarkRiftFrames.DataOffset);
}

/// <summary>
/// Cuts the game's TCP stream (DarkRift 1, after the server's handshake) into its messages: each
/// is the marker <c>LTD2</c>, a little-endian length, then a header of version, sender (2 bytes),
/// distribution, destination (2), tag and subject (2), then the data. Anything else, or a message
/// over <see cref="MostBytes"/>, ends the stream: a relay never passes on bytes it cannot read.
/// </summary>
public sealed class DarkRiftFrames
{
    public static readonly byte[] Marker = Encoding.ASCII.GetBytes("LTD2");
    /// <summary>The marker and the length.</summary>
    public const int PreHeader = 8;
    private const int Header = 9;
    public const int DataOffset = PreHeader + Header;
    private const int TagOffset = PreHeader + 6;
    private const int SubjectOffset = PreHeader + 7;
    /// <summary>The largest message passed on; the game's own stay well under it.</summary>
    public const int MostBytes = 1 << 20;

    private const int SenderOffset = PreHeader + 1;
    private const int DistributionOffset = PreHeader + 3;
    private const int DestinationOffset = PreHeader + 4;
    // DarkRift 1's DistributionType.Server: the server reads the message and forwards it to no one.
    private const byte ToServerOnly = 1;

    private readonly List<byte> _buffer = new();

    /// <summary>Rewrites a whole message's header: from <paramref name="sender"/>, for the server alone.</summary>
    public static void ToServer(byte[] frame, ushort sender)
    {
        frame[SenderOffset] = Convert.ToByte(sender & 0xFF);
        frame[SenderOffset + 1] = Convert.ToByte(sender >> 8);
        frame[DistributionOffset] = ToServerOnly;
        frame[DestinationOffset] = 0;
        frame[DestinationOffset + 1] = 0;
    }

    /// <summary>Why the stream stopped being readable; null while it reads.</summary>
    public string? Error { get; private set; }

    /// <summary>Bytes of the stream, in order.</summary>
    public void Feed(byte[] bytes, int count)
    {
        if (Error != null) { return; }
        for (var i = 0; i < count; i++) { _buffer.Add(bytes[i]); }
    }

    /// <summary>The next whole message, or null when more bytes are needed or the stream is unreadable (<see cref="Error"/>).</summary>
    public DarkRiftFrame? Next()
    {
        if (Error != null || _buffer.Count < PreHeader) { return null; }
        for (var i = 0; i < Marker.Length; i++)
        {
            if (_buffer[i] != Marker[i])
            {
                Error = "the stream is not the game's messages";
                return null;
            }
        }
        var length = Convert.ToInt64(_buffer[4]) | Convert.ToInt64(_buffer[5]) << 8 | Convert.ToInt64(_buffer[6]) << 16 | Convert.ToInt64(_buffer[7]) << 24;
        if (length < Header || length > MostBytes)
        {
            Error = $"a message of {length} bytes";
            return null;
        }
        var total = PreHeader + Convert.ToInt32(length);
        if (_buffer.Count < total) { return null; }
        var bytes = _buffer.GetRange(0, total).ToArray();
        _buffer.RemoveRange(0, total);
        return new DarkRiftFrame(bytes, bytes[TagOffset], Convert.ToUInt16(bytes[SubjectOffset] | bytes[SubjectOffset + 1] << 8));
    }
}
