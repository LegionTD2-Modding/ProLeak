using System;
using System.Collections.Generic;
using System.Linq;
using ProLeak.Core.Events;

namespace ProLeak.Core.Hooks;

public sealed class HookTarget
{
    public HookTarget(string id, string typeName, string methodName, IReadOnlyList<string> events, bool afterGameStart = false,
        IReadOnlyList<string>? parameters = null)
    {
        Parameters = parameters;
        Id = id;
        TypeName = typeName;
        MethodName = methodName;
        Events = events;
        AfterGameStart = afterGameStart;
    }

    public string Id { get; }
    public string TypeName { get; }
    public string MethodName { get; }

    /// <summary>Event names or prefixes ending in '*' that depend on this target.</summary>
    public IReadOnlyList<string> Events { get; }

    /// <summary>
    /// Patch only once the game is running: patching runs the type's static initializer, and
    /// some initializers load game resources that do not exist yet at startup.
    /// </summary>
    public bool AfterGameStart { get; }

    /// <summary>The overload to patch, by its parameter types' full names; none, the only method of that name.</summary>
    public IReadOnlyList<string>? Parameters { get; }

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
        new HookTarget("unit.kill", "Assets.Api.UnitApi", "KillUnit", new[] { "unit.died", "fighter.died" }),
        new HookTarget("unit.built", "Assets.Features.NewTower", "ShowTowerOnScoreboard", new[] { "unit.built" }, afterGameStart: true),
        new HookTarget("unit.removed", "Assets.Api.UnitApi", "ForceHideUnit", new[] { "unit.sold" }, afterGameStart: true),
        new HookTarget("hud.name", "Assets.States.Objects.HudUnitProperties", "Create", System.Array.Empty<string>(), afterGameStart: true),
        new HookTarget("input.click", "Assets.Api.InputApi", "ClickScreen", new[] { "input.click", "input.release" }, afterGameStart: true),
        new HookTarget("input.hover", "Assets.Api.SelectionApi", "HoverUnit", new[] { "input.hover" }, afterGameStart: true),
        new HookTarget("input.unhover", "Assets.Api.SelectionApi", "UnhoverUnit", new[] { "input.click", "input.release" }, afterGameStart: true),
        // The overload the two-argument one calls.
        new HookTarget("input.unitmenu", "Assets.Api.HudApi", "EnablePingChooser", Array.Empty<string>(), afterGameStart: true,
            parameters: new[] { "System.Boolean", "aag.Natives.Lib.Primitives.Point", "System.Boolean" }),
        new HookTarget("input.cameramove", "Assets.Api.CameraApi", "MoveCamera", Array.Empty<string>(), afterGameStart: true),
        // The game's camera jumps, each by the overload the others call: they end a unit view first.
        new HookTarget("input.camerajump.focus", "Assets.Api.CameraApi", "FocusCameraOnPoint", Array.Empty<string>(), afterGameStart: true,
            parameters: new[] { "aag.Natives.Lib.Primitives.Point", "System.Single", "System.Single" }),
        new HookTarget("input.camerajump.minimap", "Assets.Api.CameraApi", "SetCameraPosition", Array.Empty<string>(), afterGameStart: true,
            parameters: new[] { "UnityEngine.Vector2" }),
        new HookTarget("input.camerajump.reset", "Assets.Api.CameraApi", "ResetCamera", Array.Empty<string>(), afterGameStart: true,
            parameters: Array.Empty<string>()),
        new HookTarget("input.camerajump.bookmark", "Assets.Api.HudApi", "ApplyCameraBookmark", Array.Empty<string>(), afterGameStart: true,
            parameters: new[] { "System.Int32", "System.Boolean" }),
    };

    /// <summary>The unit hooks installed while the game starts; the rest wait for the game UI.</summary>
    public static IEnumerable<HookTarget> UnitHooksAtStartup =>
        All.Where(t => !t.AfterGameStart && t.Id.StartsWith("unit.", StringComparison.Ordinal));

    /// <summary>
    /// True when <paramref name="type"/> has a method named <paramref name="method"/>, overloads
    /// included (a lookup that wants a single match throws on those).
    /// </summary>
    public static bool Exists(Type? type, string method) =>
        type != null && type.GetMethods(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic |
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Static).Any(m => m.Name == method);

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

/// <summary>Installs hooks one at a time, so one that fails disables only its own events.</summary>
public static class HookInstaller
{
    public static IReadOnlyList<HookTarget> InstallEach(IEnumerable<HookTarget> targets, IReadOnlyCollection<HookTarget> unresolved,
        Action<HookTarget> install, EventRegistry registry, Action<string> warn)
    {
        var installed = new List<HookTarget>();
        foreach (var t in targets)
        {
            if (unresolved.Any(u => u.Id == t.Id)) { continue; }
            try
            {
                install(t);
                installed.Add(t);
            }
            catch (Exception e)
            {
                var reason = $"{t} could not be patched: {e.GetBaseException().Message}";
                HookTable.MarkUnavailable(registry, t, reason);
                warn(reason + Environment.NewLine + e);
            }
        }
        return installed;
    }
}
