using UnityEngine;

namespace ProLeak.Game.Recording;

/// <summary>
/// The game's sound while a paused replay catches up to a new point: off, and back once the
/// game has paused again, at the volume it had. Main thread.
/// </summary>
internal static class PlaybackAudio
{
    private static bool _muted;
    private static float _volume = 1f;
    private static long _backAt = long.MaxValue;

    /// <summary>The game is silent while it catches up.</summary>
    public static bool Muted => _muted;

    public static void Mute()
    {
        _backAt = long.MaxValue;
        if (_muted) { return; }
        _volume = AudioListener.volume;
        AudioListener.volume = 0f;
        _muted = true;
    }

    /// <summary>The sound comes back at <paramref name="at"/> (playback's clock).</summary>
    public static void UnmuteAt(long at) => _backAt = at;

    public static void Tick(long now)
    {
        if (now >= _backAt) { Unmute(); }
    }

    public static void Unmute()
    {
        _backAt = long.MaxValue;
        if (!_muted) { return; }
        AudioListener.volume = _volume;
        _muted = false;
    }
}
