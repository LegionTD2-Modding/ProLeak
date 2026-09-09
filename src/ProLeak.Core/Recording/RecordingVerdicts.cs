using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ProLeak.Core.Drift;

namespace ProLeak.Core.Recording;

/// <summary>
/// Whether each listed recording of another game plays on the running one, as Watch would find
/// (<see cref="ReplayCheck"/>). The check reads the whole recording, so it runs away from the
/// frame, one recording at a time; a recording is checked once for each version of its file.
/// </summary>
public sealed class RecordingVerdicts
{
    private readonly Func<string, ReplayKind> _check;
    private readonly object _gate = new();
    // By key: the kind found, or null while the check runs.
    private readonly Dictionary<string, ReplayKind?> _known = new(StringComparer.Ordinal);
    private Task _queue = Task.CompletedTask;
    private bool _changed;

    /// <param name="check">The check of the recording at a path; it may throw, which refuses it.</param>
    public RecordingVerdicts(Func<string, ReplayKind> check) => _check = check;

    /// <summary>
    /// What the check of the recording at <paramref name="path"/> found, or null while it runs
    /// (it starts when first asked). <paramref name="key"/> names the version of the file and of
    /// the running game: another key checks it again.
    /// </summary>
    public ReplayKind? Of(string path, string key)
    {
        lock (_gate)
        {
            if (_known.TryGetValue(key, out var kind)) { return kind; }
            // The key of an older version of the same file goes.
            foreach (var old in _known.Keys.Where(k => k.StartsWith(path + "|", StringComparison.Ordinal)).ToList()) { _known.Remove(old); }
            _known[key] = null;
            _queue = _queue.ContinueWith(_ => Run(path, key), TaskScheduler.Default);
            return null;
        }
    }

    /// <summary>True once after one or more checks finished.</summary>
    public bool ChangedNow()
    {
        lock (_gate)
        {
            var changed = _changed;
            _changed = false;
            return changed;
        }
    }

    /// <summary>The checks asked for so far have all finished.</summary>
    public Task Idle
    {
        get { lock (_gate) { return _queue; } }
    }

    private void Run(string path, string key)
    {
        ReplayKind kind;
        try { kind = _check(path); }
        catch (Exception) { kind = ReplayKind.Refused; }
        lock (_gate)
        {
            if (_known.ContainsKey(key)) { _known[key] = kind; }
            _changed = true;
        }
    }
}
