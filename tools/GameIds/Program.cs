using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Runtime.Loader;
using System.Text.Json;
using System.Xml.Linq;

// Writes the game's ids the docs list to a JSON file: units, legions, legion spells, playstyles
// (with the number the game's code gives each), researches, abilities, buffs, waves and emotes.
// Reads the installed game, so it runs on a machine that has it.
if (args.Length != 2)
{
    Console.Error.WriteLine("usage: GameIds <game dir> <out.json>");
    return 2;
}
var game = Path.GetFullPath(args[0]);
var data = Path.Combine(game, "Legion TD 2_Data");
var managed = Path.Combine(data, "Managed");
var mapZip = Path.Combine(data, "StreamingAssets", "Maps", "legiontd2.zip");
var emojis = Path.Combine(data, "uiresources", "AeonGT", "hud", "img", "emotes");
if (!File.Exists(Path.Combine(managed, "Natives.dll")) || !File.Exists(mapZip) || !Directory.Exists(emojis))
{
    Console.Error.WriteLine($"GameIds: no game at {game}");
    return 1;
}

// The playstyles' numbers, from the game's own enum.
var context = new AssemblyLoadContext("game", isCollectible: true);
context.Resolving += (c, name) =>
{
    var path = Path.Combine(managed, name.Name + ".dll");
    return File.Exists(path) ? c.LoadFromAssemblyPath(path) : null;
};
var variants = context.LoadFromAssemblyPath(Path.Combine(managed, "Natives.dll")).GetType("aag.Natives.MastermindVariant", throwOnError: true)!;

var tables = new Dictionary<string, List<XElement>>(StringComparer.Ordinal);
using (var zip = ZipFile.OpenRead(mapZip))
{
    foreach (var file in new[] { "units", "legions", "powerups", "masterminds", "researches", "abilities", "buffs", "waves", "items" })
    {
        using var stream = zip.GetEntry(file + ".xml")!.Open();
        tables[file] = XDocument.Load(stream).Root!.Elements().ToList();
    }
}

// A cell holds "type:::value", and a list cell holds such values separated by commas.
static string Value(XElement row, string field) => (row.Element(field)?.Value ?? "").Split(":::").Last();
static IEnumerable<string> Values(XElement row, string field) =>
    (row.Element(field)?.Value ?? "").Split(',').Select(v => v.Split(":::").Last()).Where(v => v.Length > 0);
static string Id(XElement row) => row.Attribute("id")!.Value;
static string Name(XElement row) => Value(row, "name") is { Length: > 0 } n ? n : Id(row);
static bool Off(XElement row, string field) => string.Equals(Value(row, field), "false", StringComparison.OrdinalIgnoreCase);

var ids = new List<Dictionary<string, string>>();
void Add(string kind, string id, string name, string detail) =>
    ids.Add(new Dictionary<string, string> { ["kind"] = kind, ["id"] = id, ["name"] = name, ["detail"] = detail });

var legionNames = tables["legions"].ToDictionary(Id, Name);
var kinds = new Dictionary<string, string>
{
    ["ai_fighter"] = "fighter", ["ai_attacker"] = "mercenary", ["ai_creature"] = "wave creature",
    ["ai_worker"] = "worker", ["ai_king"] = "king",
};
foreach (var unit in tables["units"])
{
    var kind = kinds.TryGetValue(Value(unit, "unitclass"), out var k) ? k : "other unit";
    var detail = kind switch
    {
        "fighter" => $"{(legionNames.TryGetValue(Value(unit, "legion"), out var legion) ? legion : Value(unit, "legion"))}, tier {Value(unit, "infotier")}",
        "mercenary" => $"{Value(unit, "mythiumcost")} mythium",
        _ => "",
    };
    Add(kind, Id(unit), Name(unit), detail);
}
foreach (var legion in tables["legions"]) { Add("legion", Id(legion), Name(legion), Off(legion, "playable") ? "not playable" : ""); }
var secondChoices = tables["powerups"].SelectMany(p => Values(p, "subpowerups").Select(s => (Sub: s, Of: Name(p))))
    .GroupBy(t => t.Sub).ToDictionary(g => g.Key, g => g.First().Of);
foreach (var spell in tables["powerups"])
{
    var detail = secondChoices.TryGetValue(Id(spell), out var of) ? $"second choice of {of}" : Off(spell, "isenabled") ? "not offered" : "";
    Add("legion spell", Id(spell), Name(spell), detail);
}
foreach (var playstyle in tables["masterminds"])
{
    var id = Id(playstyle);
    var pascal = ProLeak.Core.World.GameIds.Pascal(id.EndsWith("_mastermind_id", StringComparison.Ordinal) ? id[..^"_mastermind_id".Length] : id);
    var number = Enum.GetNames(variants).Contains(pascal) ? Convert.ToInt32(Enum.Parse(variants, pascal)).ToString(System.Globalization.CultureInfo.InvariantCulture) : "";
    if (number.Length == 0) { Console.Error.WriteLine($"GameIds: {id} has no number in the game's code"); }
    Add("playstyle", id, Name(playstyle), number.Length > 0 ? $"number {number}" : "");
}
foreach (var research in tables["researches"]) { Add("research", Id(research), Name(research), ""); }
foreach (var ability in tables["abilities"]) { Add("ability", Id(ability), Name(ability), ""); }
foreach (var buff in tables["buffs"]) { Add("buff", Id(buff), Name(buff), ""); }
foreach (var wave in tables["waves"]) { Add("wave", Id(wave), Name(wave), $"wave {Value(wave, "levelnum")}"); }

// The emote wheel: the HUD's emote pictures, then an emote for each game coach but the standard one.
foreach (var file in Directory.GetFiles(emojis, "*.*", SearchOption.AllDirectories)
             .Where(f => f.EndsWith(".png", StringComparison.Ordinal) || f.EndsWith(".gif", StringComparison.Ordinal))
             .OrderBy(f => Path.GetFileName(f), StringComparer.OrdinalIgnoreCase))
{
    var name = Path.GetFileNameWithoutExtension(file);
    Add("emote", name, name, "");
}
foreach (var coach in tables["items"].Where(i => Value(i, "itemclass") == "gamecoach" && Id(i) != "standard_game_coach_item_id"))
{
    var name = Path.GetFileName(Value(coach, "itemimage"));
    Add("emote", name, name, $"with the {Name(coach)}");
}

var output = new Dictionary<string, object>
{
    ["game"] = File.ReadAllText(Path.Combine(game, "gameversion.txt")).Trim(),
    ["ids"] = ids,
};
Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(args[1]))!);
File.WriteAllText(args[1], JsonSerializer.Serialize(output, new JsonSerializerOptions { WriteIndented = true }) + "\n");
Console.WriteLine($"GameIds: {ids.Count} ids, " + string.Join(", ", ids.GroupBy(i => i["kind"]).Select(g => $"{g.Count()} {g.Key}")));
return 0;
