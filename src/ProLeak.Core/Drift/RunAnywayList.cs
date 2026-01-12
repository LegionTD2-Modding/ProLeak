using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ProLeak.Core.Text;

namespace ProLeak.Core.Drift;

/// <summary>What a start does with the run-anyway list.</summary>
public sealed class RunAnywayStart
{
    public RunAnywayStart(IReadOnlyList<string> force, IReadOnlyList<string> noLongerNeeded, IReadOnlyList<string> cannotRun, IReadOnlyList<string> suspended)
    {
        Force = force;
        NoLongerNeeded = noLongerNeeded;
        CannotRun = cannotRun;
        Suspended = suspended;
    }

    /// <summary>Still changed: run anyway this start.</summary>
    public IReadOnlyList<string> Force { get; }
    /// <summary>Runs on this game as it is: dropped.</summary>
    public IReadOnlyList<string> NoLongerNeeded { get; }
    /// <summary>Can no longer run at all (something it needs is gone): dropped.</summary>
    public IReadOnlyList<string> CannotRun { get; }
    /// <summary>The game did not close cleanly while these ran anyway: dropped, not run.</summary>
    public IReadOnlyList<string> Suspended { get; }
}

/// <summary>
/// The features the player chose to run anyway on a game that changed under them, kept in
/// <c>ProLeak/config/run-anyway.json</c> across starts. While any runs anyway the file is marked
/// running until ProLeak stops cleanly: a start that finds the mark still set does not run them
/// anyway again, so a feature that brings the game down cannot do so at every start.
/// </summary>
public sealed class RunAnywayList
{
    private readonly string _path;
    private readonly SortedSet<string> _features = new(StringComparer.Ordinal);
    private bool _running;

    private RunAnywayList(string path) => _path = path;

    public IReadOnlyList<string> Features => _features.ToList();

    /// <summary>The list at <paramref name="path"/>; a file that is missing or cannot be read is an empty list.</summary>
    public static RunAnywayList Load(string path)
    {
        var list = new RunAnywayList(path);
        try
        {
            if (File.Exists(path) && JsonTree.Parse(File.ReadAllText(path)) is IReadOnlyDictionary<string, object?> o)
            {
                if (o.TryGetValue("features", out var f) && f is IReadOnlyList<object?> features)
                {
                    foreach (var id in features.OfType<string>()) { list._features.Add(id); }
                }
                list._running = o.TryGetValue("running", out var r) && (r is bool running ? running : string.Equals(r as string, "true", StringComparison.Ordinal));
            }
        }
        catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is ArgumentException)
        {
            // Unreadable: nothing runs anyway.
        }
        return list;
    }

    public void Add(string id)
    {
        if (_features.Add(id)) { Save(); }
    }

    public void Remove(string id)
    {
        if (_features.Remove(id)) { Save(); }
    }

    /// <summary>
    /// Decides this start, from each feature's state on the running game. <paramref name="legacy"/>
    /// is an older list from <c>proleak.yml</c>, taken over once.
    /// </summary>
    public RunAnywayStart Start(Func<string, FeatureState> state, IEnumerable<string> legacy)
    {
        foreach (var id in legacy) { _features.Add(id); }
        var suspended = _running ? _features.ToList() : new List<string>();
        if (_running) { _features.Clear(); }
        var force = new List<string>();
        var gone = new List<string>();
        var cannot = new List<string>();
        foreach (var id in _features.ToList())
        {
            switch (state(id))
            {
                case FeatureState.Changed:
                case FeatureState.Forced:
                    force.Add(id);
                    break;
                case FeatureState.Missing:
                case FeatureState.Failed:
                    cannot.Add(id);
                    _features.Remove(id);
                    break;
                default:
                    gone.Add(id);
                    _features.Remove(id);
                    break;
            }
        }
        _running = force.Count > 0;
        Save();
        return new RunAnywayStart(force, gone, cannot, suspended);
    }

    /// <summary>ProLeak stopped cleanly: the next start runs the list anyway again.</summary>
    public void Stopped()
    {
        if (!_running) { return; }
        _running = false;
        Save();
    }

    private void Save()
    {
        try
        {
            var dir = Path.GetDirectoryName(_path);
            if (!string.IsNullOrEmpty(dir)) { Directory.CreateDirectory(dir); }
            var tmp = _path + ".tmp";
            File.WriteAllText(tmp, Json.Write(new Dictionary<string, object?> { ["features"] = _features.ToList(), ["running"] = _running }));
            if (File.Exists(_path)) { File.Delete(_path); }
            File.Move(tmp, _path);
        }
        catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
        {
            // Kept in memory for this session.
        }
    }
}
