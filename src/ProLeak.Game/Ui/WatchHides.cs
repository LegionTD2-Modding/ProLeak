using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace ProLeak.Game.Ui;

/// <summary>
/// What the game shows that a watched game hides: the guild emblem it stands under the foot of
/// each lane (GuildEmblems; the lane's sends lie there, <see cref="ProLeak.Core.Ui.LaneRows"/>), and
/// the yellow arrow it raises over each tower of the recorded player that gold can upgrade
/// (HudUpgradeAvailable). Both show again once the game is no longer watched. The orange arrow a
/// targeted legion spell stands over each tower its player may pick (a buff whose effect is
/// <see cref="ClickMe"/>) never shows while watching, nor the line the game floats over a lane's
/// flag at its foot when the mouse rests on it ("Name's lane"; the boards and name cards say whose
/// lane it is). Main thread.
/// </summary>
internal static class WatchHides
{
    private static readonly FieldInfo? Emblems = GameSurface.Field("watch.guild-emblems");
    private static readonly FieldInfo? Arrows = GameSurface.Field("watch.upgrade-arrows");

    // The effect of the buffs that ask a player to pick a tower for their legion spell.
    internal const string ClickMe = "click_me_effect_id";

    private static readonly FieldInfo? Hovered = GameSurface.Field("watch.unit-hovered");
    // The flag at a lane's foot, which the game names on hover.
    private const string LaneFlag = "lane_flag_unit_id";

    /// <summary>The game's buff effects and world tooltips, stepped in front of once the game has started.</summary>
    public static void Patch(GameAssets.LatePatches late)
    {
        late.Prefix("watch.click-me", "camera", typeof(WatchHides), nameof(BuffPrefix));
        late.Found("watch.world-tooltips handler", () => Tooltips(GameSurface.Type("watch.world-tooltips")), "camera", typeof(WatchHides), nameof(TooltipPrefix));
    }

    // The handler the game's world tooltips subscribed to a unit hovered.
    private static MethodBase? Tooltips(Type? owner) =>
        owner == null || Hovered?.GetValue(null) is not Delegate hovered
            ? null
            : hovered.GetInvocationList().Select(h => h.Method).FirstOrDefault(m => m.DeclaringType == owner || m.DeclaringType?.DeclaringType == owner);

    // While watching, a lane's flag floats no line on hover; the other flags still do.
    [PatchBody]
    private static bool TooltipPrefix(short unit, MethodBase __originalMethod)
    {
        if (!PatchGuard.Active(__originalMethod)) { return true; }
        try { return !(WatchHud.Watching && World.GameWorld.TypeOf(unit) == LaneFlag); }
        catch (Exception e)
        {
            PatchGuard.Fail(__originalMethod, e);
            return true;
        }
    }

    // While watching, a buff that asks its player to pick a tower draws nothing (its effect is for that player).
    [PatchBody]
    private static bool BuffPrefix(string buffType, ref bool __result, MethodBase __originalMethod)
    {
        if (!PatchGuard.Active(__originalMethod)) { return true; }
        try
        {
            if (!WatchHud.Watching) { return true; }
            string effect = aag.Natives.Api.MapApi.Get("buffs", buffType, "targeteffect");
            if (effect != ClickMe) { return true; }
            __result = false;
            return false;
        }
        catch (Exception e)
        {
            PatchGuard.Fail(__originalMethod, e);
            return true;
        }
    }

    /// <summary>Each frame while watching: every emblem and arrow the game stood is hidden (it can stand one at any time).</summary>
    public static void Tick() => Show(false);

    /// <summary>The game is no longer watched: they show again.</summary>
    public static void End() => Show(true);

    private static void Show(bool shown)
    {
        var emblems = Emblems?.GetValue(null) as GameObject[] ?? new GameObject[0];
        var arrows = Arrows?.GetValue(null) is IDictionary saved ? saved.Values.OfType<GameObject>() : Enumerable.Empty<GameObject>();
        foreach (var mark in emblems.Concat(arrows))
        {
            if (mark != null && mark.activeSelf != shown) { mark.SetActive(shown); }
        }
    }
}
