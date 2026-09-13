using System.Collections.Generic;
using System.Linq;
using ProLeak.Core.Ui;
using ProLeak.Game.World;
using UnityEngine;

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
    private static readonly List<(short Tower, GameObject Icon)> Tracked = new();
    // The game's bars hidden now, by the unit they stand over, with the scale they had.
    private static readonly Dictionary<short, (Transform Bar, Vector3 Scale)> Hidden = new();

    /// <summary>An icon drawn for <paramref name="tower"/>, alive while <paramref name="icon"/> is.</summary>
    public static void Track(short tower, GameObject icon) => Tracked.Add((tower, icon));

    /// <summary>Each frame while watching: the game's bars over the units whose icon shows hidden.</summary>
    public static void Tick()
    {
        Tracked.RemoveAll(t => t.Icon == null);
        var hiding = new HashSet<short>();
        foreach (var (tower, _) in Tracked)
        {
            var fighter = GameWorld.FighterOf(tower);
            var unit = IconBars.Follows(tower, fighter, fighter >= 0 && GameWorld.UnitObject(fighter) != null);
            if (!GameWorld.UnitSlot(unit)) { continue; }
            hiding.Add(unit);
            hiding.Add(tower);
        }
        // The units hidden under their icons (icons alone) lose their bars too.
        foreach (var unit in FighterBodies.Hidden)
        {
            if (GameWorld.UnitSlot(unit)) { hiding.Add(unit); }
        }
        foreach (var unit in hiding)
        {
            if (GameWorld.LifebarOf(unit) is not { } bar) { continue; }
            if (!Hidden.ContainsKey(unit)) { Hidden[unit] = (bar, bar.localScale); }
            if (bar.localScale != Vector3.zero) { bar.localScale = Vector3.zero; }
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
        if (Hidden.TryGetValue(unit, out var was) && was.Bar != null) { was.Bar.localScale = was.Scale; }
        Hidden.Remove(unit);
    }
}
