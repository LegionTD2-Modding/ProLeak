using System.Collections.Generic;
using System.Linq;
using ProLeak.Core.Ui;
using ProLeak.Game.World;
using UnityEngine;
using aag.Natives;

namespace ProLeak.Game.Ui;

/// <summary>
/// The game's bars over each fighter whose icon lies on its lane while Tab shows every lane
/// (<see cref="GroundArt"/>): hidden while the icon shows (the fighter's while it fights, else
/// its tower's: <see cref="IconBars"/>), shown again once it goes. The icons carry no bar of
/// their own. The game turns its bars on again at each of its slow ticks, so they are hidden by
/// their scale, which the game never sets. Main thread.
/// </summary>
internal static class FighterBars
{
    private static readonly List<(short Tower, Transform Life, Transform Mana, float Width)> Tracked = new();
    // The game's bars hidden now, by the unit they stand over, with the scale they had.
    private static readonly Dictionary<short, GameObject> Hidden = new();

    /// <summary>
    /// An icon drawn with its bar: <paramref name="tower"/>'s, its fill <paramref name="width"/> map
    /// units across when full, on <paramref name="back"/>; filled now.
    /// </summary>
    public static void Track(short tower, Transform life, Transform mana, float width) => Tracked.Add((tower, life, mana, width));

    /// <summary>Each frame while watching: the game's bars over the units whose icon shows hidden.</summary>
    public static void Tick()
    {
        Tracked.RemoveAll(t => t.Life == null || t.Mana == null);
        var units = Snapshot.UnitProperties;
        var time = Snapshot.RenderTime;
        var hiding = new HashSet<short>();
        foreach (var (tower, life, mana, width) in Tracked)
        {
            var fighter = GameWorld.FighterOf(tower);
            var unit = IconBars.Follows(tower, fighter, fighter >= 0 && GameWorld.UnitObject(fighter) != null);
            if (!GameWorld.UnitSlot(unit)) { continue; }
            var p = units[unit];
            Fill(life, width, IconBars.Share(p.Hp.GetLife(time), p.Hp.GetMaxLife(time)) ?? 0.0);
            var full = IconBars.Share(p.Mana.GetLife(time), p.Mana.GetMaxLife(time));
            mana.gameObject.SetActive(full != null);
            Fill(mana, width, full ?? 0.0);
            hiding.Add(unit);
            hiding.Add(tower);
        }
        foreach (var unit in hiding)
        {
            if (GameWorld.LifebarOf(unit)?.gameObject is not { } bar) { continue; }
            if (bar.activeSelf) { bar.SetActive(false); }
            Hidden[unit] = bar;
        }
        foreach (var unit in Hidden.Keys.Where(u => !hiding.Contains(u)).ToList()) { Show(unit); }
    }

    /// <summary>The game is no longer watched: every bar of the game shows again.</summary>
    public static void End()
    {
        Tracked.Clear();
        foreach (var unit in Hidden.Keys.ToList()) { Show(unit); }
    }

    private static void Show(short unit)
    {
        if (Hidden.TryGetValue(unit, out var bar) && bar != null && !bar.activeSelf) { bar.SetActive(true); }
        Hidden.Remove(unit);
    }

    private static void Fill(Transform fill, float width, double share)
    {
        var scale = fill.localScale;
        var wide = Mathf.Max(0.0001f, width * System.Convert.ToSingle(share));
        if (Mathf.Abs(scale.x - wide) > 0.0001f) { fill.localScale = new Vector3(wide, scale.y, scale.z); }
    }
}
