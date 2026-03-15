using System;
using System.Reflection;
using aag.Natives;
using Assets.Api;
using Assets.Features.Core;
using HarmonyLib;

namespace ProLeak.Game.LocalServer;

/// <summary>
/// The client hides the enemy king itself through every build phase (Kings: night hides it, day
/// shows it), maphack or not. With <c>local_maphack_shows_king</c>, once the local server sent
/// maphack the enemy king stays in view: the game's hiding of it is skipped, and a night that hid
/// it is undone as the game's own day does. Anywhere else the game is left as it is.
/// </summary>
internal static class MaphackKingPatch
{
    private static bool _installed;
    private static Action<Action>? _later;

    /// <summary>Once per process; a game version without the method keeps the game's way.</summary>
    public static void Install(Harmony harmony, Action<Action> later)
    {
        if (_installed) { return; }
        _installed = true;
        _later = later;
        if (GameSurface.Method("local-server.kings.hide-enemy") is { } hide)
        {
            Patches.Install(harmony, hide, "local-server", prefix: new HarmonyMethod(typeof(MaphackKingPatch), nameof(Hide)));
        }
        // After the game's own handler for the theme, which hides the king at night.
        HudApi.OnPostSetHudTheme += theme =>
        {
            if (theme == "night" && LocalHost.EnemyKingShown) { _later?.Invoke(Reveal); }
        };
    }

    /// <summary>The enemy king shows again, as the game's day shows it.</summary>
    public static void Reveal()
    {
        var unit = HudApi.GetHudShortcutUnit(HudShortcut.SelectEnemyKing);
        if (unit == -1 || unit == short.MaxValue) { return; }
        var flags = Snapshot.UnitProperties[unit].Flags.Get();
        if ((flags & TargetFilter.Hidden) == 0) { return; }
        Snapshot.UnitProperties[unit].Flags.Set(flags & ~TargetFilter.Hidden);
        Rendering.ForceTriggerOnUnitUnhidden(unit);
    }

    [PatchBody]
    private static bool Hide(MethodBase __originalMethod)
    {
        if (!PatchGuard.Active(__originalMethod)) { return true; }
        try { return !LocalHost.EnemyKingShown; }
        catch (Exception e)
        {
            PatchGuard.Fail(__originalMethod, e);
            return true;
        }
    }
}
