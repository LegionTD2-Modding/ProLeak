using System;
using System.Collections.Generic;
using System.Threading;
using ProLeak.Core.Text;

namespace ProLeak.Core.Streaming;

/// <summary>
/// The frames waiting to go to one client. World messages wait in a lane of their own and go
/// before the others, so a flood of events or log lines cannot crowd them out. Messages beyond the count or byte limit are dropped and
/// counted; the count goes out as a <c>dropped</c> message before the next one. At most one pong
/// waits (a newer ping replaces it) and goes first; a close frame goes after everything already
/// waiting, and nothing follows it. Any thread may add; one writer takes.
/// </summary>
public sealed class ClientQueue
{
    public const long DefaultMaxBytes = 4L * 1024 * 1024;

    private readonly int _limit;
    private readonly long _maxBytes;
    private readonly object _lock = new();
    private readonly Queue<byte[]> _messages = new();
    private readonly Queue<byte[]> _world = new();
    private readonly SemaphoreSlim _ready = new(0);
    private byte[]? _pong;
    private long _bytes;
    private long _dropped;
    private bool _closing;
    private bool _closed;

    public ClientQueue(int limit, long maxBytes = DefaultMaxBytes)
    {
        _limit = limit;
        _maxBytes = maxBytes;
    }

    public bool Add(string json) => Add(Frames.Text(json));

    /// <summary>Queues a text frame built once for every client that gets it; false when it was dropped.</summary>
    public bool Add(byte[] frame)
    {
        lock (_lock)
        {
            if (_closing) { return false; }
            if (_messages.Count >= _limit || _bytes + frame.Length > _maxBytes)
            {
                _dropped++;
                return false;
            }
            _messages.Enqueue(frame);
            _bytes += frame.Length;
        }
        _ready.Release();
        return true;
    }

    /// <summary>Queues a world message ahead of events and log lines; false when it was dropped.</summary>
    public bool AddWorld(byte[] frame)
    {
        lock (_lock)
        {
            if (_closing) { return false; }
            if (_world.Count >= _limit || _bytes + frame.Length > _maxBytes)
            {
                _dropped++;
                return false;
            }
            _world.Enqueue(frame);
            _bytes += frame.Length;
        }
        _ready.Release();
        return true;
    }

    /// <summary>Answers a ping; only the latest unanswered ping is answered (RFC 6455 5.5.3).</summary>
    public void AddPong(byte[] payload)
    {
        lock (_lock) { _pong = Frames.Control(Opcode.Pong, payload); }
        _ready.Release();
    }

    /// <summary>Sends a close frame once what is already waiting has gone.</summary>
    public void AddClose()
    {
        lock (_lock) { _closing = true; }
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
            if (_closed)
            {
                frame = null!;
                return false;
            }
            if (_pong != null)
            {
                frame = _pong;
                _pong = null;
                return true;
            }
            if (_dropped > 0)
            {
                frame = Frames.Text(Json.Write(new Dictionary<string, object?> { ["type"] = "dropped", ["count"] = _dropped }));
                _dropped = 0;
                return true;
            }
            if (_world.Count > 0)
            {
                frame = _world.Dequeue();
                _bytes -= frame.Length;
                return true;
            }
            if (_messages.Count > 0)
            {
                frame = _messages.Dequeue();
                _bytes -= frame.Length;
                return true;
            }
            if (_closing)
            {
                _closed = true;
                frame = Frames.Control(Opcode.Close, Array.Empty<byte>());
                return true;
            }
        }
        frame = null!;
        return false;
    }

    /// <summary>Waits up to <paramref name="milliseconds"/> for something to take.</summary>
    public void Wait(int milliseconds) => _ready.Wait(milliseconds);
}
