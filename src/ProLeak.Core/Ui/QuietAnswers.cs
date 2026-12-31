using System;
using System.Collections.Generic;

namespace ProLeak.Core.Ui;

/// <summary>
/// The chat lines the server answers ProLeak's own commands with, kept out of the chat. Each is
/// expected once and for a short time, so the answer to a command the player types still shows.
/// </summary>
public sealed class QuietAnswers
{
    /// <summary>How long an answer is expected, in seconds the game is not paused.</summary>
    public const double Patience = 5;

    // The server's color for the answers to its debug commands.
    private const string Color = "|c(8ff110):";

    private readonly List<(string Start, double Left)> _expected = new();

    /// <summary>A command was sent whose answer starts with <paramref name="start"/>.</summary>
    public void Expect(string start) => _expected.Add((Color + start, Patience));

    /// <summary>A line from the server: whether it is an expected answer, which the chat must not show.</summary>
    public bool Takes(string? line)
    {
        var at = line == null ? -1 : _expected.FindIndex(e => line.StartsWith(e.Start, StringComparison.Ordinal));
        if (at < 0) { return false; }
        _expected.RemoveAt(at);
        return true;
    }

    /// <summary>Time passes.</summary>
    public void Pass(double seconds, bool paused)
    {
        if (paused) { return; }
        for (var i = _expected.Count - 1; i >= 0; i--)
        {
            var (start, left) = _expected[i];
            if (left <= seconds) { _expected.RemoveAt(i); }
            else { _expected[i] = (start, left - seconds); }
        }
    }

    /// <summary>The game is left.</summary>
    public void Forget() => _expected.Clear();
}
