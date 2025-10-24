using System;
using System.IO;
using System.Linq;
using System.Text;
using ProLeak.Core.Streaming;
using Xunit;

namespace ProLeak.Core.Tests;

public class WebSocketTests
{
    private const string Request =
        "GET /?token=abc HTTP/1.1\r\nHost: 127.0.0.1:47600\r\nUpgrade: websocket\r\nConnection: keep-alive, Upgrade\r\n" +
        "Sec-WebSocket-Key: dGhlIHNhbXBsZSBub25jZQ==\r\nSec-WebSocket-Version: 13\r\nOrigin: null\r\n\r\n";

    [Fact]
    public void AHandshakeReadsItsTokenKeyAndOrigin()
    {
        var (request, error) = Handshake.Parse(Request);
        Assert.Null(error);
        Assert.Equal("abc", request!.Token);
        Assert.Equal("dGhlIHNhbXBsZSBub25jZQ==", request.Key);
        Assert.Equal("null", request.Origin);
    }

    [Fact]
    public void TheAcceptKeyIsTheOneTheRfcGives() =>
        Assert.Contains("Sec-WebSocket-Accept: s3pPLMBiTxaQ9kYGzzhZRbK+xOo=\r\n", Handshake.Accept("dGhlIHNhbXBsZSBub25jZQ=="));

    [Theory]
    [InlineData("POST / HTTP/1.1\r\nUpgrade: websocket\r\nConnection: Upgrade\r\nSec-WebSocket-Key: a\r\nSec-WebSocket-Version: 13\r\n\r\n", "GET")]
    [InlineData("GET / HTTP/1.1\r\nConnection: Upgrade\r\nSec-WebSocket-Key: a\r\nSec-WebSocket-Version: 13\r\n\r\n", "websocket")]
    [InlineData("GET / HTTP/1.1\r\nUpgrade: websocket\r\nConnection: Upgrade\r\nSec-WebSocket-Version: 13\r\n\r\n", "key")]
    [InlineData("GET / HTTP/1.1\r\nUpgrade: websocket\r\nConnection: Upgrade\r\nSec-WebSocket-Key: a\r\nSec-WebSocket-Version: 8\r\n\r\n", "version")]
    public void ABadHandshakeIsRefused(string text, string reason)
    {
        var (request, error) = Handshake.Parse(text);
        Assert.Null(request);
        Assert.Contains(reason, error);
    }

    [Fact]
    public void TheTokenIsReadWhereverItSitsInTheQuery()
    {
        var (request, _) = Handshake.Parse(Request.Replace("/?token=abc", "/stream?x=1&token=a%62c"));
        Assert.Equal("abc", request!.Token);
        Assert.Null(Handshake.Parse(Request.Replace("/?token=abc", "/")).Request!.Token);
    }

    private static byte[] ClientFrame(byte opcode, byte[] payload, bool fin = true, bool masked = true)
    {
        var ms = new MemoryStream();
        ms.WriteByte(Convert.ToByte((fin ? 0x80 : 0) | opcode));
        var mask = masked ? 0x80 : 0;
        if (payload.Length < 126) { ms.WriteByte(Convert.ToByte(mask | payload.Length)); }
        else if (payload.Length <= 0xFFFF)
        {
            ms.WriteByte(Convert.ToByte(mask | 126));
            ms.WriteByte(Convert.ToByte(payload.Length >> 8));
            ms.WriteByte(Convert.ToByte(payload.Length & 0xFF));
        }
        else
        {
            ms.WriteByte(Convert.ToByte(mask | 127));
            for (var i = 7; i >= 0; i--) { ms.WriteByte(Convert.ToByte((Convert.ToInt64(payload.Length) >> (8 * i)) & 0xFF)); }
        }
        var key = new byte[] { 1, 2, 3, 4 };
        if (masked) { ms.Write(key, 0, 4); }
        ms.Write(payload.Select((b, i) => masked ? Convert.ToByte(b ^ key[i % 4]) : b).ToArray(), 0, payload.Length);
        ms.Position = 0;
        return ms.ToArray();
    }

    [Theory]
    [InlineData(5)]
    [InlineData(200)]
    [InlineData(70000)]
    public void MaskedTextFramesOfEveryLengthClassRead(int length)
    {
        var text = new string('x', length);
        var (frame, error) = Frames.Read(new MemoryStream(ClientFrame(1, Encoding.UTF8.GetBytes(text))), 100_000);
        Assert.Null(error);
        Assert.Equal(Opcode.Text, frame!.Opcode);
        Assert.Equal(text, frame.Text);
    }

    [Fact]
    public void ServerFramesRoundTripTheLengthClasses()
    {
        foreach (var length in new[] { 5, 200, 70000 })
        {
            var bytes = Frames.Text(new string('y', length));
            Assert.Equal(0x81, bytes[0]);
            Assert.Equal(0, bytes[1] & 0x80);                       // servers never mask
            var payloadStart = length < 126 ? 2 : length <= 0xFFFF ? 4 : 10;
            Assert.Equal(payloadStart + length, bytes.Length);
        }
    }

    [Theory]
    [InlineData(1, true, false, 10, "masked")]
    [InlineData(1, false, true, 10, "fragment")]
    [InlineData(0, true, true, 10, "fragment")]
    [InlineData(2, true, true, 10, "binary")]
    [InlineData(1, true, true, 2000, "larger")]
    public void BadClientFramesAreRefused(byte opcode, bool fin, bool masked, int length, string reason)
    {
        var (frame, error) = Frames.Read(new MemoryStream(ClientFrame(opcode, new byte[length], fin, masked)), 1000);
        Assert.Null(frame);
        Assert.Contains(reason, error);
    }

    [Fact]
    public void ControlFramesRead()
    {
        Assert.Equal(Opcode.Ping, Frames.Read(new MemoryStream(ClientFrame(9, new byte[] { 7 })), 1000).Frame!.Opcode);
        Assert.Equal(Opcode.Close, Frames.Read(new MemoryStream(ClientFrame(8, Array.Empty<byte>())), 1000).Frame!.Opcode);
        Assert.Equal(new byte[] { 0x8A, 1, 7 }, Frames.Control(Opcode.Pong, new byte[] { 7 }));
    }

    [Fact]
    public void TheEndOfTheStreamIsNoFrameAndNoError()
    {
        var (frame, error) = Frames.Read(new MemoryStream(new byte[] { 0x81 }), 1000);
        Assert.Null(frame);
        Assert.Equal(Frames.Closed, error);
    }
}
