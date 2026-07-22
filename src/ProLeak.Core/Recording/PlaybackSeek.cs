using System;

namespace ProLeak.Core.Recording;

/// <summary>
/// The seek a replay has under way: a jump ahead waiting for its frame (when the recording was not
/// read for keyframes), and a hold, in which the game plays on muted at the fastest rate up to a
/// point, then pauses or plays on at the watcher's rate.
/// </summary>
/// <remarks>
/// A jump lands on a keyframe; one to a point past it plays the rest of the way in a hold. A
/// paused jump holds at least <see cref="SettleMillis"/> past its keyframe: the game applies part
/// of what it is sent only as its own clock passes (a unit's flags a tick after its keyframe, a
/// tower hidden half a second later), so a clock stopped at the keyframe leaves that undone.
/// </remarks>
public sealed class PlaybackSeek
{
    /// <summary>How far past its keyframe a paused jump plays before it pauses again.</summary>
    public const long SettleMillis = 1000;

    private long? _until;

    /// <summary>Where a jump ahead lands, once its frame comes.</summary>
    public long? AheadTo { get; private set; }

    /// <summary>Where a jump back goes, once what was sent before it has reached the game.</summary>
    public long? BackTo { get; private set; }

    /// <summary>A paused seek is playing on to its settling point.</summary>
    public bool Holding => _until != null;

    /// <summary>The watcher's rate, which a hold plays on at or pauses at once over.</summary>
    public float HeldRate { get; private set; } = 1f;

    private int _backWait;

    /// <summary>A jump ahead to <paramref name="target"/>; a jump back still waiting is dropped.</summary>
    public void Ahead(long target)
    {
        AheadTo = target;
        BackTo = null;
    }

    /// <summary>A jump back to <paramref name="target"/> after <paramref name="frames"/> frames; a jump ahead not yet landed is dropped.</summary>
    public void Back(long target, int frames)
    {
        BackTo = target;
        _backWait = Math.Max(0, frames);
        AheadTo = null;
    }

    /// <summary>Drops a jump back still waiting; whether there was one.</summary>
    public bool DropBack()
    {
        var was = BackTo != null;
        BackTo = null;
        return was;
    }

    /// <summary>The jump ahead whose frame this is, taken; null when none waits.</summary>
    public long? TakeAhead()
    {
        var to = AheadTo;
        AheadTo = null;
        return to;
    }

    /// <summary>
    /// Where a jump to <paramref name="target"/> from <paramref name="keyframe"/> holds until, or
    /// null for none: past the keyframe to the target, and paused at least
    /// <see cref="SettleMillis"/> past it.
    /// </summary>
    public long? TakeBack()
    {
        if (BackTo is not { } to || _backWait-- > 0) { return null; }
        BackTo = null;
        return to;
    }

    /// <summary>
    /// Plays on to <paramref name="until"/> (at most <paramref name="last"/>), then pauses
    /// (<paramref name="pause"/>) or plays on at <paramref name="rate"/>. A hold made while one is
    /// held keeps how the first ends.
    /// </summary>
    public void Hold(long point, long last, float rate)
    {
        if (!Holding) { HeldRate = rate; }
        _until = Math.Min(last, point + SettleMillis);
    }

    /// <summary>Changes the rate a hold ends at; false when none is held.</summary>
    public bool Rate(float rate)
    {
        if (!Holding) { return false; }
        HeldRate = rate;
        return true;
    }

    /// <summary>
    /// Whether a hold is over: the recorded clock is at <paramref name="recordedNow"/>, everything
    /// due has gone out (<paramref name="drained"/>), and the recording may have run out.
    /// </summary>
    public bool Settled(long recordedNow, bool drained, bool finished) =>
        _until is { } until && drained && (recordedNow >= until || finished);

    /// <summary>Ends the hold; the rate it ends at.</summary>
    public float Release()
    {
        _until = null;
        return HeldRate;
    }
}
