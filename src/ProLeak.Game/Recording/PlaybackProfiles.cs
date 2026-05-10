using System;
using System.Collections.Generic;
using System.Reflection;
using Assets.Api;
using HarmonyLib;
using ProLeak.Core.Drift;
using aag.Natives.Lib.Misc;

namespace ProLeak.Game.Recording;

/// <summary>
/// The players of a recording playing, as the game's profile caches see them. The loading screen,
/// the scoreboard and the profile views look a player up on PlayFab by account id; for a recorded
/// player the answer comes from the recording and nothing is asked of PlayFab, so a played-back id
/// (a real one, or a shared copy's stand-in) never reaches an official server.
/// </summary>
internal static class PlaybackProfiles
{
    private static bool? _installed;

    /// <summary>
    /// Once per process. False when a request that names a player cannot be held back on this game
    /// version: a recording must not play then.
    /// </summary>
    public static bool Install(Harmony harmony)
    {
        if (_installed is { } done) { return done; }
        var refresh = GameSurface.Method(RecordedPlayers.Refresh);
        var name = GameSurface.Method(RecordedPlayers.DisplayName);
        var asking = new List<MethodInfo>();
        foreach (var id in RecordedPlayers.Held)
        {
            if (GameSurface.Method(id) is not { } m)
            {
                _installed = false;
                return false;
            }
            asking.Add(m);
        }
        if (refresh == null || name == null)
        {
            _installed = false;
            return false;
        }
        Patches.Install(harmony, refresh, "playback", prefix: new HarmonyMethod(typeof(PlaybackProfiles), nameof(Refresh)));
        Patches.Install(harmony, name, "playback", prefix: new HarmonyMethod(typeof(PlaybackProfiles), nameof(Name)));
        foreach (var m in asking) { Patches.Install(harmony, m, "playback", prefix: new HarmonyMethod(typeof(PlaybackProfiles), nameof(Hold))); }
        _installed = true;
        return true;
    }

    /// <summary>Main thread. The recorded players to answer for, their caches filled at once.</summary>
    public static void Show(IEnumerable<RecordedProfile> profiles)
    {
        foreach (var p in profiles)
        {
            RecordedPlayers.Remember(p);
            Fill(p);
        }
    }

    /// <summary>Playback ended: the players go back to PlayFab's answers.</summary>
    public static void Forget() => RecordedPlayers.Forget();

    // What the loading screen and the scoreboard read of a player; the rest stays empty.
    private static void Fill(RecordedProfile p)
    {
        PlayFabApi.StringCache.Set(p.Id, "DisplayName", p.Name);
        PlayFabApi.StringCache.Set(p.Id, "Avatar", p.Avatar);
        PlayFabApi.StringCache.Set(p.Id, "CountryCode", "");
        PlayFabApi.IntCache.Set(p.Id, "Elo", p.Rank?.Elo ?? Convert.ToInt32(Math.Round(p.Rating)));
        PlayFabApi.XpTableCache.Set(p.Id, "TotalXp", new XpTable(p.TotalXp));
        PlayFabApi.EmailCache.Set(p.Id, "Email", PlayerEmailEncodedInfo.Empty);
        // Last season's peak, which picks the loading card's border: none when the recording did not keep it.
        var stats = new Dictionary<string, int>();
        if (p.Rank?.PeakLastSeason is { } peak && peak > 0) { stats["overallPeakEloLastSeason"] = peak; }
        PlayFabApi.UserStatsCache.Set(p.Id, "Stats", stats);
        PlayFabApi.UserRanksCache.Set(p.Id, "Ranks", new Dictionary<string, int>());
        SetEmpty("playback.playfab.items-cache", p.Id, "Inventory");
        SetEmpty("playback.playfab.user-data-cache", p.Id, "UserData");
    }

    // A cache whose value type is PlayFab's own: set to a new, empty value of that type.
    private static void SetEmpty(string cacheId, string playFabId, string field)
    {
        var cache = GameSurface.Field(cacheId)?.GetValue(null) ?? throw new InvalidOperationException($"the game has no {cacheId}");
        var set = Surface.Method(cache.GetType(), "playback.profile-cache.set") ?? throw new InvalidOperationException("the game's profile cache has no Set");
        set.Invoke(cache, new[] { playFabId, field, Activator.CreateInstance(cache.GetType().GetGenericArguments()[0]) });
    }

    // RefreshPlayerInfo: a recorded player is filled again from the recording, as if PlayFab had answered.
    [PatchBody]
    private static bool Refresh(string playFabId, ref bool __result, MethodBase __originalMethod)
    {
        if (RecordedPlayers.Of(playFabId) is not { } p) { return true; }
        // Once the feature failed a recorded player is no longer filled in, and still never asked for.
        if (!PatchGuard.Active(__originalMethod)) { return false; }
        try
        {
            Fill(p);
            __result = true;
        }
        catch (Exception e) { PatchGuard.Fail(__originalMethod, e); }
        return false;
    }

    // GetPlayerDisplayName: the recorded name.
    [PatchBody]
    private static bool Name(string playFabId, Action<string> action, MethodBase __originalMethod)
    {
        if (RecordedPlayers.Of(playFabId) is not { } p) { return true; }
        if (!PatchGuard.Active(__originalMethod)) { return false; }
        try { action?.Invoke(p.Name); }
        catch (Exception e) { PatchGuard.Fail(__originalMethod, e); }
        return false;
    }

    // Any other request naming a recorded player is not sent, even once the feature failed.
    [PatchBody]
    private static bool Hold(string playFabId, MethodBase __originalMethod)
    {
        if (!PatchGuard.Active(__originalMethod)) { return !RecordedPlayers.IsShown(playFabId); }
        try { return !RecordedPlayers.IsShown(playFabId); }
        catch (Exception e)
        {
            PatchGuard.Fail(__originalMethod, e);
            return false;
        }
    }
}
