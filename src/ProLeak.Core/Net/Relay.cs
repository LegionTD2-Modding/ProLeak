using System;
using System.Collections.Generic;
using System.Linq;
using ProLeak.Core.Text;

namespace ProLeak.Core.Net;

/// <summary>
/// The part of a client's stream a relay passes on: every message but the session ticket
/// (<c>AuthenticateSessionTicketMessage</c>), a credential that never leaves its computer. A
/// friend's ProLeak drops it and says hello instead; the host refuses a link that sends one.
/// </summary>
public sealed class RelayFilter
{
    private const string TicketName = "aag.Natives.Lib.Networking.Messages.AuthenticateSessionTicketMessage";
    private readonly DarkRiftFrames _frames = new();
    private readonly (byte Tag, ushort Subject) _ticket;

    public RelayFilter(IReadOnlyDictionary<string, (byte Tag, ushort Subject)> messages)
    {
        _ticket = messages.TryGetValue(TicketName, out var t) ? t : throw new ArgumentException("the message table has no session ticket");
    }

    /// <summary>The client's session ticket was held back (once each time it comes).</summary>
    public int TicketsHeld { get; private set; }

    /// <summary>Why the stream can no longer be passed on; null while it can.</summary>
    public string? Error => _frames.Error;

    /// <summary>
    /// The client's next bytes: what may go on, whole messages only. With <paramref name="sender"/>,
    /// each message's header names that connection and the server alone as its destination.
    /// </summary>
    public byte[] Pass(byte[] bytes, int count, ushort? sender = null)
    {
        _frames.Feed(bytes, count);
        var passed = new List<byte>();
        while (_frames.Next() is { } frame)
        {
            if (frame.Tag == _ticket.Tag && frame.Subject == _ticket.Subject)
            {
                TicketsHeld++;
                continue;
            }
            if (sender is { } from) { DarkRiftFrames.ToServer(frame.Bytes, from); }
            passed.AddRange(frame.Bytes);
        }
        return passed.ToArray();
    }
}

/// <summary>A message between a friend's ProLeak and the host's, on the relay's control channel.</summary>
public sealed class RelayMessage
{
    /// <summary>A mode's message (16 KB of data at most) with room for its envelope.</summary>
    public const int MostBytes = 20 * 1024;
    private const int MostData = 16384;
    public const string Hello = "hello";
    public const string Welcome = "welcome";
    public const string Refused = "refused";
    public const string Bye = "bye";
    /// <summary>The friend's game asked to sign in (its ticket stayed home): the host signs in its seat.</summary>
    public const string Auth = "auth";
    /// <summary>A friend's mode client tells the host's mode server (modes.tell).</summary>
    public const string Mode = "mode";
    /// <summary>The host's mode server tells a friend's mode client (game.tell).</summary>
    public const string Told = "told";

    private RelayMessage(string op, string playFabId, string name, string version, string reason, string message = "", string data = "")
    {
        Message = message;
        Data = data;
        Op = op;
        PlayFabId = playFabId;
        Name = name;
        Version = version;
        Reason = reason;
    }

    public string Op { get; }
    /// <summary>A hello's account (the friend's PlayFab id).</summary>
    public string PlayFabId { get; }
    /// <summary>A hello's display name.</summary>
    public string Name { get; }
    /// <summary>A hello's or a welcome's ProLeak version.</summary>
    public string Version { get; }
    /// <summary>Why a link was refused, or a bye's reason.</summary>
    public string Reason { get; }
    /// <summary>A mode message's name.</summary>
    public string Message { get; }
    /// <summary>A mode message's data, as JSON text.</summary>
    public string Data { get; }

    public static RelayMessage SayHello(string playFabId, string name, string version) => new(Hello, playFabId, name, version, "");
    public static RelayMessage SayWelcome(string version) => new(Welcome, "", "", version, "");
    public static RelayMessage Refuse(string reason) => new(Refused, "", "", "", reason);
    public static RelayMessage SayBye(string reason = "") => new(Bye, "", "", "", reason);
    public static RelayMessage SignIn() => new(Auth, "", "", "", "");
    public static RelayMessage TellHost(string message, string data) => new(Mode, "", "", "", "", message, data);
    public static RelayMessage TellFriend(string message, string data) => new(Told, "", "", "", "", message, data);

    public byte[] ToBytes() => System.Text.Encoding.UTF8.GetBytes(Json.Write(new Dictionary<string, object?>
    {
        ["op"] = Op, ["playfab"] = PlayFabId, ["name"] = Name, ["version"] = Version, ["reason"] = Reason, ["message"] = Message, ["data"] = Data,
    }));

    /// <summary>A control message, or null for anything that is not one (too long, not JSON, unknown).</summary>
    public static RelayMessage? Parse(byte[] bytes, int count)
    {
        if (count <= 0 || count > MostBytes) { return null; }
        object? root;
        try { root = JsonTree.Parse(System.Text.Encoding.UTF8.GetString(bytes, 0, count)); }
        catch (ArgumentException) { return null; }
        if (root is not IReadOnlyDictionary<string, object?> o) { return null; }
        string Str(string key) => JsonTree.Str(o, key) ?? "";
        var op = Str("op");
        if (op is not (Hello or Welcome or Refused or Bye or Auth or Mode or Told)) { return null; }
        var playFabId = Str("playfab");
        // A PlayFab id is 16 hex digits; a name and a reason are short text.
        if (op == Hello && (playFabId.Length != 16 || !playFabId.All(Uri.IsHexDigit))) { return null; }
        var name = Str("name");
        var reason = Str("reason");
        if (name.Length > 64 || reason.Length > 256 || Str("version").Length > 64) { return null; }
        var message = Str("message");
        var data = Str("data");
        if (op is Mode or Told && (message.Length is 0 or > 64 || data.Length > MostData)) { return null; }
        return new RelayMessage(op, playFabId, name, Str("version"), reason, message, data);
    }
}

/// <summary>
/// The host's door for friends: only Steam ids it invited, each to the seat (slot and account)
/// it holds. A friend's hello names their account. It must be the seat's.
/// </summary>
public sealed class RelayGate
{
    private readonly Dictionary<ulong, (int Slot, string PlayFabId)> _invited = new();

    /// <summary>A friend may come, to <paramref name="slot"/>, as <paramref name="playFabId"/>.</summary>
    public void Invite(ulong steamId, int slot, string playFabId) => _invited[steamId] = (slot, playFabId);

    public bool Invited(ulong steamId) => _invited.ContainsKey(steamId);

    /// <summary>
    /// A friend's hello: the seat they take, or why not (not invited, another account or
    /// another ProLeak version). A friend may say hello again: it is the same seat.
    /// </summary>
    public (int Slot, string? Refusal) Admit(ulong steamId, RelayMessage hello, string version)
    {
        if (hello.Op != RelayMessage.Hello) { return (0, "no hello"); }
        if (!_invited.TryGetValue(steamId, out var seat)) { return (0, "you were not invited to this game"); }
        if (!string.Equals(hello.PlayFabId, seat.PlayFabId, StringComparison.OrdinalIgnoreCase)) { return (0, "this game was set for another account"); }
        if (hello.Version != version) { return (0, $"the host plays ProLeak {version}, you play {hello.Version}"); }
        return (seat.Slot, null);
    }
}
