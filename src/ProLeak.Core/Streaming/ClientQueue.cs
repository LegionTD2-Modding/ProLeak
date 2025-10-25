using System.Collections.Generic;
using System.Threading;
using ProLeak.Core.Text;

namespace ProLeak.Core.Streaming;

/// <summary>
/// The frames waiting to go to one client. Messages beyond the count or byte limit are dropped and
/// counted; the count goes out as a <c>dropped</c> message before the next one. At most one pong
/// waits (a newer ping replaces it) and goes first; a close frame goes after everything already
/// waiting, and nothing follows it. Any thread may add; one writer takes.
/// </summary>
public sealed class ClientQueue
{
    private readonly int _limit;
    private readonly object _lock = new();
    private readonly Queue<byte[]> _messages = new();
    private readonly Queue<byte[]> _control = new();
    private readonly SemaphoreSlim _ready = new(0);
    private long _dropped;

    public ClientQueue(int limit) => _limit = limit;

    public void Add(string json)
    {
        lock (_lock)
        {
            if (_messages.Count >= _limit)
            {
                _dropped++;
                return;
            }
            _messages.Enqueue(Frames.Text(json));
        }
        _ready.Release();
    }

    public void AddFrame(byte[] frame)
    {
        lock (_lock) { _control.Enqueue(frame); }
        _ready.Release();
    }

    /// <summary>Records this client missed elsewhere (the shared ring overflowed).</summary>
    public void AddDropped(long count)
    {
        if (count <= 0) { return; }
        lock (_lock) { _dropped += count; }
        _ready.Release();
    }

    public bool TryTake(out byte[] frame)
    {
        lock (_lock)
        {
            if (_control.Count > 0)
            {
                frame = _control.Dequeue();
                return true;
            }
            if (_dropped > 0)
            {
                frame = Frames.Text(Json.Write(new Dictionary<string, object?> { ["type"] = "dropped", ["count"] = _dropped }));
                _dropped = 0;
                return true;
            }
            if (_messages.Count > 0)
            {
                frame = _messages.Dequeue();
                return true;
            }
        }
        frame = null!;
        return false;
    }

    /// <summary>Waits up to <paramref name="milliseconds"/> for something to take.</summary>
    public void Wait(int milliseconds) => _ready.Wait(milliseconds);
}
