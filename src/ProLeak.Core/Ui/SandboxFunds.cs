using System;
using System.Collections.Generic;
using System.Globalization;

namespace ProLeak.Core.Ui;

/// <summary>
/// The gold and mythium of a player who pays for nothing in the sandbox (<c>sandbox_refunds:</c>):
/// once a purchase, or a run of them, is over, the server is asked to set back to
/// <see cref="Level"/> each of the two that is lower (<c>-gold</c>, <c>-mythium</c>). The mercenary
/// send mode starts at Save, since the other modes would spend the mythium by themselves.
/// </summary>
public sealed class SandboxFunds
{
    /// <summary>The gold and mythium <c>-greedisgood</c> gives.</summary>
    public const int Level = 10000;

    /// <summary>How long after its last purchase a run of them is over, in seconds the game is not paused.</summary>
    public const double Settle = 0.5;

    /// <summary>How long after a purchase its price is still looked for, in seconds the game is not paused.</summary>
    public const double Patience = 2;

    private bool _gold;
    private bool _mythium;
    private bool _started;
    private double _since;

    /// <summary>The player bought something.</summary>
    public void Bought()
    {
        _gold = _mythium = true;
        _since = 0;
    }

    /// <summary>Time passes with the player at <paramref name="gold"/> and <paramref name="mythium"/>: the chat commands to send now.</summary>
    public IReadOnlyList<string> Pass(double seconds, bool paused, int gold, int mythium)
    {
        if (paused || !(_gold || _mythium)) { return Array.Empty<string>(); }
        _since += seconds;
        if (_since < Settle) { return Array.Empty<string>(); }
        var commands = new List<string>();
        if (_gold && gold < Level)
        {
            _gold = false;
            commands.Add("-gold " + Level.ToString(CultureInfo.InvariantCulture));
        }
        if (_mythium && mythium < Level)
        {
            _mythium = false;
            commands.Add("-mythium " + Level.ToString(CultureInfo.InvariantCulture));
        }
        if (_since >= Patience) { _gold = _mythium = false; }
        return commands;
    }

    /// <summary>
    /// The client sends the server a send mode: true when it is the one the client sends by itself as
    /// the game starts, which is to be Save. One the player picked (<paramref name="picked"/>) stays.
    /// </summary>
    public bool StartsSaving(bool picked)
    {
        if (_started) { return false; }
        _started = true;
        return !picked;
    }

    /// <summary>The game is left.</summary>
    public void Forget() => _gold = _mythium = _started = false;
}
