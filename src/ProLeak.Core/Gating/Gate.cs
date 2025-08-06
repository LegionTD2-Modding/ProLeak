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
        Capability.Actions => kind == ServerKind.OfficialCasual || kind == ServerKind.Local,
        Capability.CosmeticsModify => kind == ServerKind.Local,
        _ => false,
    };
}
