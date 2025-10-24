using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace ProLeak.Core.Streaming;

/// <summary>What a client asked for in its opening request.</summary>
public sealed class HandshakeRequest
{
    public HandshakeRequest(string key, string? token, string? origin)
    {
        Key = key;
        Token = token;
        Origin = origin;
    }

    public string Key { get; }
    /// <summary>The <c>token</c> query parameter, or null.</summary>
    public string? Token { get; }
    /// <summary>The Origin header (browsers send it), or null.</summary>
    public string? Origin { get; }
}

/// <summary>The HTTP upgrade that opens a WebSocket (RFC 6455 section 4).</summary>
public static class Handshake
{
    private const string Guid = "258EAFA5-E914-47DA-95CA-C5AB0DC85B11";

    /// <summary>Largest request read before giving up on it.</summary>
    public const int MaxRequestBytes = 8192;

    /// <summary>The request, or why it is not a WebSocket upgrade ProLeak takes.</summary>
    public static (HandshakeRequest? Request, string? Error) Parse(string text)
    {
        var lines = text.Split(new[] { "\r\n" }, StringSplitOptions.None);
        var start = lines[0].Split(' ');
        if (start.Length != 3 || start[0] != "GET" || !start[2].StartsWith("HTTP/1.1", StringComparison.Ordinal))
        {
            return (null, "expected a GET request over HTTP/1.1");
        }
        var headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var line in lines.Skip(1).TakeWhile(l => l.Length > 0))
        {
            var colon = line.IndexOf(':');
            if (colon > 0) { headers[line.Substring(0, colon).Trim()] = line.Substring(colon + 1).Trim(); }
        }
        string Header(string name) => headers.TryGetValue(name, out var v) ? v : "";
        if (!Header("Upgrade").Equals("websocket", StringComparison.OrdinalIgnoreCase) ||
            !Header("Connection").Split(',').Any(t => t.Trim().Equals("Upgrade", StringComparison.OrdinalIgnoreCase)))
        {
            return (null, "not a websocket upgrade");
        }
        var key = Header("Sec-WebSocket-Key");
        if (key.Length == 0) { return (null, "no websocket key (Sec-WebSocket-Key)"); }
        if (Header("Sec-WebSocket-Version") != "13") { return (null, "only websocket version 13 is supported"); }
        return (new HandshakeRequest(key, Query(start[1], "token"), headers.TryGetValue("Origin", out var origin) ? origin : null), null);
    }

    private static string? Query(string target, string name)
    {
        var q = target.IndexOf('?');
        if (q < 0) { return null; }
        foreach (var pair in target.Substring(q + 1).Split('&'))
        {
            var eq = pair.IndexOf('=');
            var k = eq < 0 ? pair : pair.Substring(0, eq);
            if (k != name) { continue; }
            try
            {
                return Uri.UnescapeDataString(eq < 0 ? "" : pair.Substring(eq + 1));
            }
            catch (UriFormatException)
            {
                return null;
            }
        }
        return null;
    }

    /// <summary>The 101 response that completes the upgrade.</summary>
    public static string Accept(string key)
    {
        string accept;
        using (var sha = SHA1.Create())
        {
            accept = Convert.ToBase64String(sha.ComputeHash(Encoding.ASCII.GetBytes(key + Guid)));
        }
        return "HTTP/1.1 101 Switching Protocols\r\nUpgrade: websocket\r\nConnection: Upgrade\r\n" +
               $"Sec-WebSocket-Accept: {accept}\r\n\r\n";
    }

    /// <summary>A plain HTTP refusal, after which the connection closes.</summary>
    public static string Refuse(int status, string reason) =>
        $"HTTP/1.1 {status} {reason}\r\nContent-Length: 0\r\nConnection: close\r\n\r\n";
}

public enum Opcode
{
    Continuation = 0x0,
    Text = 0x1,
    Binary = 0x2,
    Close = 0x8,
    Ping = 0x9,
    Pong = 0xA,
}

