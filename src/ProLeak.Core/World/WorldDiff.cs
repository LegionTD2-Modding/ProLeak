using System;
using System.Collections.Generic;
using System.Linq;

namespace ProLeak.Core.World;

/// <summary>Turns two consecutive frames into the events that happened between them.</summary>
public static class WorldDiff
{
    /// <param name="before">The previous frame; null for the first frame, which fires nothing.</param>
    /// <param name="upgradesInto">True when the first unit type upgrades into the second; without it every
    /// change of a placed fighter's type counts as an upgrade.</param>
    public static IReadOnlyList<(string Event, IReadOnlyDictionary<string, object?> Fields)> Compare(
        WorldFrame? before, WorldFrame now, Func<string, string, bool>? upgradesInto = null)
    {
        var events = new List<(string, IReadOnlyDictionary<string, object?>)>();
        if (before == null) { return events; }
        void Add(string name, Dictionary<string, object?> fields) => events.Add((name, fields));

        if (before.Phase != now.Phase && now.Phase != "none")
        {
            if (before.Phase == "fight" && now.Phase == "build") { Add("wave.ended", new() { ["wave"] = before.Wave }); }
            Add("phase.changed", new() { ["phase"] = now.Phase, ["wave"] = now.Wave });
        }

        var oldUnits = before.Units.ToDictionary(u => u.Id);
        var newUnits = now.Units.ToDictionary(u => u.Id);
        foreach (var u in now.Units)
        {
            if (!oldUnits.TryGetValue(u.Id, out var o) || o.Generation != u.Generation) { continue; }
            if (o.Type != u.Type && u.Alive && u.Class == "ai_fighter")
            {
                var down = upgradesInto != null && upgradesInto(u.Type, o.Type) && !upgradesInto(o.Type, u.Type);
                Add(down ? "tower.downgraded" : "tower.upgraded",
                    new() { ["player"] = (int)u.Owner, ["unit"] = (int)u.Id, ["old_type"] = o.Type, ["new_type"] = u.Type });
            }
            if (o.Spell.Length > 0 && o.Spell != u.Spell)
            {
                Add("spell.removed", new() { ["player"] = (int)u.Owner, ["spell"] = o.Spell, ["unit"] = (int)u.Id });
            }
            if (u.Spell.Length > 0 && o.Spell != u.Spell)
            {
                Add("spell.placed", new() { ["player"] = (int)u.Owner, ["spell"] = u.Spell, ["unit"] = (int)u.Id });
            }
        }

        var oldPlayers = before.Players.ToDictionary(p => p.Slot);
        foreach (var t in now.Teams)
        {
            var nowSum = Leak(now, t, now.Wave);
            var oldSum = Leak(before, t, now.Wave);
            if (nowSum > oldSum && nowSum > 0)
            {
                Add("team.leaked", new()
                {
                    ["team"] = t.Id, ["wave"] = now.Wave, ["percent"] = nowSum, ["players"] = t.Players.Select(p => (int)p).ToList(),
                });
            }
            if (t.King >= 0 && newUnits.TryGetValue(t.King, out var king) && oldUnits.TryGetValue(t.King, out var oldKing))
            {
                if (king.Hp < oldKing.Hp && oldKing.Hp > 0)
                {
                    Add("king.damaged", new()
                    {
                        ["king"] = (int)king.Id, ["team"] = t.Id, ["amount"] = oldKing.Hp - king.Hp, ["hp"] = king.Hp, ["max_hp"] = king.MaxHp,
                    });
                }
                if (king.Hp <= 0 && oldKing.Hp > 0) { Add("king.died", new() { ["king"] = (int)king.Id, ["team"] = t.Id }); }
            }
        }

        foreach (var p in now.Players)
        {
            if (!oldPlayers.TryGetValue(p.Slot, out var o)) { continue; }
            foreach (var kv in p.MercsSent)
            {
                o.MercsSent.TryGetValue(kv.Key, out var oldList);
                var seen = oldList?.Count ?? 0;
                foreach (var type in kv.Value.Skip(seen))
                {
                    Add("mercenary.sent", new() { ["player"] = (int)p.Slot, ["target"] = (int)p.Attacking, ["type"] = type, ["wave"] = kv.Key });
                }
            }
            if (p.Spell != o.Spell && p.Spell.Length > 0)
            {
                Add("spell.chosen", new() { ["player"] = (int)p.Slot, ["spell"] = p.Spell });
            }
            foreach (var kv in p.KingUpgrades)
            {
                o.KingUpgrades.TryGetValue(kv.Key, out var was);
                if (kv.Value > was)
                {
                    Add("king.upgraded", new() { ["player"] = (int)p.Slot, ["team"] = p.Team, ["upgrade"] = kv.Key, ["level"] = kv.Value });
                }
            }
            if (p.Mastermind != o.Mastermind && p.Mastermind.Length > 0)
            {
                Add("mastermind.chosen", new() { ["player"] = (int)p.Slot, ["mastermind"] = p.Mastermind });
            }
            if (o.Rolls.Count > 0 && p.Rolls.Count > 0 && !o.Rolls.SequenceEqual(p.Rolls))
            {
                Add("roll.rerolled", new() { ["player"] = (int)p.Slot, ["old"] = o.Rolls.ToList(), ["new"] = p.Rolls.ToList() });
            }
            if (o.Connected && !p.Connected) { Add("player.disconnected", new() { ["player"] = (int)p.Slot }); }
            if (!o.Connected && p.Connected) { Add("player.reconnected", new() { ["player"] = (int)p.Slot }); }
            if (!o.Afk && p.Afk) { Add("player.afk", new() { ["player"] = (int)p.Slot }); }
        }
        return events;
    }

    private static float Leak(WorldFrame frame, TeamState team, int wave) =>
        frame.Players.Where(p => team.Players.Contains(p.Slot))
            .Sum(p => p.Leaked.TryGetValue(wave, out var v) ? v : 0f);
}
