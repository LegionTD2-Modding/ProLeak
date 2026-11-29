using System.Collections.Generic;
using System.Linq;

namespace ProLeak.Core.Recording;

/// <summary>
/// A round of a recording: a build phase and the wave it leads to, when the build phase began and
/// when the wave itself started (record ticks). Its number is the game's: from wave 21 the game
/// plays wave 21 again, round after round, until a king falls.
/// </summary>
public sealed class BoardWave
{
    public BoardWave(int number, long buildStart, long waveStart)
    {
        Number = number;
        BuildStart = buildStart;
        WaveStart = waveStart;
    }

    public int Number { get; }
    public long BuildStart { get; }
    public long WaveStart { get; }
}

/// <summary>
/// A fighter a recording shows when it appears: the tower it fights for and where its keyframe
/// sits (the record, and its place in that record's batch).
/// </summary>
public sealed class BoardFighter
{
    public BoardFighter(long tick, short tower, int owner, string unitType, int record, int index)
    {
        Tick = tick;
        Tower = tower;
        Owner = owner;
        UnitType = unitType;
        Record = record;
        Index = index;
    }

    public long Tick { get; }
    public short Tower { get; }
    public int Owner { get; }
    public string UnitType { get; }
    public int Record { get; }
    public int Index { get; }
}

public enum BoardStepKind
{
    /// <summary>The tower stands where its fighter appeared, as that fighter's type.</summary>
    ShowTower,
    /// <summary>The unit is hidden: a tower gone (sold), or a unit of the other team held until the build phase.</summary>
    HideTower,
    /// <summary>The record is sent again.</summary>
    Resend,
    /// <summary>The wave started: the tower takes no orders.</summary>
    LockTower,
    /// <summary>Its fighter appeared: the tower is hidden while the fighter fights.</summary>
    TowerFights,
    /// <summary>The next build phase began: the tower, unchanged, shows again and takes orders.</summary>
    TowerReturns,
}

/// <summary>One thing a spectator is shown, at a record tick: after the records of that tick that came before it, and before the next.</summary>
public sealed class BoardStep
{
    public BoardStep(long tick, BoardStepKind kind, short tower, int record, int index)
    {
        Tick = tick;
        Kind = kind;
        Tower = tower;
        Record = record;
        Index = index;
    }

    public long Tick { get; }
    public BoardStepKind Kind { get; }
    public short Tower { get; }
    /// <summary>For a tower, the record holding the fighter it stands as; for a resend, the record.</summary>
    public int Record { get; }
    /// <summary>For a tower, its fighter's place in the record's batch.</summary>
    public int Index { get; }
}

/// <summary>A player's opening: the fighters they had in the opening wave, as they appeared.</summary>
public sealed class BoardOpening
{
    public BoardOpening(long tick, int player, IReadOnlyList<string> unitTypes)
    {
        Tick = tick;
        Player = player;
        UnitTypes = unitTypes;
    }

    public long Tick { get; }
    public int Player { get; }
    public IReadOnlyList<string> UnitTypes { get; }
}

