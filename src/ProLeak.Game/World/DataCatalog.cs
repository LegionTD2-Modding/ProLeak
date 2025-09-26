using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using aag.GameData.Reader;
using HarmonyLib;
using ProLeak.Core.Text;

namespace ProLeak.Game.World;

/// <summary>
/// Reads the game's data tables (units, legions, waves, powerups, masterminds, researches, ...).
/// The table keeps its entries in a private dictionary keyed by (module, entity, field); the index
/// of entities and fields is rebuilt when the table changes size. Main thread.
/// </summary>
internal sealed class DataCatalog
{
    // Fields that hold lists; every other field is one value, even when its text has commas.
    private static readonly HashSet<string> ListFields = new(StringComparer.Ordinal)
    {
        "upgradesto", "upgradesfrom", "abilities", "unitssold", "buffs", "subpowerups",
    };

    private static readonly System.Reflection.FieldInfo? EntriesField = AccessTools.Field(typeof(FieldTable), "dict");

    private int _indexedKeys = -1;
    private bool _warned;

    /// <summary>Told once when the table no longer keeps its entries where the index reads them.</summary>
    public Action<string>? Warn { get; set; }
    private readonly Dictionary<string, Dictionary<string, List<string>>> _index = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string> _modules = new(StringComparer.Ordinal);
    private Dictionary<string, (string, string)>? _byDescription;

    private FieldTable? Table() => ReaderApi.Loaded ? ReaderApi.GetDataTable() : null;

    private void Index(FieldTable table)
    {
        var count = table.GetKeyCount();
        if (count == _indexedKeys) { return; }
        _index.Clear();
        _modules.Clear();
        _byDescription = null;
        if (EntriesField?.GetValue(table) is not IDictionary dict)
        {
            if (!_warned)
            {
                _warned = true;
                Warn?.Invoke("game data: FieldTable.dict not found; proleak.data lookups return nothing");
            }
            return;                         // left unindexed, so the next request tries again
        }
        foreach (var key in dict.Keys.OfType<FieldKey>())
        {
            if (!_index.TryGetValue(key.module, out var entities))
            {
                _index[key.module] = entities = new Dictionary<string, List<string>>(StringComparer.Ordinal);
            }
            if (!entities.TryGetValue(key.entity, out var fields)) { entities[key.entity] = fields = new List<string>(); }
            fields.Add(key.field);
        }
        _indexedKeys = count;
    }

    /// <summary>
    /// Every entity of a module with all its fields, as one JSON object keyed by entity id; "{}"
    /// before the tables load. Built once per table size, so a plugin reading the whole module
    /// costs one call.
    /// </summary>
    public string ModuleJson(string module)
    {
        var table = Table();
        if (table == null) { return "{}"; }
        Index(table);
        if (_modules.TryGetValue(module, out var cached)) { return cached; }
        var records = new SortedDictionary<string, object?>(StringComparer.Ordinal);
        if (_index.TryGetValue(module, out var entities))
        {
            foreach (var kv in entities)
            {
                var record = new Dictionary<string, object?>(StringComparer.Ordinal);
                foreach (var field in kv.Value)
                {
                    var value = table.Get(module, kv.Key, field);
                    record[field] = ListFields.Contains(field) ? (object)ListOf(value) : TextOf(value);
                }
                records[kv.Key] = record;
            }
        }
        var json = Json.Write(records);
        _modules[module] = json;
        return json;
    }

    // An empty cell holds a null string, which the game's own ToString cannot print.
    private static string TextOf(FieldValue? value) => value?.Value ?? "";

    private static List<string> ListOf(FieldValue? value) =>
        string.IsNullOrEmpty(value?.Value) ? new List<string>() : value!.ToStringList();

    /// <summary>
    /// The unit type or research whose description key is <paramref name="description"/>, as
    /// ("units" or "researches", id), or null. Signals to teammates name what they are about this way.
    /// </summary>
    public (string Module, string Id)? ByDescription(string description)
    {
        var table = Table();
        if (table == null) { return null; }
        Index(table);
        if (_byDescription == null)
        {
            _byDescription = new Dictionary<string, (string, string)>(StringComparer.Ordinal);
            foreach (var module in new[] { "units", "researches" })
            {
                if (!_index.TryGetValue(module, out var entities)) { continue; }
                foreach (var kv in entities)
                {
                    if (!kv.Value.Contains("description")) { continue; }
                    var key = TextOf(table.Get(module, kv.Key, "description"));
                    if (key.Length > 0 && !_byDescription.ContainsKey(key)) { _byDescription[key] = (module, kv.Key); }
                }
            }
        }
        return _byDescription.TryGetValue(description, out var hit) ? hit : null;
    }

    /// <summary>One field as text, or null.</summary>
    public string? Field(string module, string entity, string field)
    {
        var table = Table();
        if (table == null || !table.ContainsKey(module, entity, field)) { return null; }
        return TextOf(table.Get(module, entity, field));
    }
}
