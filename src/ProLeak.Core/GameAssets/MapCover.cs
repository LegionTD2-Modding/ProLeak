using System.Collections.Generic;

namespace ProLeak.Core.GameAssets;

/// <summary>
/// The map's doodad groups under a model a plugin shows in the map's place. Covering turns off
/// only the groups shown at the time, and uncovering turns those back on, so a group the game
/// keeps off (the seasonal decorations, the group for high video settings) stays off.
/// </summary>
public sealed class MapCover<TGroup> where TGroup : notnull
{
    private readonly HashSet<TGroup> _covered = new();

    /// <summary>Whether <paramref name="group"/>, now <paramref name="active"/>, is shown while the map is <paramref name="covering"/>.</summary>
    public bool Shown(TGroup group, bool active, bool covering)
    {
        if (!covering) { return _covered.Remove(group) || active; }
        if (active) { _covered.Add(group); }
        return false;
    }

    /// <summary>A newly loaded map: its groups are its own.</summary>
    public void Clear() => _covered.Clear();
}
