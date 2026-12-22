using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;
using ProLeak.Game.LocalServer;
using Xunit;

namespace ProLeak.Game.Tests;

// The skins a local game's players wear, from the items of their inventory.
public class InventoryItemsFromTheGameTests
{
    private sealed class Item
    {
        public string? ItemId;
        public Dictionary<string, string>? CustomData;
    }

    [Fact]
    public void OnlyEquippedSkinsAreWorn()
    {
        var game = Environment.GetEnvironmentVariable("LTD2_DIR") ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".local/share/Steam/steamapps/common/Legion TD 2");
        var managed = Path.Combine(game, "Legion TD 2_Data", "Managed");
        if (!File.Exists(Path.Combine(managed, "Natives.dll")))
        {
            Assert.NotNull(Environment.GetEnvironmentVariable("CI"));
            return;
        }
        // Only these: other tests load the rest of the game into their own contexts meanwhile.
        Func<AssemblyLoadContext, AssemblyName, Assembly?> installed = (c, name) =>
            name.Name is "Natives" or "GameData" ? c.LoadFromAssemblyPath(Path.Combine(managed, name.Name + ".dll")) : null;
        AssemblyLoadContext.Default.Resolving += installed;
        try { Assert.Equal(new[] { "worn_skin_item_id" }, Worn()); }
        finally { AssemblyLoadContext.Default.Resolving -= installed; }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static List<string> Worn()
    {
        var on = new Dictionary<string, string> { ["equipped"] = "True" };
        var items = new object[]
        {
            new Item { ItemId = "worn_skin_item_id", CustomData = on },
            new Item { ItemId = "stored_skin_item_id", CustomData = new Dictionary<string, string> { ["equipped"] = "False" } },
            new Item { ItemId = "owned_skin_item_id" },
            new Item { ItemId = "worn_avatar_item_id", CustomData = on },
            new Item { CustomData = on },
        };
        return InventoryItems.Equipped(items, id => id.Contains("_skin_")).ToList();
    }
}
