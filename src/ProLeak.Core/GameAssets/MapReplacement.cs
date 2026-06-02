namespace ProLeak.Core.GameAssets;

/// <summary>
/// The model or scene a plugin shows in the map's place. The game's map is covered only while the
/// replacement shows, so one that cannot show (a bundle still loading, a name the bundle lacks)
/// leaves the map as it is. One that has not shown is tried again each time a bundle finishes
/// loading.
/// </summary>
public sealed class MapReplacement
{
    private int _triedAt = -1;

    /// <summary>The model or scene asked for, or null for the game's own map.</summary>
    public string? Asked { get; private set; }

    /// <summary>Whether the replacement shows on the current map.</summary>
    public bool Showing { get; private set; }

    /// <summary>Whether the game's map is hidden under the replacement.</summary>
    public bool Covering => Asked != null && Showing;

    public void Ask(string? model)
    {
        Asked = model;
        Showing = false;
        _triedAt = -1;
    }

    /// <summary>Whether to try showing it again, <paramref name="loads"/> bundles having finished loading so far.</summary>
    public bool Due(int loads) => Asked != null && !Showing && loads != _triedAt;

    /// <summary>An attempt to show it, with <paramref name="loads"/> bundles loaded.</summary>
    public void Tried(int loads) => _triedAt = loads;

    public void Shown() => Showing = Asked != null;

    /// <summary>A newly loaded map: the replacement is shown on it again.</summary>
    public void NewMap()
    {
        Showing = false;
        _triedAt = -1;
    }
}
