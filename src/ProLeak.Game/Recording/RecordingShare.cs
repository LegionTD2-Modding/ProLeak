using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using ProLeak.Core.Net;
using aag.Natives.Lib.Networking.Messages;
using ProLeak.Core.Recording;

namespace ProLeak.Game.Recording;

/// <summary>
/// A copy of a recording for others (<see cref="DemoShare"/>): the players' names are read from
/// the recording's welcome, and each message that names a player is rewritten through the game's
/// own message types when they write it back byte for byte, else by swapping whole strings.
/// </summary>
internal static class RecordingShare
{
    private const BindingFlags Fields = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    private const int MostDepth = 8;

    /// <summary>Away from the frame: writes the copy of <paramref name="from"/> to <paramref name="to"/>.</summary>
    public static ShareResult Write(string from, string to, ShareKeep keep, IReadOnlyList<MessageInfo> messages, Func<string, string> tables)
    {
        var types = messages.GroupBy(m => (m.Tag, m.Subject)).ToDictionary(g => g.Key, g => g.First().Type);
        DemoHeader header;
        var names = new List<string?>();
        using (var reader = DemoReader.Open(File.OpenRead(from)))
        {
            header = reader.Header;
            var welcome = messages.FirstOrDefault(m => m.Type == typeof(GameServerWelcomeMessage));
            var record = welcome == null ? null
                : reader.Records().FirstOrDefault(r => r.Kind == DemoKind.Server && r.Tag == welcome.Tag && r.Subject == welcome.Subject);
            if (record?.Payload != null && WireBytes.Decode(typeof(GameServerWelcomeMessage), record.Payload) is GameServerWelcomeMessage decoded)
            {
                names.AddRange(NamesBySlot(decoded, header.SlotIds));
            }
        }
        var plan = SharePlan.Of(header, names, keep);
        return DemoShare.Copy(from, to, plan, r => Rewrite(r, types, plan), tables);
    }

    // Each slot's name: the name the match gives the slot's account id, else the welcome's
    // display name for the slot (a bot's).
    private static IReadOnlyList<string?> NamesBySlot(GameServerWelcomeMessage welcome, IReadOnlyList<string> slotIds)
    {
        var byId = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var team in new[] { welcome.matchInfo?.LeftTeam, welcome.matchInfo?.RightTeam })
        {
            foreach (var player in team?.GetPlayers() ?? Array.Empty<aag.Natives.Lib.Matchmaking.Common.MatchedPlayer>())
            {
                if (!string.IsNullOrEmpty(player.PlayFabId) && !string.IsNullOrEmpty(player.Name)) { byId[player.PlayFabId] = player.Name; }
            }
        }
        var display = welcome.displayNames ?? Array.Empty<string>();
        return slotIds.Select((id, slot) => byId.TryGetValue(id ?? "", out var n) ? n : slot < display.Length ? display[slot] : null).ToList();
    }

    // A message decoded into the game's own type and written back: null when the game's type is
    // unknown or does not write the message back byte for byte (then whole strings are swapped).
    private static byte[]? Rewrite(DemoRecord record, IReadOnlyDictionary<(byte, ushort), Type> types, SharePlan plan)
    {
        if (record.Payload is not { } payload || !types.TryGetValue((record.Tag, record.Subject), out var type)) { return null; }
        try
        {
            var message = WireBytes.Decode(type, payload);
            if (!WireBytes.Encode(message).SequenceEqual(payload)) { return null; }
            var swaps = plan.All;
            Walk(message, 0, new HashSet<object>(ReferenceEqualityComparer.Instance), _ => { }, s => ShareText.Swap(s, swaps));
            return WireBytes.Encode(message);
        }
        catch (Exception) { return null; }
    }

    // Visits each object of a message, and rewrites each string held in a field, an array, a list
    // or a dictionary's keys and values.
    private static void Walk(object? o, int depth, HashSet<object> seen, Action<object> visit, Func<string, string>? swap = null)
    {
        if (o == null || depth > MostDepth || o is string || o.GetType().IsPrimitive || o.GetType().IsEnum) { return; }
        if (!o.GetType().IsValueType && !seen.Add(o)) { return; }
        visit(o);
        switch (o)
        {
            case string[] strings when swap != null:
                for (var i = 0; i < strings.Length; i++) { if (strings[i] != null) { strings[i] = swap(strings[i]); } }
                return;
            case IDictionary dictionary:
                if (swap != null && dictionary.Keys.OfType<string>().Any())
                {
                    var entries = dictionary.Keys.Cast<object>().Select(k => (Key: k, Value: dictionary[k])).ToList();
                    dictionary.Clear();
                    foreach (var (key, value) in entries) { dictionary[key is string s ? swap(s) : key] = value is string v ? swap(v) : value; }
                }
                foreach (var value in dictionary.Values.Cast<object>().ToList()) { Walk(value, depth + 1, seen, visit, swap); }
                return;
            case IList list:
                for (var i = 0; i < list.Count; i++)
                {
                    if (list[i] is string s && swap != null) { list[i] = swap(s); }
                    else { Walk(list[i], depth + 1, seen, visit, swap); }
                }
                return;
        }
        foreach (var field in o.GetType().GetFields(Fields))
        {
            var value = field.GetValue(o);
            if (value is string s)
            {
                if (swap != null) { field.SetValue(o, swap(s)); }
            }
            else if (value != null && field.FieldType.IsValueType && !field.FieldType.IsPrimitive && !field.FieldType.IsEnum)
            {
                // A struct is a copy: walked, then put back.
                Walk(value, depth + 1, seen, visit, swap);
                field.SetValue(o, value);
            }
            else { Walk(value, depth + 1, seen, visit, swap); }
        }
    }

    private sealed class ReferenceEqualityComparer : IEqualityComparer<object>
    {
        public static readonly ReferenceEqualityComparer Instance = new();
        public new bool Equals(object? x, object? y) => ReferenceEquals(x, y);
        public int GetHashCode(object o) => System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(o);
    }
}
