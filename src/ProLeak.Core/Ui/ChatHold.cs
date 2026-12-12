using System;
using System.Collections.Generic;

namespace ProLeak.Core.Ui;

/// <summary>
/// The lines plugins write to the game's chat (<c>chat.say</c>). While a game starts, before its
/// game view loads, the game writes a line to the menus' chat, which the game view never shows
/// (HudApi.WriteGameChatOutput). A line said then waits, and goes to the chat once the view is the
/// game's or the game is left. <see cref="MostLines"/> wait at most: past them the oldest go.
/// </summary>
public sealed class ChatHold
{
    public const int MostLines = 64;

    private static readonly HashSet<string> Starting = new(StringComparer.Ordinal)
    {
        "loading", "pregame", "modevoting", "selectguaranteedroll", "mastermindvariants", "extragoldvariants",
    };

    private readonly Queue<string> _lines = new();
    private readonly Action<string> _write;

    /// <param name="write">Writes a line to the game's chat.</param>
    public ChatHold(Action<string> write)
    {
        _write = write;
    }

    /// <summary>The lines waiting for the game view.</summary>
    public int Held => _lines.Count;

    /// <summary>Writes <paramref name="text"/>, or keeps it while the game's view
    /// <paramref name="view"/> is one a game starts with.</summary>
    public void Say(string text, string? view)
    {
        if (Holds(view))
        {
            _lines.Enqueue(text);
            while (_lines.Count > MostLines) { _lines.Dequeue(); }
            return;
        }
        Release();
        _write(text);
    }

    /// <summary>Each frame: the lines kept go to the chat once the view is past the game's start.</summary>
    public void Tick(string? view)
    {
        if (_lines.Count > 0 && !Holds(view)) { Release(); }
    }

    private static bool Holds(string? view) => view != null && Starting.Contains(view);

    private void Release()
    {
        while (_lines.Count > 0) { _write(_lines.Dequeue()); }
    }
}
