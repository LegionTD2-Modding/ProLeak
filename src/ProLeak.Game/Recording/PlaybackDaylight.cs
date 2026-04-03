using System;
using System.Reflection;
using HarmonyLib;

namespace ProLeak.Game.Recording;

/// <summary>
/// A recording plays in daylight: each build phase the game turns the map's lighting to night
/// (OnNight), which a watcher sees the whole map under; while a recording plays, the lighting
/// stays day. The rest of the build phase (its sound, the spectator's grid) is the game's.
/// </summary>
internal static class PlaybackDaylight
{
    public const string Lighting = "playback.lighting.theme";
    private const string Night = "night";
    private const string Day = "day";
    private static bool _installed;

    private static volatile bool _on;

    /// <summary>Whether a recording plays: the lighting is held at day.</summary>
    public static bool On
    {
        get => _on;
        set => _on = value;
    }

    /// <summary>Once per process; a game version without the method keeps its lighting.</summary>
    public static void Install(Harmony harmony)
    {
        if (_installed) { return; }
        _installed = true;
        if (GameSurface.Method(Lighting) is { } set)
        {
            Patches.Install(harmony, set, "playback", prefix: new HarmonyMethod(typeof(PlaybackDaylight), nameof(Hold)));
        }
    }

    /// <summary>The theme the game sets while a recording plays.</summary>
    public static string Theme(string theme, bool watching) => watching && theme == Night ? Day : theme;

    [PatchBody]
    private static void Hold(ref string theme, MethodBase __originalMethod)
    {
        if (!PatchGuard.Active(__originalMethod)) { return; }
        try { theme = Theme(theme, On); }
        catch (Exception e) { PatchGuard.Fail(__originalMethod, e); }
    }
}
