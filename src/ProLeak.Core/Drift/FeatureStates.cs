using System;
using System.Collections.Generic;
using System.Linq;
using ProLeak.Core.Hooks;

namespace ProLeak.Core.Drift;

public enum FeatureState { Ready, Changed, Missing, Forced, Failed }

/// <summary>What an event depends on: itself (its message), its hooks, and for a curated event the messages it comes from.</summary>
public static class EventSources
{
    public static IReadOnlyList<string> For(string id, IEnumerable<(string Event, string Message)> curated)
    {
        var sources = new List<string> { id };
        if (id.StartsWith("net.in.", StringComparison.Ordinal)) { sources.Add("hook.net.receive"); }
        if (id.StartsWith("net.out.", StringComparison.Ordinal)) { sources.Add("hook.net.send"); }
        sources.AddRange(HookTable.All.Where(t => t.Affects(id)).Select(t => "hook." + t.Id));
        foreach (var c in curated.Where(c => c.Event == id))
        {
            sources.AddRange(new[] { "net.in." + c.Message, "net.out." + c.Message, "hook.net.receive", "hook.net.send" });
        }
        return sources.Distinct(StringComparer.Ordinal).ToList();
    }
}

/// <summary>
/// The state of each ProLeak feature, event and hook on the running game. A feature whose game
/// members changed is off with the reason until the user forces it for the session; one whose
/// members are missing, one a watchdog failed and one refused (the recorder's security check)
/// cannot be forced. Changes to ProLeak's own hooks into the game (<c>core</c>) reach every feature.
/// </summary>
public sealed class FeatureStates
{
    public const string RecorderSecurity = "recorder.security";

    private readonly DriftReport _report;
    private readonly Func<string, IReadOnlyList<string>> _sources;
    private readonly HashSet<string> _forced = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string> _failed = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string> _refused = new(StringComparer.Ordinal);
    private readonly object _gate = new();

    public FeatureStates(DriftReport report, Func<string, IReadOnlyList<string>> sources)
    {
        _report = report;
        _sources = sources;
    }

    /// <summary>Raised with a feature's id when its state changes after startup (forced, failed, refused).</summary>
    public event Action<string>? Changed;

    public DriftReport Report => _report;

    public FeatureState State(string id) => Evaluate(id).State;

    public string Reason(string id) => Evaluate(id).Reason;

    /// <summary>The feature may run: nothing it depends on changed, or the user forced it.</summary>
    public bool Allowed(string id)
    {
        var s = State(id);
        return s == FeatureState.Ready || s == FeatureState.Forced;
    }

    /// <summary>Runs a changed feature anyway: null when done, else why it cannot.</summary>
    public string? Force(string id)
    {
        var (state, reason) = Evaluate(id);
        switch (state)
        {
            case FeatureState.Missing:
                return $"{id} cannot run on this game version: {reason}";
            case FeatureState.Failed:
                return $"{id} failed this session ({reason}); restart the game to try it again";
            case FeatureState.Forced:
                return null;
            default:
                // Ready ones are forced too: the advanced API checks types against IsForced.
                lock (_gate) { _forced.Add(id); }
                Changed?.Invoke(id);
                return null;
        }
    }

    public bool IsForced(string id)
    {
        lock (_gate) { return _forced.Contains(id); }
    }

    /// <summary>A watchdog saw <paramref name="id"/> fail: off until the game restarts.</summary>
    public void Fail(string id, string reason)
    {
        lock (_gate) { _failed[id] = reason; }
        Changed?.Invoke(id);
    }

    /// <summary>A check that never lets <paramref name="id"/> run this session (the recorder's security check).</summary>
    public void Refuse(string id, string reason)
    {
        lock (_gate) { _refused[id] = reason; }
        Changed?.Invoke(id);
    }

    /// <summary>Every feature, event and hook that is not ready, and the core features that are.</summary>
    public IReadOnlyList<(string Id, FeatureState State, string Reason)> All
    {
        get
        {
            List<string> ids;
            lock (_gate) { ids = _failed.Keys.Concat(_refused.Keys).ToList(); }
            ids.AddRange(FeatureMap.AllFeatures);
            ids.AddRange(_report.Items.SelectMany(i => i.Features));
            return ids.Distinct(StringComparer.Ordinal).OrderBy(i => i, StringComparer.Ordinal)
                .Select(i => (i, Evaluate(i))).Select(x => (x.Item1, x.Item2.State, x.Item2.Reason)).ToList();
        }
    }

    private (FeatureState State, string Reason) Evaluate(string id)
    {
        var worst = (Rank: 0, State: FeatureState.Ready, Reason: "");
        foreach (var source in _sources(id).Append(FeatureMap.Core).Distinct(StringComparer.Ordinal))
        {
            var own = Own(source);
            var rank = own.State switch { FeatureState.Failed => 3, FeatureState.Missing => 2, FeatureState.Changed => 1, _ => 0 };
            if (rank > worst.Rank) { worst = (rank, own.State, own.Reason); }
        }
        bool forced;
        lock (_gate) { forced = _forced.Contains(id); }
        return worst.State == FeatureState.Changed && forced ? (FeatureState.Forced, worst.Reason) : (worst.State, worst.Reason);
    }

    // One id on its own: refused, failed, or what the drift report says of its members.
    private (FeatureState State, string Reason) Own(string id)
    {
        lock (_gate)
        {
            if (_refused.TryGetValue(id, out var refused)) { return (FeatureState.Missing, refused); }
            if (_failed.TryGetValue(id, out var failed)) { return (FeatureState.Failed, failed); }
        }
        var items = _report.For(id);
        if (items.Count == 0) { return (FeatureState.Ready, ""); }
        var state = items.Any(i => i.Status == ItemStatus.Missing) ? FeatureState.Missing : FeatureState.Changed;
        var named = items.OrderBy(i => i.Status == ItemStatus.Missing ? 0 : 1).Take(3).Select(i => $"`{i.Name}` {(i.Status == ItemStatus.Missing ? "is missing" : "changed")} ({i.Detail})");
        var more = items.Count > 3 ? $", and {items.Count - 3} more" : "";
        return (state, string.Join(", ", named) + more);
    }
}

/// <summary>
/// The advanced API reaches any game type a plugin names: on a game whose files differ, a type
/// whose fingerprint changed is refused until the user forces <c>advanced</c>. A type the build
/// did not record (Unity's, the framework's) passes.
/// </summary>
public static class AdvancedCheck
{
    public const string Feature = "advanced";

    public static string? Refusal(FeatureStates states, string typeName, Func<string?> livePrint, Func<IReadOnlyDictionary<string, string>> recordedTypes)
    {
        if (states.Report.Same || states.IsForced(Feature)) { return null; }
        if (!recordedTypes().TryGetValue(typeName, out var recorded)) { return null; }
        return livePrint() == recorded ? null : $"`{typeName}` changed on this game version";
    }
}
