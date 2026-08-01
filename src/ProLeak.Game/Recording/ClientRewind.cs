using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using ProLeak.Core.Drift;
using ProLeak.Core.Recording;
using aag.Natives;
using aag.Natives.Lib.Collections;

namespace ProLeak.Game.Recording;

/// <summary>
/// Takes the client back to an earlier tick of the game it shows, without leaving it. The client
/// keeps the history of every unit's and player's timeline: each is cut back to the tick, the
/// clock set there, and the actions it scheduled from then on dropped (the messages sent again
/// schedule them again). The checks that ignore a unit sync, a text or a heartbeat older than one
/// already seen start over, as they do when the client resets, and so does each player's leak
/// share per wave.
/// </summary>
internal static class ClientRewind
{
    private const BindingFlags Fields = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

    private static readonly FieldInfo? ForceSynced = GameSurface.Field("playback.rewind.force-synced");
    private static readonly FieldInfo? Activated = GameSurface.Field("playback.rewind.activated");
    private static readonly FieldInfo?[] MessageNumbers =
    {
        GameSurface.Field("playback.rewind.west-enemies"), GameSurface.Field("playback.rewind.east-enemies"), GameSurface.Field("playback.rewind.rolls-number"),
    };
    // The latest heartbeat the game took: it takes none older, so its clock would wait at the
    // point for heartbeats past where it was before the cut.
    private static readonly FieldInfo? LastHeartbeat = GameSurface.Field("playback.rewind.last-heartbeat");
    private static readonly FieldInfo? ActionKeys = Surface.Field(typeof(ActionTimeline), "playback.rewind.actions-keyframes");
    private static readonly FieldInfo? ActionIndex = Surface.Field(typeof(ActionTimeline), "playback.rewind.actions-index");
    private static readonly PropertyInfo? ActionChecked = Surface.Property(typeof(ActionTimeline), "playback.rewind.actions-checked");

    // What to cut in each kind of object: its timelines, and the objects holding timelines (a unit's
    // movement holds its position and velocity timelines).
    private static readonly Dictionary<Type, (FieldInfo Field, ICut? Cut)[]> Plans = new();

    /// <summary>What of the client this game version lacks for going back, or null when it has it all.</summary>
    public static string? Missing()
    {
        var missing = new List<string>();
        if (ForceSynced == null || Activated == null || LastHeartbeat == null || MessageNumbers.Any(f => f == null)) { missing.Add("the client's sync checks"); }
        if (ActionKeys == null || ActionIndex == null || ActionChecked?.GetSetMethod(nonPublic: true) == null) { missing.Add("its scheduled actions"); }
        if (!Cutter<int>.Complete) { missing.Add("its timelines"); }
        if (!Stepper<int>.Complete) { missing.Add("its timelines' change checks"); }
        if (PulseActions(Snapshot.SetVisibles) == null) { missing.Add("its pulses"); }
        return missing.Count == 0 ? null : string.Join(", ", missing);
    }

    /// <summary>Takes the client back to <paramref name="at"/> (main thread).</summary>
    public static void To(long at)
    {
        Snapshot.SetAllTime(at);
        foreach (var unit in Snapshot.UnitProperties)
        {
            if (unit != null) { Walk(unit, at); }
        }
        foreach (var player in Snapshot.PlayerProperties)
        {
            if (player == null) { continue; }
            Walk(player, at);
            // Each wave's leak share is kept apart from the timelines: every one up to the point is sent again.
            player.LeakedPercentPerWave.Clear();
        }
        // Actions run as render time passes them; pulses as the clock does (just past it).
        CutActions(Snapshot.Actions, Snapshot.RenderTime);
        foreach (var pulse in new[] { PulseActions(Snapshot.Constructions), PulseActions(Snapshot.SetVisibles), PulseActions(Snapshot.SetHiddens),
                     PulseActions(Snapshot.ChatHistory) })
        {
            if (pulse != null) { CutActions(pulse, at + 1); }
        }
        Fill(ForceSynced, 0L);
        Fill(Activated, -1L);
        foreach (var f in MessageNumbers) { f?.SetValue(null, 0); }
        LastHeartbeat?.SetValue(null, 0L);
    }

    /// <summary>
    /// Runs the change checks of every step timeline of <paramref name="o"/> (a unit's or a
    /// player's properties), so what the game shows of them moves to their value now; with
    /// <paramref name="fresh"/>, from each one's first value, as for a unit the game has just made.
    /// How many checks failed in the game's own handlers.
    /// </summary>
    public static int Check(object o, bool fresh)
    {
        var failed = 0;
        foreach (var (field, cut) in PlanOf(o.GetType()))
        {
            var value = field.GetValue(o);
            if (value == null) { continue; }
            if (cut == null)
            {
                failed += Check(value, fresh);
                continue;
            }
            try { StepperOf(value.GetType())?.Check(value, fresh); }
            catch (Exception) { failed++; }
        }
        return failed;
    }

    /// <summary>Whether the unit exists at <paramref name="at"/>, once cut back there: made by then and not taken away since.</summary>
    public static bool ExistsAt(StepTimeline<bool> active, long at) => active.Keys.Count > 0 && active.Keys[0] <= at && active.GetMostRecentValue();

