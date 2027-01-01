using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

namespace ProLeak.Core.Recording;

/// <summary>What a shared recording keeps of the players' names and account ids.</summary>
[Flags]
public enum ShareKeep
{
    None = 0,
    MyName = 1,
    MyId = 2,
    AllyNames = 4,
    AllyIds = 8,
    EnemyNames = 16,
    EnemyIds = 32,
}

/// <summary>The <c>share_keep:</c> setting's names for <see cref="ShareKeep"/>.</summary>
public static class ShareKeeps
{
    /// <summary>The default: every id goes, the recorded player's own name stays.</summary>
    public const ShareKeep Default = ShareKeep.MyName;

    public static readonly IReadOnlyList<(string Name, ShareKeep Flag)> All = new[]
    {
        ("my_name", ShareKeep.MyName), ("my_id", ShareKeep.MyId), ("ally_names", ShareKeep.AllyNames),
        ("ally_ids", ShareKeep.AllyIds), ("enemy_names", ShareKeep.EnemyNames), ("enemy_ids", ShareKeep.EnemyIds),
    };

    /// <summary>The flags a list of names sets; the names it does not know go to <paramref name="unknown"/>.</summary>
    public static ShareKeep Parse(IEnumerable<string> names, out IReadOnlyList<string> unknown)
    {
        var keep = ShareKeep.None;
        var bad = new List<string>();
        foreach (var name in names)
        {
            var found = All.Where(a => a.Name == name).ToList();
            if (found.Count > 0) { keep |= found[0].Flag; }
            else { bad.Add(name); }
        }
        unknown = bad;
        return keep;
    }

    /// <summary>The names of the flags set, in the setting's order.</summary>
    public static IReadOnlyList<string> Names(ShareKeep keep) => All.Where(a => (keep & a.Flag) != 0).Select(a => a.Name).ToList();
}

/// <summary>
/// What a shared copy of a recording puts in place of the names and account ids it does not keep:
/// each player's name becomes <c>Player N</c> and each id a stand-in of its slot. Players are the
/// slots 1 to 8 with an account id (a bot's id starts with an underscore); slots 1 to 4 are one
/// team, 5 to 8 the other.
/// </summary>
public sealed class SharePlan
{
    private SharePlan(IReadOnlyDictionary<string, string> names, IReadOnlyDictionary<string, string> ids)
    {
        Names = names;
        Ids = ids;
    }

    /// <summary>Each name that goes, and what takes its place.</summary>
    public IReadOnlyDictionary<string, string> Names { get; }

    /// <summary>Each account id that goes, and what takes its place.</summary>
    public IReadOnlyDictionary<string, string> Ids { get; }

    /// <summary>Both maps together, the longest value first so no value replaces part of a longer one.</summary>
    public IReadOnlyList<KeyValuePair<string, string>> All =>
        Ids.Concat(Names).OrderByDescending(kv => kv.Key.Length).ToList();

    /// <summary>An account id's stand-in: sixteen hex digits, as the game's ids, holding the slot.</summary>
    public static string IdFor(int slot) => slot.ToString("X16", CultureInfo.InvariantCulture);

    /// <summary>
    /// The plan for a recording whose players have the account ids of <paramref name="header"/>
    /// and the names <paramref name="names"/> (both by slot), keeping what <paramref name="keep"/> says.
    /// </summary>
    public static SharePlan Of(DemoHeader header, IReadOnlyList<string?> names, ShareKeep keep)
    {
        var nameMap = new Dictionary<string, string>(StringComparer.Ordinal);
        var idMap = new Dictionary<string, string>(StringComparer.Ordinal);
        var mine = header.Slot;
        var myWest = mine is >= 1 and <= 4;
        for (var slot = 1; slot < header.SlotIds.Count; slot++)
        {
            var id = header.SlotIds[slot];
            if (id.Length == 0 || id.StartsWith("_", StringComparison.Ordinal)) { continue; }
            var me = slot == mine;
            var ally = !me && slot is >= 1 and <= 8 && (slot <= 4) == myWest;
            var (keepName, keepId) = me ? (ShareKeep.MyName, ShareKeep.MyId)
                : ally ? (ShareKeep.AllyNames, ShareKeep.AllyIds) : (ShareKeep.EnemyNames, ShareKeep.EnemyIds);
            if ((keep & keepId) == 0) { idMap[id] = IdFor(slot); }
            var name = slot < names.Count ? names[slot] : null;
            if (!string.IsNullOrEmpty(name) && (keep & keepName) == 0) { nameMap[name!] = $"Player {slot}"; }
        }
        return new SharePlan(nameMap, idMap);
    }

