using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using aag.Natives.Lib.Misc;
using Assets.Api;
using ProLeak.Core.Drift;

namespace ProLeak.Game.LocalServer;

/// <summary>
/// What a player owns and has equipped, for a local game's clients to show: read from the game's
/// own cache of each player's inventory, which the game fills from the account's data. Skins
/// equipped through the Legion Pass are in no inventory. The game knows those of the player at
/// this computer only.
/// </summary>
internal static class Cosmetics
{
    private const string Inventory = "Inventory";
    private const string CardClass = "card";

    /// <summary>
    /// Runs <paramref name="then"/> once the player's inventory is in the game's cache, which asks
    /// for it when it is not. It may run on any thread, or never when the account cannot be read.
    /// </summary>
    public static void WhenKnown(string playFabId, Action then)
    {
        var cache = Cache();
        var refresh = cache == null ? null : Surface.Method(cache.GetType(), "local-server.items-cache.refresh");
        // The cache's action takes the item list, for which one of any object stands.
        refresh?.Invoke(cache, new object[] { playFabId, Inventory, new Action<object>(_ => then()) });
    }

    /// <summary>The skins the player has equipped, by item type; empty while their inventory is unknown.</summary>
    public static IReadOnlyList<string> Skins(string playFabId)
    {
        var skins = InventoryItems.Equipped(Items(playFabId), LoadPlayerMapOverrides.IsCustomization).ToList();
        if (playFabId == ConfigApi.PlayFabId) { skins.AddRange(PassSkins().Except(skins)); }
        return skins;
    }

    /// <summary>
    /// Each card the player owns (inventory items of class <c>card</c>) with the monument slots it
    /// fills; empty while their inventory is unknown.
    /// </summary>
    public static IReadOnlyDictionary<string, IReadOnlyList<int>> MonumentSlots(string playFabId)
    {
        var result = new Dictionary<string, IReadOnlyList<int>>();
        if (GameSurface.Method("local-server.playfab.monument-slots") is not { } slotsOf) { return result; }
        foreach (var item in Items(playFabId))
        {
            if (!string.Equals(InventoryItems.Read(item, "local-server.item.class") as string, CardClass, StringComparison.OrdinalIgnoreCase)
                || InventoryItems.Read(item, "local-server.item.id") is not string card)
            {
                continue;
            }
            if (slotsOf.Invoke(null, new[] { item, false }) is IEnumerable<int> slots && slots.Any()) { result[card] = slots.ToList(); }
        }
        return result;
    }

    /// <summary>The skins the player at this computer equipped through the Legion Pass, while it runs.</summary>
    public static IReadOnlyList<string> PassSkins() =>
        GameSurface.Property("local-server.pass.until")?.GetValue(null) is long until && until > DateTime.UtcNow.Ticks
            && GameSurface.Field("local-server.pass.items")?.GetValue(null) is IEnumerable<string> items
            ? items.Where(LoadPlayerMapOverrides.IsCustomization).ToList()
            : new List<string>();

    private static object? Cache() => GameSurface.Field("local-server.playfab.items-cache")?.GetValue(null);

    // The PlayFab types stay behind reflection.
    private static IEnumerable<object> Items(string playFabId)
    {
        var cache = Cache();
        var lastValue = cache == null || playFabId.Length == 0 ? null : Surface.Method(cache.GetType(), "local-server.items-cache.last-value");
        return lastValue?.Invoke(cache, new object[] { playFabId, Inventory }) is IEnumerable inventory ? inventory.Cast<object>().ToList() : Enumerable.Empty<object>();
    }
}
