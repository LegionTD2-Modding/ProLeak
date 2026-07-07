using System;
using System.Reflection;
using Assets.Api;
using ProLeak.Core.Ui;
using ProLeak.Game.GameAssets;

namespace ProLeak.Game.Ui;

/// <summary>
/// The game's king-under-attack alarm kept off a spectator's overview (<see cref="OverviewAlarms"/>),
/// and turned off as the overview shows.
/// </summary>
internal static class SpectatorAlarms
{
    public static void Patch(LatePatches late) =>
        late.Prefix("watch.full-screen-effect", "camera", typeof(SpectatorAlarms), nameof(EffectPrefix));

    /// <summary>The overview shows: an alarm already on goes.</summary>
    public static void Quiet()
    {
        if (ClientApi.IsSpectator()) { Assets.Features.Hud.HudVfx.EnableFullScreenEffect(Assets.FullScreenEffectType.KingTakesDamage, enabled: false); }
    }

    [PatchBody]
    private static bool EffectPrefix(Assets.FullScreenEffectType fset, bool enabled, MethodBase __originalMethod)
    {
        if (!PatchGuard.Active(__originalMethod)) { return true; }
        try
        {
            return OverviewAlarms.Allowed(fset.ToString(), enabled, ClientApi.IsSpectator() && SpectatorOverview.Shown);
        }
        catch (Exception e)
        {
            PatchGuard.Fail(__originalMethod, e);
            return true;
        }
    }
}
