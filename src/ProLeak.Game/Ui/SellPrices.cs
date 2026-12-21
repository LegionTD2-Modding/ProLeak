using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using ProLeak.Game.GameAssets;

namespace ProLeak.Game.Ui;

/// <summary>
/// A game mode's sale price on the game's Sell tooltip. The game works out a sale from the unit's
/// value. When a mode prices sales itself, the local server reports the price of the fighter the
/// player selected (core/sell_price), and the tooltip shows that price for that unit.
/// </summary>
internal static class SellPrices
{
    private static readonly object Gate = new();
    private static short _unit = -1;
    private static int _gold;

    /// <summary>The game's sale price, stepped in front of once the game has started.</summary>
    public static void Patch(LatePatches late) => late.Prefix("local-server.sell-gold", "local-server", typeof(SellPrices), nameof(Prefix));

    /// <summary>The server's price for a unit (JSON <c>{"unit":21,"gold":7}</c>), until the next one.</summary>
    public static void Told(string data)
    {
        object? tree;
        try { tree = ProLeak.Core.Text.JsonTree.Parse(data); }
        catch (ArgumentException) { return; }
        if (tree is not IReadOnlyDictionary<string, object?> map || !map.TryGetValue("unit", out var unit) || !map.TryGetValue("gold", out var gold)
            || !short.TryParse(unit as string, NumberStyles.Integer, CultureInfo.InvariantCulture, out var id)
            || !int.TryParse(gold as string, NumberStyles.Integer, CultureInfo.InvariantCulture, out var price))
        {
            return;
        }
        lock (Gate)
        {
            _unit = id;
            _gold = price;
        }
    }

    /// <summary>The game ended: no price is kept for the next one.</summary>
    public static void Forget()
    {
        lock (Gate) { _unit = -1; }
    }

    [PatchBody]
    private static bool Prefix(short unit, ref int __result, MethodBase __originalMethod)
    {
        if (!PatchGuard.Active(__originalMethod)) { return true; }
        try
        {
            lock (Gate)
            {
                if (unit < 0 || unit != _unit) { return true; }
                __result = _gold;
                return false;
            }
        }
        catch (Exception e)
        {
            PatchGuard.Fail(__originalMethod, e);
            return true;
        }
    }
}
