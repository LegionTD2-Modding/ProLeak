using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using ProLeak.Core.Text;

namespace ProLeak.Core.Recording;

/// <summary>
/// What a record holds: a message from the server, one from the client, a dev-mode line, or a local
/// game's state as a wave ended (its server's canonical state, which the footer's chain covers).
/// </summary>
public enum DemoKind : byte
{
    Server = 0,
    Client = 1,
    Dev = 2,
    WaveState = 3,
}

/// <summary>One recorded item at a server tick.</summary>
public sealed class DemoRecord
{
    public DemoKind Kind { get; set; }
    /// <summary>The client's estimate of the server clock, in milliseconds.</summary>
    public long Tick { get; set; }
    public byte Tag { get; set; }
    public ushort Subject { get; set; }
    /// <summary>The message as the game encodes it (kinds 0 and 1), or a later kind's bytes.</summary>
    public byte[]? Payload { get; set; }
    /// <summary>The decoded line of a dev record (kind 2).</summary>
    public string? Dev { get; set; }
}

/// <summary>What game a recording holds.</summary>
public sealed class DemoHeader
{
    public int Format { get; set; } = DemoFormat.Version;
    public string GameVersion { get; set; } = "";
    public string ProLeakVersion { get; set; } = "";
    public string Map { get; set; } = "";
    public string Queue { get; set; } = "";
    /// <summary>The local player's index in <see cref="SlotIds"/>, or -1.</summary>
    public int Slot { get; set; } = -1;
    public IReadOnlyList<string> SlotIds { get; set; } = Array.Empty<string>();
    /// <summary>The game ran on ProLeak's local server.</summary>
    public bool Local { get; set; }
    /// <summary>Recorded in dev mode: the file holds dev records.</summary>
    public bool Dev { get; set; }
    public IReadOnlyList<string> BuilderTypes { get; set; } = Array.Empty<string>();
    /// <summary>The local server's random seed; null for an official game.</summary>
    public long? Seed { get; set; }
    /// <summary>The SHA-256 of each game assembly when recorded (<c>game_files</c>): equal versions with other files are another game.</summary>
    public IReadOnlyDictionary<string, string> GameFiles { get; set; } = new Dictionary<string, string>();
    /// <summary>The game mode a local game played (<c>plugin:name</c>); empty for the official game.</summary>
    public string Mode { get; set; } = "";
    /// <summary>The version of the plugin whose mode it played.</summary>
    public string ModeVersion { get; set; } = "";
    /// <summary>The game data the messages refer to (<c>tables</c>), packed by <see cref="GameTables"/>; empty when the file has none.</summary>
    public string Tables { get; set; } = "";
}

/// <summary>How a recording ended.</summary>
public sealed class DemoFooter
{
    public string Result { get; set; } = "";
    public int Waves { get; set; }
    public long Records { get; set; }
    public long Dropped { get; set; }
    /// <summary>Each message type the recording holds, by full name, with its format on the recording game (<c>messages</c>).</summary>
    public IReadOnlyDictionary<string, ProLeak.Core.Drift.MessageFormat> Messages { get; set; } = new Dictionary<string, ProLeak.Core.Drift.MessageFormat>();
    /// <summary>Message types the game read short while recording: their records cannot be trusted (<c>broken</c>).</summary>
    public IReadOnlyList<string> Broken { get; set; } = Array.Empty<string>();
    /// <summary>The recorded player's line of the game, from its end screen (<c>card</c>); none for a game cut before it.</summary>
    public RecordingCard? Card { get; set; }
    /// <summary>Each player's ratings as the loading screen had them (<c>ranks</c>); none in an older recording.</summary>
    public IReadOnlyList<RecordedRank> Ranks { get; set; } = Array.Empty<RecordedRank>();
    /// <summary>A local game's chain salt (<c>chain.salt</c>); none for a game without a chain.</summary>
    public byte[]? ChainSalt { get; set; }
    /// <summary>The chain's link for each wave that ended, in order (<c>chain.links</c>).</summary>
    public IReadOnlyList<byte[]> ChainLinks { get; set; } = Array.Empty<byte[]>();
}

