using System;
using System.Collections.Generic;

namespace ProLeak.Core.GameAssets;

/// <summary>
/// Work the engine does for a plugin's asset calls (loading and making a model, starting an
/// effect), queued by key and done in order on later frames, a slice of each frame at a time. A
/// key queued again while it waits keeps its place.
/// </summary>
public sealed class PendingWork<TKey> where TKey : notnull
{
    private readonly LinkedList<TKey> _order = new();
    private readonly Dictionary<TKey, LinkedListNode<TKey>> _queued;

    public PendingWork(IEqualityComparer<TKey>? comparer = null) => _queued = new Dictionary<TKey, LinkedListNode<TKey>>(comparer);

    public int Count => _queued.Count;

    public bool Contains(TKey key) => _queued.ContainsKey(key);

    public void Add(TKey key)
    {
        if (!_queued.ContainsKey(key)) { _queued[key] = _order.AddLast(key); }
    }

    public void Drop(TKey key)
    {
        if (!_queued.TryGetValue(key, out var node)) { return; }
        _queued.Remove(key);
        _order.Remove(node);
    }

    public void Clear()
    {
        _queued.Clear();
        _order.Clear();
    }

    /// <summary>
    /// Does the queued work in order: always the first key, then each next one while
    /// <paramref name="elapsedMs"/> stays under <paramref name="sliceMs"/>. Only keys queued
    /// before the run start; a key is off the queue before its work runs, so work that throws or
    /// queues a key again waits for the next run.
    /// </summary>
    public void Run(Action<TKey> work, Func<double> elapsedMs, double sliceMs)
    {
        var queued = _order.Count;
        for (var done = 0; done < queued && _order.First is { } node && (done == 0 || elapsedMs() < sliceMs); done++)
        {
            _order.RemoveFirst();
            _queued.Remove(node.Value);
            work(node.Value);
        }
    }
}
