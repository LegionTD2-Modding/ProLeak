using System;
using System.Collections.Generic;
using System.Linq;
using ProLeak.Core.Requests;

namespace ProLeak.Core.Tests;

/// <summary>A game's state as the request checks read it, set by each test.</summary>
internal sealed class FakeRequestFacts : IRequestFacts
{
    public int LocalPlayer { get; set; } = 3;
    public string? Off { get; set; }
    public Dictionary<int, (int Owner, string Type)> Units { get; } = new();
    public Dictionary<int, List<string>> Sold { get; } = new();
    public Dictionary<int, List<string>> Trained { get; } = new();
    public List<string> Offered { get; } = new();
    public Dictionary<int, List<string>> Abilities { get; } = new();
    public HashSet<int> Sellable { get; } = new();
    public HashSet<int> Downgradable { get; } = new();
    public HashSet<int> SpellTargets { get; } = new();
    public Dictionary<string, int> Levels { get; } = new();
    public Func<int, string, string> UnitAffordance { get; set; } = (_, _) => "Ready";
    public Func<string, int, string> ResearchAffordance { get; set; } = (_, _) => "Ready";
    public List<string> Spells { get; } = new();
    public Dictionary<string, List<string>> Subs { get; } = new();
    public List<string> Masterminds { get; } = new();
    public List<string> Fighters { get; } = new();
    public List<int> SavedExclusions { get; } = new();
    public int Picks { get; set; } = 1;
    public Dictionary<string, int> Statuses { get; } = new();
    public Dictionary<string, (string Key, IReadOnlyList<string> Args)> Signals { get; } = new();
    public (float MinX, float MaxX, float MinZ, float MaxZ) Bounds { get; set; } = (-10f, 10f, -40f, 40f);
    public List<int> Emotes { get; } = new() { 0, 1, 2, 40 };
    public Func<string, string> Filter { get; set; } = s => s;

    public bool UnitExists(int unit) => Units.ContainsKey(unit);
    // Thrown by OwnerOf when set, as a game call that fails underneath a fact.
    public Exception? Failure { get; set; }

    public int OwnerOf(int unit) => Failure != null ? throw Failure : Units[unit].Owner;
    public string TypeOf(int unit) => Units[unit].Type;
    public IReadOnlyList<string> UnitsSold(int unit) => Sold.TryGetValue(unit, out var l) ? l : new List<string>();
    public IReadOnlyList<string> UnitsTrained(int unit) => Trained.TryGetValue(unit, out var l) ? l : new List<string>();
    public IReadOnlyList<string> ResearchesOffered() => Offered;
    public IReadOnlyList<int> OwnUnits() => Units.Where(kv => kv.Value.Owner == LocalPlayer).Select(kv => kv.Key).ToList();
    public string CanAffordUnit(int builder, string type) => UnitAffordance(builder, type);
    public string CanAffordResearch(string research, int level) => ResearchAffordance(research, level);
    public int ResearchLevel(string research) => Levels.TryGetValue(research, out var l) ? l : 0;
    public bool CanSell(int unit) => Sellable.Contains(unit);
    public bool CanDowngrade(int unit) => Downgradable.Contains(unit);
    public bool CanTakeSpell(int unit) => SpellTargets.Contains(unit);
    public IReadOnlyList<string> AbilitiesOf(int unit) => Abilities.TryGetValue(unit, out var l) ? l : new List<string>();
    public IReadOnlyList<string> SpellChoices() => Spells;
    public IReadOnlyList<string> SubSpells(string spell) => Subs.TryGetValue(spell, out var l) ? l : new List<string>();
    public IReadOnlyList<string> MastermindChoices() => Masterminds;
    public int LockInPicks() => Picks;
    public IReadOnlyList<string> LockInFighters() => Fighters;
    public IReadOnlyList<int> MegamindExclusions() => SavedExclusions;
    public IReadOnlyDictionary<string, int> PlaystyleStatuses() => Statuses;
    public (string Key, IReadOnlyList<string> Args)? HudSignal(string module, string id) =>
        Signals.TryGetValue(module + "/" + id, out var s) ? s : null;
    public bool OnMap(float x, float z) => x >= Bounds.MinX && x <= Bounds.MaxX && z >= Bounds.MinZ && z <= Bounds.MaxZ;
    public IReadOnlyList<int> EmotesOffered() => Emotes;
    public string EmoteAnimation(int index) => index == 40 ? "simple" : "bounce" + index;
    public string ChatFiltered(string text) => Filter(text);
}
