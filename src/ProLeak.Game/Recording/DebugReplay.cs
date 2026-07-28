using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ProLeak.Core.Logging;
using ProLeak.Server.Replay;

namespace ProLeak.Game.Recording;

/// <summary>
/// One official game of the debug report: replayed against ProLeak's match on the installed map
/// (<c>maps/&lt;map&gt;.zip</c>), the harness's summary; or why it could not be compared (another
/// game version, a capture that cannot be read, the replay failing, which is worth reporting too).
/// Runs away from the frame.
/// </summary>
internal static class DebugReplay
{
    public static Dictionary<string, object?> Of(string file, string maps, string game)
    {
        var header = DebugGames.Header(file);
        if (header == null) { return DebugReport.Game(file, new CaptureHeader(), null, null, "the file is no capture ProLeak can read"); }
        var footer = DebugGames.Footer(file);
        if (header.GameVersion != game)
        {
            return DebugReport.Game(file, header, footer, null, $"recorded on game {header.GameVersion}; this game is {game}");
        }
        try
        {
            using var text = new StreamReader(file);
            var report = Replayer.Run(text, Path.Combine(maps, header.Map + ".zip"), game, Path.GetFileName(file));
            return DebugReport.Game(file, header, footer, report.Summary(), null);
        }
        catch (Exception e) when (!(e is OutOfMemoryException))
        {
            // The exception's type and the first frame where it threw: enough to find it.
            var at = e.StackTrace?.Split('\n').FirstOrDefault()?.Trim() ?? "";
            return DebugReport.Game(file, header, footer, null, $"{e.GetType().Name}: {e.Message} {at}".Trim());
        }
    }
}
