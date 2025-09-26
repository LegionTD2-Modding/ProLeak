using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using aag.Natives;
using aag.Natives.Api;
using aag.Natives.Lib.Properties;
using HarmonyLib;
using ProLeak.Core.World;

namespace ProLeak.Game.World;

/// <summary>
/// Copies the game's player and unit tables into a <see cref="WorldFrame"/>. The only code that
/// reads those game types for the world API. Main thread, after the game has started.
/// </summary>
internal sealed class SnapshotReader
{
    private static readonly string[] KingResearches = { "king_attack_research_id", "king_regen_research_id", "king_spell_research_id" };
    private static readonly string[] KingUpgradeNames = { "attack", "regen", "spell" };

    // Globals and Game are internal game types with static initializers; reached by reflection, never at startup.
    private static readonly Type? GlobalsType = AccessTools.TypeByName("Assets.Features.Globals");
    private static readonly Type? GameType = AccessTools.TypeByName("Assets.Services.Game");
    private static readonly System.Reflection.FieldInfo? LaneRegion = GlobalsType == null ? null : AccessTools.Field(GlobalsType, "LaneRegion");
    private static readonly System.Reflection.PropertyInfo? GameInstance = GameType == null ? null : AccessTools.Property(GameType, "Z");
    private static readonly System.Reflection.FieldInfo? SelectedField = GameType == null ? null : AccessTools.Field(GameType, "SelectedUnits");
    private static readonly System.Reflection.PropertyInfo? SelectedProperty = GameType == null ? null : AccessTools.Property(GameType, "SelectedUnits");

    private readonly Func<bool> _inGame;
    private readonly QuietProbe _probe = new(2);
    private UnitGenerations? _generations;
    private bool _seeding = true;
    private readonly Dictionary<string, string> _classes = new();

    /// <param name="inGame">True while connected to a game server.</param>
    public SnapshotReader(Func<bool> inGame) => _inGame = inGame;

    // The game's playing players, or null outside a match (asked sparingly, see QuietProbe).
    private IList<ushort>? Playing()
    {
        var now = UnityEngine.Time.realtimeSinceStartup;
        if (!_probe.MayAsk(_inGame(), now)) { return null; }
        var playing = PlayerApi.GetPlayingPlayers();
        var empty = playing == null || playing.Count == 0;
        _probe.Answered(empty, now);
        return empty ? null : playing;
    }

    /// <summary>A new game or a reconnect: every unit seen from now on is new.</summary>
    public void Reset()
    {
        _generations?.Reset();
        _seeding = true;
    }

    /// <summary>
    /// Updates which ids hold a unit. Runs every frame of a game, read or not, so a unit that dies
    /// and a new one on the same id never share a generation.
    /// </summary>
    public void Track()
    {
        if (Playing() != null) { Scan(); }
    }

    private void Scan()
    {
        var props = Snapshot.UnitProperties;
        _generations ??= new UnitGenerations(props.Length);
        for (short id = 0; id < props.Length; id++)
        {
            _generations.Observe(id, Present(props[id], id));
        }
        _seeding = false;
    }

    // Active, or a tower the game hid for the wave (its fighter fights in its place).
    private bool Present(UnitProperties? p, short id)
    {
        if (p == null) { return false; }
        if (Snapshot.CachedActive[id]) { return (p.UnitType.Get() ?? "").Length > 0; }
        // Only a unit already present can turn into a hidden tower, except on the first scan of a
        // game, which may start in the middle of a wave.
        return (_seeding || _generations!.Present(id)) && Hidden(p) && (p.UnitType.Get() ?? "").Length > 0;
    }

    private static bool Hidden(UnitProperties p) => (p.Flags.Get() & TargetFilter.Hidden) != 0;

    public WorldFrame? Read(long frame)
    {
        var playing = Playing();
        if (playing == null) { return null; }
        Scan();
        var units = ReadUnits();
        var teams = Teams(playing, units);
        var me = Assets.Api.ClientApi.GetLocalPlayer();
        var selected = Selected();
        var world = new WorldFrame
        {
            Frame = frame,
            Wave = Assets.Api.HudApi.GetWaveNumber(),
            // The client never receives the server's match phase; the game sets this flag on the
            // spawning event (and on the day theme sent after a reconnect) and clears it at intermission.
            Phase = VisibilityApi.CachedIsBattlePhase ? "fight" : "build",
            Players = playing.Select(p => ReadPlayer(p, teams, p == me ? selected : Array.Empty<short>())).ToList(),
            Teams = teams,
            Units = units,
        };
        world.FillSentFromReceived();
        return world;
    }

