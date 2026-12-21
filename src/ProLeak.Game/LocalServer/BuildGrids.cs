using System;
using System.Collections.Generic;
using System.Linq;
using Assets.Api;
using Assets.Features.Gameplay;
using ProLeak.Core.World;
using UnityEngine;
using aag.Natives;
using aag.Natives.Api;
using aag.Natives.Lib.Networking.Common;
using aag.Natives.Lib.Networking.Messages;
using aag.Natives.Lib.Primitives;

namespace ProLeak.Game.LocalServer;

/// <summary>
/// The game's own build grid over the squares a server opens outside the map's build areas (a
/// mode's build area): the game makes its grid planes (GridOverlay) only for the map's areas, once
/// a game. Each MakeSquaresBuildable the client reads updates <see cref="OpenSquares"/>, and when
/// the game next shows or hides its grid, a plane of its own kind covers each open rectangle (one
/// per band of rows on the same floor height, where the floor steps). The planes join the game's
/// list, so they light up while a fighter is placed as the lanes' do.
/// Main thread.
/// </summary>
internal static class BuildGrids
{
    // GridOverlay's planes. A plane of scale 1 covers 9.88 map units (InitializeGrids).
    private static readonly System.Reflection.FieldInfo? GridOverlays = GameSurface.Field("lanes.grid-overlays");
    private const float PlaneUnits = 9.88f;
    private const float PlaneLift = 0.01f;
    // GridOverlay draws no grid on the 2v2 map's areas from this x (the classic map's middles).
    private const float TwoVersusTwoUnusedX = 100f;

    private static readonly OpenSquares Open = new();
    private static readonly Dictionary<(float Left, float Bottom, float Right, float Top), GameObject> Planes = new();
    private static readonly HashSet<string> Failed = new();
    private static bool _hooked;

    public static event Action<string>? Problem;

    /// <summary>A message the server sent, as the game read it (before the game applies it).</summary>
    public static void Received(GenericMessage m)
    {
        if (m is not MakeSquaresBuildableMessage sb || sb.points == null) { return; }
        Hook();
        var areas = MapAreas();
        Open.Apply(sb.points.Select(p => (p.x, p.z)), sb.buildable, (x, z) => areas.Any(a => a.ContainsPoint(x, z)));
    }

    private static void Hook()
    {
        if (_hooked) { return; }
        _hooked = true;
        EnvironmentApi.OnEnableGridOverlay += enabled => Guard("showing the grid", () => Show(enabled));
        Snapshot.OnReset += () => Guard("a new game", Reset);
    }

    // The map's areas the game draws its own grid on, for the local player.
    private static List<Rectangle> MapAreas() =>
        SquareApi.GetBuildableAreas(ClientApi.GetLocalPlayer()).Where(a => !ClientApi.Is2v2Map() || a.BottomLeft.x < TwoVersusTwoUnusedX).ToList();

    // The game shows or hides its grid: the planes follow the open squares, then show as the
    // game's own do (where the local player may build).
    private static void Show(bool enabled)
    {
        Sync();
        foreach (var plane in Planes.Values)
        {
            var at = plane.transform.position;
            plane.SetActive(enabled && (ClientApi.IsSpectator() || SquareApi.IsSquareBuildable(ClientApi.GetLocalPlayer(), new Point(at.x, at.z))));
        }
    }

    private static void Sync()
    {
        var grids = GridOverlays?.GetValue(null) as List<GameObject>;
        var bands = Open.Rectangles().SelectMany(r => OpenSquares.Bands(r, (x, z) => SquareApi.GetGroundPosition(new Point(x, z)).y))
            .ToDictionary(b => (b.Left, b.Bottom, b.Right, b.Top), b => b.Y);
        var wanted = bands.Keys.ToHashSet();
        // A plane the game destroyed with its own (a new scene) is made again.
        foreach (var key in Planes.Where(kv => kv.Value == null || !wanted.Contains(kv.Key)).Select(kv => kv.Key).ToList())
        {
            var plane = Planes[key];
            Planes.Remove(key);
            if (plane == null) { continue; }
            grids?.Remove(plane);
            UnityEngine.Object.Destroy(plane);
        }
        foreach (var r in wanted.Where(r => !Planes.ContainsKey(r)))
        {
            var plane = Extensions.LoadObject("Controllers/GridOverlay");
            if (plane == null) { return; }
            plane.SetParent(SceneManagement.Planes);
            var centre = new Point((r.Left + r.Right) / 2f, (r.Bottom + r.Top) / 2f);
            plane.transform.position = new Vector3(centre.x, bands[r] + PlaneLift, centre.z);
            plane.transform.localScale = new Vector3((r.Right - r.Left) / PlaneUnits, 1f, (r.Top - r.Bottom) / PlaneUnits);
            plane.SetActive(false);
            Planes[r] = plane;
            grids?.Add(plane);
        }
    }

    // A new game: the game destroyed its planes, ours with them, and the squares are the map's.
    private static void Reset()
    {
        Open.Clear();
        Planes.Clear();
    }

    private static void Guard(string what, Action step)
    {
        try { step(); }
        catch (Exception e) when (!(e is OutOfMemoryException))
        {
            if (Failed.Add(what)) { Problem?.Invoke(what + ": " + e.GetBaseException()); }
        }
    }
}
