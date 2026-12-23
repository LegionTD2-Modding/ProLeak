using System;
using System.Collections.Generic;

namespace ProLeak.Core.Runtime;

/// <summary>
/// The time each plugin's slow calls took. A slow call is harmless alone: code run for the first
/// time, a collection or a busy computer all make one. A plugin is too slow once its slow calls
/// fill half of the last ten seconds.
/// </summary>
public sealed class SlowCalls
{
    public static readonly TimeSpan Window = TimeSpan.FromSeconds(10);
    public static readonly TimeSpan Most = TimeSpan.FromSeconds(5);

    private sealed class Owner
    {
        public readonly Queue<(TimeSpan At, TimeSpan Took)> Calls = new();
        public TimeSpan Total;
        public TimeSpan? Told;
    }

    private readonly IClock _clock;
    private readonly Dictionary<string, Owner> _owners = new(StringComparer.Ordinal);

    public SlowCalls(IClock clock) => _clock = clock;

    /// <summary>
    /// A slow call of <paramref name="owner"/>'s ended: whether to log it (once per window, since a
    /// plugin can be slow each frame), and whether the plugin is too slow.
    /// </summary>
    public (bool Tell, bool TooSlow) Record(string owner, TimeSpan took)
    {
        var now = _clock.Now;
        if (!_owners.TryGetValue(owner, out var o)) { _owners[owner] = o = new Owner(); }
        o.Calls.Enqueue((now, took));
        o.Total += took;
        while (now - o.Calls.Peek().At > Window) { o.Total -= o.Calls.Dequeue().Took; }
        var tell = o.Told is not { } told || now - told > Window;
        if (tell) { o.Told = now; }
        return (tell, o.Total >= Most);
    }

    public void Reset(string owner) => _owners.Remove(owner);
}
