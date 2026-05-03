using System;
using System.Linq;
using System.Reflection;
using Assets.Api;
using ProLeak.Game.GameAssets;
using aag.Natives;

namespace ProLeak.Game.Ui;

/// <summary>
/// A spectator hears no ping a player places on the map, as the game's stream view: the ping still
/// shows, only its sound is left out. The game decides which pings are a player's (its
/// IsPlayerPlacedPing); the others, such as a leak or the king reached, keep their sound.
/// </summary>
internal static class SpectatorPings
{
    private static readonly FieldInfo? Pinged = GameSurface.Field("watch.ping-event");
    private static readonly Type? Sounds = GameSurface.Type("watch.ping-sounds");
    private static readonly MethodInfo? PlayerPlaced = GameSurface.Method("watch.player-ping");

    /// <summary>The game's ping sound, stepped in front of once the game has started.</summary>
    public static void Patch(LatePatches late) =>
        late.Found("ping sound handler", Handler, "camera", typeof(SpectatorPings), nameof(Prefix));

    // The handler HudSounds subscribed to the minimap's ping event: it plays the ping's sound.
    private static MethodBase? Handler() =>
        Sounds == null || PlayerPlaced == null || Pinged?.GetValue(null) is not Delegate pinged
            ? null
            : pinged.GetInvocationList().Select(h => h.Method).FirstOrDefault(m => m.DeclaringType == Sounds || m.DeclaringType?.DeclaringType == Sounds);

    [PatchBody]
    private static bool Prefix(object[] __args, MethodBase __originalMethod)
    {
        if (!PatchGuard.Active(__originalMethod)) { return true; }
        try
        {
            return !(ClientApi.IsSpectator() && __args.Length > 1 && __args[1] is PingType type && PlayerPlaced!.Invoke(null, new object[] { type }) is true);
        }
        catch (Exception e)
        {
            PatchGuard.Fail(__originalMethod, e);
            return true;
        }
    }
}