/// <summary>
/// A player's ratings as the recorded player's loading screen had them: the account's exact rating
/// (its Elo on PlayFab), the rating its card showed, last season's peak (the card's border), and
/// whether the card showed ranks. A value the recording did not learn is null.
/// </summary>
public sealed class RecordedRank
{
    public RecordedRank(int slot, int? elo, int? rating, int? peakLastSeason, bool? showRanks)
    {
        Slot = slot;
        Elo = elo;
        Rating = rating;
        PeakLastSeason = peakLastSeason;
        ShowRanks = showRanks;
    }

    public int Slot { get; }
    public int? Elo { get; }
    public int? Rating { get; }
    public int? PeakLastSeason { get; }
    public bool? ShowRanks { get; }
}

/// <summary>
/// What a match history row shows of a recorded game, for the recorded player: their value,
/// workers, income and leak ratio, the last wave's creature, their last build, opening, legion and
/// spell. Unit types by id; the list turns them into the game's icons.
/// </summary>
public sealed class RecordingCard
{
    public int Value { get; set; }
    public int Workers { get; set; }
    public int Income { get; set; }
    public int LeakFirst { get; set; }
    public int LeakSecond { get; set; }
    public string WaveUnit { get; set; } = "";
    /// <summary>The fighters of the first wave, by type, with how many of each.</summary>
    public IReadOnlyList<(string Type, int Count)> Opening { get; set; } = Array.Empty<(string, int)>();
    /// <summary>The legion's or the Mastermind playstyle's icon, as the end screen names it.</summary>
    public string LegionIcon { get; set; } = "";
    public string SpellIcon { get; set; } = "";
    /// <summary>The fighters of the last wave, by type, with how many of each.</summary>
    public IReadOnlyList<(string Type, int Count)> Build { get; set; } = Array.Empty<(string, int)>();

    /// <summary>
    /// Fighters as the game's match history counts them: each unit type once with how many there
    /// are, the types worth the most in total first (ties by name).
    /// </summary>
    public static IReadOnlyList<(string Type, int Count)> Counted(IEnumerable<string> fighters, Func<string, int> totalValue) => fighters
        .Where(t => !string.IsNullOrEmpty(t)).GroupBy(t => t, StringComparer.Ordinal)
        .Select(g => (Type: g.Key, Count: g.Count(), Total: g.Sum(totalValue)))
        .OrderByDescending(u => u.Total).ThenBy(u => u.Type, StringComparer.Ordinal)
        .Select(u => (u.Type, u.Count)).ToList();
}

/// <summary>A file that is no recording, or one this version cannot read.</summary>
public sealed class DemoFormatException : Exception
{
    public DemoFormatException(string message) : base(message) { }
}

/// <summary>The <c>.ltd2demo</c> format's constants and its JSON parts.</summary>
public static class DemoFormat
{
    public const ushort Version = 1;
    public static readonly byte[] Magic = Encoding.ASCII.GetBytes("LTD2DEMO");
    public static readonly byte[] EndMagic = Encoding.ASCII.GetBytes("LTD2DEND");
    /// <summary>A chunk closes after this many milliseconds of ticks...</summary>
    public const int ChunkMillis = 10000;
    /// <summary>...or this many bytes of raw records.</summary>
    public const int ChunkBytes = 262144;
    public const byte ChunkMark = 0x43;   // 'C'
    public const byte IndexMark = 0x49;   // 'I'
    public const byte FooterMark = 0x46;  // 'F'
    /// <summary>Kinds from here to <see cref="LastKind"/> carry a length, so older readers skip them (3 is <see cref="DemoKind.WaveState"/>).</summary>
    public const int FirstLaterKind = 3;
    public const int LastKind = 15;

    public static string HeaderJson(DemoHeader h)
    {
        var o = HeaderMap(h);
        if (h.Tables.Length > 0) { o["tables"] = h.Tables; }
        return Json.Write(o);
    }

