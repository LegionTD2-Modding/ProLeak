using System;
using System.Linq;
using System.Reflection;
using aag.GameData.Actions;
using aag.Natives;
using aag.Natives.Api;
using Assets.Api;
using ProLeak.Core.Ui;
using ProLeak.Game.GameAssets;
using ProLeak.Game.World;

namespace ProLeak.Game.Ui;

/// <summary>
/// A game mode's sale prices on the game's Sell tooltip. The game works out a sale from the unit's
/// value. When a mode prices sales itself, the local server reports the price of each fighter the
/// player can sell (core/sell_prices). The tooltip then shows that price, or the sum of them for a
/// selection of several, under the mode's own text when it has one.
/// </summary>
internal static class SellPrices
{
    private const float RefreshSeconds = 0.25f;

    private static readonly object Gate = new();
    private static readonly SellPriceBook Book = new();
    private static bool _due;
    private static float _refreshed;

    public static void Patch(LatePatches late)
    {
        late.Prefix("local-server.sell-gold", "local-server", typeof(SellPrices), nameof(Prefix));
        late.Around("local-server.sell-text", "local-server", typeof(SellPrices), nameof(Describing), nameof(Described));
    }

    /// <summary>The server's new prices. The game writes the tooltip as it fills the bottom bar, so a
    /// selected fighter's new price fills the bar again (Tick).</summary>
    public static void Told(string data)
    {
        lock (Gate)
        {
            var changed = Book.Told(data);
            if (changed.Count > 0 && UnitSelect.Current().Any(changed.Contains)) { _due = true; }
        }
    }

    /// <summary>Main thread, each frame: shows new prices, a few times a second at most.</summary>
    public static void Tick()
    {
        var now = UnityEngine.Time.realtimeSinceStartup;
        if (!_due || now - _refreshed < RefreshSeconds) { return; }
        _due = false;
        _refreshed = now;
        HudApi.RefreshHudSource(HudSection.Dashboard);
    }

    /// <summary>The game ended: no price is kept for the next one.</summary>
    public static void Forget()
    {
        lock (Gate) { Book.Forget(); }
        _due = false;
    }

    [PatchBody]
    private static bool Prefix(short unit, ref int __result, MethodBase __originalMethod)
    {
        if (!PatchGuard.Active(__originalMethod)) { return true; }
        try
        {
            lock (Gate)
            {
                if (Book.Of(unit) is not { } gold) { return true; }
                __result = gold;
                return false;
            }
        }
        catch (Exception e)
        {
            PatchGuard.Fail(__originalMethod, e);
            return true;
        }
    }

    [PatchBody(Total = true)]
    private static void Describing()
    {
    }

    // HudAbilityTooltips.GetAbilityTooltip: the mode's text on a Sell button's tooltip.
    [PatchBody]
    private static void Described(string abilityType, ref string __result, MethodBase __originalMethod)
    {
        if (__result == null || !PatchGuard.Active(__originalMethod)) { return; }
        try
        {
            lock (Gate)
            {
                if (Book.Text != null && MapApi.GetOrderString(abilityType) == OrderStrings.Sell) { __result = Book.Describe(__result); }
            }
        }
        catch (Exception e) { PatchGuard.Fail(__originalMethod, e); }
    }
}
