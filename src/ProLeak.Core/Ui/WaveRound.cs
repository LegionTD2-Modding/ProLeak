namespace ProLeak.Core.Ui;

/// <summary>
/// The next wave to fight, from what the game's HUD shows each frame: its wave number, which counts
/// on through the sudden deaths here, and whether a fight is on. After a fight the number moves on
/// and the fight ends in either order, so the wave being fought is the one shown when the fight
/// began.
/// </summary>
public sealed class WaveRound
{
    private int _fought;

    /// <summary>The next wave to fight (22 and up in sudden death), or 0 when the game has none yet.</summary>
    public int Next { get; private set; }

    /// <summary>A fight is on, or has just ended and the next build phase has not begun.</summary>
    public bool Fighting { get; private set; }

    public void Frame(int wave, int suddenDeaths, bool fight)
    {
        var round = wave == WaveSignals.LastWave ? wave + suddenDeaths : wave;
        if (fight && !Fighting) { _fought = round; }
        Fighting = fight;
        Next = round < 1 ? 0 : fight && round == _fought ? round + 1 : round;
    }

    /// <summary>The game is left.</summary>
    public void Left()
    {
        _fought = 0;
        Fighting = false;
        Next = 0;
    }
}
