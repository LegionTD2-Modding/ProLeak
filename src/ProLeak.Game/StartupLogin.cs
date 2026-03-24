using System;
using System.Reflection;
using HarmonyLib;
using ProLeak.Core.GameAssets;

namespace ProLeak.Game;

/// <summary>
/// The game's login waits while ProLeak loads at the start (<see cref="LoadingPhase"/>):
/// Login.TryLoginIfReady, which the game calls once Steam has logged in and once its news is
/// read, does nothing meanwhile, and runs once as the phase ends.
/// </summary>
internal static class StartupLogin
{
    private const string Feature = "startup.login";
    private static LoadingPhase? _phase;
    private static MethodBase? _tryLogin;

    /// <summary>Patches the login for <paramref name="phase"/>; false (with the reason) when the game has none.</summary>
    public static bool Install(Harmony harmony, LoadingPhase phase, Action<string> warn)
    {
        try
        {
            if (GameSurface.Method("startup.login.try") is not { } method)
            {
                warn($"the game has no login to hold; {Feature} is off");
                return false;
            }
            _phase = phase;
            _tryLogin = method;
            Patches.Install(harmony, method, Feature, prefix: new HarmonyMethod(typeof(StartupLogin), nameof(TryLoginPrefix)));
            return true;
        }
        catch (Exception e)
        {
            warn($"the game's login could not be held; {Feature} is off: {e.GetBaseException().Message}");
            _phase = null;
            return false;
        }
    }

    /// <summary>The phase ended with a login asked for: it runs now.</summary>
    public static void Release(Action<string> warn)
    {
        try { _tryLogin?.Invoke(null, null); }
        catch (Exception e) { warn($"the game's login did not start after ProLeak loaded: {e.GetBaseException().Message}"); }
    }

    [PatchBody]
    private static bool TryLoginPrefix(MethodBase __originalMethod)
    {
        if (!PatchGuard.Active(__originalMethod)) { return true; }
        try { return _phase?.MayLogin() ?? true; }
        catch (Exception e)
        {
            PatchGuard.Fail(__originalMethod, e);
            return true;
        }
    }
}