    private static Dictionary<string, object?> HeaderMap(DemoHeader h) => new()
    {
        ["format"] = h.Format, ["game_version"] = h.GameVersion, ["proleak_version"] = h.ProLeakVersion, ["map"] = h.Map,
        ["queue"] = h.Queue, ["slot"] = h.Slot, ["slot_ids"] = h.SlotIds.ToList(), ["local"] = h.Local, ["dev"] = h.Dev,
        ["builder_types"] = h.BuilderTypes.ToList(), ["seed"] = h.Seed, ["mode"] = h.Mode, ["mode_version"] = h.ModeVersion,
        ["game_files"] = new SortedDictionary<string, string>(h.GameFiles.ToDictionary(kv => kv.Key, kv => kv.Value), StringComparer.Ordinal),
    };

    public static DemoHeader ParseHeader(string json)
    {
        var o = Object(json, "header");
        return new DemoHeader
        {
            Format = Int(o, "format"), GameVersion = JsonTree.Str(o, "game_version") ?? "",
            ProLeakVersion = JsonTree.Str(o, "proleak_version") ?? "", Map = JsonTree.Str(o, "map") ?? "",
            Queue = JsonTree.Str(o, "queue") ?? "", Slot = Int(o, "slot"), SlotIds = Strings(o, "slot_ids"),
            Local = JsonTree.Str(o, "local") == "true", Dev = JsonTree.Str(o, "dev") == "true",
            BuilderTypes = Strings(o, "builder_types"), Mode = JsonTree.Str(o, "mode") ?? "", ModeVersion = JsonTree.Str(o, "mode_version") ?? "",
            Tables = JsonTree.Str(o, "tables") ?? "",
            Seed = long.TryParse(JsonTree.Str(o, "seed"), NumberStyles.Integer, CultureInfo.InvariantCulture, out var seed) ? seed : null,
            GameFiles = o.TryGetValue("game_files", out var files) && files is IReadOnlyDictionary<string, object?> map
                ? map.Where(kv => kv.Value is string).ToDictionary(kv => kv.Key, kv => (kv.Value as string)!, StringComparer.Ordinal)
                : new Dictionary<string, string>(),
        };
    }

    public static string FooterJson(DemoFooter f) => Json.Write(new Dictionary<string, object?>
    {
        ["result"] = f.Result, ["waves"] = f.Waves, ["records"] = f.Records, ["dropped"] = f.Dropped,
        ["messages"] = new SortedDictionary<string, object?>(f.Messages.ToDictionary(kv => kv.Key, kv => Boxed(ProLeak.Core.Drift.SurfaceFile.FormatJson(kv.Value))),
            StringComparer.Ordinal),
        ["broken"] = f.Broken.ToList(),
        ["card"] = f.Card == null ? null : CardJson(f.Card),
        ["chain"] = f.ChainSalt == null ? null : Boxed(new Dictionary<string, object?>
        {
            ["salt"] = Hex(f.ChainSalt), ["links"] = f.ChainLinks.Select<byte[], object?>(Hex).ToList(),
        }),
        ["ranks"] = f.Ranks.Select<RecordedRank, object?>(r => new Dictionary<string, object?>
        {
            ["slot"] = r.Slot, ["elo"] = r.Elo, ["rating"] = r.Rating, ["peak_last_season"] = r.PeakLastSeason, ["show_ranks"] = r.ShowRanks,
        }).ToList(),
    });

    private static Dictionary<string, object?> CardJson(RecordingCard c) => new()
    {
        ["value"] = c.Value, ["workers"] = c.Workers, ["income"] = c.Income, ["leak_first"] = c.LeakFirst, ["leak_second"] = c.LeakSecond,
        ["wave_unit"] = c.WaveUnit, ["opening"] = Units(c.Opening), ["legion_icon"] = c.LegionIcon, ["spell_icon"] = c.SpellIcon,
        ["build"] = Units(c.Build),
    };

