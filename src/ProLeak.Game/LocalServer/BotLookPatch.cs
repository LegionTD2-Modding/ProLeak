using System;
using System.Reflection;
using HarmonyLib;

namespace ProLeak.Game.LocalServer;

/// <summary>
/// The client names and draws a bot itself (HudApi.GetLocalizedBotName, HudApi.GetBotIcon). In a
/// local game ProLeak's bots go by their own name, in their slot's colour where the game colours
/// it, and wear ProLeak's helmet, which the HUD script animates on the loading screen (in a local
/// game and when its recording plays). A ping on a lane no one plays reads as an open lane rather
/// than as a player's. A friend's client in the leader's game shows that game's bots the same way.
/// Anywhere else the game is left as it is.
/// </summary>
internal static class BotLookPatch
{
    // Relative to the HUD's image folder: the helmet the UI assets ship.
    private const string Helmet = "../../proleak/bot-base.svg";
    private static bool _installed;

    /// <summary>At a friend in the leader's game: the bot's name for a slot, or null for a slot with no bot.</summary>
    public static Func<int, string?> Guest { get; set; } = _ => null;

    private static string? BotNameOf(int slot) => LocalHost.BotNameOf(slot) ?? Guest(slot);

    /// <summary>Once per process; a game version without either method keeps the game's look.</summary>
    public static void Install(Harmony harmony)
    {
        if (_installed) { return; }
        _installed = true;
        if (GameSurface.Method("local-server.hud.bot-name") is { } name)
        {
            Patches.Install(harmony, name, "local-server", postfix: new HarmonyMethod(typeof(BotLookPatch), nameof(Name)));
        }
        if (GameSurface.Method("local-server.hud.bot-icon") is { } icon)
        {
            Patches.Install(harmony, icon, "local-server", postfix: new HarmonyMethod(typeof(BotLookPatch), nameof(Icon)));
        }
        if (GameSurface.Method("local-server.hud.chat-send") is { } chat)
        {
            Patches.Install(harmony, chat, "local-server", prefix: new HarmonyMethod(typeof(BotLookPatch), nameof(Chat)));
        }
    }

    [PatchBody]
    private static void Chat(ref string message, MethodBase __originalMethod)
    {
        if (!PatchGuard.Active(__originalMethod)) { return; }
        try
        {
            if (LocalHost.OpenLaneNames() is { } open && ProLeak.Core.Text.LanePings.Rewrite(message, open) is { } line) { message = line; }
        }
        catch (Exception e) { PatchGuard.Fail(__originalMethod, e); }
    }

    [PatchBody]
    private static void Name(ushort player, bool wrapWithHexColor, ref string __result, MethodBase __originalMethod)
    {
        if (!PatchGuard.Active(__originalMethod)) { return; }
        try
        {
            if (BotNameOf(player) is { } name)
            {
                __result = wrapWithHexColor ? ProLeak.Server.MatchOptions.InColour(name, aag.Natives.Snapshot.PlayerProperties[player].Color.Hex) : name;
            }
        }
        catch (Exception e) { PatchGuard.Fail(__originalMethod, e); }
    }

    [PatchBody]
    private static void Icon(ushort player, ref string __result, MethodBase __originalMethod)
    {
        if (!PatchGuard.Active(__originalMethod)) { return; }
        try
        {
            if (BotNameOf(player) != null) { __result = Helmet; }
        }
        catch (Exception e) { PatchGuard.Fail(__originalMethod, e); }
    }
}
