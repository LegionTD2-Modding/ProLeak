using System;
using System.Reflection;
using HarmonyLib;
using ProLeak.Core.Logging;

namespace ProLeak.Game;

/// <summary>
/// Marks the game's own logs as written with ProLeak running (<see cref="GameLogMark"/>). Each
/// HTML log in <c>Dev/Logs</c> gets the note when the game starts it, including the log of each
/// game, and the open log gets it again when the running plugins change. The local server's text
/// log in <c>Logs</c> gets it at the start of each local game.
/// </summary>
internal static class GameLogMarks
{
    private const string Feature = "logs.mark";
    private static MethodBase? _write;
    private static MethodBase? _server;
    private static Action<string>? _warn;
    // Read by the game's logger from any thread: the note is built on the main thread.
    private static volatile string? _line;

    /// <summary>Patches the game's logger and marks the log open now; false when the game cannot be marked.</summary>
    public static bool Install(Harmony harmony, string line, Action<string> warn)
    {
        try
        {
            if (GameSurface.Method("logs.mark.write") is not { } write)
            {
                warn($"the game's logs cannot be written to; {Feature} is off");
                return false;
            }
            _write = write;
            _warn = warn;
            _server = GameSurface.Method("logs.mark.server");
            _line = line;
            foreach (var id in new[] { "logs.mark.new-file", "logs.mark.renamed" })
            {
                if (GameSurface.Method(id) is { } started)
                {
                    Patches.Install(harmony, started, Feature, postfix: new HarmonyMethod(typeof(GameLogMarks), nameof(Started)));
                }
            }
            Mark();
            return true;
        }
        catch (Exception e)
        {
            warn($"the game's logs could not be marked; {Feature} is off: {e.GetBaseException().Message}");
            _write = null;
            return false;
        }
    }

    /// <summary>The running plugins changed: the open log gets the new note.</summary>
    public static void Update(string line)
    {
        if (_write == null || line == _line) { return; }
        _line = line;
        Mark();
    }

    /// <summary>A local game starts on the local server: its text log gets the note.</summary>
    public static void MarkServerLog()
    {
        if (_server == null || _line is not { } line) { return; }
        try { _server.Invoke(null, new object[] { line }); }
        catch (Exception e) { _warn?.Invoke($"the local server's log could not be marked: {e.GetBaseException().Message}"); }
    }

    private static void Mark()
    {
        if (_write != null && _line is { } line) { _write.Invoke(null, new object[] { GameLogMark.Html(line) }); }
    }

    [PatchBody]
    private static void Started(MethodBase __originalMethod)
    {
        if (!PatchGuard.Active(__originalMethod)) { return; }
        try { Mark(); }
        catch (Exception e) { PatchGuard.Fail(__originalMethod, e); }
    }
}
