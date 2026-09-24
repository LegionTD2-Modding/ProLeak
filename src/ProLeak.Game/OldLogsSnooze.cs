using System;
using System.Reflection;
using HarmonyLib;
using ProLeak.Core.Ui;

namespace ProLeak.Game;

/// <summary>
/// The game's prompt to delete its old debug logs shows at most once every 14 days
/// (<see cref="OldLogsPrompt"/>): HudApi.TriggerHudEvent, which shows it, skips it meanwhile.
/// </summary>
internal static class OldLogsSnooze
{
    private const string Feature = "startup.old-logs";
    private static string? _stamp;
    private static Action<string>? _info;

    /// <summary>Patches the prompt, keeping when it showed in <paramref name="stamp"/>; false when the game has none.</summary>
    public static bool Install(Harmony harmony, string stamp, Action<string> info, Action<string> warn)
    {
        try
        {
            if (GameSurface.Method("startup.old-logs.hud-event") is not { } method)
            {
                warn($"the game has no HUD event to hold; {Feature} is off");
                return false;
            }
            _stamp = stamp;
            _info = info;
            Patches.Install(harmony, method, Feature, prefix: new HarmonyMethod(typeof(OldLogsSnooze), nameof(TriggerPrefix)));
            return true;
        }
        catch (Exception e)
        {
            warn($"the game's old logs prompt could not be held; {Feature} is off: {e.GetBaseException().Message}");
            _stamp = null;
            return false;
        }
    }

    [PatchBody]
    private static bool TriggerPrefix(string eventName, MethodBase __originalMethod)
    {
        if (!OldLogsPrompt.Holds(eventName) || _stamp is not { } stamp || !PatchGuard.Active(__originalMethod)) { return true; }
        try
        {
            var now = DateTime.UtcNow;
            var last = OldLogsPrompt.Read(stamp);
            if (!OldLogsPrompt.MayAsk(now, last))
            {
                _info?.Invoke($"the game's old logs prompt stays away until {last!.Value.Add(OldLogsPrompt.Quiet):yyyy-MM-dd}");
                return false;
            }
            OldLogsPrompt.Write(stamp, now);
            return true;
        }
        catch (Exception e)
        {
            PatchGuard.Fail(__originalMethod, e);
            return true;
        }
    }
}
