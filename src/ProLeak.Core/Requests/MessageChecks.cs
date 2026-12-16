using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using ProLeak.Core.Curated;
using ProLeak.Core.Events;
using ProLeak.Core.World;

namespace ProLeak.Core.Requests;

/// <summary>
/// The checks of edited messages to other players: pings, emotes, signals and chat. Each keeps an
/// edit to what the client's own ping wheel, emote wheel, HUD buttons and chat box can send.
/// </summary>
public static class MessageChecks
{
    public static readonly RequestCheckFactory Ping = (ev, m) => new PingCheck(ev, m);
    public static readonly RequestCheckFactory Emote = (ev, m) => new EmoteCheck(ev, m);
    public static readonly RequestCheckFactory Signal = (ev, m) => new SignalCheck(ev, m);
    public static readonly RequestCheckFactory GameChat = (ev, m) => new ChatCheck(ev, m);
    public static readonly RequestCheckFactory RoomChat = (ev, m) => new ChatCheck(ev, m);

    // game-sources client: Pings, PingWheel
    // events: ping.sending
    private static readonly string[] PingKinds = { "regular", "question" };

    // game-sources hud: chat-views.js
    // events: chat.send
    private const int ChatLength = 300;

    /// <summary>An edited signal item, kept for the check that rewrites the whole signal.</summary>
    public static void IntendSignal(IEventPayload message, string field, object? value)
    {
        if (message is not RequestView view) { throw new InvalidOperationException($"signal {field} is written through its check"); }
        view.Intend(field, value);
    }

    /// <summary>A map point's coordinate, read from the message's point.</summary>
    public static float Coord(IEventPayload m, string axis) =>
        m.Get("point") is IDictionary<string, object?> p && p.TryGetValue(axis, out var v) && v != null
            ? Convert.ToSingle(v, CultureInfo.InvariantCulture) : 0f;

    /// <summary>The message's point with one coordinate moved.</summary>
    public static Dictionary<string, object?> Moved(IEventPayload m, string axis, object? value) => new(StringComparer.Ordinal)
    {
        ["x"] = axis == "x" ? Convert.ToSingle(value, CultureInfo.InvariantCulture) : Coord(m, "x"),
        ["z"] = axis == "z" ? Convert.ToSingle(value, CultureInfo.InvariantCulture) : Coord(m, "z"),
    };

    private static string Number(float f) => f.ToString(CultureInfo.InvariantCulture);

    // events: ping.sending
    private sealed class PingCheck : RequestCheck
    {
        public PingCheck(string ev, IEventPayload message) : base(ev, message, RequestFacts.Current) { }

        protected override string? Refusal(RequestView after)
        {
            if (!PingKinds.Contains(GameIds.Snake(PurchaseChecks.Text(after, "pingType"))))
            {
                return "the client sends only regular and question pings";
            }
            var (x, z) = (Coord(after, "x"), Coord(after, "z"));
            var finite = !float.IsNaN(x) && !float.IsInfinity(x) && !float.IsNaN(z) && !float.IsInfinity(z);
            return finite && Facts.OnMap(x, z) ? null : $"({Number(x)}, {Number(z)}) is off the map";
        }
    }

    // game-sources client: PingWheel, HudSounds, HudOptions
    // events: emote.sending
    private sealed class EmoteCheck : RequestCheck
    {
        public EmoteCheck(string ev, IEventPayload message) : base(ev, message, RequestFacts.Current) { }

        private bool Offered(RequestView after, out int index)
        {
            index = PurchaseChecks.Id(after, "emoteIndex");
            return Facts.EmotesOffered().Contains(index);
        }

        protected override void Dependants(RequestView after, string field)
        {
            if (Offered(after, out var index)) { after.Set("animationType", Facts.EmoteAnimation(index)); }
        }

        protected override string? Refusal(RequestView after) =>
            Offered(after, out var index) ? null : $"emote {index} is not on this player's wheel";
    }

    // game-sources client: HudActions, HudApi
    // events: signal.sending
    private sealed class SignalCheck : RequestCheck
    {
        private string? _refusal;

        public SignalCheck(string ev, IEventPayload message) : base(ev, message, RequestFacts.Current) { }

        // The whole signal is rewritten as the HUD's button for the new item would send it.
        protected override void Dependants(RequestView after, string field)
        {
            _refusal = null;
            if (!after.Intended(field, out var value)) { return; }
            var id = Convert.ToString(value, CultureInfo.InvariantCulture) ?? "";
            if (Facts.HudSignal(field == "research" ? "researches" : "units", id) is { } signal)
            {
                after.Set("message", Curated.Signal.Render(signal.Key, signal.Args));
            }
            else { _refusal = $"the HUD shows no button for {id}"; }
        }

        protected override string? Refusal(RequestView after) => _refusal;
    }

    // game-sources client: ChatInGame, ChatMessageSending, BannedWords
    // game-sources hud: chat-views.js
    // events: chat.send
    private sealed class ChatCheck : RequestCheck
    {
        public ChatCheck(string ev, IEventPayload message) : base(ev, message, RequestFacts.Current) { }

        // The client drops lone surrogates before it sends a line.
        protected override void Dependants(RequestView after, string field)
        {
            if (field == "text") { after.Set("message", Regex.Replace(PurchaseChecks.Text(after, "message"), "\\p{Cs}", "")); }
        }

        protected override string? Refusal(RequestView after)
        {
            var text = PurchaseChecks.Text(after, "message");
            if (text.Length == 0) { return "empty text is never sent"; }
            if (text.Length > ChatLength) { return $"longer than the {ChatLength} characters the chat box takes"; }
            return Facts.ChatFiltered(text) == text ? null : "the game's word filter would hold it back";
        }
    }
}
