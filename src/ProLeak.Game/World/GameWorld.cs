using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;
using aag.Natives;
using ProLeak.Core.World;

namespace ProLeak.Game.World;

/// <summary>Reads the client's units. Game thread only; never called during startup.</summary>
internal static class GameWorld
{
    /// <summary>The id the game uses for no unit.</summary>
    public const short NoUnit = -1;

    private static readonly System.Reflection.PropertyInfo? Instance = GameSurface.Property("world.game.z");
    private static readonly System.Reflection.FieldInfo? Units = GameSurface.Field("world.game.units");

    /// <param name="at">The tick to read the position at (the unit's sync tick when it activates); render time when null.</param>
    public static Dictionary<string, object?>? Describe(short id, long? at = null)
    {
        if (id < 0 || id >= Snapshot.UnitProperties.Length) { return null; }
        var p = Snapshot.UnitProperties[id];
        if (p == null) { return null; }
        var pos = at is { } tick ? UnitPoints.At(p.Position, tick) : p.Position.CurrentPosition;
        return new Dictionary<string, object?>
        {
            ["id"] = Convert.ToInt32(id),
            ["type"] = p.UnitType.Get(),
            ["owner"] = Convert.ToInt32(p.Owner.Get()),
            ["x"] = pos.x,
            ["z"] = pos.z,
            ["alive"] = p.UnitType.Get().Length > 0 && UnitTransform(id) != null,
            ["placed"] = Convert.ToInt32(TowerOf(id)),
            ["wave_fighter"] = Convert.ToInt32(FighterOf(id)),
        };
    }

    public static IEnumerable<short> LiveUnits()
    {
        for (short i = 0; i < Snapshot.UnitProperties.Length; i++)
        {
            var p = Snapshot.UnitProperties[i];
            if (p != null && p.UnitType.Get().Length > 0 && UnitTransform(i) != null) { yield return i; }
        }
    }

    public static Transform? UnitTransform(short id) => LabelAnchor(id, out _);

    /// <summary>
    /// Where a label above unit <paramref name="id"/> belongs right now: its overhead point, else its
    /// head, else its container. Null while the unit is inactive. The game can rebuild a unit's
    /// visual, so callers look this up again rather than keep the transform.
    /// </summary>
    public static Transform? LabelAnchor(short id, out AnchorKind kind) => LabelAnchor(id, out kind, out _);

    /// <param name="shown">The unit whose anchor this is: <paramref name="id"/> or its fighter.</param>
    public static Transform? LabelAnchor(short id, out AnchorKind kind, out short shown)
    {
        shown = id;
        var anchor = AnchorOf(id, out kind);
        if (anchor != null) { return anchor; }
        // In the fighting phase a tower is hidden and its fighter, another unit, fights instead.
        shown = FighterOf(id);
        return AnchorOf(shown, out kind);
    }

    /// <summary>True for an id inside the game's unit table, whether or not its model exists yet.</summary>
    public static bool UnitSlot(short id) => id >= 0 && id < Snapshot.UnitProperties.Length && Snapshot.UnitProperties[id] != null;

    // When a wave starts the server sends each fighter with its tower: the fighter's TowerUnit
    // names the tower and the tower's FighterUnit names the fighter. FighterLink checks the pair,
    // as a slot keeps both ids from its earlier units.

    /// <summary>The fighter unit a tower sends into a wave, or -1.</summary>
    public static short FighterOf(short tower) => FighterLink.FighterOf(tower, LinkSlot);

    /// <summary>The tower a wave fighter belongs to, or -1.</summary>
    public static short TowerOf(short fighter) => FighterLink.TowerOf(fighter, LinkSlot);

    /// <summary>Whether the unit fights for a placed fighter, which this client may not hold (an enemy's in the fog).</summary>
    public static bool Fights(short fighter) => FighterLink.Fights(fighter, LinkSlot);

