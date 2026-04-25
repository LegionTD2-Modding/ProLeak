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
        return OpenBoard.Fought(buildStarts.Where(b => waveStarts.TryGetValue(b.Key, out var s) && s > b.Value)
            .Select(b => new BoardWave(b.Key, b.Value, waveStarts[b.Key])));
    }

    /// <summary>Each fighter the recording shows as it appears (any team), in order.</summary>
    public static IReadOnlyList<BoardFighter> Fighters(IReadOnlyList<DemoRecord> records, Func<DemoRecord, string> name)
    {
        var fighters = new List<BoardFighter>();
        for (var i = 0; i < records.Count; i++)
        {
            var r = records[i];
            if (r.Kind != DemoKind.Server || r.Payload == null || name(r) != nameof(ForceSyncUnitBatchMessage)) { continue; }
            var list = Decode<ForceSyncUnitBatchMessage>(r.Payload).keyframesList ?? new List<ForceSyncUnitMessage>();
            for (var k = 0; k < list.Count; k++)
            {
                if (list[k].isNewUnit && list[k].towerUnit >= 0) { fighters.Add(new BoardFighter(r.Tick, list[k].towerUnit, list[k].owner, list[k].unitType, i, k)); }
            }
        }
        return fighters;
    }

    /// <summary>
    /// The mythium each player spent in each wave's build phase: the mercenaries they sent and the
    /// king upgrades they bought, as the wave's RefreshMercenariesReceivedMessage lists them (each
    /// upgrade costs its research's mythium). A player whose upgrade <paramref name="mythiumCost"/>
    /// does not know is left out of that wave. Once the client has loaded a map.
    /// </summary>
    public static IReadOnlyDictionary<(int Wave, int Player), int> Spending(IReadOnlyList<DemoRecord> records, Func<DemoRecord, string> name,
        IReadOnlyList<BoardWave> waves, Func<string, int?> mythiumCost)
    {
        var spending = new Dictionary<(int, int), int>();
        var ordered = waves.OrderBy(w => w.Number).ToList();
        for (var i = 0; i < ordered.Count; i++)
        {
            var end = i + 1 < ordered.Count ? ordered[i + 1].BuildStart : long.MaxValue;
            var record = records.FirstOrDefault(r => r.Kind == DemoKind.Server && r.Payload != null && r.Tick >= ordered[i].WaveStart && r.Tick < end
                && name(r) == nameof(RefreshMercenariesReceivedMessage));
            if (record == null) { continue; }
            var m = Decode<RefreshMercenariesReceivedMessage>(record.Payload!);
            for (var player = 1; player < Math.Min(m.mythiumSent?.Count ?? 0, m.kingUpgrades?.Count ?? 0); player++)
            {
                var costs = m.kingUpgrades![player].Select(u => mythiumCost(aag.Natives.Api.MapApi.DeserializeResearchType(u))).ToList();
                if (costs.Any(c => c == null)) { continue; }
                spending[(ordered[i].Number, player)] = m.mythiumSent![player] + costs.Sum(c => c!.Value);
            }
        }
        return spending;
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
        var fogs = new List<(long, int)>();
        for (var i = 0; i < records.Count; i++)
        {
            var r = records[i];
            if (r.Kind != DemoKind.Server || r.Payload == null) { continue; }
            switch (name(r))
            {
                case nameof(RefreshMercenariesReceivedMessage):
                    mercenaries.Add((r.Tick, i));
                    break;
                case nameof(SetRegionHiddenMessage):
                    fogs.Add((r.Tick, i));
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
        foreach (var step in OpenBoard.Plan(waves, fighters, towers.Keys.ToList(), mentions, mercenaries).Concat(OpenBoard.HoldFog(waves, fogs)))
        {
            switch (step.Kind)
            {
                case BoardStepKind.ShowTower:
                    messages.Add(new BoardMessage(step.Tick, Sync.Tag, Sync.Subject,
                        TowerOf(keyframes[(step.Record, step.Index)], step.Tower, step.Tick, abilities, buffs, isNew: true)));
                    break;
                case BoardStepKind.LockTower:
                    messages.Add(FlagsOf(step.Tower, step.Tick, TowerFlags(keyframes[(step.Record, step.Index)]) | TargetFilter.Uncontrollable));
                    break;
                case BoardStepKind.TowerFights:
                    messages.Add(FlagsOf(step.Tower, step.Tick, TowerFlags(keyframes[(step.Record, step.Index)]) | TargetFilter.Uncontrollable | TargetFilter.Hidden));
                    break;
                case BoardStepKind.TowerReturns:
                    // Shown, then synced in full: the client keeps a hidden unit out of the scene.
                    var stood = keyframes[(step.Record, step.Index)];
                    messages.Add(FlagsOf(step.Tower, step.Tick, TowerFlags(stood) | TargetFilter.Hidden, TowerFlags(stood)));
                    messages.Add(new BoardMessage(step.Tick, Sync.Tag, Sync.Subject, TowerOf(stood, step.Tower, step.Tick, abilities, buffs, isNew: false)));
                    break;
                case BoardStepKind.HideTower:
                    var hide = new ForceHideUnitMessage { tick = step.Tick, unit = step.Tower };
                    messages.Add(new BoardMessage(step.Tick, hide.Tag, hide.Subject, WireBytes.Encode(hide)));
                    break;
                case BoardStepKind.Resend:
                    var again = records[step.Record];
                    messages.Add(new BoardMessage(step.Tick, again.Tag, again.Subject, Quiet(again.Payload!)));
                    break;
                case BoardStepKind.Held:
                    var held = records[step.Record];
                    messages.Add(new BoardMessage(step.Tick, held.Tag, held.Subject, held.Payload!));
                    break;
            }
        }
        foreach (var o in OpenBoard.Openings(waves, fighters))
        {
            var opening = new RefreshPlayerOpeningsMessage { player = Convert.ToUInt16(o.Player), unitTypes = o.UnitTypes.ToList() };
            messages.Add(new BoardMessage(o.Tick, opening.Tag, opening.Subject, WireBytes.Encode(opening)));
        }
        return messages.OrderBy(m => m.Tick).ToList();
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

    private static ForceSyncUnitBatchMessage Sync => new();
    private static UnitKeyframesBatchMessage Keyframes => new();
    private const byte FlagsKeyframe = 18;

    // A placed tower is a building and a ghost its player controls.
    private static TargetFilter TowerFlags(ForceSyncUnitMessage fighter) => (fighter.flags & ~TargetFilter.Uncontrollable) | Placed;

    // The tower's flags, set in turn at one tick, as the server sends them (a keyframe batch).
    private static BoardMessage FlagsOf(short tower, long tick, params TargetFilter[] flags) =>
        new(tick, Keyframes.Tag, Keyframes.Subject, WireBytes.Write(typeof(UnitKeyframesBatchMessage).Assembly, o =>
        {
            var w = o as INetworkWriter ?? throw new InvalidOperationException("the game's writer is no network writer");
            w.Write(flags.Length);
            foreach (var f in flags) { w.Write(new UnitKeyframeMessage(tower, FlagsKeyframe, tick, f)); }
            w.Write(0);                                   // batch number: the client reads none
        }));

    // The tower a fighter fights for, standing where the fighter was made: the fighter's keyframe
    // as the tower's (it neither moves nor fights). New, or a full sync of a tower the client has.
    private static byte[] TowerOf(ForceSyncUnitMessage kf, short tower, long tick, IReadOnlyList<ushort> abilities, IReadOnlyList<ushort> buffs, bool isNew) =>
        Batch(tick, w => WriteUnit(w, kf, new UnitWrite
        {
            Tick = tick, Unit = tower, IsNew = isNew, Position = kf.creationPosition, Velocity = new Velocity(0f, 0f), AttackTarget = NoUnit,
            TargetedBy = Array.Empty<short>(), Flags = TowerFlags(kf),
            Abilities = (kf.extraAbilities ?? new List<ushort>()).Concat(abilities).Distinct().ToArray(),
            Buffs = (kf.extraBuffs ?? new List<ushort>()).Concat(buffs).ToArray(), Tower = NoUnit, Summoner = NoUnit,
        }));

    /// <summary>What of a unit's keyframe is written in place of its own fields.</summary>
    internal sealed class UnitWrite
    {
        public long Tick;
        public short Unit;
        public bool IsNew;
        public Point Position;
        public Velocity Velocity;
        public short AttackTarget;
        public short[] TargetedBy = Array.Empty<short>();
        public TargetFilter Flags;
        public ushort[] Abilities = Array.Empty<ushort>();
        public ushort[] Buffs = Array.Empty<ushort>();
        public short Tower;
        public short Summoner;

        /// <summary>The keyframe's own fields.</summary>
        public static UnitWrite Of(ForceSyncUnitMessage kf, bool isNew) => new()
        {
            Tick = kf.tick, Unit = kf.unit, IsNew = isNew, Position = kf.position, Velocity = kf.lastVelocity, AttackTarget = kf.attackTarget,
            TargetedBy = (kf.attackTargetedBy ?? new HashSet<short>()).ToArray(), Flags = kf.flags,
            Abilities = (kf.extraAbilities ?? new List<ushort>()).ToArray(), Buffs = (kf.extraBuffs ?? new List<ushort>()).ToArray(),
            Tower = kf.towerUnit, Summoner = kf.summonerTowerUnit,
        };
    }

    /// <summary>A unit sync batch of the given units, as the game writes one (its tick, then each unit).</summary>
    internal static byte[] Batch(long tick, params Action<INetworkWriter>[] units) =>
        WireBytes.Write(typeof(ForceSyncUnitBatchMessage).Assembly, o =>
        {
            var w = o as INetworkWriter ?? throw new InvalidOperationException("the game's writer is no network writer");
            w.Write(tick);
            w.Write(units.Length);
            foreach (var unit in units) { unit(w); }
        });

    // A unit's keyframe in the order the game reads one (ReadForceSyncUnit): its own fields, with
    // those of <paramref name="o"/> in their place.
    internal static void WriteUnit(INetworkWriter w, ForceSyncUnitMessage kf, UnitWrite o)
    {
        w.Write(o.Tick);
        w.Write(o.Unit);
        w.Write(o.IsNew);
        w.Write(o.Position);
        w.Write(o.Velocity);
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
        w.Write(o.AttackTarget);
        w.Write(o.TargetedBy);
        w.Write(o.Flags);
        w.Write(o.Abilities);
        w.Write(o.Buffs);
        w.Write(kf.buildingsBuilt ?? "");
        w.Write(kf.unitsTrained ?? "");
        w.Write(kf.firstItemProgress);
        w.Write((kf.trainingQueueTypes ?? new List<string>()).ToArray());
        w.Write(kf.unitsSold ?? "");
        w.Write((kf.supplierCounts ?? new List<int>()).ToArray());
        w.Write((kf.supplierProgresses ?? new List<float>()).ToArray());
        w.Write(kf.modelScale);
        w.Write(o.Tower);
        w.Write(o.Summoner);
        w.Write(kf.attackRange);
        w.Write(kf.creationPosition);
        w.Write(kf.totalUnitValue);
        w.Write(kf.extraValueFromBoosts);
    }

    private const short NoUnit = -1;

    /// <summary>
    /// A wave's sends shown ahead of the wave: without the game's notices, which come with the
    /// wave, and without the icons beyond the sends, which the game counts each time they come (a
    /// Kingsguard bought).
    /// </summary>
    public static byte[] Quiet(byte[] payload)
    {
        var m = Decode<RefreshMercenariesReceivedMessage>(payload);
        m.hideNotifications = true;
        m.opponentExtraIcons = (m.opponentExtraIcons ?? new List<List<string>>()).Select(_ => new List<string>()).ToList();
        return WireBytes.Encode(m);
    }

    private static T Decode<T>(byte[] payload) where T : class =>
        WireBytes.Decode(typeof(T), payload) as T ?? throw new InvalidOperationException($"{typeof(T).Name} could not be read");
}
