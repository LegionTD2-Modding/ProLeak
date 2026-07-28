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
    private bool _changed;

    public DebugControl(CoreConfig config, string configPath, string folder)
    {
        _config = config;
        _configPath = configPath;
        Folder = folder;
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
            (_work, _done, _total, _changed) = (kind, 0, 0, true);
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
        lock (_lock) { (_work, _changed) = (null, true); }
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
    public (int Removed, string? Problem) Clear()
    {
        lock (_lock)
        {
            if (_work != null) { return (0, "the debug games are being shared or reported on"); }
        }
        try { return (DebugGames.Clear(Folder, CurrentFile?.Invoke()), null); }
        catch (Exception e) when (e is System.IO.IOException || e is UnauthorizedAccessException) { return (0, $"they could not all be removed: {e.Message}"); }
    }

    public string StatusJson()
    {
        var (games, official, bytes) = DebugGames.Usage(Folder, CurrentFile?.Invoke());
        lock (_lock)
        {
            return Json.Write(new Dictionary<string, object?>
            {
                ["on"] = _config.Capture, ["capturing"] = _config.CaptureEnabled && CurrentFile?.Invoke() != null,
                ["games"] = games, ["official"] = official, ["bytes"] = bytes,
                ["work"] = _work, ["done"] = _done, ["total"] = _total,
            });
        }
    }
}
