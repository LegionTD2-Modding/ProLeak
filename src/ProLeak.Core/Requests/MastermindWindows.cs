using System;
using System.Collections.Generic;
using ProLeak.Core.World;

namespace ProLeak.Core.Requests;

/// <summary>
/// The Mastermind windows the server opened for this player in the current game: the playstyle
/// window, and the Lock-in prompt while it is open. A new playstyle window closes the prompt, and
/// the end of the game forgets both.
/// </summary>
public sealed class MastermindWindows<TWindow> where TWindow : class
{
    private readonly object _gate = new();
    private TWindow? _window;
    private int? _lockInPrompt;

    /// <summary>The open playstyle window, or null.</summary>
    public TWindow? Window
    {
        get { lock (_gate) { return _window; } }
    }

    public void Opened(TWindow window)
    {
        lock (_gate) { (_window, _lockInPrompt) = (window, null); }
    }

    public void Prompted(int picks)
    {
        lock (_gate) { _lockInPrompt = picks; }
    }

    public void Ended()
    {
        lock (_gate) { (_window, _lockInPrompt) = (null, null); }
    }

    /// <summary>The playstyles on offer: Lock-in alone while the prompt is open, else what the window offers.</summary>
    public IReadOnlyList<string> Offered(Func<TWindow, IReadOnlyList<string>> fromWindow)
    {
        TWindow? window;
        lock (_gate)
        {
            if (_lockInPrompt != null) { return new[] { GameIds.Mastermind("LockIn") }; }
            window = _window;
        }
        return fromWindow(window ?? throw new InvalidOperationException("no playstyle window was opened"));
    }

    /// <summary>How many fighters a Lock-in pick names: the prompt's count while it is open, else the window's.</summary>
    public int LockInPicks(Func<int> fromWindow)
    {
        lock (_gate) { return _lockInPrompt ?? fromWindow(); }
    }
}
