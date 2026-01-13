using System;
using System.Collections.Generic;

namespace ProLeak.Core.Net;

/// <summary>
/// The game ids ProLeak's local server and playback gave the client. Once the client leaves such
/// a game, its saved game id is blanked: the client would otherwise report it to the official
/// lobby as a finished game and use it for the post-game chat room and the stay-as-team message.
/// </summary>
public sealed class LocalGameIds
{
    private readonly HashSet<string> _ids = new(StringComparer.OrdinalIgnoreCase);
    private readonly object _gate = new();
    // The last game the client left was one ProLeak gave out.
    private bool _leftLocal;

    public void Remember(string id)
    {
        lock (_gate) { _ids.Add(id); }
    }

    /// <summary>The id the client keeps after leaving the game <paramref name="saved"/>: blank for one ProLeak gave out.</summary>
    public string Forget(string saved)
    {
        lock (_gate)
        {
            if (string.IsNullOrEmpty(saved)) { return ""; }
            _leftLocal = _ids.Contains(saved);
            return _leftLocal ? "" : saved;
        }
    }

    /// <summary>
    /// The player asked for the last end screen: ProLeak opens it when the last game left was
    /// ProLeak's (its id was blanked, so the game declines) and the client still holds it.
    /// </summary>
    public bool ReopensEndScreen(string savedGameId, bool hasEndScreen, bool inGame)
    {
        lock (_gate) { return _leftLocal && string.IsNullOrEmpty(savedGameId) && hasEndScreen && !inGame; }
    }
}
