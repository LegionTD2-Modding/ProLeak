using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Runtime.Loader;
using System.Text.Json;
using System.Xml.Linq;
using ProLeak.Game.LocalServer;

// Writes the game values the docs show to a JSON file: those that live in the game's code (the
// Mastermind draw's tables, the mercenaries the game calls powerful), in the map's rules (the
// hourglass weights) and in the map's data (the leak shares of each wave, the bosses' fixed
// bounty). Reads the installed game, so it runs on a machine that has it.
if (args.Length != 2)
{
    Console.Error.WriteLine("usage: GameTables <game dir> <out.json>");
    return 2;
}
var game = Path.GetFullPath(args[0]);
var managed = Path.Combine(game, "Legion TD 2_Data", "Managed");
var mapZip = Path.Combine(game, "Legion TD 2_Data", "StreamingAssets", "Maps", "legiontd2.zip");
if (!File.Exists(Path.Combine(managed, "Natives.dll")) || !File.Exists(mapZip))
{
    Console.Error.WriteLine($"GameTables: no game at {game}");
    return 1;
}

// The game's assemblies, loaded apart from the tool's own; only Natives' plain code runs.
var context = new AssemblyLoadContext("game", isCollectible: true);
context.Resolving += (c, name) =>
{
    var path = Path.Combine(managed, name.Name + ".dll");
    return File.Exists(path) ? c.LoadFromAssemblyPath(path) : null;
};
var natives = context.LoadFromAssemblyPath(Path.Combine(managed, "Natives.dll"));
var variants = natives.GetType("aag.Natives.MastermindVariant", throwOnError: true)!;
var problems = new List<string>();
var tables = GameRollTables.Read(natives.GetType(GameRollTables.BuilderType, throwOnError: true)!, i => Enum.GetName(variants, i), problems);
foreach (var p in problems) { Console.Error.WriteLine($"GameTables: Mastermind draw: {p}"); }
var problemsBefore = problems.Count;

// Unit names and the barracks' mercenaries, from the classic map's units.
XDocument units;
using (var zip = ZipFile.OpenRead(mapZip))
using (var stream = zip.GetEntry("units.xml")!.Open()) { units = XDocument.Load(stream); }
static string Value(XElement row, string field) => (row.Element(field)?.Value ?? "").Split(":::").Last();
var rows = units.Root!.Elements("unit").ToDictionary(u => u.Attribute("id")!.Value, u => u);
string Name(string id) => rows.TryGetValue(id, out var row) && Value(row, "name") is { Length: > 0 } n ? n : id;
// What the players' barracks sell (the game also has test mercenaries).
var mercenaries = (rows["barracks_unit_id"].Element("unitssold")?.Value ?? "").Split(',')
    .Select(u => u.Split(":::").Last()).Where(u => u.Length > 0).Distinct().OrderBy(id => id, StringComparer.Ordinal).ToList();
var powerful = natives.GetType("aag.Natives.Extensions", throwOnError: true)!.GetMethod("IsPowerfulMercenary", BindingFlags.Public | BindingFlags.Static)!;
var powerfulOnes = mercenaries.Where(id => Convert.ToBoolean(powerful.Invoke(null, new object[] { id }))).ToList();

// Each wave's leak shares and a boss's fixed bounty, from the classic map's data.
static double Round(float value) => Math.Round(Convert.ToDouble(value), 4);
var map = ProLeak.Server.Data.MapData.Load(mapZip);
var leakShares = map.Waves.Select(w => new Dictionary<string, object>
{
    ["wave"] = w.Number, ["leaker"] = Round(w.Leak.Leaker), ["leaker_1v1"] = Round(w.Leak.Leaker1v1),
    ["catch"] = Round(w.Leak.Killer), ["hourglass"] = Round(w.Leak.Hourglass),
}).ToList();
var bossBounties = map.Waves.Where(w => w.BossLeakConstant > 0)
    .Select(w => new Dictionary<string, object> { ["wave"] = w.Number, ["bounty"] = Round(w.BossLeakConstant) }).ToList();

// The hourglass gold's weights by team size, from the map's rules (their Globals).
ProLeak.Rules.RuleSet rules;
using (var zip = ZipFile.OpenRead(mapZip))
using (var stream = zip.GetEntry("server_triggers.dll")!.Open())
using (var copy = new MemoryStream())
{
    stream.CopyTo(copy);
    copy.Position = 0;
    rules = ProLeak.Rules.RuleSet.Read(copy);
}
var globals = rules.Initials(ProLeak.Rules.DormantKnobs.Type);
object? Global(string field)
{
    if (globals.TryGetValue(field, out var value)) { return Math.Round(Convert.ToDouble(value), 4); }
    problems.Add($"the rules hold no {field}");
    return null;
}
var hourglass = new[] { (4, "4v4"), (3, "3v3"), (2, "2v2") }.Select(t => new Dictionary<string, object?>
{
    ["players"] = t.Item1,
    ["attacker"] = Global("HourglassMultiplierToAttacker" + t.Item2),
    ["others"] = Global("HourglassMultiplierToNonAttacker" + t.Item2),
}).ToList();

object Weights(IReadOnlyDictionary<string, double> table) =>
    table.OrderBy(kv => Name(kv.Key), StringComparer.Ordinal).Select(kv => new Dictionary<string, object> { ["unit"] = kv.Key, ["name"] = Name(kv.Key), ["weight"] = kv.Value }).ToList();
var output = new Dictionary<string, object?>
{
    ["game"] = File.ReadAllText(Path.Combine(game, "gameversion.txt")).Trim(),
    ["mastermind_pick_weights"] = Weights(tables.PickWeights),
    ["mastermind_role_weights"] = Weights(tables.RoleWeights),
    ["mastermind_skip_rules"] = tables.SkipRules.Select(r => new Dictionary<string, object?>
    {
        ["units"] = r.Units.Select(u => new Dictionary<string, object> { ["unit"] = u, ["name"] = Name(u) }).ToList(),
        ["percent"] = r.Percent, ["map"] = r.Map, ["elo_below"] = r.EloBelow, ["playstyle"] = r.Variant,
    }).ToList(),
    ["powerful_mercenaries"] = powerfulOnes.Select(u => new Dictionary<string, object> { ["unit"] = u, ["name"] = Name(u) }).ToList(),
    ["leak_shares"] = leakShares,
    ["boss_fixed_bounties"] = bossBounties,
    ["hourglass_weights"] = hourglass,
};
foreach (var p in problems.Skip(problemsBefore)) { Console.Error.WriteLine($"GameTables: {p}"); }
Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(args[1]))!);
File.WriteAllText(args[1], JsonSerializer.Serialize(output, new JsonSerializerOptions { WriteIndented = true }) + "\n");
Console.WriteLine($"GameTables: {tables.PickWeights.Count} pick weights, {tables.RoleWeights.Count} role weights, {tables.SkipRules.Count} skip rules, "
    + $"{powerfulOnes.Count} powerful mercenaries, {leakShares.Count} waves' leak shares, {bossBounties.Count} boss bounties");
return problems.Count == 0 ? 0 : 1;