    private List<UnitState> ReadUnits()
    {
        var list = new List<UnitState>();
        var props = Snapshot.UnitProperties;
        var t = Snapshot.RenderTime;
        for (short id = 0; id < props.Length; id++)
        {
            if (!_generations!.Present(id)) { continue; }
            var p = props[id];
            var type = p.UnitType.Get() ?? "";
            var pos = p.Position.CurrentPosition;
            list.Add(new UnitState
            {
                Id = id,
                Type = type,
                Owner = p.Owner.Get(),
                Class = ClassOf(type),
                Hp = p.Hp.GetLife(t),
                MaxHp = p.Hp.GetMaxLife(t),
                Mana = p.Mana.GetLife(t),
                MaxMana = p.Mana.GetMaxLife(t),
                X = pos.x,
                Z = pos.z,
                Alive = Snapshot.CachedAlive[id],
                Hidden = !Snapshot.CachedActive[id],
                Generation = _generations!.Of(id),
                Tower = GameWorld.TowerOf(id),
                Fighter = GameWorld.FighterOf(id),
                Target = p.AttackTarget.Get(),
                TargetedBy = p.AttackTargetedBy.Get()?.ToList() ?? new List<short>(),
                Upgrades = p.Upgrades?.ToList() ?? new List<string>(),
                Researches = p.Researches?.ToList() ?? new List<string>(),
                Abilities = p.ExtraAbilities.Get()?.ToList() ?? new List<string>(),
                Buffs = p.Buffs.UniqueBuffTypes.ToDictionary(b => b, b => p.Buffs.GetCount(b)),
            });
        }
        return list;
    }

    private string ClassOf(string type)
    {
        if (!_classes.TryGetValue(type, out var cls))
        {
            cls = MapApi.Get("units", type, "unitclass") ?? "";
            _classes[type] = cls;
        }
        return cls;
    }

    private static List<TeamState> Teams(IList<ushort> playing, List<UnitState> units)
    {
        var teams = new List<TeamState>();
        foreach (var p in playing)
        {
            if (teams.Any(t => t.Players.Contains(p))) { continue; }
            var members = playing.Where(o => o == p || PlayerApi.IsPlayerAlly(p, o)).ToList();
            var king = units.FirstOrDefault(u => u.Class == "ai_king" && members.Any(m => m == u.Owner || PlayerApi.IsPlayerAlly(m, u.Owner)));
            teams.Add(new TeamState { Id = teams.Count, Players = members, King = king?.Id ?? (short)-1 });
        }
        return teams;
    }

    private static PlayerState ReadPlayer(ushort slot, List<TeamState> teams, IReadOnlyList<short> selected)
    {
        var p = Snapshot.PlayerProperties[slot];
        var legion = p.LegionUnitType.Get() ?? "";
        var lane = Lane(slot);
        return new PlayerState
        {
            Slot = slot,
            Name = p.Name.Get() ?? "",
            Team = teams.FindIndex(t => t.Players.Contains(slot)),
            Gold = p.Gold.Get(),
            Mythium = p.Mythium.Get(),
            Income = p.Income.Get(),
            Workers = p.Workers.Get(),
            Food = p.FoodUsed.Get(),
            FoodCap = p.FoodCap.Get(),
            Value = p.Value.Get(),
            Connected = p.IsConnected.Get(),
            Afk = p.Afk.Get(),
            Attacking = p.DefenderPlayer.Get(),
            Defending = p.AttackerPlayer.Get(),
            Legion = legion,
            Mastermind = GameIds.Mastermind(p.ChosenVariant.ToString()),
            Spell = p.PowerupSelected.Get() ?? "",
            Rolls = p.Rolls.Get()?.ToList() ?? new List<string>(),
            KingUpgrades = Enumerable.Range(0, KingResearches.Length)
                .ToDictionary(i => KingUpgradeNames[i], i => PlayerApi.GetResearchLevel(slot, KingResearches[i])),
            MercsReceived = ByWave(p.MercenariesReceivedPerWave),
            Leaked = p.LeakedPercentPerWave.ToDictionary(kv => kv.Key, kv => kv.Value),
            Selected = selected,
            Lane = lane,
        };
    }

    private static Dictionary<int, IReadOnlyList<string>> ByWave(Dictionary<int, List<string>> lists) =>
        lists.ToDictionary(kv => kv.Key, kv => (IReadOnlyList<string>)kv.Value.ToList());

    private static IReadOnlyList<float> Lane(ushort slot)
    {
        if (LaneRegion?.GetValue(null) is not Array regions
            || slot >= regions.Length || regions.GetValue(slot) is not aag.Natives.Lib.Primitives.Region region)
        {
            return Array.Empty<float>();
        }
        var a = region.Area;
        return new[] { a.BottomLeft.x, a.BottomLeft.z, a.TopRight.x, a.TopRight.z };
    }

    private static IReadOnlyList<short> Selected()
    {
        var game = GameInstance?.GetValue(null);
        if (game == null) { return Array.Empty<short>(); }
        var member = SelectedField?.GetValue(game) ?? SelectedProperty?.GetValue(game);
        return member is IEnumerable items ? items.OfType<short>().ToList() : Array.Empty<short>();
    }
}
