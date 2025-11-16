namespace ProLeak.Core.Curated;

/// <summary>
/// The wave numbers the game shows. The game server sends the same number again (after loading,
/// after a builder is picked); only a change is a new wave.
/// </summary>
public static class WaveChanges
{
    private static readonly object Gate = new();
    private static long _last;

    /// <summary>True when <paramref name="wave"/> is a wave and differs from the last one shown.</summary>
    public static bool IsNew(long wave)
    {
        lock (Gate)
        {
            if (wave < 1 || wave == _last) { return false; }
            _last = wave;
            return true;
        }
    }

    /// <summary>A game starts: its first wave is new whatever the last game ended on.</summary>
    public static void Reset()
    {
        lock (Gate) { _last = 0; }
    }
}
