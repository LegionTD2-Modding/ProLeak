using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace ProLeak.Core.Runtime;

/// <summary>What a failed startup task takes down with it.</summary>
public enum StartupSeverity
{
    /// <summary>ProLeak itself: nothing of it runs.</summary>
    Core,

    /// <summary>One feature of ProLeak: it is off, the rest runs.</summary>
    Feature,

    /// <summary>One plugin: it is off, the rest runs.</summary>
    Plugin,

    /// <summary>A check online (updates, the plugin registry, the donors): everything runs as it is.</summary>
    Update,
}

/// <summary>A startup task that failed or ran out of time.</summary>
public sealed class StartupFailure
{
    public StartupFailure(string id, string label, StartupSeverity severity, string reason)
    {
        Id = id;
        Label = label;
        Severity = severity;
        Reason = reason;
    }

    public string Id { get; }

    /// <summary>What failed, as the card names it.</summary>
    public string Label { get; }

    public StartupSeverity Severity { get; }

    public string Reason { get; }

    /// <summary>The card that tells the player: its header and its text.</summary>
    public (string Header, string Text) Card() => Severity switch
    {
        StartupSeverity.Core => ("ProLeak failed to load", Reason + ". The game runs without ProLeak."),
        StartupSeverity.Feature => ($"ProLeak's {Label} failed to load", Reason + ". ProLeak runs without it."),
        StartupSeverity.Plugin => ($"{Label} failed to load", Reason + ". The plugin is off."),
        _ => ($"{Label} could not be checked for updates", Reason + "."),
    };
}

/// <summary>
/// The work ProLeak does at the game's start, while the game's login waits: each task has a
/// severity and a time limit of its own, and ends done, failed or out of time. Main thread.
/// </summary>
public sealed class StartupTasks
{
    private sealed class Task
    {
        public string Label = "";
        public StartupSeverity Severity;
        public double Deadline;
        public double Limit;
        public string? Failure;
        public bool Over;
        public bool Told;
    }

    private readonly Dictionary<string, Task> _tasks = new(StringComparer.Ordinal);
    private readonly List<string> _order = new();

    /// <summary>Starts a task at <paramref name="now"/> (seconds); it fails once <paramref name="limit"/> has passed.</summary>
    public void Begin(string id, string label, StartupSeverity severity, TimeSpan limit, double now)
    {
        if (_tasks.ContainsKey(id)) { throw new InvalidOperationException($"the startup task {id} has begun already"); }
        _tasks[id] = new Task { Label = label, Severity = severity, Limit = limit.TotalSeconds, Deadline = now + limit.TotalSeconds };
        _order.Add(id);
    }

    /// <summary>Whether a task of this id has begun.</summary>
    public bool Has(string id) => _tasks.ContainsKey(id);

    /// <summary>A task finished well. A task already over stays as it ended.</summary>
    public void Done(string id)
    {
        if (_tasks.TryGetValue(id, out var t) && !t.Over) { t.Over = true; }
    }

    /// <summary>A task failed, for <paramref name="reason"/>. A task already over stays as it ended.</summary>
    public void Fail(string id, string reason)
    {
        if (_tasks.TryGetValue(id, out var t) && !t.Over)
        {
            t.Over = true;
            t.Failure = reason;
        }
    }

    /// <summary>Whether a task is still running.</summary>
    public bool Busy => _tasks.Values.Any(t => !t.Over);

    /// <summary>
    /// Each frame: tasks past their time limit fail. Returns the failures not returned before, in
    /// the order their tasks began.
    /// </summary>
    public IReadOnlyList<StartupFailure> Update(double now)
    {
        var told = new List<StartupFailure>();
        foreach (var id in _order)
        {
            var t = _tasks[id];
            if (!t.Over && now >= t.Deadline)
            {
                t.Over = true;
                t.Failure = $"it did not finish within {t.Limit.ToString("0", CultureInfo.InvariantCulture)} seconds";
            }
            if (t.Over && t.Failure != null && !t.Told)
            {
                t.Told = true;
                told.Add(new StartupFailure(id, t.Label, t.Severity, t.Failure));
            }
        }
        return told;
    }
}