    private static readonly Dictionary<Type, IStep?> Steppers = new();

    private static IStep? StepperOf(Type type)
    {
        if (Steppers.TryGetValue(type, out var known)) { return known; }
        IStep? step = null;
        for (var t = type; t != null; t = t.BaseType)
        {
            if (t.IsGenericType && t.GetGenericTypeDefinition() == typeof(StepTimeline<>))
            {
                step = Activator.CreateInstance(typeof(Stepper<>).MakeGenericType(t.GetGenericArguments()[0])) as IStep;
                break;
            }
        }
        return Steppers[type] = step;
    }

    private interface IStep
    {
        void Check(object timeline, bool fresh);
    }

    private sealed class Stepper<T> : IStep
    {
        private static readonly FieldInfo? Previous = Surface.Field(typeof(StepTimeline<T>), "playback.rewind.step-previous");
        private static readonly FieldInfo? Initial = Surface.Field(typeof(Timeline<T>), "playback.rewind.timeline-initial");

        public static bool Complete => Previous != null && Initial != null;

        public void Check(object timeline, bool fresh)
        {
            if (timeline is not StepTimeline<T> step) { return; }
            if (fresh && Initial != null) { Previous?.SetValue(step, Initial.GetValue(step)); }
            step.CheckIfChanged();
        }
    }

    private static ActionTimeline? PulseActions(object pulse) =>
        Surface.Field(pulse.GetType(), "playback.rewind.pulses-actions")?.GetValue(pulse) as ActionTimeline;

    private static void CutActions(ActionTimeline actions, long from)
    {
        if (ActionKeys?.GetValue(actions) is not SortedList<long, List<Action>> keys) { return; }
        ActionIndex?.SetValue(actions, PlaybackRewind.CutActions(keys, from));
        ActionChecked?.SetValue(actions, from);
    }

    private static void Fill(FieldInfo? field, long value)
    {
        if (field?.GetValue(null) is not long[] ticks) { return; }
        for (var i = 0; i < ticks.Length; i++) { ticks[i] = value; }
    }

    private static void Walk(object o, long at)
    {
        foreach (var (field, cut) in PlanOf(o.GetType()))
        {
            var value = field.GetValue(o);
            if (value == null) { continue; }
            if (cut != null) { cut.Cut(value, at); }
            else { Walk(value, at); }
        }
    }

    private static (FieldInfo Field, ICut? Cut)[] PlanOf(Type type)
    {
        if (Plans.TryGetValue(type, out var plan)) { return plan; }
        var found = new List<(FieldInfo, ICut?)>();
        for (var t = type; t != null && t != typeof(object); t = t.BaseType)
        {
            foreach (var f in t.GetFields(Fields))
            {
                if (ValueOf(f.FieldType) is { } value) { found.Add((f, Activator.CreateInstance(typeof(Cutter<>).MakeGenericType(value)) as ICut)); }
                else if (HoldsTimelines(f.FieldType)) { found.Add((f, null)); }
            }
        }
        return Plans[type] = found.ToArray();
    }

    // The value type of a timeline (StepTimeline<int> is a Timeline<int>), or null for anything else.
    private static Type? ValueOf(Type type)
    {
        for (var t = type; t != null; t = t.BaseType)
        {
            if (t.IsGenericType && t.GetGenericTypeDefinition() == typeof(Timeline<>)) { return t.GetGenericArguments()[0]; }
        }
        return null;
    }

    // The game's other timelines (movement, life, string lists) are made of its timelines; its
    // action and pulse timelines are schedules, cut on their own.
    private static bool HoldsTimelines(Type type) =>
        type.IsClass && type.Namespace == typeof(ActionTimeline).Namespace && type.Name.EndsWith("Timeline", StringComparison.Ordinal)
        && type != typeof(ActionTimeline);

    private interface ICut
    {
        void Cut(object timeline, long at);
    }

    private sealed class Cutter<T> : ICut
    {
        private static readonly FieldInfo? Keys = Surface.Field(typeof(Timeline<T>), "playback.rewind.timeline-keyframes");
        private static readonly FieldInfo? Numbers = Surface.Field(typeof(Timeline<T>), "playback.rewind.timeline-numbers");
        private static readonly FieldInfo? RecentTick = Surface.Field(typeof(Timeline<T>), "playback.rewind.timeline-recent-tick");
        private static readonly FieldInfo? Recent = Surface.Field(typeof(Timeline<T>), "playback.rewind.timeline-recent");
        private static readonly FieldInfo? Initial = Surface.Field(typeof(Timeline<T>), "playback.rewind.timeline-initial");

        public static bool Complete => Keys != null && Numbers != null && RecentTick != null && Recent != null && Initial != null;

        public void Cut(object timeline, long at)
        {
            if (Keys?.GetValue(timeline) is not SortedList<long, T> keys) { return; }
            var initial = Initial?.GetValue(timeline) is T first ? first : default!;
            var (tick, value) = PlaybackRewind.Cut(keys, Numbers?.GetValue(timeline) as IDictionary<long, int>, at, initial);
            RecentTick?.SetValue(timeline, tick);
            Recent?.SetValue(timeline, value);
        }
    }
}
