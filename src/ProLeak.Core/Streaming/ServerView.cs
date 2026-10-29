using System;
using System.Collections.Generic;
using System.Linq;

namespace ProLeak.Core.Streaming;

/// <summary>
/// The area the game asks the server for. The server keeps the client up to date only inside the
/// area the camera shows (the game sends it in <c>RefreshAreaOfInterestMessage</c>). While a stream
/// client watches the world, the game asks for the whole map instead, so every lane stays live; once
/// none watches, the camera's area goes back. Areas are x0, z0, x1, z1.
/// </summary>
public sealed class ServerView
{
    private bool _whole;

    /// <summary>The area last sent to the server, null before any in this game.</summary>
    public IReadOnlyList<float>? Sent { get; private set; }

    /// <summary>A new game: nothing has been asked for in it yet.</summary>
    public void Reset()
    {
        _whole = false;
        Sent = null;
    }

    /// <summary>
    /// The area a message from the camera goes with: the whole map while a client watches the world,
    /// else the camera's own.
    /// </summary>
    public IReadOnlyList<float> Outgoing(IReadOnlyList<float> camera, IReadOnlyList<float> map)
    {
        var area = _whole && map.Count == 4 ? map : camera;
        Sent = area;
        return area;
    }

    /// <summary>
    /// Each frame: the area to send now when whether a client watches the world changed (the whole
    /// map, or the camera's area back), else null.
    /// </summary>
    public IReadOnlyList<float>? Tick(bool watched, IReadOnlyList<float> camera, IReadOnlyList<float> map)
    {
        var whole = watched && map.Count == 4;
        if (whole == _whole) { return null; }
        _whole = whole;
        return Outgoing(camera, map);
    }

    /// <summary>The map as the area all its regions cover, empty without regions.</summary>
    public static IReadOnlyList<float> MapOf(IReadOnlyDictionary<string, IReadOnlyList<float>> regions)
    {
        var rects = regions.Values.Where(r => r.Count == 4).ToList();
        if (rects.Count == 0) { return Array.Empty<float>(); }
        return new[] { rects.Min(r => r[0]), rects.Min(r => r[1]), rects.Max(r => r[2]), rects.Max(r => r[3]) };
    }
}
