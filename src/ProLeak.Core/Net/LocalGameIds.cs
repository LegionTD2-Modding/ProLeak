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

    public void Remember(string id)
    {
        lock (_gate) { _ids.Add(id); }
    }

    /// <summary>The id the client keeps after leaving the game <paramref name="saved"/>: blank for one ProLeak gave out.</summary>
    public string Forget(string saved)
    {
        lock (_gate) { return !string.IsNullOrEmpty(saved) && _ids.Contains(saved) ? "" : saved ?? ""; }
    }
}
