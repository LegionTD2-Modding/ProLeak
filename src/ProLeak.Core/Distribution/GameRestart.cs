using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace ProLeak.Core.Distribution;

/// <summary>
/// Starts the game again after a ProLeak update. A helper script, run by ProLeak's own Python,
/// waits for the game's process to end and then starts the game with the arguments it had.
/// </summary>
public static class GameRestart
{
    /// <summary>The helper script, under ProLeak's <c>lib</c> folder.</summary>
    public static readonly string[] Helper = { "proleak", "_restart.py" };

    /// <summary>
    /// The helper's command line for <c>pythonw.exe</c>: the script, the process to wait for,
    /// then the game and its arguments, each quoted the way Windows splits a command line.
    /// </summary>
    public static string Arguments(string helper, int pid, string game, IEnumerable<string> args) =>
        string.Join(" ", new[] { "-I", helper, pid.ToString(CultureInfo.InvariantCulture), game }.Concat(args).Select(Quote));

    /// <summary>One argument, quoted so that <c>CommandLineToArgvW</c> reads it back unchanged.</summary>
    public static string Quote(string arg)
    {
        if (arg.Length > 0 && arg.IndexOfAny(new[] { ' ', '\t', '\n', '\v', '"' }) < 0) { return arg; }
        var quoted = new StringBuilder("\"");
        var backslashes = 0;
        foreach (var c in arg)
        {
            if (c == '\\')
            {
                backslashes++;
                continue;
            }
            // Backslashes count only before a quote: there each one doubles, and the quote is escaped.
            quoted.Append('\\', c == '"' ? backslashes * 2 + 1 : backslashes);
            quoted.Append(c);
            backslashes = 0;
        }
        quoted.Append('\\', backslashes * 2);
        quoted.Append('"');
        return quoted.ToString();
    }
}
