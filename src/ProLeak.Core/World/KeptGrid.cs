namespace ProLeak.Core.World;

/// <summary>
/// The build grid of a watched game, kept on: the game turns it off for each fight and builds it
/// again after a reset or a new map, and each time it is turned on again at the next frame.
/// </summary>
public sealed class KeptGrid
{
    private bool _due;

    /// <summary>A game is watched from now: the grid goes on.</summary>
    public void Begin() => _due = true;

    /// <summary>The game turned the grid on or off; off while a game is watched, it goes on again.</summary>
    public void Turned(bool enabled, bool watching)
    {
        if (!enabled && watching) { _due = true; }
    }

    /// <summary>The game built its grids again (they start off).</summary>
    public void Rebuilt() => _due = true;

    /// <summary>Whether to turn the grid on now; true once for each change.</summary>
    public bool Take()
    {
        var due = _due;
        _due = false;
        return due;
    }
}
