using ProLeak.Core.Logging;
using ProLeak.Game.Recording;
using Xunit;

namespace ProLeak.Game.Tests;

// The game reads a keyframe batch into keyframesList but writes it from keyframes, so a received
// batch cannot be re-encoded: the recorder keeps the bytes the server sent.
public class ReceivedBytesTests
{

    [Fact]
    public void AServerMessageIsRecordedAsReceivedAndAClientMessageAsSent()
    {
        var encoded = 0;
        byte[] Encode()
        {
            encoded++;
            return new byte[] { 9 };
        }
        Assert.Equal(new byte[] { 1, 2 }, ReceivedBytes.ForRecording(CaptureSide.Server, "UnitKeyframesBatchMessage", new byte[] { 1, 2 }, Encode));
        Assert.Equal(0, encoded);
        // Without the server's bytes the message is left out, never re-encoded.
        Assert.Null(ReceivedBytes.ForRecording(CaptureSide.Server, "UnitKeyframesBatchMessage", null, Encode));
        Assert.Equal(0, encoded);
        Assert.Equal(new byte[] { 9 }, ReceivedBytes.ForRecording(CaptureSide.Client, "SendChatMessage", null, Encode));
        Assert.Empty(ReceivedBytes.ForRecording(CaptureSide.Client, "AuthenticateSessionTicketMessage", null, Encode)!);
        Assert.Equal(1, encoded);
    }
}
