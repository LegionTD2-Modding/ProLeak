using System;

namespace ProLeak.Core.Recording;

/// <summary>
/// The view a replay switches to by itself as it plays (<c>-autoview</c> turns it off and on): its
/// first build phase, while the players connect, shows the start view (<c>replay_start_view:</c>);
/// each later build phase and each fight, as it starts, the view its setting names
/// (<c>replay_build_view:</c>, <c>replay_fight_view:</c>), Keep leaving the view as it is. A jump
/// switches nothing on its way: once it lands, the view the phases it went through would have
/// left applies, the arrival's own when it names one. The phase comes from the recording's
/// timeline, which the game's own light and HUD themes do not follow at a replay's start.
/// </summary>
public sealed class ReplayAutoView
{
    private readonly Func<(ReplayStartView Start, PhaseView Build, PhaseView Fight)> _settings;
    // The phase last seen: its round (a wave number repeats from wave 21 on) and whether it is the fight.
    private (int Round, bool Fight)? _seen;
    private (bool Overview, bool TopDown)? _pending;

    /// <param name="settings">The views, read at each phase.</param>
    public ReplayAutoView(Func<(ReplayStartView Start, PhaseView Build, PhaseView Fight)> settings) => _settings = settings;

    /// <summary>Whether phases switch the view (until <c>-autoview</c> turns it off, for the replay).</summary>
    public bool On { get; private set; } = true;

    /// <summary>A replay starts: on again, from its first phase.</summary>
    public void Start()
    {
        On = true;
        _seen = null;
        _pending = null;
    }

    /// <summary>
    /// Each frame of a replay, at the phase playing (<paramref name="first"/>: the recording's first
    /// build phase; <paramref name="loading"/>: a jump not landed yet): the view to switch to now, or null.
    /// </summary>
    public (bool Overview, bool TopDown)? Tick(TimelineMark at, bool first, bool loading)
    {
        var key = (at.Round, at.Fight);
        if (_seen != key)
        {
            _seen = key;
            if (On && Wanted(at, first) is { } view) { _pending = view; }
        }
        if (loading) { return null; }
        var now = _pending;
        _pending = null;
        return now;
    }

    /// <summary><c>-autoview</c>: off, or on again with the view of the phase playing (none when it keeps the view).</summary>
    public (bool Overview, bool TopDown)? Toggle(TimelineMark? at, bool first)
    {
        On = !On;
        _pending = null;
        return On && at != null ? Wanted(at, first) : null;
    }

    // The view a phase asks for, or null for one that keeps the view.
    private (bool Overview, bool TopDown)? Wanted(TimelineMark at, bool first)
    {
        var (start, build, fight) = _settings();
        if (first) { return ReplayViews.Camera(start); }
        return ReplayViews.Camera(at.Fight ? fight : build);
    }
}
