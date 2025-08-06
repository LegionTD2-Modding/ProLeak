namespace ProLeak.Core.Gating;

public sealed class ConnectionSnapshot
{
    public static readonly ConnectionSnapshot Menu = new(false, false, null, false, null);
    public static readonly ConnectionSnapshot Connecting = new(true, false, null, false, null);

    public ConnectionSnapshot(bool inGameServer, bool welcomed, string? queueType, bool directConnection, string? buildId)
    {
        InGameServer = inGameServer;
        Welcomed = welcomed;
        QueueType = queueType;
        DirectConnection = directConnection;
        BuildId = buildId;
    }

    public bool InGameServer { get; }
    public bool Welcomed { get; }
    public string? QueueType { get; }
    public bool DirectConnection { get; }
    public string? BuildId { get; }
}

public interface IConnectionSource
{
    ConnectionSnapshot Current { get; }
}
