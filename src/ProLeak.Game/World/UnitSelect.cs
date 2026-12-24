using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using aag.Natives;
using aag.Natives.Api;
using aag.Natives.Lib.Properties;

namespace ProLeak.Game.World;

/// <summary>
/// Selects units through the game's own SelectionApi, so the selection rings, the unit panel and
/// the game's message telling the server which unit the HUD shows follow as for a click. Main thread.
/// </summary>
internal static class UnitSelect
{
    private static readonly MethodInfo? SelectOne = GameSurface.Method("world.select-unit");
    private static readonly MethodInfo? DeselectOne = GameSurface.Method("world.deselect-unit");
    private static readonly MethodInfo? ClearAll = GameSurface.Method("world.clear-selection");
    private static readonly PropertyInfo? GameInstance = GameSurface.Property("world.game.z");
    private static readonly FieldInfo? SelectedField = GameSurface.Field("world.game.selected");

    /// <summary>The units now selected among <paramref name="units"/>.</summary>
    public static IReadOnlyList<short> Select(IReadOnlyList<short> units, bool add)
    {
        if (SelectOne == null || ClearAll == null) { throw new InvalidOperationException("world.select: the game's selection could not be found"); }
        var (clear, select) = ProLeak.Core.World.SelectionPlan.For(Current(), units, add, Selectable);
        if (clear) { ClearAll.Invoke(null, null); }
        foreach (var unit in select) { SelectOne.Invoke(null, new object[] { unit }); }
        var now = Current();
        return units.Distinct().Where(now.Contains).ToList();
    }

    /// <summary>Deselects <paramref name="units"/>, or every unit when null.</summary>
    public static void Deselect(IReadOnlyList<short>? units)
    {
        if (DeselectOne == null || ClearAll == null) { throw new InvalidOperationException("world.deselect: the game's selection could not be found"); }
        if (units == null)
        {
            ClearAll.Invoke(null, null);
            return;
        }
        var current = Current();
        foreach (var unit in units.Distinct().Where(current.Contains)) { DeselectOne.Invoke(null, new object[] { unit }); }
    }

    // As the game's click: a unit it may select, active and shown.
    private static bool Selectable(short unit)
    {
        if (!GameWorld.UnitSlot(unit) || !Snapshot.CachedActive[unit]) { return false; }
        var flags = Snapshot.UnitProperties[unit].Flags.Get();
        return (flags & (TargetFilter.Unselectable | TargetFilter.Hidden | TargetFilter.Dead)) == 0;
    }

    /// <summary>The units selected now.</summary>
    public static IReadOnlyList<short> Current()
    {
        var game = GameInstance?.GetValue(null);
        return game != null && SelectedField?.GetValue(game) is IEnumerable items ? items.OfType<short>().ToList() : Array.Empty<short>();
    }
}