/// <summary>
/// The whole board for a spectator of a recording. A player's game is sent the other team's
/// towers only as fighters once each wave starts, and the mercenaries and king upgrades of a wave
/// only then. A spectator sees each tower from the start of the build phase of the wave it fights
/// in (where and as what its fighter appears), and the wave's mercenaries and king upgrades at the
/// same moment. When during the build phase each was placed or hired is not in the recording. As
/// for the recorded team's towers, a tower takes no orders once its wave starts, hides while its
/// fighter fights and shows again as the next build phase begins.
/// </summary>
public static class OpenBoard
{
    /// <summary>
    /// <paramref name="recorded"/>: the towers the recording itself shows (the recorded player's
    /// team's), by unit and owner, which are left as recorded. <paramref name="mentions"/>: when the
    /// recording names a unit as made, killed or hidden; a unit number is reused once its unit is
    /// gone, so a tower shows only after its number's last mention before its wave.
    /// <paramref name="mercenaries"/>: the records that list each player's mercenaries and king
    /// upgrades, by record tick.
    /// </summary>
    public static IReadOnlyList<BoardStep> Plan(IReadOnlyList<BoardWave> waves, IReadOnlyList<BoardFighter> fighters,
        IReadOnlyCollection<(short Tower, int Owner)> recorded, IReadOnlyList<(long Tick, short Unit)> mentions,
        IReadOnlyList<(long Tick, int Record)> mercenaries)
    {
        var steps = new List<BoardStep>();
        var standing = new Dictionary<short, BoardFighter>();
        var ordered = Fought(waves).ToList();
        for (var i = 0; i < ordered.Count; i++)
        {
            var wave = ordered[i];
            // The wave's fighters appear from its start until the next build phase begins.
            var end = i + 1 < ordered.Count ? ordered[i + 1].BuildStart : long.MaxValue;
            var towers = new Dictionary<short, BoardFighter>();
            foreach (var f in fighters.Where(f => f.Tick >= wave.WaveStart && f.Tick < end && f.Tower >= 0 && !recorded.Contains((f.Tower, f.Owner))))
            {
                if (!towers.ContainsKey(f.Tower)) { towers[f.Tower] = f; }
            }
            // A wave the recording never reached tells nothing of its towers: they stay as they stood.
            if (towers.Count == 0 && !fighters.Any(f => f.Tick >= wave.WaveStart && f.Tick < end)) { continue; }
            foreach (var t in towers.Values.OrderBy(t => t.Tower))
            {
                if (!standing.TryGetValue(t.Tower, out var was) || was.UnitType != t.UnitType)
                {
                    var last = mentions.Where(m => m.Unit == t.Tower && m.Tick < wave.WaveStart).Select(m => m.Tick).DefaultIfEmpty(long.MinValue).Max();
                    var at = last == long.MinValue ? wave.BuildStart : System.Math.Max(wave.BuildStart, last + 1);
                    steps.Add(new BoardStep(at, BoardStepKind.ShowTower, t.Tower, t.Record, t.Index));
                }
                else { steps.Add(new BoardStep(wave.BuildStart, BoardStepKind.TowerReturns, t.Tower, was.Record, was.Index)); }
                steps.Add(new BoardStep(wave.WaveStart, BoardStepKind.LockTower, t.Tower, t.Record, t.Index));
                steps.Add(new BoardStep(System.Math.Max(wave.WaveStart, t.Tick), BoardStepKind.TowerFights, t.Tower, t.Record, t.Index));
            }
            foreach (var gone in standing.Keys.Where(k => !towers.ContainsKey(k)).OrderBy(k => k))
            {
                steps.Add(new BoardStep(wave.BuildStart, BoardStepKind.HideTower, gone, -1, -1));
            }
            standing = towers;
            var mercs = mercenaries.Where(m => m.Tick >= wave.WaveStart && m.Tick < end).OrderBy(m => m.Tick).ToList();
            // Right after the build phase's own messages: the game files sends under the wave it is at.
            if (mercs.Count > 0) { steps.Add(new BoardStep(wave.BuildStart + 1, BoardStepKind.Resend, -1, mercs[0].Record, -1)); }
        }
        return steps.OrderBy(st => st.Tick).ToList();
    }

    /// <summary>
    /// The other team's units the server hides from the recorded player as a fight ends
    /// (SpectatorFeed.Held), hidden as the next build phase begins instead: the recorded team's own
    /// fighters stay on their lanes until then, so both teams leave together. A hide after the
    /// last build phase goes at its own tick.
    /// </summary>
    public static IReadOnlyList<BoardStep> HoldHides(IReadOnlyList<BoardWave> waves, IReadOnlyList<(long Tick, short Unit)> hides)
    {
        var starts = waves.Select(w => w.BuildStart).OrderBy(t => t).ToList();
        return hides.Select(h => new BoardStep(starts.Where(s => s >= h.Tick).DefaultIfEmpty(h.Tick).First(), BoardStepKind.HideTower, h.Unit, -1, -1))
            .ToList();
    }

    /// <summary>
    /// The board's steps and the held hides (<see cref="HoldHides"/>) in tick order, a hide before
    /// the steps of its tick: it hides a unit of the fight that ended, and a tower shown as the build
    /// phase begins may reuse its number.
    /// </summary>
    public static IReadOnlyList<BoardStep> Steps(IReadOnlyList<BoardStep> plan, IReadOnlyList<BoardStep> hides) =>
        hides.Concat(plan).OrderBy(s => s.Tick).ToList();

