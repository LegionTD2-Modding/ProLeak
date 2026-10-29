using System;
using System.Collections.Generic;
using aag.Natives.Lib.Networking.Common;
using aag.Natives.Lib.Networking.Messages;
using aag.Natives.Lib.Primitives;
using ProLeak.Core.Streaming;

namespace ProLeak.Game.Net;

/// <summary>
/// Puts <see cref="ServerView"/> into the game: each <c>RefreshAreaOfInterestMessage</c> the camera
/// sends goes with the area it chooses, and a change of choice is sent at once. Main thread.
/// </summary>
internal static class ServerViewTap
{
    private static readonly ServerView View = new();
    private static IReadOnlyList<float> _map = Array.Empty<float>();

    /// <summary>The area last sent to the server in this game, null before any.</summary>
    public static IReadOnlyList<float>? Sent => View.Sent;

    /// <summary>A new game, or none.</summary>
    public static void Reset()
    {
        View.Reset();
        _map = Array.Empty<float>();
    }

    /// <summary>Called by the send hook before a message leaves.</summary>
    public static void Rewrite(GenericMessage m)
    {
        if (m is not RefreshAreaOfInterestMessage aoi) { return; }
        aoi.area = Rect(View.Outgoing(Area(aoi.area), _map));
    }

    /// <summary>Each frame in a game: <paramref name="watched"/> while a stream client watches the world.</summary>
    public static void Tick(bool watched, Func<IReadOnlyDictionary<string, IReadOnlyList<float>>> regions)
    {
        if (watched && _map.Count == 0) { _map = ServerView.MapOf(regions()); }
        var camera = Area(Assets.Features.Gameplay.AreaOfInterest.GetAreaOfInterest());
        if (View.Tick(watched, camera, _map) is not { } area) { return; }
        Assets.Api.NetworkApi.SendMessage(new RefreshAreaOfInterestMessage { area = Rect(area) });
    }

    private static IReadOnlyList<float> Area(Rectangle r) => new[] { r.BottomLeft.x, r.BottomLeft.z, r.TopRight.x, r.TopRight.z };

    private static Rectangle Rect(IReadOnlyList<float> a) => new(new Point(a[0], a[1]), new Point(a[2], a[3]));
}
