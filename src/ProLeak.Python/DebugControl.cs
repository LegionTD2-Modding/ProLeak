using System;
using System.Collections.Generic;
using ProLeak.Core.Config;
using ProLeak.Core.Logging;
using ProLeak.Core.Text;

namespace ProLeak.Python;

/// <summary>
/// Record debug games (<c>capture:</c>, developer mode only): every game captured in full detail
/// to its own folder, apart from Record games' recordings. Its state for the Mods menu: the
/// setting, what the captures take, and a report or zip under way (one at a time). A game uses the
/// value the setting had when it began.
/// </summary>
/// <remarks>
/// Counting the captures reads every header, which takes longer than a menu build may, so it runs
/// off the main thread: the status holds the last count (none at first) and the menu shows the
/// new one when it differs. A count runs at most every <see cref="RecountMillis"/>, and at once
/// after the captures change (cleared, shared, the setting switched).
/// </remarks>
public sealed class DebugControl
{
    private readonly CoreConfig _config;
    private readonly string _configPath;
    private readonly object _lock = new();
    private string? _work;
    private int _done;
    private int _total;
    private string? _problem;
    private bool _changed;
    private readonly Action<Action> _run;
    private readonly Func<long> _now;
    private readonly CaptureHeaders _headers = new();
    private (int Games, int Official, long Bytes)? _usage;
    private bool _counting;
    private bool _stale = true;
    private long _counted;

    /// <summary>How long a count stands before the menu's next build counts again.</summary>
    public const long RecountMillis = 5000;

    /// <param name="run">Runs a count off the main thread (a thread-pool task by default).</param>
    /// <param name="now">Milliseconds of a steady clock (a stopwatch by default).</param>
    public DebugControl(CoreConfig config, string configPath, string folder, Action<Action>? run = null, Func<long>? now = null)
    {
        _config = config;
        _configPath = configPath;
        Folder = folder;
        _run = run ?? (work => System.Threading.Tasks.Task.Run(work));
        _now = now ?? Steady;
    }

    /// <summary>Where the debug games go.</summary>
    public string Folder { get; }

    /// <summary>The capture being written now, set by the game side.</summary>
    public Func<string?>? CurrentFile { get; set; }

    /// <summary>The setting (on unless turned off); it captures only in developer mode.</summary>
    public bool On
    {
        get { lock (_lock) { return _config.Capture; } }
    }

    /// <summary>Saves the setting; the game in progress keeps the value it started with.</summary>
    public void Set(bool on)
    {
        lock (_lock)
        {
            if (_config.Capture == on) { return; }
            _config.Capture = on;
            _config.Save(_configPath);
            _stale = true;
        }
    }

    /// <summary>A report or a zip is under way: <c>report</c> or <c>games</c>, or null.</summary>
    public string? Work
    {
        get { lock (_lock) { return _work; } }
    }

    /// <summary>Main thread. Starts work of <paramref name="kind"/>; false when some already runs.</summary>
    public bool Begin(string kind)
    {
        lock (_lock)
        {
            if (_work != null) { return false; }
            (_work, _done, _total, _changed, _problem) = (kind, 0, 0, true, null);
            return true;
        }
    }

    /// <summary>Main thread. How far the report is: games replayed of all.</summary>
    public void Progress(int done, int total)
    {
        lock (_lock) { (_done, _total, _changed) = (done, total, true); }
    }

    /// <summary>The work ended (done, refused or cancelled); any thread.</summary>
    public void Finish()
    {
        lock (_lock) { (_work, _changed, _stale) = (null, true, true); }
    }

    /// <summary>True once after the state changed: the Mods menu shows it again.</summary>
    public bool ChangedNow()
    {
        lock (_lock)
        {
            var now = _changed;
            _changed = false;
            return now;
        }
    }

    /// <summary>
    /// Main thread. Removes every debug game but the one being captured, off the main thread
    /// (as <c>clear</c> work, which the menu shows). Null when it started, or why not; a
    /// failure shows in the status as <c>problem</c>.
    /// </summary>
    public string? Clear()
    {
        if (!Begin("clear")) { return "the debug games are being shared or reported on"; }
        var current = CurrentFile?.Invoke();
        _run(() =>
        {
            string? problem = null;
            try { DebugGames.Clear(Folder, current); }
            catch (Exception e) when (e is System.IO.IOException || e is UnauthorizedAccessException) { problem = $"they could not all be removed: {e.Message}"; }
            finally
            {
                lock (_lock) { _problem = problem; }
                Finish();
            }
        });
        return null;
    }

    /// <summary>
    /// Main thread. The state for the Mods menu; <c>games</c>, <c>official</c> and
    /// <c>bytes</c> are null until the first count is in. Starts a count when one is due.
    /// </summary>
    public string StatusJson()
    {
        var current = CurrentFile?.Invoke();
        Count(current);
        lock (_lock)
        {
            return Json.Write(new Dictionary<string, object?>
            {
                ["on"] = _config.Capture, ["capturing"] = _config.CaptureEnabled && current != null,
                ["games"] = _usage?.Games, ["official"] = _usage?.Official, ["bytes"] = _usage?.Bytes,
                ["work"] = _work, ["done"] = _done, ["total"] = _total, ["problem"] = _problem,
            });
        }
    }

    private static readonly System.Diagnostics.Stopwatch Clock = System.Diagnostics.Stopwatch.StartNew();

    private static long Steady() => Clock.ElapsedMilliseconds;

    private void Count(string? current)
    {
        lock (_lock)
        {
            if (_counting || !(_stale || _now() - _counted >= RecountMillis)) { return; }
            (_counting, _stale) = (true, false);
        }
        _run(() =>
        {
            (int, int, long)? usage = null;
            try { usage = DebugGames.Usage(Folder, current, _headers); }
            catch (Exception e) when (e is System.IO.IOException || e is UnauthorizedAccessException) { }
            finally
            {
                lock (_lock)
                {
                    _counting = false;
                    _counted = _now();
                    if (usage != null && usage != _usage) { (_usage, _changed) = (usage, true); }
                    // The captures changed during this count: the menu builds again and counts anew.
                    if (_stale) { _changed = true; }
                }
            }
        });
    }
}
