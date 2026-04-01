using System;
using System.Collections.Generic;
using System.Linq;
using ProLeak.Core.Recording;
using aag.Natives;
using aag.Natives.Lib.Networking.Common;
using aag.Natives.Lib.Networking.Messages;
using aag.Natives.Lib.Primitives;

namespace ProLeak.Game.Recording;

/// <summary>A message a spectator's playback adds, at a record tick, as its tag, subject and payload.</summary>
internal sealed class BoardMessage
{
    public BoardMessage(long tick, byte tag, ushort subject, byte[] payload)
    {
        Tick = tick;
        Tag = tag;
        Subject = subject;
        Payload = payload;
    }

    public long Tick { get; }
    public byte Tag { get; }
    public ushort Subject { get; }
    public byte[] Payload { get; }
}

/// <summary>
/// The messages that open the whole board to a spectator (<see cref="OpenBoard"/>), read from a
/// recording: each tower of the other team stands from the build phase of the wave its fighter
/// appears in, as that fighter shows it (its type, place, abilities and value); every player's
/// opening, which only a spectator is sent, follows from their wave 1 fighters.
/// </summary>
internal static class BoardFeed
{
    private const int FirstWave = 1;
    // A placed tower, as the recorded team's own towers show it: a building and a ghost.
    private const TargetFilter Placed = TargetFilter.Building | TargetFilter.Ghost;

    /// <summary>
    /// When each wave's build phase began and when the wave started (record ticks), for the waves
    /// the recording saw start: a wave's number is last set as its build phase begins, and its
    /// timer is last set to when it starts.
    /// </summary>
    public static IReadOnlyList<BoardWave> Waves(IReadOnlyList<DemoRecord> records, Func<DemoRecord, string> name)
    {
        var buildStarts = new Dictionary<int, long>();
        var waveStarts = new Dictionary<int, long>();
        var wave = 0;
        foreach (var r in records)
        {
            if (r.Kind != DemoKind.Server || r.Payload == null) { continue; }
            var n = name(r);
            if (n == nameof(SetWaveNumberMessage))
            {
                wave = Decode<SetWaveNumberMessage>(r.Payload).waveNumber;
                if (wave >= FirstWave && !waveStarts.ContainsKey(wave)) { buildStarts[wave] = r.Tick; }
            }
            else if (n == nameof(SetWaveTimeMessage) && wave >= FirstWave)
            {
                waveStarts[wave] = Decode<SetWaveTimeMessage>(r.Payload).endTick;
            }
        }
        return buildStarts.Where(b => waveStarts.TryGetValue(b.Key, out var s) && s > b.Value)
            .Select(b => new BoardWave(b.Key, b.Value, waveStarts[b.Key])).OrderBy(w => w.Number).ToList();
    }

    /// <summary>
    /// The messages to add, read from <paramref name="records"/>. Main thread or away from it, once
    /// the client has loaded a map (the unit types a keyframe names are the map's).
    /// </summary>
    public static IReadOnlyList<BoardMessage> Plan(IReadOnlyList<DemoRecord> records, Func<DemoRecord, string> name)
    {
        var fighters = new List<BoardFighter>();
        var keyframes = new Dictionary<(int, int), ForceSyncUnitMessage>();
        var towers = new Dictionary<(short, int), ForceSyncUnitMessage>();
        var mentions = new List<(long, short)>();
        var pairs = new List<(ForceSyncUnitMessage Fighter, short Tower)>();
        var mercenaries = new List<(long, int)>();
        for (var i = 0; i < records.Count; i++)
        {
            var r = records[i];
            if (r.Kind != DemoKind.Server || r.Payload == null) { continue; }
            switch (name(r))
            {
                case nameof(RefreshMercenariesReceivedMessage):
                    mercenaries.Add((r.Tick, i));
                    break;
                case nameof(UnitKilledEventMessage):
                    mentions.Add((r.Tick, Decode<UnitKilledEventMessage>(r.Payload).unit));
                    break;
                case nameof(ForceHideUnitMessage):
                    mentions.Add((r.Tick, Decode<ForceHideUnitMessage>(r.Payload).unit));
                    break;
                case nameof(ForceSyncUnitBatchMessage):
                    var batch = Decode<ForceSyncUnitBatchMessage>(r.Payload);
                    var list = batch.keyframesList ?? new List<ForceSyncUnitMessage>();
                    for (var k = 0; k < list.Count; k++)
                    {
                        var kf = list[k];
                        if (!kf.isNewUnit) { continue; }
                        mentions.Add((r.Tick, kf.unit));
                        if (kf.towerUnit >= 0)
                        {
                            fighters.Add(new BoardFighter(r.Tick, kf.towerUnit, kf.owner, kf.unitType, i, k));
                            keyframes[(i, k)] = kf;
                            pairs.Add((kf, kf.towerUnit));
                        }
                        else if ((kf.flags & Placed) == Placed && kf.owner >= 1 && kf.owner <= 8)
                        {
                            towers[(kf.unit, kf.owner)] = kf;
                        }
                    }
                    break;
            }
        }
        var waves = Waves(records, name);
        var (abilities, buffs) = TowerOnly(pairs.Where(p => towers.ContainsKey((p.Tower, p.Fighter.owner))).Select(p => (p.Fighter, towers[(p.Tower, p.Fighter.owner)])));
        var messages = new List<BoardMessage>();
        foreach (var step in OpenBoard.Plan(waves, fighters, towers.Keys.ToList(), mentions, mercenaries))
        {
            switch (step.Kind)
            {
                case BoardStepKind.ShowTower:
                    var batch = new ForceSyncUnitBatchMessage();
                    messages.Add(new BoardMessage(step.Tick, batch.Tag, batch.Subject,
                        TowerOf(keyframes[(step.Record, step.Index)], step.Tower, step.Tick, abilities, buffs)));
                    break;
                case BoardStepKind.HideTower:
                    var hide = new ForceHideUnitMessage { tick = step.Tick, unit = step.Tower };
                    messages.Add(new BoardMessage(step.Tick, hide.Tag, hide.Subject, WireBytes.Encode(hide)));
                    break;
                case BoardStepKind.Resend:
                    var again = records[step.Record];
                    messages.Add(new BoardMessage(step.Tick, again.Tag, again.Subject, again.Payload!));
                    break;
            }
        }
        return messages;
    }

