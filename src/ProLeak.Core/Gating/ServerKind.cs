using System;

namespace ProLeak.Core.Gating;

public enum ServerKind { Menu, OfficialRanked, OfficialCasual, Local, Unknown }

public enum Capability { Observe, Actions, CosmeticsModify, RawAccess, ServerModify }

public static class ServerKindNames
{
    public static string Of(ServerKind kind) => kind switch
    {
        ServerKind.Menu => "menu",
        ServerKind.OfficialRanked => "official_ranked",
        ServerKind.OfficialCasual => "official_casual",
        ServerKind.Local => "local",
        _ => "unknown",
    };
}

public static class CapabilityNames
{
    public static string Of(Capability c) => c switch
    {
        Capability.Observe => "observe",
        Capability.Actions => "actions",
        Capability.RawAccess => "raw.access",
        Capability.ServerModify => "server.modify",
        _ => "cosmetics.modify",
    };

    public static Capability Parse(string name) => name switch
    {
        "observe" => Capability.Observe,
        "actions" => Capability.Actions,
        "cosmetics.modify" => Capability.CosmeticsModify,
        "raw.access" => Capability.RawAccess,
        "server.modify" => Capability.ServerModify,
        _ => throw new ArgumentException($"unknown capability '{name}'"),
    };
}

public sealed class NotAllowedHereException : InvalidOperationException
{
    public NotAllowedHereException(Capability capability, ServerKind kind)
        : base($"{CapabilityNames.Of(capability)} is not allowed on a {ServerKindNames.Of(kind)} server")
    {
        Capability = capability;
        Kind = kind;
    }

    public Capability Capability { get; }
    public ServerKind Kind { get; }
}
