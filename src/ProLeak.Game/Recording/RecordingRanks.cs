using System;
using System.Collections.Generic;
using System.Reflection;
using Assets.Api;
using ProLeak.Core.Recording;
using aag.Natives;
using aag.Natives.Lib.ViewObjects;

namespace ProLeak.Game.Recording;

/// <summary>
/// Each player's ratings as the recorded player's loading screen had them, kept with the recording
/// (<see cref="RecordedRank"/>): the rating and last season's peak its card showed, whether it showed
/// ranks, and the account's exact rating from the game's PlayFab cache. A slot whose card never drew
/// is left out; a value the game did not have is null.
/// </summary>
internal static class RecordingRanks
{
    private static readonly FieldInfo? Stickers = GameSurface.Field("watch.loading-stickers");

    /// <summary>The ranks of slots 1 to 8, read once the game has ended.</summary>
    public static IReadOnlyList<RecordedRank> Collect()
    {
        var ranks = new List<RecordedRank>();
        if (Stickers?.GetValue(null) is not LoadingStickerProperties[] stickers) { return ranks; }
        for (ushort slot = 1; slot <= 8 && slot < stickers.Length; slot++)
        {
            var card = stickers[slot];
            if (card == null || string.IsNullOrEmpty(card.name)) { continue; }
            var account = Snapshot.PlayerProperties[slot].Controller.Get() ?? "";
            int? elo = account.Length > 0 && !account.StartsWith("_", StringComparison.Ordinal) && PlayFabApi.IntCache.GetLastValue(account, "Elo") is var e && e > 0
                ? e : null;
            ranks.Add(new RecordedRank(slot, elo, card.rating, card.lastSeasonRating, card.showRanks));
        }
        return ranks;
    }
}
