using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using ProLeak.Core.Lobby;
using ProLeak.Core.Net;
using aag.Natives;
using aag.Natives.Lib.Networking.Messages;

namespace ProLeak.Game.LocalServer;

/// <summary>
/// What keeps a player's game safe in a friend's game, where the leader's computer sends the
/// game's messages. The client never leaves a server of this computer for one elsewhere (except
/// to sign in again), so no message can send it with its session ticket to another host. Player
/// names read from the server keep only what draws as text, because some of the HUD draws them as
/// HTML. The leader's computer cannot read which skins this player equipped through the Legion
/// Pass, so this client adds them to its own player.
/// </summary>
internal static class FriendsGameGuard
{
    private static string? _refusal;
    private static bool _installed;
    private static PropertyInfo? _lastHost;

    /// <summary>A hop the guard refused, by the host it aimed at.</summary>
    internal static Action<string>? Refused { get; set; }

    /// <summary>
    /// In a leader's game, the skins this player equipped through the pass (serialized item types)
    /// when the account named is this player's; empty anywhere else.
    /// </summary>
    internal static Func<string, IReadOnlyList<ushort>>? OwnSkins { get; set; }

    /// <summary>Once per process: null when both are in place, else why the game cannot join.</summary>
    public static string? Install(Harmony harmony)
    {
        if (_installed) { return _refusal; }
        _installed = true;
        try
        {
            var connect = GameSurface.Method("local-server.multiplayer.connect");
            _lastHost = GameSurface.Property("local-server.multiplayer.last-hostname");
            var reads = new[] { "local-server.sync-controller.read", "local-server.force-sync-player.read", "local-server.welcome.read" }
                .Select(GameSurface.Method).ToList();
            if (connect == null || _lastHost == null || reads.Any(r => r == null))
            {
                return _refusal = "this game version cannot be kept to the leader's server";
            }
            Patches.Install(harmony, connect, "local-server", prefix: new HarmonyMethod(typeof(FriendsGameGuard), nameof(Connect)));
            Patches.Install(harmony, reads[0]!, "local-server", postfix: new HarmonyMethod(typeof(FriendsGameGuard), nameof(Synced)));
            Patches.Install(harmony, reads[1]!, "local-server", postfix: new HarmonyMethod(typeof(FriendsGameGuard), nameof(ForceSynced)));
            Patches.Install(harmony, reads[2]!, "local-server", postfix: new HarmonyMethod(typeof(FriendsGameGuard), nameof(Welcomed)));
            return null;
        }
        catch (Exception e) { return _refusal = "this game version cannot be kept to the leader's server: " + e.GetBaseException().Message; }
    }

    // Runs even after its feature failed, because a guard that stands aside lets the hop through.
    // A hop it cannot judge is refused.
    [PatchBody(Total = true)]
    private static bool Connect(object __instance, string ip, LegionTD2ServerType serverType)
    {
        try
        {
            var allowed = ServerHop.Allowed(_lastHost?.GetValue(__instance) as string, ip ?? "", serverType == LegionTD2ServerType.LoginServer);
            if (!allowed) { Refused?.Invoke(ip ?? ""); }
            return allowed;
        }
        catch (Exception) { return false; }
    }

    [PatchBody(Total = true)]
    private static void Synced(SyncPlayerControllerMessage __instance)
    {
        __instance.name = PlayerNames.Clean(__instance.name);
        try
        {
            if (OwnSkins?.Invoke(__instance.controller) is { Count: > 0 } skins) { __instance.customizationIds = __instance.customizationIds.Union(skins).ToList(); }
        }
        catch (Exception) { /* the player keeps the skins the leader sent */ }
    }

    [PatchBody(Total = true)]
    private static void ForceSynced(ForceSyncPlayerMessage __instance) => __instance.name = PlayerNames.Clean(__instance.name);

    [PatchBody(Total = true)]
    private static void Welcomed(GameServerWelcomeMessage __instance) =>
        __instance.displayNames = __instance.displayNames?.Select(PlayerNames.Clean).ToArray()!;
}