    /// <summary>
    /// The recording's header with the account ids replaced. A recording without game data gets
    /// what <paramref name="tables"/> gives for its map.
    /// </summary>
    public DemoHeader Header(DemoHeader header, Func<string, string>? tables = null) => new()
    {
        Format = header.Format, GameVersion = header.GameVersion, ProLeakVersion = header.ProLeakVersion, Map = header.Map,
        Queue = header.Queue, Slot = header.Slot,
        SlotIds = header.SlotIds.Select(id => Ids.TryGetValue(id ?? "", out var other) ? other : id ?? "").ToList(),
        Local = header.Local, Dev = false, BuilderTypes = header.BuilderTypes, Seed = header.Seed, GameFiles = header.GameFiles,
        Mode = header.Mode, ModeVersion = header.ModeVersion,
        Tables = header.Tables.Length > 0 ? header.Tables : tables?.Invoke(header.Map) ?? "",
    };
}

/// <summary>
/// Strings in a game message's bytes as the game writes them (a .NET BinaryWriter: the length in
/// bytes as a 7-bit number, then the UTF-8 bytes). A whole string can be swapped for another of
/// any length: no message holds the byte length of what surrounds it.
/// </summary>
public static class WholeStrings
{
    /// <summary>How a string is written.</summary>
    public static byte[] Encode(string value)
    {
        var bytes = Encoding.UTF8.GetBytes(value);
        var output = new List<byte>(bytes.Length + 5);
        var length = Convert.ToUInt32(bytes.Length);
        while (length >= 0x80)
        {
            output.Add(Convert.ToByte((length & 0x7F) | 0x80));
            length >>= 7;
        }
        output.Add(Convert.ToByte(length));
        output.AddRange(bytes);
        return output.ToArray();
    }

    /// <summary>The payload with each whole string that is a key of <paramref name="swaps"/> replaced by its value.</summary>
    public static byte[] Replace(byte[] payload, IReadOnlyList<KeyValuePair<string, string>> swaps, out int count)
    {
        var patterns = swaps.Select(kv => (From: Encode(kv.Key), To: Encode(kv.Value))).OrderByDescending(p => p.From.Length).ToList();
        var output = new List<byte>(payload.Length);
        count = 0;
        var i = 0;
        while (i < payload.Length)
        {
            var hit = patterns.FirstOrDefault(p => Matches(payload, i, p.From));
            if (hit.From != null)
            {
                output.AddRange(hit.To);
                i += hit.From.Length;
                count++;
                continue;
            }
            output.Add(payload[i]);
            i++;
        }
        return output.ToArray();
    }

    /// <summary>Whether any of <paramref name="values"/> appears in the payload's bytes, whole or inside a longer string.</summary>
    public static bool Contains(byte[] payload, IEnumerable<string> values) =>
        values.Select(v => Encoding.UTF8.GetBytes(v)).Any(v => v.Length > 0 && v.Length <= payload.Length
            && Enumerable.Range(0, payload.Length - v.Length + 1).Any(i => Matches(payload, i, v)));

    private static bool Matches(byte[] payload, int at, byte[] pattern)
    {
        if (at + pattern.Length > payload.Length) { return false; }
        for (var k = 0; k < pattern.Length; k++)
        {
            if (payload[at + k] != pattern[k]) { return false; }
        }
        return true;
    }
}

