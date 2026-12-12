using System;
using System.Collections.Generic;
using System.Linq;

namespace ProLeak.Game.Ui;

/// <summary>
/// Plugins' marks on the map's ground (a text, a picture, a black board), drawn by GroundOverlay
/// in every camera that shows them, and their lines, which GroundLines lays again each frame. Each
/// plugin's other marks go to the overlay together, as one owner of it. A mark lasts until its plugin removes it or the player leaves the game. Main thread.
/// </summary>
internal static class GroundMarks
{
    private sealed class Mark
    {
        public string Owner = "";
        public string Kind = "";
        public float X;
        public float Z;
        public float Width;
        public float Depth;
        public float Opacity;
        public Dictionary<string, object?> Data = new();
    }

    private static readonly Dictionary<long, Mark> Marks = new();
    private static long _next;
    private static bool _inGame;

    /// <summary>A mark the game took away (the player left the game).</summary>
    public static event Action<long>? Gone;

    /// <summary>Each frame: whether a game goes on (on screen, or under a menu). Leaving it takes every mark away.</summary>
    public static void Tick(bool inGame)
    {
        if (inGame == _inGame) { return; }
        _inGame = inGame;
        if (inGame) { return; }
        var gone = Marks.Keys.ToList();
        var owners = Marks.Values.Select(m => m.Owner).Distinct().ToList();
        Marks.Clear();
        GroundLines.Clear();
        foreach (var owner in owners) { GroundOverlay.Set(Layer(owner), Array.Empty<object?>()); }
        foreach (var handle in gone) { Gone?.Invoke(handle); }
    }

    /// <summary>A new mark of <paramref name="owner"/>: its handle, or 0 outside a game.</summary>
    public static long Add(string owner, string kind, float x, float z, float width, float depth, float opacity, Dictionary<string, object?> data)
    {
        if (!_inGame) { return 0; }
        var handle = ++_next;
        Marks[handle] = new Mark { Owner = owner, Kind = kind, X = x, Z = z, Width = width, Depth = depth, Opacity = opacity, Data = data };
        if (kind == Line) { GroundLines.Add(handle, data, width, opacity); }
        else { Send(owner); }
        return handle;
    }

    public static bool Alive(long handle) => Marks.ContainsKey(handle);

    /// <summary>The mark goes to another map point; a line follows its ends.</summary>
    public static void Move(long handle, float x, float z)
    {
        if (!Marks.TryGetValue(handle, out var mark) || mark.Kind == Line) { return; }
        mark.X = x;
        mark.Z = z;
        Send(mark.Owner);
    }

    public static void Remove(long handle)
    {
        if (!Marks.TryGetValue(handle, out var mark)) { return; }
        Marks.Remove(handle);
        if (mark.Kind == Line) { GroundLines.Remove(handle); }
        else { Send(mark.Owner); }
    }

    private const string Line = "line";

    private static string Layer(string owner) => "plugin:" + owner;

    private static void Send(string owner) => GroundOverlay.Set(Layer(owner), Marks.OrderBy(kv => kv.Key).Select(kv => kv.Value).Where(m => m.Owner == owner && m.Kind != Line)
        .Select<Mark, object?>(m => GroundOverlay.At(m.Kind, m.X, m.Z, m.Width, m.Depth, m.Data, m.Opacity)).ToList());
}