    /// <summary>
    /// The rounds that were fought, in time order: a round whose timer was set but whose start the
    /// next build phase came before is left out (Mini &amp; Wumbo sets wave 1, then starts at wave 3).
    /// </summary>
    public static IReadOnlyList<BoardWave> Fought(IEnumerable<BoardWave> waves)
    {
        var ordered = waves.OrderBy(w => w.BuildStart).ThenBy(w => w.Number).ToList();
        return ordered.Where((w, i) => i + 1 >= ordered.Count || w.WaveStart <= ordered[i + 1].BuildStart).ToList();
    }

    /// <summary>
    /// The rounds a recording saw start, in time order, from its wave number and wave timer messages
    /// (<c>Timer</c> false: <c>Value</c> is the wave number set; true: the tick the wave's timer
    /// ends on). A round's build phase begins where its number is last set before its timer, and its
    /// wave starts where its timer is last set to. The same number set again once its wave has
    /// started begins another round (wave 21, played again until a king falls); set again after the
    /// timer but before the wave starts, it changes nothing. Numbers below wave 1 begin no round, and
    /// a timer set outside a round is left out.
    /// </summary>
    public static IReadOnlyList<BoardWave> Rounds(IEnumerable<(long Tick, bool Timer, long Value)> messages)
    {
        var rounds = new List<(int Number, long Build, long? Start)>();
        var open = false;
        foreach (var (tick, timer, value) in messages)
        {
            var last = rounds.Count - 1;
            if (timer)
            {
                if (open) { rounds[last] = (rounds[last].Number, rounds[last].Build, value); }
                continue;
            }
            var number = System.Convert.ToInt32(value);
            open = number >= FirstWave;
            if (!open) { continue; }
            var same = last >= 0 && rounds[last].Number == number && (rounds[last].Start is not { } started || tick < started);
            if (!same) { rounds.Add((number, tick, null)); }
            else if (rounds[last].Start == null) { rounds[last] = (number, tick, null); }
        }
        return Fought(rounds.Where(r => r.Start is { } s && s > r.Build).Select(r => new BoardWave(r.Number, r.Build, r.Start!.Value)));
    }

    // The game's first wave.
    private const int FirstWave = 1;

    /// <summary>
    /// The rounds by wave number, as the end screen keys its waves: a number played over several
    /// rounds spans them, from its first build phase to its last fight's start.
    /// </summary>
    public static IReadOnlyList<BoardWave> ByNumber(IEnumerable<BoardWave> rounds) =>
        rounds.GroupBy(r => r.Number).OrderBy(g => g.Key)
            .Select(g => new BoardWave(g.Key, g.Min(r => r.BuildStart), g.OrderBy(r => r.BuildStart).Last().WaveStart)).ToList();

    /// <summary>
    /// Each player's opening, which only a spectator is sent (SaveOpeningFighters): every fighter
    /// of theirs in the first wave fought (wave 1; wave 3 in Mini &amp; Wumbo, which starts there),
    /// once the wave's last fighter has appeared. None when the recording never saw a wave start.
    /// </summary>
    public static IReadOnlyList<BoardOpening> Openings(IReadOnlyList<BoardWave> waves, IReadOnlyList<BoardFighter> fighters)
    {
        var ordered = Fought(waves).ToList();
        var at = ordered.Count > 0 ? 0 : -1;
        if (at < 0) { return new List<BoardOpening>(); }
        var end = at + 1 < ordered.Count ? ordered[at + 1].BuildStart : long.MaxValue;
        var fought = fighters.Where(f => f.Tick >= ordered[at].WaveStart && f.Tick < end && f.Tower >= 0 && f.Owner >= 1 && f.Owner <= 8).ToList();
        if (fought.Count == 0) { return new List<BoardOpening>(); }
        var spawned = fought.Max(f => f.Tick);
        return fought.GroupBy(f => f.Owner).OrderBy(g => g.Key)
            .Select(g => new BoardOpening(spawned, g.Key, g.OrderBy(f => f.Tick).Select(f => f.UnitType).ToList())).ToList();
    }
}
