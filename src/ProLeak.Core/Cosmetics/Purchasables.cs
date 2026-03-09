using System;
using System.Collections.Generic;
using System.Linq;
using ProLeak.Core.Text;

namespace ProLeak.Core.Cosmetics;

/// <summary>
/// The game assets players buy (the cosmetics), from the game's own data: every skin's folder
/// (an item's <c>skinpath</c>), the effects a skin brings (<c>itemvfx1</c>.. and its missile's
/// effect) with their sounds, and the monuments' pedestals. Only a local ProLeak server may
/// change, show or play them.
/// </summary>
public sealed class Purchasables
{
    /// <summary>The monuments' pedestal models (CardEquips).</summary>
    public const string MonumentModels = "Models/Characters/Aspect/Monument";

    private readonly List<string> _prefixes;
    private readonly HashSet<string> _paths;

    private Purchasables(List<string> prefixes, HashSet<string> paths)
    {
        _prefixes = prefixes;
        _paths = paths;
    }

    /// <summary>Whether players buy the asset at <paramref name="path"/> (a resource, effect or sound path).</summary>
    public bool Contains(string path) =>
        _paths.Contains(path) || _paths.Contains(Trimmed(path)) || _prefixes.Any(p => path.StartsWith(p, StringComparison.Ordinal));

    // An effect path is kept with and without ".pkfx".
    private static string Trimmed(string path) => path.EndsWith(".pkfx", StringComparison.Ordinal) ? path.Substring(0, path.Length - 5) : path;

    /// <summary>
    /// The set, from the data modules' JSON (entities by id, fields as text); null while any of
    /// them is still empty, as before the game loads its data.
    /// </summary>
    public static Purchasables? From(string itemsJson, string effectsJson, string projectilesJson)
    {
        var items = Module(itemsJson);
        var effects = Module(effectsJson);
        var projectiles = Module(projectilesJson);
        if (items == null || effects == null || projectiles == null) { return null; }
        var prefixes = new List<string> { "Skins/", MonumentModels };
        var paths = new HashSet<string>(StringComparer.Ordinal);
        void Effect(string id)
        {
            if (id.Length == 0 || !effects.TryGetValue(id, out var e)) { return; }
            foreach (var field in new[] { "pkfxpath", "pkfxpathdeath", "birthsound", "deathsound" })
            {
                var path = Field(e, field);
                if (path.Length > 0) { paths.Add(Trimmed(path)); }
            }
        }
        foreach (var item in items.Values)
        {
            var skin = Field(item, "skinpath");
            if (skin.Length > 0) { prefixes.Add(skin); }
            foreach (var kv in item.Where(kv => kv.Key.StartsWith("itemvfx", StringComparison.Ordinal) && !kv.Key.EndsWith("path", StringComparison.Ordinal)))
            {
                Effect(kv.Value as string ?? "");
            }
            if (Field(item, "itemunitmissile") is { Length: > 0 } missile && projectiles.TryGetValue(missile, out var p)) { Effect(Field(p, "targeteffect")); }
        }
        return new Purchasables(prefixes.Distinct().ToList(), paths);
    }

    private static Dictionary<string, IReadOnlyDictionary<string, object?>>? Module(string json)
    {
        if (JsonTree.Parse(json) is not IReadOnlyDictionary<string, object?> all || all.Count == 0) { return null; }
        var rows = new Dictionary<string, IReadOnlyDictionary<string, object?>>(StringComparer.Ordinal);
        foreach (var kv in all)
        {
            if (kv.Value is IReadOnlyDictionary<string, object?> row) { rows[kv.Key] = row; }
        }
        return rows;
    }

    private static string Field(IReadOnlyDictionary<string, object?> row, string field) => row.TryGetValue(field, out var v) && v is string s ? s : "";
}
