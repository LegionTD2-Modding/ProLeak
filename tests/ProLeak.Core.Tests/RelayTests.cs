using System;
using System.Collections.Generic;
using System.Linq;
using ProLeak.Core.Net;
using Xunit;

namespace ProLeak.Core.Tests;

// The relay between a friend's game and the host's server: the session ticket never crosses, and
// only invited friends take their own seats.
public class RelayTests
{
    private const string Friend = "0123456789ABCDEF";
    private const ulong FriendSteam = 76561198000000001;

    private static byte[] Frame(byte tag, ushort subject, params byte[] data)
    {
        var body = new List<byte> { 1, 7, 0, 0, 0, 0, tag };
        body.AddRange(BitConverter.GetBytes(subject));
        body.AddRange(data);
        return DarkRiftFrames.Marker.Concat(BitConverter.GetBytes(Convert.ToUInt32(body.Count))).Concat(body).ToArray();
    }

    [Fact]
    public void TheTicketIsHeldBackAndEveryOtherMessagePasses()
    {
        var filter = new RelayFilter(MessageTable.Embedded());
        var ticket = Frame(0, 3, 0xAA, 0xBB);
        var other = Frame(2, 40, 1);
        var stream = other.Concat(ticket).Concat(other).ToArray();
        var passed = filter.Pass(stream, stream.Length);
        Assert.Equal(other.Concat(other), passed);
        Assert.Equal(1, filter.TicketsHeld);
        Assert.Null(filter.Error);
    }

    [Fact]
    public void AStreamThatIsNotTheGamesPassesNothing()
    {
        var filter = new RelayFilter(MessageTable.Embedded());
        var junk = new byte[] { 0, 3, 0, 1, 2, 3, 4, 5, 6, 7 };
        Assert.Empty(filter.Pass(junk, junk.Length));
        Assert.NotNull(filter.Error);
    }

    [Fact]
    public void OnlyAnInvitedFriendTakesTheirSeatOnceWithTheirAccountAndVersion()
    {
        var gate = new RelayGate();
        var hello = RelayMessage.SayHello(Friend, "Friend", "1.0.0");
        Assert.Equal("you were not invited to this game", gate.Admit(FriendSteam, hello, "1.0.0").Refusal);
        gate.Invite(FriendSteam, 2, Friend);
        Assert.Contains("another account", gate.Admit(FriendSteam, RelayMessage.SayHello("FEDCBA9876543210", "x", "1.0.0"), "1.0.0").Refusal);
        Assert.Contains("ProLeak", gate.Admit(FriendSteam, RelayMessage.SayHello(Friend, "Friend", "0.9.0"), "1.0.0").Refusal);
        var admitted = gate.Admit(FriendSteam, hello, "1.0.0");
        Assert.Equal(2, admitted.Slot);
        Assert.Null(admitted.Refusal);
        Assert.Equal("you are already in this game", gate.Admit(FriendSteam, hello, "1.0.0").Refusal);
        gate.Left(FriendSteam);
        var back = gate.Admit(FriendSteam, hello, "1.0.0");                     // back to the same seat
        Assert.Equal((2, true), (back.Slot, back.Refusal == null));
    }

    [Fact]
    public void ControlMessagesReadBackAndAnythingElseIsNone()
    {
        var hello = RelayMessage.SayHello(Friend, "Friend", "1.0.0").ToBytes();
        var back = RelayMessage.Parse(hello, hello.Length)!;
        Assert.Equal((RelayMessage.Hello, Friend, "Friend", "1.0.0"), (back.Op, back.PlayFabId, back.Name, back.Version));
        Assert.Equal(RelayMessage.Refused, RelayMessage.Parse(RelayMessage.Refuse("no").ToBytes(), RelayMessage.Refuse("no").ToBytes().Length)!.Op);
        byte[] Text(string s) => System.Text.Encoding.UTF8.GetBytes(s);
        foreach (var bad in new[] { "not json", "{\"op\":\"launch\"}", "{\"op\":\"hello\",\"playfab\":\"short\"}", "[1]" })
        {
            Assert.Null(RelayMessage.Parse(Text(bad), Text(bad).Length));
        }
        var told = RelayMessage.TellFriend("king", "{\"unit\": 7}").ToBytes();
        Assert.Equal(("king", "{\"unit\": 7}"), (RelayMessage.Parse(told, told.Length)!.Message, RelayMessage.Parse(told, told.Length)!.Data));
        var nameless = RelayMessage.TellHost("", "{}").ToBytes();
        Assert.Null(RelayMessage.Parse(nameless, nameless.Length));
        var huge = new byte[RelayMessage.MostBytes + 1];
        Assert.Null(RelayMessage.Parse(huge, huge.Length));
    }
}
