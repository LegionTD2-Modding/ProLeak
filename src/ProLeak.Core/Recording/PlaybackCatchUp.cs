namespace ProLeak.Core.Recording;

/// <summary>
/// Whether the game has taken in what a jump sent it. A jump sends the records between in a
/// burst, faster than the game reads them, so the board is still being made for a while after the
/// last one went out. The game reads its messages in the order they were sent: once it has read
/// as many as were sent by the jump's last frame, the board is the one at the point. A game that
/// reads nothing for <see cref="StallMillis"/> is waited for no longer.
/// </summary>
public sealed class PlaybackCatchUp
{
    /// <summary>How long the game may read nothing before the wait ends without it.</summary>
    public const long StallMillis = 3000;

    private long? _mark;
    private long _read;
    private long _since;

    /// <summary>The game has not read every message up to the mark yet.</summary>
    public bool Waiting => _mark != null;

    /// <summary>The last wait ended because the game read nothing for <see cref="StallMillis"/>.</summary>
    public bool GaveUp { get; private set; }

    /// <summary>How many messages the wait is for, when one is under way.</summary>
    public long? Mark => _mark;

    /// <summary>
    /// Waits until the game has read <paramref name="sent"/> messages; <paramref name="read"/> it
    /// has read so far. A later mark replaces an earlier one.
    /// </summary>
    public void Wait(long sent, long read, long now)
    {
        if (read >= sent)
        {
            _mark = null;
            return;
        }
        if (_mark == null) { (_read, _since) = (read, now); }
        _mark = sent;
        GaveUp = false;
    }

    /// <summary>Each frame, with how many messages the game has read: whether it still waits.</summary>
    public bool Tick(long read, long now)
    {
        if (_mark is not { } mark) { return false; }
        if (read >= mark)
        {
            _mark = null;
            return false;
        }
        if (read != _read)
        {
            (_read, _since) = (read, now);
            return true;
        }
        if (now - _since < StallMillis) { return true; }
        _mark = null;
        GaveUp = true;
        return false;
    }

    /// <summary>Ends the wait (playback stopped or started again).</summary>
    public void End() => _mark = null;
}
