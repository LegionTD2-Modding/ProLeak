using System;

namespace ProLeak.Core.GameAssets;

/// <summary>
/// The game's start while ProLeak loads: from the UI bind until its work is done (plugins'
/// assets, code compiled ahead, the game's data read) and the startup checks for updates have
/// answered, the game's login waits, and a login asked for meanwhile runs as the phase ends. Work
/// that makes no progress for <see cref="Quiet"/> ends the phase all the same; the checks hold it
/// for <see cref="ChecksWait"/> at most, and carry on afterwards.
/// </summary>
public sealed class LoadingPhase
{
    /// <summary>How long the work may go without progress before the login goes ahead.</summary>
    public static readonly TimeSpan Quiet = TimeSpan.FromSeconds(30);

    /// <summary>How long the startup checks for updates may hold the login, from the phase's start.</summary>
    public static readonly TimeSpan ChecksWait = TimeSpan.FromSeconds(10);

    private enum Step { Before, Loading, Over }

    private Step _step;
    private bool _loginAsked;
    private long _progress;
    private double _since;
    private double _started;

    /// <summary>Whether the phase is on: the login waits.</summary>
    public bool Loading => _step == Step.Loading;

    /// <summary>The game asks to log in: false while the phase is on (the login runs as it ends).</summary>
    public bool MayLogin()
    {
        if (_step != Step.Loading) { return true; }
        _loginAsked = true;
        return false;
    }

    /// <summary>
    /// Each frame from the UI bind: whether work is left. The first call starts the phase when work
    /// is left. Returns, on the frame the phase ends, whether a login was asked for meanwhile; else null.
    /// </summary>
    public (bool Login, bool TimedOut)? Update(bool busy, long progress, double now, bool checking = false)
    {
        if (_step == Step.Over) { return null; }
        if (_step == Step.Before)
        {
            _step = busy || checking ? Step.Loading : Step.Over;
            (_progress, _since, _started) = (progress, now, now);
            return null;
        }
        if (checking && now - _started < ChecksWait.TotalSeconds) { busy = true; }
        if (progress != _progress) { (_progress, _since) = (progress, now); }
        var timedOut = busy && now - _since >= Quiet.TotalSeconds;
        if (busy && !timedOut) { return null; }
        _step = Step.Over;
        return (_loginAsked, timedOut);
    }
}
