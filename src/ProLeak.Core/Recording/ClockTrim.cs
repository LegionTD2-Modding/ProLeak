namespace ProLeak.Core.Recording;

/// <summary>
/// Keeps a replay's game clock from running ahead of the recording. The game stops its clock 1.1 s
/// past the last heartbeat's time and draws 0.2 s behind its clock, so a clock ahead of the
/// recording stops for a moment before each heartbeat: units walk, halt, and walk on. While the
/// clock is ahead, it runs a little slower until it stands where a live game's would (a heartbeat
/// 100 ms after its time); the recording itself goes out as recorded.
/// </summary>
public sealed class ClockTrim
{
    /// <summary>A live client gets a heartbeat this long after the time it carries.</summary>
    public const long LiveLate = 100;

    /// <summary>How fast the game's clock runs while it is ahead.</summary>
    public const float Slower = 0.95f;

    // Ahead by more than this, the clock slows; back to LiveLate, it runs at speed again.
    private const long Slack = 100;

    /// <summary>The game sets its clock back to a heartbeat's time when it is more than this past it.</summary>
    public const long SetBackPast = 500;

    public bool Slowing { get; private set; }

    /// <summary>The speed the game's clock runs at, for a playback rate.</summary>
    public float Rate(float rate) => Slowing ? rate * Slower : rate;

    /// <summary>
    /// The speed the game's clock runs at, for a playback rate, while the recorded clock runs or
    /// stands (a jump being made): standing, the game's clock stands too. Run on, it would get
    /// ahead of the recording, and the next heartbeat would set it back.
    /// </summary>
    public float Rate(float rate, bool recordingStands) => rate > 0f && !recordingStands ? Rate(rate) : 0f;

    /// <summary>
    /// Whether a heartbeat carrying <paramref name="serverTime"/> goes out too late and would set
    /// back the game's clock, reading <paramref name="clientTime"/>: the recorded clock, at
    /// <paramref name="recordedTime"/>, ran on past it as far (a long frame at a fast rate). A game
    /// merely ahead of a recording on time gets it, and sets its clock back once, as it would live.
    /// Left out, the game's clock stands at the last heartbeat's grace until the recording comes
    /// level with it.
    /// </summary>
    public static bool SetsBack(long serverTime, long clientTime, long recordedTime) =>
        clientTime - serverTime > SetBackPast && recordedTime - serverTime > SetBackPast;

    /// <summary>
    /// A heartbeat carrying <paramref name="serverTime"/> went out while the game's clock read
    /// <paramref name="clientTime"/>. True when the clock's speed changes.
    /// </summary>
    public bool Heartbeat(long serverTime, long clientTime)
    {
        var ahead = clientTime - serverTime - LiveLate;
        var slow = Slowing ? ahead > 0 : ahead > Slack;
        if (slow == Slowing) { return false; }
        Slowing = slow;
        return true;
    }
}
