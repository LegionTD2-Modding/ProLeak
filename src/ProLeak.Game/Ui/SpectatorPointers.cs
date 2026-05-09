using System;
using System.Linq;
using System.Reflection;
using Assets.Api;
using ProLeak.Core.Ui;
using ProLeak.Game.GameAssets;

namespace ProLeak.Game.Ui;

/// <summary>
/// A spectator who selects a fighter sees no pointers over the units its ability would take
/// (<see cref="SpectatorHints"/>): the game's four helpers that float them when a unit is selected
/// stand aside.
/// </summary>
internal static class SpectatorPointers
{
    private static readonly FieldInfo? Focused = GameSurface.Field("watch.unit-focused");
    private static readonly string[] Helpers = { "watch.gaia-pointers", "watch.mindwarp-pointers", "watch.devotion-pointers", "watch.dominion-pointers" };

    /// <summary>Each helper's handler, stepped in front of once the game has started.</summary>
    public static void Patch(LatePatches late)
    {
        foreach (var helper in Helpers)
        {
            late.Found(helper + " handler", () => Handler(GameSurface.Type(helper)), "camera", typeof(SpectatorPointers), nameof(Prefix));
        }
    }

    // The handler the helper subscribed to the game's unit selection.
    private static MethodBase? Handler(Type? helper) =>
        helper == null || Focused?.GetValue(null) is not Delegate focused
            ? null
            : focused.GetInvocationList().Select(h => h.Method).FirstOrDefault(m => m.DeclaringType == helper || m.DeclaringType?.DeclaringType == helper);

    [PatchBody]
    private static bool Prefix(MethodBase __originalMethod)
    {
        if (!PatchGuard.Active(__originalMethod)) { return true; }
        try { return SpectatorHints.ShowsPointers(ClientApi.IsSpectator()); }
        catch (Exception e)
        {
            PatchGuard.Fail(__originalMethod, e);
            return true;
        }
    }
}
