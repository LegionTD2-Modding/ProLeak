using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Assets.Features.Hud;
using HarmonyLib;
using ProLeak.Core.Recording;

namespace ProLeak.Game.Recording;

/// <summary>
/// The game's match history (Profile, Match History) lists a player's stored games. As it builds
/// the rows, ProLeak tells the page which of them were recorded, with their recording's file; the
/// page puts a Watch button on those rows.
/// </summary>
internal static class HistoryWatch
{
    private static Func<string?>? _folder;
    private static Action<string>? _send;
    private static bool _installed;

    /// <summary>Once per process; a game version without the method keeps its match history as it is.</summary>
    public static void Install(Harmony harmony, Func<string?> folder, Action<string> send)
    {
        _folder = folder;
        _send = send;
        if (_installed) { return; }
        _installed = true;
        if (GameSurface.Method("playback.history.compact") is { } compact)
        {
            Patches.Install(harmony, compact, "playback", postfix: new HarmonyMethod(typeof(HistoryWatch), nameof(Compact)));
        }
    }

    [PatchBody]
    private static void Compact(string playFabId, object userData, HudMatchHistory.CompactMatchHistoryCombined __result, MethodBase __originalMethod)
    {
        if (!PatchGuard.Active(__originalMethod)) { return; }
        try
        {
            // The game's placeholder while the history is not fetched yet.
            if (__result == null || __result.wins < 0 || _send == null || _folder?.Invoke() is not { } folder) { return; }
            // The rows follow the stored matches one for one, newest on top.
            if (userData is not System.Collections.IDictionary records) { return; }
            var values = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (System.Collections.DictionaryEntry kv in records)
            {
                // PlayFab's UserDataRecord holds the stored text in its Value field.
                if (kv.Key is string key && kv.Value != null && Traverse.Create(kv.Value).Field("Value").GetValue() is string text) { values[key] = text; }
            }
            var ids = HudMatchHistory.GetCachedSummaryMatchHistory(playFabId, values).matches.Select(m => m.gameId).ToList();
            var files = Directory.Exists(folder) ? Directory.GetFiles(folder, "*" + RecordingList.Extension).Select(Path.GetFileName) : Enumerable.Empty<string>();
            var rows = new Dictionary<string, object?>(StringComparer.Ordinal);
            foreach (var kv in HistoryRecordings.Rows(ids, files.Where(f => f != null).Select(f => f!)))
            {
                rows[kv.Key.ToString(System.Globalization.CultureInfo.InvariantCulture)] = kv.Value;
            }
            _send(ProLeak.Core.Text.Json.Write(new Dictionary<string, object?>
            {
                ["op"] = "history.recordings", ["id"] = "core/history", ["playFabId"] = playFabId, ["rows"] = rows,
            }));
        }
        catch (Exception e) { PatchGuard.Fail(__originalMethod, e); }
    }
}
