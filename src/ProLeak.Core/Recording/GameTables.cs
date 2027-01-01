using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using ProLeak.Core.Text;
using ProLeak.Core.Ui;

namespace ProLeak.Core.Recording;

/// <summary>
/// The game data a recording's messages refer to, for a reader without the game: each unit type,
/// buff, legion spell and king upgrade in the order of the map's files (the number a message
/// carries is a row's index), the masterminds, legions and waves, and the map's regions. Read from
/// the map archive the game ships and written in the recording's header (<see cref="DemoHeader.Tables"/>).
/// </summary>
public static class GameTables
{
    public const int Format = 1;

    private const int MostBytes = 16 * 1024 * 1024;

    // The game's text codes: colors, pictures, names the game fills in and HTML tags.
    private static readonly Regex Codes = new(@"\|c\([0-9a-fA-F]+\):|\|r|\|img\([^)]*\)|\|proper\([^)]*\)|<[^>]*>", RegexOptions.CultureInvariant);
    private static readonly Regex Spaces = new(@"\s+", RegexOptions.CultureInvariant);
    private static readonly Regex MapName = new("^[A-Za-z0-9_-]+$", RegexOptions.CultureInvariant);

    /// <summary>
    /// The packed tables of the map <paramref name="map"/> among the archives in <paramref name="mapsFolder"/>.
    /// Throws <see cref="InvalidDataException"/> or an IO exception when they cannot be read.
    /// </summary>
    public static string ReadPacked(string mapsFolder, string map, string gameVersion)
    {
        // The name comes from the server: it names a file of this folder and nothing else.
        if (!MapName.IsMatch(map)) { throw new InvalidDataException($"'{map}' is no map name"); }
        using var file = new FileStream(Path.Combine(mapsFolder, map + ".zip"), FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        return Pack(Read(file, map, gameVersion));
    }

    /// <summary>The tables as JSON, from a map archive.</summary>
    public static string Read(Stream archive, string map, string gameVersion)
    {
        using var zip = new ZipArchive(archive, ZipArchiveMode.Read, leaveOpen: true);
        var units = Rows(zip, "units.xml", "name", "iconpath", "unitclass", "legion", "mythiumcost");
        var buffs = Rows(zip, "buffs.xml", "name", "iconpath", "tooltip", "bufftype");
        var abilities = Rows(zip, "abilities.xml", "linkedabilities", "casterbuff");
        // The game finds an entry whatever its case ("Vampire_ability_id").
        var abilityAt = abilities.Select((a, i) => (a.Id, i)).ToDictionary(p => p.Id, p => p.i, StringComparer.OrdinalIgnoreCase);
        var buffAt = buffs.Select((b, i) => (b.Id, i)).ToDictionary(p => p.Id, p => p.i, StringComparer.OrdinalIgnoreCase);
        var spells = Rows(zip, "powerups.xml", "name", "iconpath", "tooltip", "powerupfighterability").Select(p =>
        {
            var placed = abilityAt.TryGetValue(p["powerupfighterability"], out var at) ? abilities[at] : null;
            // A list's items carry their own type: "ability_id:::a,ability_id:::b".
            var linked = placed == null ? Array.Empty<string>() : placed["linkedabilities"].Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
            return Boxed(new Dictionary<string, object?>
            {
                ["id"] = p.Id, ["name"] = Plain(p["name"]), ["icon"] = p["iconpath"], ["tooltip"] = Plain(p["tooltip"]),
                ["marks"] = LegionSpells.Marks(linked.Select(Value)).Where(abilityAt.ContainsKey).Select(m => abilityAt[m]).ToList(),
                ["buff"] = placed != null && buffAt.TryGetValue(placed["casterbuff"], out var buff) ? buff : -1,
            });
        }).ToList();
        return Json.Write(new Dictionary<string, object?>
        {
            ["format"] = Format, ["game_version"] = gameVersion, ["map"] = map,
            ["units"] = units.Select(u => Boxed(new Dictionary<string, object?>
            {
                ["id"] = u.Id, ["name"] = Plain(u["name"]), ["icon"] = u["iconpath"], ["class"] = u["unitclass"], ["legion"] = u["legion"],
                ["mythium"] = Number(u["mythiumcost"]),
            })).ToList(),
            ["buffs"] = buffs.Select(b => Boxed(new Dictionary<string, object?>
            {
                ["id"] = b.Id, ["name"] = Plain(b["name"]), ["icon"] = b["iconpath"], ["tooltip"] = Plain(b["tooltip"]),
                ["good"] = b["bufftype"] != "buff_negative",
            })).ToList(),
            ["spells"] = spells,
            ["researches"] = Rows(zip, "researches.xml", "name", "iconpath", "mythiumcost").Select(r => Boxed(new Dictionary<string, object?>
            {
                ["id"] = r.Id, ["name"] = Plain(r["name"]), ["icon"] = r["iconpath"], ["mythium"] = Number(r["mythiumcost"]),
            })).ToList(),
            ["masterminds"] = Named(zip, "masterminds.xml"),
            ["legions"] = Named(zip, "legions.xml"),
            ["waves"] = Rows(zip, "waves.xml", "name", "levelnum", "unit", "amount").Select(w => Boxed(new Dictionary<string, object?>
            {
                ["number"] = Number(w["levelnum"]), ["name"] = Plain(w["name"]), ["unit"] = w["unit"], ["amount"] = Number(w["amount"]),
            })).ToList(),
            ["regions"] = Regions(zip),
        });
    }

    /// <summary>The JSON as the header holds it: deflated, in base64.</summary>
    public static string Pack(string json)
    {
        var packed = new MemoryStream();
        using (var deflate = new DeflateStream(packed, CompressionLevel.Optimal, leaveOpen: true))
        {
            var bytes = Encoding.UTF8.GetBytes(json);
            deflate.Write(bytes, 0, bytes.Length);
        }
        return Convert.ToBase64String(packed.ToArray());
    }

    private static List<object?> Named(ZipArchive zip, string file) => Rows(zip, file, "name", "iconpath")
        .Select(r => Boxed(new Dictionary<string, object?> { ["id"] = r.Id, ["name"] = Plain(r["name"]), ["icon"] = r["iconpath"] })).ToList();

    private static Dictionary<string, object?> Regions(ZipArchive zip)
    {
        var text = new StreamReader(Open(zip, "floorplan.json"), Encoding.UTF8).ReadToEnd();
        var regions = new Dictionary<string, object?>(StringComparer.Ordinal);
        object? parsed;
        try { parsed = JsonTree.Parse(text); }
        catch (ArgumentException e) { throw new InvalidDataException("floorplan.json: " + e.Message); }
        if (parsed is not IReadOnlyDictionary<string, object?> root || !root.TryGetValue("GroundData", out var ground)
            || ground is not IReadOnlyList<object?> list)
        {
            throw new InvalidDataException("floorplan.json has no ground data");
        }
        foreach (var area in list.OfType<IReadOnlyDictionary<string, object?>>())
        {
            if (JsonTree.Str(area, "IsRegion") != "true" || JsonTree.Str(area, "Name") is not { Length: > 0 } name) { continue; }
            regions[name] = new[] { "BottomLeftX", "BottomLeftZ", "TopRightX", "TopRightZ" }.Select(k =>
                double.TryParse(JsonTree.Str(area, k), NumberStyles.Float, CultureInfo.InvariantCulture, out var v) ? Math.Round(v, 3)
                    : throw new InvalidDataException($"floorplan.json: the region {name} has no {k}")).ToList();
        }
        return regions;
    }

    // Each row of a map file in the file's order, with the fields asked for ("" when absent).
    private static List<Row> Rows(ZipArchive zip, string file, params string[] fields)
    {
        var rows = new List<Row>();
        try
        {
            using var stream = Open(zip, file);
            using var xml = XmlReader.Create(stream, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, IgnoreComments = true });
            xml.MoveToContent();
            Row? row = null;
            xml.Read();
            while (!xml.EOF)
            {
                if (xml.NodeType == XmlNodeType.Element && xml.Depth == 1)
                {
                    row = new Row(xml.GetAttribute("id") ?? "", fields);
                    rows.Add(row);
                    xml.Read();
                }
                else if (xml.NodeType == XmlNodeType.Element && xml.Depth == 2 && row != null)
                {
                    if (fields.Contains(xml.Name))
                    {
                        // Reads past the field's end, to the next node.
                        var name = xml.Name;
                        row[name] = Value(xml.ReadElementContentAsString());
                    }
                    else { xml.Skip(); }
                }
                else { xml.Read(); }
            }
        }
        catch (XmlException e) { throw new InvalidDataException($"{file}: {e.Message}"); }
        return rows;
    }

    private static Stream Open(ZipArchive zip, string file)
    {
        var entry = zip.GetEntry(file) ?? throw new InvalidDataException($"the map has no {file}");
        if (entry.Length > MostBytes) { throw new InvalidDataException($"{file} is too large"); }
        return entry.Open();
    }

    // A map field is written "type:::value".
    private static string Value(string text)
    {
        var at = text.IndexOf(":::", StringComparison.Ordinal);
        return (at < 0 ? text : text.Substring(at + 3)).Trim();
    }

    private static string Plain(string text) => Spaces.Replace(Codes.Replace(text.Replace("|n", " ").Replace("|amp", "&").Replace("<br>", " "), ""), " ").Trim();

    private static int Number(string text) => int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var n) ? n : 0;

    private static object? Boxed(object value) => value;

    private sealed class Row
    {
        private readonly Dictionary<string, string> _values;

        public Row(string id, IEnumerable<string> fields)
        {
            Id = id;
            _values = fields.ToDictionary(f => f, _ => "", StringComparer.Ordinal);
        }

        public string Id { get; }

        public string this[string field]
        {
            get => _values[field];
            set => _values[field] = value;
        }
    }
}
