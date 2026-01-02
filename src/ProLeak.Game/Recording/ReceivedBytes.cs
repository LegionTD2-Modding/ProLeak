using System;
using System.IO;
using ProLeak.Core.Drift;
using ProLeak.Core.Logging;

namespace ProLeak.Game.Recording;

/// <summary>
/// The payload of a received message as the server sent it. The recorder keeps these bytes: the
/// game reads some messages into other fields than it writes them from (a keyframe batch fills
/// <c>keyframesList</c> and writes <c>keyframes</c>), so a received message cannot be encoded
/// again.
/// </summary>
internal static class ReceivedBytes
{
    private const string TicketMessage = "AuthenticateSessionTicketMessage";

    /// <summary>
    /// The bytes left to read in the game's network reader, which is left where it was; null when
    /// the reader is not one ProLeak can read from (another netcode, or a stream it cannot seek).
    /// </summary>
    public static byte[]? Copy(object? readerWrapper)
    {
        if (readerWrapper == null) { return null; }
        var inner = Surface.Field(readerWrapper.GetType(), "wire.reader.inner")?.GetValue(readerWrapper);
        if (inner == null || Surface.Property(inner.GetType(), "wire.reader.stream")?.GetValue(inner) is not Stream stream || !stream.CanSeek) { return null; }
        var at = stream.Position;
        try
        {
            var bytes = new byte[stream.Length - at];
            var read = 0;
            while (read < bytes.Length)
            {
                var n = stream.Read(bytes, read, bytes.Length - read);
                if (n <= 0) { return null; }
                read += n;
            }
            return bytes;
        }
        finally { stream.Position = at; }
    }

    /// <summary>The bytes the game's network reader has not read yet; null when it cannot tell.</summary>
    public static long? Left(object? readerWrapper)
    {
        if (readerWrapper == null) { return null; }
        var inner = Surface.Field(readerWrapper.GetType(), "wire.reader.inner")?.GetValue(readerWrapper);
        if (inner == null || Surface.Property(inner.GetType(), "wire.reader.stream")?.GetValue(inner) is not Stream stream || !stream.CanSeek) { return null; }
        return stream.Length - stream.Position;
    }

    /// <summary>
    /// What the recorder stores for a message: a server message's bytes as received (null, and
    /// left out, without them); a client message as its own serializer writes it; the session
    /// ticket never.
    /// </summary>
    public static byte[]? ForRecording(CaptureSide side, string name, byte[]? received, Func<byte[]> encode)
    {
        if (side == CaptureSide.Server) { return received; }
        return name == TicketMessage ? Array.Empty<byte>() : encode();
    }
}