    private static LinkEnd? LinkSlot(short id)
    {
        var props = Snapshot.UnitProperties;
        if (id < 0 || id >= props.Length || props[id] is not { } p) { return null; }
        var flags = p.Flags.Get();
        var held = (p.UnitType.Get() ?? "").Length > 0 && (flags & TargetFilter.Dead) == 0;
        return new LinkEnd(p.TowerUnit, p.FighterUnit, (flags & TargetFilter.Building) != 0, p.Owner.Get(), p.UnitClass ?? "", held);
    }

    /// <summary>The game's object for unit <paramref name="id"/> while its model is shown, else null.</summary>
    public static Assets.States.Objects.Unit? UnitObject(short id) =>
        UnitState(id) is { Container: { } container } unit && container.activeInHierarchy ? unit : null;

    /// <summary>The game's object for unit slot <paramref name="id"/>, shown or not, else null.</summary>
    public static Assets.States.Objects.Unit? UnitState(short id)
    {
        var game = Instance?.GetValue(null);
        if (game == null || Units?.GetValue(game) is not Array units || id < 0 || id >= units.Length) { return null; }
        return units.GetValue(id) is Assets.States.Objects.Unit { Container: not null } unit ? unit : null;
    }

    /// <summary>True when the game has marked the unit in slot <paramref name="id"/> dead.</summary>
    public static bool MarkedDead(short id) => UnitSlot(id) && (Snapshot.UnitProperties[id].Flags.Get() & TargetFilter.Dead) != 0;

    /// <summary>True when the unit in slot <paramref name="id"/> is alive and on screen.</summary>
    public static bool IsAlive(short id)
    {
        if (!UnitSlot(id) || UnitObject(id) == null) { return false; }
        var p = Snapshot.UnitProperties[id];
        var t = Snapshot.RenderTime;
        return ProLeak.Core.World.GameIds.Alive((p.Flags.Get() & TargetFilter.Dead) != 0, p.Hp.GetLife(t), p.Hp.GetMaxLife(t));
    }

    /// <summary>The unit type in slot <paramref name="id"/>, or "" when the slot holds no unit.</summary>
    public static string TypeOf(short id) => UnitSlot(id) ? Snapshot.UnitProperties[id].UnitType.Get() ?? "" : "";

    private static Transform? AnchorOf(short id, out AnchorKind kind)
    {
        kind = AnchorKind.Container;
        var unit = UnitObject(id);
        if (unit == null) { return null; }
        var bar = LifebarOf(id);
        if (bar != null)
        {
            kind = AnchorKind.Lifebar;
            return bar;
        }
        var points = unit.AttachmentPoints;
        if (points != null)
        {
            var overhead = points.Overhead;
            if (overhead != null)
            {
                kind = AnchorKind.Overhead;
                return overhead;
            }
            var head = points.Head;
            if (head != null)
            {
                kind = AnchorKind.Head;
                return head;
            }
        }
        return unit.Container.transform;
    }

    // The game places each unit's health bar itself (head height plus a margin, set when the
    // model is created); its object is the most exact anchor for a label above the bar. The
    // table is private, so it is read by reflection once units exist.
    private static System.Reflection.FieldInfo? _lifebars;
    private static System.Reflection.FieldInfo? _lifebarObject;

    internal static Transform? LifebarOf(short id)
    {
        try
        {
            _lifebars ??= GameSurface.Field("world.lifebars");
            if (_lifebars?.GetValue(null) is not Array bars || id < 0 || id >= bars.Length) { return null; }
            var bar = bars.GetValue(id);
            if (bar == null) { return null; }
            _lifebarObject ??= ProLeak.Core.Drift.Surface.Field(bar.GetType(), "world.lifebar.container");
            var go = _lifebarObject?.GetValue(bar) as GameObject;
            return go != null ? go.transform : null;
        }
        catch (Exception)
        {
            return null;
        }
    }

    public static ushort LocalPlayer() => Assets.Api.ClientApi.GetLocalPlayer();
}

internal enum AnchorKind { Lifebar, Overhead, Head, Container }