/// <summary>One complete frame from a client.</summary>
public sealed class Frame
{
    public Frame(Opcode opcode, byte[] payload)
    {
        Opcode = opcode;
        Payload = payload;
    }

    public Opcode Opcode { get; }
    public byte[] Payload { get; }
    public string Text => Encoding.UTF8.GetString(Payload);
}

/// <summary>
/// WebSocket framing: what a server writes (unmasked, unfragmented) and what it accepts from a
/// client (masked, unfragmented text and control frames).
/// </summary>
public static class Frames
{
    /// <summary>The error <see cref="Read"/> gives when the connection ended.</summary>
    public const string Closed = "connection closed";

    public static byte[] Text(string text) => Build(Opcode.Text, Encoding.UTF8.GetBytes(text));

    public static byte[] Control(Opcode opcode, byte[] payload) => Build(opcode, payload.Length > 125 ? payload.Take(125).ToArray() : payload);

    private static byte[] Build(Opcode opcode, byte[] payload)
    {
        var header = new List<byte> { Convert.ToByte(0x80 | Convert.ToInt32(opcode)) };
        var length = payload.Length;
        if (length < 126) { header.Add(Convert.ToByte(length)); }
        else if (length <= 0xFFFF)
        {
            header.Add(126);
            header.Add(Convert.ToByte(length >> 8));
            header.Add(Convert.ToByte(length & 0xFF));
        }
        else
        {
            header.Add(127);
            for (var i = 7; i >= 0; i--) { header.Add(Convert.ToByte((Convert.ToInt64(length) >> (8 * i)) & 0xFF)); }
        }
        var frame = new byte[header.Count + length];
        header.CopyTo(frame);
        Array.Copy(payload, 0, frame, header.Count, length);
        return frame;
    }

    /// <summary>
    /// Reads one client frame. Refuses unmasked, fragmented or binary frames and payloads over
    /// <paramref name="maxPayload"/> bytes; returns <see cref="Closed"/> when the stream ends.
    /// </summary>
    public static (Frame? Frame, string? Error) Read(Stream input, int maxPayload)
    {
        var head = ReadExactly(input, 2);
        if (head == null) { return (null, Closed); }
        var fin = (head[0] & 0x80) != 0;
        var opcode = head[0] & 0x0F;
        var masked = (head[1] & 0x80) != 0;
        long length = head[1] & 0x7F;
        if (!fin || opcode == 0) { return (null, "fragmented frames are not supported"); }
        if (opcode == 2) { return (null, "binary frames are not supported"); }
        Opcode kind;
        switch (opcode)
        {
            case 1: kind = Opcode.Text; break;
            case 8: kind = Opcode.Close; break;
            case 9: kind = Opcode.Ping; break;
            case 10: kind = Opcode.Pong; break;
            default: return (null, $"unknown opcode {opcode}");
        }
        if (!masked) { return (null, "client frames must be masked"); }
        if (length == 126)
        {
            var ext = ReadExactly(input, 2);
            if (ext == null) { return (null, Closed); }
            length = (ext[0] << 8) | ext[1];
        }
        else if (length == 127)
        {
            var ext = ReadExactly(input, 8);
            if (ext == null) { return (null, Closed); }
            length = 0;
            foreach (var b in ext) { length = (length << 8) | b; }
        }
        if (length < 0 || length > maxPayload) { return (null, $"frame larger than {maxPayload} bytes"); }
        var mask = ReadExactly(input, 4);
        if (mask == null) { return (null, Closed); }
        var payload = ReadExactly(input, Convert.ToInt32(length));
        if (payload == null) { return (null, Closed); }
        for (var i = 0; i < payload.Length; i++) { payload[i] ^= mask[i % 4]; }
        return (new Frame(kind, payload), null);
    }

    private static byte[]? ReadExactly(Stream input, int count)
    {
        var buffer = new byte[count];
        var read = 0;
        while (read < count)
        {
            var n = input.Read(buffer, read, count - read);
            if (n <= 0) { return null; }
            read += n;
        }
        return buffer;
    }
}
