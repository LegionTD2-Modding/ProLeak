namespace ProLeak.Core.Ui;

/// <summary>
/// A player's rank as the game's loading screen draws it beside a name: the simple icon of the
/// rating's tier (its getRatingImageSimplified, whose classic tiers are the same), from the HUD's
/// picture folder.
/// </summary>
public static class SimpleRanks
{
    private static readonly (int From, string Name)[] Tiers =
    {
        (2800, "Legend"), (2600, "GrandMaster"), (2400, "SeniorMaster"), (2200, "Master"), (2000, "Expert"),
        (1800, "Diamond"), (1600, "Platinum"), (1400, "Gold"), (1200, "Silver"), (1000, "Bronze"),
    };

    /// <summary>The icon of <paramref name="rating"/>, under the HUD's picture folder; null for no rating (a bot's).</summary>
    public static string? Icon(int rating)
    {
        if (rating <= 0) { return null; }
        foreach (var (from, name) in Tiers)
        {
            if (rating >= from) { return "icons/Ranks/Simple/" + name + ".png"; }
        }
        return "icons/Ranks/Simple/Unranked.png";
    }
}