    // What a placed tower carries beyond its fighter (its sell ability, its build-phase buff), as
    // most of the recorded team's own towers show it (an upgrade of this phase shows its downgrade
    // in place of the sell); nothing when the recording holds no such pair.
    private static (IReadOnlyList<ushort> Abilities, IReadOnlyList<ushort> Buffs) TowerOnly(
        IEnumerable<(ForceSyncUnitMessage Fighter, ForceSyncUnitMessage Tower)> pairs)
    {
        var abilities = new Dictionary<ushort, int>();
        var buffs = new Dictionary<ushort, int>();
        var count = 0;
        foreach (var (fighter, tower) in pairs)
        {
            count++;
            foreach (var a in (tower.extraAbilities ?? new List<ushort>()).Except(fighter.extraAbilities ?? new List<ushort>()).Distinct())
            {
                abilities[a] = abilities.TryGetValue(a, out var n) ? n + 1 : 1;
            }
            foreach (var b in (tower.extraBuffs ?? new List<ushort>()).Except(fighter.extraBuffs ?? new List<ushort>()).Distinct())
            {
                buffs[b] = buffs.TryGetValue(b, out var n) ? n + 1 : 1;
            }
        }
        IReadOnlyList<ushort> Most(Dictionary<ushort, int> seen) => seen.Where(kv => kv.Value * 2 > count).Select(kv => kv.Key).OrderBy(k => k).ToList();
        return (Most(abilities), Most(buffs));
    }

    // The tower a fighter fights for, standing where the fighter was made: the fighter's keyframe
    // as the tower's (it neither moves nor fights). New, or a full sync of a tower the client has.
    private static byte[] TowerOf(ForceSyncUnitMessage kf, short tower, long tick, IReadOnlyList<ushort> abilities, IReadOnlyList<ushort> buffs)
    {
        var flags = (kf.flags & ~TargetFilter.Uncontrollable) | Placed;
        return WireBytes.Write(typeof(ForceSyncUnitBatchMessage).Assembly, o =>
        {
            var w = o as INetworkWriter ?? throw new InvalidOperationException("the game's writer is no network writer");
            w.Write(tick);
            w.Write(1);                                   // one unit in the batch
            w.Write(tick);
            w.Write(tower);
            w.Write(true);                                // new to the client
            w.Write(kf.creationPosition);
            w.Write(new Velocity(0f, 0f));
            w.Write(kf.facing);
            w.Write(aag.Natives.Api.MapApi.SerializeUnitType(kf.unitType));
            w.Write(kf.owner);
            w.Write(kf.color);
            w.Write(kf.lastLife);
            w.Write(kf.lastRegen);
            w.Write(kf.maxLife);
            w.Write(kf.lastMana);
            w.Write(kf.lastManaRegen);
            w.Write(kf.maxMana);
            w.Write(kf.speed);
            w.Write(kf.baseDamage);
            w.Write(kf.bonusDamage);
            w.Write(kf.damageReduction);
            w.Write(kf.flatDamageReduction);
            w.Write(kf.lifesteal);
            w.Write(kf.flatLifesteal);
            w.Write(NoUnit);                              // attack target
            w.Write(Array.Empty<short>());                // targeted by
            w.Write(flags);
            w.Write((kf.extraAbilities ?? new List<ushort>()).Concat(abilities).Distinct().ToArray());
            w.Write((kf.extraBuffs ?? new List<ushort>()).Concat(buffs).ToArray());
            w.Write(kf.buildingsBuilt ?? "");
            w.Write(kf.unitsTrained ?? "");
            w.Write(kf.firstItemProgress);
            w.Write((kf.trainingQueueTypes ?? new List<string>()).ToArray());
            w.Write(kf.unitsSold ?? "");
            w.Write((kf.supplierCounts ?? new List<int>()).ToArray());
            w.Write((kf.supplierProgresses ?? new List<float>()).ToArray());
            w.Write(kf.modelScale);
            w.Write(NoUnit);                              // tower unit: it is the tower
            w.Write(NoUnit);                              // summoner tower unit
            w.Write(kf.attackRange);
            w.Write(kf.creationPosition);
            w.Write(kf.totalUnitValue);
            w.Write(kf.extraValueFromBoosts);
        });
    }

    private const short NoUnit = -1;

    private static T Decode<T>(byte[] payload) where T : class =>
        WireBytes.Decode(typeof(T), payload) as T ?? throw new InvalidOperationException($"{typeof(T).Name} could not be read");
}
