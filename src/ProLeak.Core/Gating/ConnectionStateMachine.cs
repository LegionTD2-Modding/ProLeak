namespace ProLeak.Core.Gating;

/// <summary>Turns game connection signals into snapshots. Every disconnect goes to Unknown.</summary>
public sealed class ConnectionStateMachine : IConnectionSource
{
    private readonly object _lock = new();
    private ConnectionSnapshot _current = ConnectionSnapshot.Menu;
    private bool _gamePending;

    public ConnectionSnapshot Current
    {
        get { lock (_lock) { return _current; } }
    }

    public void OnGameServerReady()
    {
        lock (_lock)
        {
            _gamePending = true;
            _current = ConnectionSnapshot.Connecting;
        }
    }

    public void OnWelcome(string queueType, bool directConnection, string? buildId)
    {
        lock (_lock)
        {
            _gamePending = false;
            _current = new ConnectionSnapshot(true, true, queueType, directConnection, buildId);
        }
    }

    public void OnDisconnected()
    {
        lock (_lock)
        {
            _current = ConnectionSnapshot.Connecting;
        }
    }

    public void OnConnectionEstablished()
    {
        lock (_lock)
        {
            if (!_gamePending && !_current.Welcomed)
            {
                _current = ConnectionSnapshot.Menu;
            }
        }
    }
}
