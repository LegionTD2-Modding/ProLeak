using System.Collections.Generic;
using ProLeak.Game.World;
using UnityEngine;

namespace ProLeak.Game.Ui;

/// <summary>
/// The units under the fighters' icons hidden with all they carry while autotab shows every lane
/// with the icons alone (<c>replay_autotab_icons: alone</c>), and shown again once it no longer
/// does: their renderers (the model, its shadow) turned off through forceRenderingOff, which the
/// game never sets; their effects (buffs, legion spells) stopped as the game stops a hidden unit's
/// (its attachment points' Hide) and started again as it does (Unhide); their bars hidden with the
/// icons' (<see cref="FighterBars"/>). What a hidden unit gains meanwhile (a new effect) goes at
/// the next look. Main thread.
/// </summary>
internal static class FighterBodies
{
    // How often the hidden units are looked through again for renderers and effects they gained.
    private const float LookSeconds = 0.25f;
    private static readonly HashSet<short> Units = new();
    private static readonly HashSet<Renderer> Off = new();
    private static float _next;

    /// <summary>The units hidden, in place of the ones hidden before (none: every unit shows).</summary>
    public static void Hide(IEnumerable<short> units)
    {
        var now = new HashSet<short>(units);
        if (now.SetEquals(Units)) { return; }
        Units.Clear();
        Units.UnionWith(now);
        // In the same frame: what stays hidden never shows in between.
        ShowAll();
        Look();
    }

    /// <summary>Each frame while watching: the hidden units are looked through again every so often.</summary>
    public static void Tick()
    {
        if (Units.Count == 0 || Time.unscaledTime < _next) { return; }
        Look();
    }

    private static void Look()
    {
        _next = Time.unscaledTime + LookSeconds;
        Off.RemoveWhere(r => r == null);
        foreach (var unit in Units)
        {
            if (GameWorld.UnitState(unit)?.Container is not { } body) { continue; }
            foreach (var renderer in body.GetComponentsInChildren<Renderer>(true))
            {
                if (renderer.forceRenderingOff) { continue; }
                renderer.forceRenderingOff = true;
                Off.Add(renderer);
            }
        }
    }

    private static void ShowAll()
    {
        foreach (var renderer in Off)
        {
            if (renderer != null) { renderer.forceRenderingOff = false; }
        }
        Off.Clear();
    }
}