/// <summary>A text's names and ids replaced, for a message ProLeak rewrites through the game's own types.</summary>
public static class ShareText
{
    /// <summary>
    /// <paramref name="text"/> with each name and id of <paramref name="swaps"/> replaced: the whole
    /// text, or each place inside it where the value stands as a word of its own (a name inside
    /// "Space" is no name).
    /// </summary>
    public static string Swap(string text, IReadOnlyList<KeyValuePair<string, string>> swaps)
    {
        foreach (var kv in swaps)
        {
            if (text == kv.Key) { return kv.Value; }
        }
        foreach (var kv in swaps)
        {
            var at = 0;
            while ((at = text.IndexOf(kv.Key, at, StringComparison.Ordinal)) >= 0)
            {
                var end = at + kv.Key.Length;
                var alone = (at == 0 || !char.IsLetterOrDigit(text[at - 1])) && (end == text.Length || !char.IsLetterOrDigit(text[end]));
                if (alone)
                {
                    text = text.Substring(0, at) + kv.Value + text.Substring(end);
                    at += kv.Value.Length;
                }
                else { at = end; }
            }
        }
        return text;
    }
}

/// <summary>What a shared copy changed.</summary>
public sealed class ShareResult
{
    /// <summary>Messages that held a name or an id that goes, and were rewritten.</summary>
    public int Rewritten { get; set; }

    /// <summary>Messages that still hold such a name, inside a text ProLeak could not rewrite.</summary>
    public int StillNamed { get; set; }

    /// <summary>The developer lines left out.</summary>
    public int DevLines { get; set; }
}

/// <summary>A copy of a recording for others: the names and ids it does not keep are replaced.</summary>
public static class DemoShare
{
    /// <summary>
    /// Writes the recording at <paramref name="from"/> to <paramref name="to"/> as <paramref name="plan"/>
    /// says. <paramref name="rewrite"/> rewrites one message with the game's own message types, or
    /// returns null when it cannot; then each whole string is swapped in the bytes. The developer
    /// lines, which hold decoded messages, are left out. The file appears whole or not at all. A
    /// local game whose chain holds gets the chain again, on the same salt, over the copy's
    /// messages; one whose chain no longer holds keeps none. <paramref name="tables"/> gives
    /// the packed game data of a map (<see cref="GameTables"/>) for a recording that has none.
    /// </summary>
    public static ShareResult Copy(string from, string to, SharePlan plan, Func<DemoRecord, byte[]?> rewrite, Func<string, string>? tables = null)
    {
        var result = new ShareResult();
        var all = plan.All;
        var values = all.Select(kv => kv.Key).ToList();
        var partial = to + ".part";
        GameChain? chain = null;
        using (var check = DemoReader.Open(File.OpenRead(from)))
        {
            var chained = check.Records().Where(r => r.Kind is DemoKind.Client or DemoKind.WaveState).ToList();
            if (check.Footer is { ChainSalt: { } salt } f && GameChain.Check(salt, f.ChainLinks, chained).Status == ChainStatus.Intact)
            {
                chain = new GameChain(salt);
            }
        }
        using (var reader = DemoReader.Open(File.OpenRead(from)))
        {
            if (reader.Problem != null && !reader.Cut) { throw new InvalidDataException(reader.Problem); }
            var writer = new DemoWriter(partial, plan.Header(reader.Header, tables), chain: chain);
            foreach (var record in reader.Records())
            {
                if (record.Kind == DemoKind.Dev)
                {
                    result.DevLines++;
                    continue;
                }
                if (record.Payload is { } payload && values.Count > 0 && WholeStrings.Contains(payload, values))
                {
                    var rewritten = rewrite(record) ?? WholeStrings.Replace(payload, all, out _);
                    if (WholeStrings.Contains(rewritten, plan.Names.Keys)) { result.StillNamed++; }
                    result.Rewritten++;
                    record.Payload = rewritten;
                }
                writer.AddWaiting(record);
            }
            var footer = reader.Footer ?? new DemoFooter();
            footer.ChainSalt = null;                              // the writer's own chain, when there is one
            footer.ChainLinks = Array.Empty<byte[]>();
            writer.Close(footer);
            writer.Wait(System.Threading.Timeout.InfiniteTimeSpan);
            if (writer.Error is { } error) { throw new IOException(error); }
            if (writer.Dropped > 0) { throw new IOException($"{writer.Dropped} records could not be copied"); }
        }
        if (File.Exists(to)) { File.Delete(to); }
        File.Move(partial, to);
        return result;
    }
}
