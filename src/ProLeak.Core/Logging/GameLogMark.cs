using System.Collections.Generic;
using System.Linq;
using System.Net;

namespace ProLeak.Core.Logging;

/// <summary>
/// The note ProLeak writes into the game's own logs (the HTML logs in <c>Dev/Logs</c> and the
/// local server's text logs in <c>Logs</c>), so whoever reads one sees at once that ProLeak and
/// its plugins ran in that game.
/// </summary>
public static class GameLogMark
{
    /// <summary>The note: the ProLeak version and every running plugin with its version.</summary>
    public static string Line(string version, IEnumerable<(string Id, string Version)> plugins)
    {
        var running = plugins.Select(p => $"{p.Id} {p.Version}").ToList();
        var with = running.Count switch
        {
            0 => "no plugins",
            1 => "plugin " + running[0],
            _ => "plugins " + string.Join(", ", running),
        };
        return $"TAINTED GAME: ProLeak v{version} is running, with {with}. Issues in this log may come from ProLeak.";
    }

    /// <summary>The note as an HTML log shows it: a large red line in a red frame.</summary>
    public static string Html(string line) =>
        "<e style=\"font-size:20px;font-weight:bold;border:2px solid #ff0000;padding:6px;margin:6px 0\">" + WebUtility.HtmlEncode(line) + "</e>";
}
