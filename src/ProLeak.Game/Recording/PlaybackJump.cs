using aag.Natives.Lib.Networking.Messages;

namespace ProLeak.Game.Recording;

/// <summary>
/// Where a jump ahead lands, told to the game as its server would: a forced heartbeat. The game
/// takes any heartbeat as the server's time, so one sent before the jump and still on its way
/// sets the clock back (the game then runs from there on the state of the point ahead). Sent
/// after the jump, the landing comes after it.
/// </summary>
internal static class PlaybackJump
{
    public static SyncTimeHeartbeatMessage Landing(long tick) => new() { currentTime = tick, forced = true };
}