    private static List<object?> Units(IReadOnlyList<(string Type, int Count)> units) =>
        units.Select(u => Boxed(new Dictionary<string, object?> { ["type"] = u.Type, ["count"] = u.Count })).ToList();

    private static List<(string, int)> ParseUnits(IReadOnlyDictionary<string, object?> o, string key) =>
        o.TryGetValue(key, out var v) && v is IReadOnlyList<object?> list
            ? list.OfType<IReadOnlyDictionary<string, object?>>().Select(e => (JsonTree.Str(e, "type") ?? "", Int(e, "count"))).Where(e => e.Item1.Length > 0).ToList()
            : new List<(string, int)>();

    private static RecordingCard? ParseCard(IReadOnlyDictionary<string, object?> o)
    {
        if (!o.TryGetValue("card", out var v) || v is not IReadOnlyDictionary<string, object?> c) { return null; }
        return new RecordingCard
        {
            Value = Int(c, "value"), Workers = Int(c, "workers"), Income = Int(c, "income"), LeakFirst = Int(c, "leak_first"), LeakSecond = Int(c, "leak_second"),
            WaveUnit = JsonTree.Str(c, "wave_unit") ?? "", Opening = ParseUnits(c, "opening"), LegionIcon = JsonTree.Str(c, "legion_icon") ?? "",
            SpellIcon = JsonTree.Str(c, "spell_icon") ?? "", Build = ParseUnits(c, "build"),
        };
    }

    private static object? Boxed(object value) => value;

    public static DemoFooter ParseFooter(string json)
    {
        var o = Object(json, "footer");
        return new DemoFooter
        {
            Result = JsonTree.Str(o, "result") ?? "", Waves = Int(o, "waves"), Records = Long(o, "records"), Dropped = Long(o, "dropped"),
            Messages = o.TryGetValue("messages", out var m) && m is IReadOnlyDictionary<string, object?> formats
                ? formats.Where(kv => kv.Value is IReadOnlyDictionary<string, object?>)
                    .ToDictionary(kv => kv.Key, kv => ProLeak.Core.Drift.SurfaceFile.ParseFormat((kv.Value as IReadOnlyDictionary<string, object?>)!), StringComparer.Ordinal)
                : new Dictionary<string, ProLeak.Core.Drift.MessageFormat>(),
            Broken = Strings(o, "broken"),
            ChainSalt = o.TryGetValue("chain", out var chain) && chain is IReadOnlyDictionary<string, object?> c ? FromHex(JsonTree.Str(c, "salt")) : null,
            ChainLinks = o.TryGetValue("chain", out var links) && links is IReadOnlyDictionary<string, object?> l
                ? Strings(l, "links").Select(FromHex).Where(b => b != null).Select(b => b!).ToList()
                : Array.Empty<byte[]>(),
            Card = ParseCard(o),
            Ranks = ParseRanks(o),
        };
    }

    private static IReadOnlyList<RecordedRank> ParseRanks(IReadOnlyDictionary<string, object?> o)
    {
        if (!o.TryGetValue("ranks", out var r) || r is not IReadOnlyList<object?> list) { return Array.Empty<RecordedRank>(); }
        int? Number(IReadOnlyDictionary<string, object?> e, string key) =>
            int.TryParse(JsonTree.Str(e, key), NumberStyles.Integer, CultureInfo.InvariantCulture, out var n) ? n : null;
        return list.OfType<IReadOnlyDictionary<string, object?>>().Where(e => Number(e, "slot") is not null)
            .Select(e => new RecordedRank(Number(e, "slot")!.Value, Number(e, "elo"), Number(e, "rating"), Number(e, "peak_last_season"),
                JsonTree.Str(e, "show_ranks") is { } shown ? shown == "true" : null))
            .ToList();
    }

    /// <summary>
    /// The footer without its message formats (left empty): what a listing needs, read without
    /// parsing the formats, which make up most of a footer.
    /// </summary>
    public static DemoFooter ParseFooterSummary(string json) => ParseFooter(WithoutValue(json, "messages"));

