using System;
using System.Collections.Generic;
using System.Linq;
using aag.Natives.Lib.Misc;
using ProLeak.Core.Drift;

namespace ProLeak.Game.LocalServer;

/// <summary>Reads a player's inventory items, whose PlayFab type stays behind reflection.</summary>
internal static class InventoryItems
{
    /// <summary>The item types of the inventory's equipped items that <paramref name="isSkin"/> accepts.</summary>
    public static IEnumerable<string> Equipped(IEnumerable<object> inventory, Func<string, bool> isSkin) =>
        inventory.Where(item => LoadPlayerMapOverrides.IsEquipped(Read(item, "local-server.item.custom-data") as Dictionary<string, string>))
            .Select(item => Read(item, "local-server.item.id") as string ?? "")
            .Where(id => id.Length > 0 && isSkin(id));

    /// <summary>An item's field, by its surface entry.</summary>
    public static object? Read(object item, string id) => Surface.Field(item.GetType(), id)?.GetValue(item);
}
