using System;
using System.Collections.Generic;
using System.Linq;
using ProLeak.Core.Events;

namespace ProLeak.Core.Hooks;

public sealed class HookTarget
{
    public HookTarget(string id, string typeName, string methodName, IReadOnlyList<string> events)
    {
        Id = id;
        TypeName = typeName;
        MethodName = methodName;
        Events = events;
    }

    public string Id { get; }
    public string TypeName { get; }
    public string MethodName { get; }

    /// <summary>Event names or prefixes ending in '*' that depend on this target.</summary>
    public IReadOnlyList<string> Events { get; }

    public bool Affects(string eventName) => Events.Any(p =>
        p.EndsWith("*", StringComparison.Ordinal)
            ? eventName.StartsWith(p.Substring(0, p.Length - 1), StringComparison.Ordinal)
            : eventName == p);

    public override string ToString() => $"{TypeName}:{MethodName}";
}

/// <summary>Every game method ProLeak patches. Resolved at startup; a missing one disables only its events.</summary>
public static class HookTable
{
    public static readonly IReadOnlyList<HookTarget> All = new[]
    {
        new HookTarget("net.receive", "Assets.Services.Multiplayer", "ReceiveData", new[] { "net.in.*", "chat.received" }),
        new HookTarget("net.send", "Assets.Api.NetworkApi", "SendMessage", new[] { "net.out.*", "chat.send" }),
        new HookTarget("unit.activate", "Assets.Api.UnitApi", "ForceActivateUnit", new[] { "unit.spawned" }),
        new HookTarget("unit.kill", "Assets.Api.UnitApi", "KillUnit", new[] { "unit.died" }),
        new HookTarget("input.click", "Assets.Api.InputApi", "ClickScreen", new[] { "input.click" }),
        new HookTarget("input.hover", "Assets.Api.SelectionApi", "HoverUnit", new[] { "input.hover" }),
    };

    public static IReadOnlyList<HookTarget> Unresolved(IEnumerable<HookTarget> targets, Func<string, string, bool> exists) =>
        targets.Where(t => !exists(t.TypeName, t.MethodName)).ToList();

    public static void MarkUnavailable(EventRegistry registry, HookTarget target, string reason)
    {
        foreach (var spec in registry.All.Where(s => target.Affects(s.Name)))
        {
            registry.MarkUnavailable(spec.Name, reason);
        }
    }
}
