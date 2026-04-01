using aag.Natives;

namespace ProLeak.Game.Recording;

/// <summary>
/// The spectator's scoreboard reads each player's country code without a check, and the game sets
/// it only when that player's loading card is drawn. A player whose card never drew would leave it
/// null, and every change of gold, mythium, workers or value would then fail before the scoreboard
/// refreshes. Once a recording's game starts, a code still missing is empty.
/// </summary>
internal static class PlaybackScoreboard
{
    private const ushort FirstPlayer = 1;
    private const ushort LastPlayer = 8;

    /// <summary>Main thread, as the recording's game starts.</summary>
    public static void Ready()
    {
        for (var player = FirstPlayer; player <= LastPlayer; player++)
        {
            Snapshot.PlayerProperties[player].CountryCode ??= "";
        }
    }
}
