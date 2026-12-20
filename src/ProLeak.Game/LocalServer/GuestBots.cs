namespace ProLeak.Game.LocalServer;

/// <summary>
/// The bots of a leader's game, as a friend's client sees them: the slots the leader's server
/// gave to a bot, by the name it sent (ProLeak's bot name until the name arrives).
/// </summary>
internal static class GuestBots
{
    // The game's controller id for a bot's slot.
    private const string BotController = "_bot";

    /// <summary>The bot's name for a slot with this controller and name; null for a slot with no bot.</summary>
    public static string? NameOf(string? controller, string? name) =>
        controller != BotController ? null : string.IsNullOrEmpty(name) ? ProLeak.Server.MatchOptions.DefaultBotName : name;
}
