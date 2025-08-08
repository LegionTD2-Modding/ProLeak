using System;
using System.Collections.Concurrent;

namespace ProLeak.Core.Runtime;

public sealed class MainThreadQueue
{
    private readonly ConcurrentQueue<Action> _queue = new();

    public bool IsEmpty => _queue.IsEmpty;

    public void Enqueue(Action action) => _queue.Enqueue(action);

    public int Drain(Action<Exception> onError)
    {
        var n = _queue.Count;
        var ran = 0;
        while (ran < n && _queue.TryDequeue(out var a))
        {
            ran++;
            try { a(); }
            catch (Exception e) { onError(e); }
        }
        return ran;
    }
}
