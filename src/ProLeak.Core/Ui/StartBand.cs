namespace ProLeak.Core.Ui;

/// <summary>
/// The band the game shows while ProLeak prepares a local game, as the game shows its own while it
/// requests a game server (an unclickable popup). It goes once the client opens its loading
/// screen or the game fails to start, and after <see cref="MostSeconds"/> whatever happens, since
/// an unclickable popup left up would keep the menus from the player. Only the band shown here is
/// hidden: another popup stays.
/// </summary>
public sealed class StartBand
{
    /// <summary>The longest the band stays up.</summary>
    public const double MostSeconds = 60;

    /// <summary>The band's text.</summary>
    public const string Text = "Starting local server...";

    private double? _since;

    /// <summary>The band is up.</summary>
    public bool Shown => _since != null;

    /// <summary>A local game starts preparing at <paramref name="now"/> seconds: true to show the band.</summary>
    public bool Show(double now)
    {
        if (_since != null) { return false; }
        _since = now;
        return true;
    }

    /// <summary>The game loads, failed or stopped: true to hide the band shown.</summary>
    public bool Hide()
    {
        if (_since == null) { return false; }
        _since = null;
        return true;
    }

    /// <summary>Each frame: true to hide the band, up <see cref="MostSeconds"/> already.</summary>
    public bool Expired(double now) => _since is { } since && now - since >= MostSeconds && Hide();
}