    // The JSON object text with the top-level key's member left out (strings and nesting respected).
    private static string WithoutValue(string json, string key)
    {
        var name = "\"" + key + "\"";
        var depth = 0;
        var inString = false;
        var last = ' ';
        for (var i = 0; i < json.Length; i++)
        {
            var c = json[i];
            if (inString)
            {
                if (c == '\\') { i++; }
                else if (c == '"') { inString = false; }
                continue;
            }
            var keyPlace = last == '{' || last == ',';
            if (!char.IsWhiteSpace(c)) { last = c; }
            if (c == '{' || c == '[') { depth++; }
            else if (c == '}' || c == ']') { depth--; }
            else if (c == '"')
            {
                if (depth == 1 && keyPlace && string.CompareOrdinal(json, i, name, 0, name.Length) == 0)
                {
                    var colon = json.IndexOf(':', i + name.Length);
                    var end = SkipValue(json, colon + 1);
                    if (colon < 0 || end < 0) { return json; }
                    // The member and one comma beside it.
                    var after = end;
                    while (after < json.Length && char.IsWhiteSpace(json[after])) { after++; }
                    if (after < json.Length && json[after] == ',') { return json.Substring(0, i) + json.Substring(after + 1); }
                    var before = i - 1;
                    while (before >= 0 && char.IsWhiteSpace(json[before])) { before--; }
                    return before >= 0 && json[before] == ',' ? json.Substring(0, before) + json.Substring(end) : json.Substring(0, i) + json.Substring(end);
                }
                inString = true;
            }
        }
        return json;
    }

    // Where the JSON value starting at or after `from` ends; -1 when it does not.
    private static int SkipValue(string json, int from)
    {
        var depth = 0;
        var inString = false;
        for (var i = from; i < json.Length; i++)
        {
            var c = json[i];
            if (inString)
            {
                if (c == '\\') { i++; }
                else if (c == '"')
                {
                    inString = false;
                    if (depth == 0) { return i + 1; }
                }
                continue;
            }
            if (c == '"') { inString = true; }
            else if (c == '{' || c == '[') { depth++; }
            else if (c == '}' || c == ']')
            {
                if (depth == 0) { return i; }
                depth--;
                if (depth == 0) { return i + 1; }
            }
            else if (c == ',' && depth == 0) { return i; }
        }
        return -1;
    }

    private static IReadOnlyDictionary<string, object?> Object(string json, string what)
    {
        try
        {
            return JsonTree.Parse(json) as IReadOnlyDictionary<string, object?>
                ?? throw new DemoFormatException($"the recording's {what} is not a JSON object");
        }
        catch (ArgumentException e)
        {
            throw new DemoFormatException($"the recording's {what} is not JSON: {e.Message}");
        }
    }

    private static IReadOnlyList<string> Strings(IReadOnlyDictionary<string, object?> o, string key) =>
        o.TryGetValue(key, out var v) && v is IReadOnlyList<object?> list ? list.Select(i => i as string ?? "").ToList() : Array.Empty<string>();

    private static long Long(IReadOnlyDictionary<string, object?> o, string key) =>
        long.TryParse(JsonTree.Str(o, key), NumberStyles.Integer, CultureInfo.InvariantCulture, out var v) ? v : 0;

    private static int Int(IReadOnlyDictionary<string, object?> o, string key) =>
        int.TryParse(JsonTree.Str(o, key), NumberStyles.Integer, CultureInfo.InvariantCulture, out var v) ? v : 0;

    private static object? Hex(byte[] bytes) => string.Concat(bytes.Select(b => b.ToString("x2", CultureInfo.InvariantCulture)));

    // Bytes from lower or upper case hex; null for anything else.
    private static byte[]? FromHex(string? hex)
    {
        if (hex == null || hex.Length % 2 != 0) { return null; }
        var bytes = new byte[hex.Length / 2];
        for (var i = 0; i < bytes.Length; i++)
        {
            if (!byte.TryParse(hex.Substring(i * 2, 2), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out bytes[i])) { return null; }
        }
        return bytes;
    }
}
