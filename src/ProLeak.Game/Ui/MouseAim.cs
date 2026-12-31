using System;
using Assets.Api;
using ProLeak.Core.Ui;
using ProLeak.Game.World;
using UnityEngine;
using aag.Natives.Api;
using aag.Natives.Lib.Primitives;

namespace ProLeak.Game.Ui;

/// <summary>What the mouse points at in the game world, as a click there reports it. Main thread.</summary>
internal static class MouseAim
{
    private static readonly System.Reflection.PropertyInfo? MouseOverHud = GameSurface.Property("bar.mouse-over-hud");

    private static readonly System.Reflection.FieldInfo? Aimer = GameSurface.Field("ui.aimer");

    private static int _frame = -1;
    private static (short Unit, Vector3? Ground) _now;

    /// <summary>The mouse is over the game's HUD, where a click never reaches the world.</summary>
    public static bool OverHud => MouseOverHud?.GetValue(null) is not false;

    /// <summary>The game aims a build, a spell or an ability at the mouse: the next click is for that.</summary>
    public static bool Aiming => Aimer?.GetValue(null) != null;

    /// <summary>
    /// The point of the map's ground drawn at <paramref name="screen"/>, or null off the map. Units
    /// and models on the way are looked through.
    /// </summary>
    public static Vector3? Ground(Vector3 screen) => Camera.main is { } camera && camera != null ? Ground(camera, screen) : null;

    /// <summary>The same through <paramref name="camera"/>.</summary>
    public static Vector3? Ground(Camera camera, Vector3 screen)
    {
        var ray = camera.ScreenPointToRay(screen);
        var (from, way) = (ray.origin, ray.direction);
        if (GroundSight.Meets((from.x, from.y, from.z), (way.x, way.y, way.z), (x, z) => EnvironmentApi.GetRenderPosition(new Point(x, z)).y) is not { } at) { return null; }
        var point = new Point(at.X, at.Z);
        return MapApi.IsPointOutOfBounds(point) ? null : EnvironmentApi.GetRenderPosition(point);
    }

    /// <summary>
    /// The living unit under the mouse, or -1 and the map point under it: what a click would order
    /// at. Neither over the HUD, or while a mouse-look view has the cursor.
    /// </summary>
    public static (short Unit, Vector3? Ground) Now
    {
        get
        {
            if (_frame == Time.frameCount) { return _now; }
            _frame = Time.frameCount;
            if (OverHud || PovCamera.Capturing()) { return _now = (-1, null); }
            var unit = Unit;
            return _now = unit >= 0 ? (unit, null) : (Convert.ToInt16(-1), Ground(Input.mousePosition));
        }
    }

    /// <summary>The living unit under the mouse, or -1.</summary>
    public static short Unit => Hooks.InputHooks.Hovered is var unit && unit >= 0 && GameWorld.IsAlive(unit) ? unit : Convert.ToInt16(-1);
}
