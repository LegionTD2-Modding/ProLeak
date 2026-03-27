namespace ProLeak.Core.GameAssets;

/// <summary>
/// The game's start while ProLeak loads: from the UI bind until every startup task is over (see
/// <see cref="ProLeak.Core.Runtime.StartupTasks"/>, each with its own time limit), the game's
/// login waits, and a login asked for meanwhile runs as the phase ends.
/// </summary>
public sealed class LoadingPhase
{
    private enum Step { Before, Loading, Over }

    private Step _step;
    private bool _loginAsked;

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
    public bool? Update(bool busy)
    {
        if (_step == Step.Over) { return null; }
        if (_step == Step.Before)
        {
            _step = busy ? Step.Loading : Step.Over;
            return null;
        }
        if (busy) { return null; }
        _step = Step.Over;
        return _loginAsked;
    }
}
