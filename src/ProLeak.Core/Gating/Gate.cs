namespace ProLeak.Core.Gating;

/// <summary>
/// Answers capability questions for the current connection. Built only from a connection
/// source; it reads the source on every call.
/// </summary>
public sealed class Gate
{
    private readonly IConnectionSource _source;

    private Gate(IConnectionSource source) => _source = source;

    public static Gate From(IConnectionSource source) =>
        new(source ?? throw new System.ArgumentNullException(nameof(source)));

    public ServerKind Kind => QueueKindTable.Classify(_source.Current);

    /// <summary>The connection now; each game the client is welcomed into is a snapshot of its own.</summary>
    public ConnectionSnapshot Connection => _source.Current;

    public bool Allows(Capability capability) => Allows(Kind, capability);

    public void Demand(Capability capability)
    {
        var kind = Kind;
        if (!Allows(kind, capability))
        {
            throw new NotAllowedHereException(capability, kind);
        }
    }

    public static bool Allows(ServerKind kind, Capability capability) => capability switch
    {
        Capability.Observe => true,
        Capability.Actions => kind == ServerKind.Local,
        Capability.CosmeticsModify => kind == ServerKind.Local,
        // advanced.type hands plugins raw game classes, which can reach anything: local servers only.
        Capability.RawAccess => kind == ServerKind.Local,
        // A game mode's server-scope code changes the game itself: only the local server runs one.
        Capability.ServerModify => kind == ServerKind.Local,
        _ => false,
    };
}
