using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;

namespace ProLeak.Game.Recording;

/// <summary>
/// A player of a recording as its welcome names them, with their ratings as the recorded loading
/// screen had them (<see cref="ProLeak.Core.Recording.RecordedRank"/>) when the recording kept them.
/// </summary>
internal sealed class RecordedProfile
{
    public RecordedProfile(string id, string name, string avatar, int totalXp, float rating, ProLeak.Core.Recording.RecordedRank? rank = null)
    {
        Id = id;
        Name = name;
        Avatar = avatar;
        TotalXp = totalXp;
        Rating = rating;
        Rank = rank;
    }

    public ProLeak.Core.Recording.RecordedRank? Rank { get; }

    public string Id { get; }
    public string Name { get; }
    public string Avatar { get; }
    public int TotalXp { get; }
    public float Rating { get; }
}

/// <summary>
/// The players of the recording playing, by account id, and the game's PlayFab requests
/// (<see cref="PlaybackProfiles"/>) that are answered or held back for them.
/// </summary>
internal static class RecordedPlayers
{
    /// <summary>The requests that name a player to PlayFab and are skipped for a recorded player.</summary>
    public static readonly IReadOnlyList<string> Held = new[]
    {
        "playback.playfab.combined-info", "playback.playfab.match-history", "playback.playfab.match-history-full",
        "playback.playfab.entity-objects", "playback.playfab.account-info", "playback.playfab.past-season",
        "playback.playfab.leaderboard-around", "playback.playfab.report",
    };

    /// <summary>The requests answered from the recording instead.</summary>
    public const string Refresh = "playback.playfab.refresh-info";
    public const string DisplayName = "playback.playfab.display-name";

    /// <summary>Every game method held back or answered for a recorded player, by surface entry.</summary>
    public static IReadOnlyList<string> Guarded { get; } = new[] { Refresh, DisplayName }.Concat(Held).ToList();

    private static readonly ConcurrentDictionary<string, RecordedProfile> Shown = new(StringComparer.Ordinal);

    public static void Remember(RecordedProfile profile) => Shown[profile.Id] = profile;

    public static void Forget() => Shown.Clear();

    /// <summary>Whether <paramref name="playFabId"/> is a player of the recording playing.</summary>
    public static bool IsShown(string? playFabId) => playFabId != null && Shown.ContainsKey(playFabId);

    public static RecordedProfile? Of(string? playFabId) => playFabId != null && Shown.TryGetValue(playFabId, out var p) ? p : null;
}
