using System;

namespace ProLeak.Game.Ui;

/// <summary>
/// The game's right-click ping (InputApi's right button, gated by HudOptions.EnableRightClickToPing)
/// switched off while a plugin holds it off; the player's option comes back as it was after.
/// </summary>
internal static class RightClickPings
{
    /// <summary>Whether a right click pings, as the player's option says; false while a plugin holds pings off.</summary>
    public static bool On { get; set; } = true;

    public static void Patch(GameAssets.LatePatches late) =>
        late.Prefix("ui.right-click-ping", "ui", typeof(RightClickPings), nameof(OptionPrefix));

    [PatchBody]
    private static bool OptionPrefix(System.Reflection.MethodBase __originalMethod, ref bool __result)
    {
        if (!PatchGuard.Active(__originalMethod)) { return true; }
        try
        {
            if (On) { return true; }
            __result = false;
            return false;
        }
        catch (Exception e)
        {
            PatchGuard.Fail(__originalMethod, e);
            return true;
        }
    }
}
