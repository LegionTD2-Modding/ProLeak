using System;
using System.Reflection;
using HarmonyLib;

namespace ProLeak.Game.LocalServer;

/// <summary>
/// The classic map's scene holds a group of seasonal decorations (lights, snowmen, candy canes).
/// A game build that ships the group switched on shows it as the player's video option allows. In
/// a local game it shows only with <c>local_seasonal: true</c>; anywhere else the game is left as
/// it is.
/// </summary>
internal static class SeasonalPatch
{
    private static bool _installed;

    /// <summary>True while a local game hides the decorations.</summary>
    internal static Func<bool>? Hidden { get; set; }

    /// <summary>Once per process; a game version without the method keeps the game's way.</summary>
    public static void Install(Harmony harmony, Func<bool> hidden)
    {
        if (_installed) { return; }
        _installed = true;
        Hidden = hidden;
        if (GameSurface.Method("local-server.scene.seasonal") is { } show)
        {
            Patches.Install(harmony, show, "local-server", prefix: new HarmonyMethod(typeof(SeasonalPatch), nameof(Show)));
        }
    }

    [PatchBody]
    private static void Show(MethodBase __originalMethod, ref bool enabled)
    {
        if (!PatchGuard.Active(__originalMethod)) { return; }
        try { enabled = enabled && !(Hidden?.Invoke() ?? false); }
        catch (Exception e) { PatchGuard.Fail(__originalMethod, e); }
    }
}
