using System;
using System.Reflection;
using Assets.Api;
using ProLeak.Core.Ui;
using ProLeak.Game.GameAssets;

namespace ProLeak.Game.Ui;

/// <summary>
/// A spectator sees no gold, healing or damage numbers float over the units, as in the game's
/// stream view (<see cref="WatchedFloats"/>), until <c>-numbers</c> shows them; the game's other
/// floating texts still show.
/// </summary>
internal static class SpectatorFloats
{
    /// <summary>Whether the numbers show, for the session.</summary>
    public static readonly WatchedFloats Floats = new();

    /// <summary>The game's makers of those numbers, stepped in front of once the game has started.</summary>
    public static void Patch(LatePatches late)
    {
        late.Prefix("watch.bounty-text", "camera", typeof(SpectatorFloats), nameof(Prefix));
        late.Prefix("watch.heal-text", "camera", typeof(SpectatorFloats), nameof(Prefix));
        late.Prefix("watch.damage-text", "camera", typeof(SpectatorFloats), nameof(Prefix));
    }

    [PatchBody]
    private static bool Prefix(MethodBase __originalMethod)
    {
        if (!PatchGuard.Active(__originalMethod)) { return true; }
        try
        {
            return Floats.Shows(__originalMethod.Name, ClientApi.IsSpectator());
        }
        catch (Exception e)
        {
            PatchGuard.Fail(__originalMethod, e);
            return true;
        }
    }
}
