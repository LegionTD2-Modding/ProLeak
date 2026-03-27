using System;
using System.Collections.Generic;
using ProLeak.Core.Runtime;

namespace ProLeak.Core.Ui;

/// <summary>
/// Messages for the game page, held until the page reports ready. The queue gives up only on
/// lack of progress: no view bound within <see cref="BindWait"/>, or no ready signal within
/// <see cref="ReadyWait"/> of the view being bound. Then it drops everything and refuses more.
/// </summary>
public sealed class UiOutbox
{
    public static readonly TimeSpan BindWait = TimeSpan.FromMinutes(10);
    public static readonly TimeSpan ReadyWait = TimeSpan.FromSeconds(60);

    private readonly object _lock = new();
    private readonly IClock _clock;
    private readonly TimeSpan _created;
    private readonly Queue<string> _queue = new();
    private TimeSpan? _boundAt;
    private bool _ready;

    public UiOutbox(IClock clock)
    {
        _clock = clock;
        _created = clock.Now;
    }

    public bool Abandoned { get; private set; }

    public void MarkBound()
    {
        lock (_lock) { _boundAt ??= _clock.Now; }
    }

    public void MarkReady()
    {
        lock (_lock)
        {
            if (!Abandoned) { _ready = true; }
        }
    }

    /// <summary>False once the queue has given up.</summary>
    public bool Enqueue(string json)
    {
        lock (_lock)
        {
            CheckProgress();
            if (Abandoned) { return false; }
            _queue.Enqueue(json);
            return true;
        }
    }

    /// <summary>Drops everything queued: ProLeak stopped before the page showed any of it.</summary>
    public void Discard()
    {
        lock (_lock) { _queue.Clear(); }
    }

    /// <summary>Everything queued, once the page is ready.</summary>
    public IReadOnlyList<string> Drain()
    {
        lock (_lock)
        {
            CheckProgress();
            if (!_ready || _queue.Count == 0) { return Array.Empty<string>(); }
            var all = _queue.ToArray();
            _queue.Clear();
            return all;
        }
    }

    private void CheckProgress()
    {
        if (_ready || Abandoned) { return; }
        var now = _clock.Now;
        var stalled = _boundAt is { } bound ? now - bound > ReadyWait : now - _created > BindWait;
        if (!stalled) { return; }
        Abandoned = true;
        _queue.Clear();
    }
}
