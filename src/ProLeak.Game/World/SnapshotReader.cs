using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using aag.Natives;
using aag.Natives.Api;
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

    private readonly Dictionary<short, long> _aliveSince = new();
    private readonly Dictionary<string, string> _classes = new();

    public WorldFrame? Read(long frame)
    {
        var playing = PlayerApi.GetPlayingPlayers();
        if (playing == null || playing.Count == 0) { return null; }
        var units = ReadUnits(frame);
        var teams = Teams(playing, units);
        var me = Assets.Api.ClientApi.GetLocalPlayer();
        var selected = Selected();
        return new WorldFrame
        {
            Frame = frame,
            Wave = Assets.Api.HudApi.GetWaveNumber(),
            Phase = Snapshot.Phase switch
            {
                ServerMatchPhase.Intermission => "build",
                ServerMatchPhase.WaveInProgress => "fight",
                ServerMatchPhase.Spawning => "fight",
                _ => "none",
            },
            Players = playing.Select(p => ReadPlayer(p, teams, p == me ? selected : Array.Empty<short>())).ToList(),
            Teams = teams,
            Units = units,
        };
    }

    private List<UnitState> ReadUnits(long frame)
    {
        var list = new List<UnitState>();
        var props = Snapshot.UnitProperties;
        var t = Snapshot.RenderTime;
        for (short id = 0; id < props.Length; id++)
        {
            var p = props[id];
            var type = p?.UnitType.Get() ?? "";
            var alive = p != null && type.Length > 0 && Snapshot.CachedActive[id];
            if (!alive)
            {
                _aliveSince.Remove(id);
                continue;
            }
            if (!_aliveSince.TryGetValue(id, out var since))
            {
                since = frame;
                _aliveSince[id] = since;
            }
            var pos = p!.Position.CurrentPosition;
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
                Generation = since,
                Tower = p.TowerUnit,
                Fighter = p.FighterUnit,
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
            Mastermind = legion.IndexOf("mastermind", StringComparison.Ordinal) >= 0 ? p.ChosenVariant.ToString() : "",
            Spell = p.PowerupSelected.Get() ?? "",
            Rolls = p.Rolls.Get()?.ToList() ?? new List<string>(),
            KingUpgrades = Enumerable.Range(0, KingResearches.Length)
                .ToDictionary(i => KingUpgradeNames[i], i => PlayerApi.GetResearchLevel(slot, KingResearches[i])),
            MercsSent = ByWave(p.MercenariesSentPerWave),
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
        if (GlobalsType == null || AccessTools.Field(GlobalsType, "LaneRegion")?.GetValue(null) is not Array regions
            || slot >= regions.Length || regions.GetValue(slot) is not aag.Natives.Lib.Primitives.Region region)
        {
            return Array.Empty<float>();
        }
        var a = region.Area;
        return new[] { a.BottomLeft.x, a.BottomLeft.z, a.TopRight.x, a.TopRight.z };
    }

    private static IReadOnlyList<short> Selected()
    {
        var game = GameType == null ? null : AccessTools.Property(GameType, "Z")?.GetValue(null);
        if (game == null) { return Array.Empty<short>(); }
        var member = (object?)AccessTools.Field(GameType, "SelectedUnits")?.GetValue(game)
                     ?? AccessTools.Property(GameType, "SelectedUnits")?.GetValue(game);
        return member is IEnumerable items ? items.OfType<short>().ToList() : Array.Empty<short>();
    }
}
