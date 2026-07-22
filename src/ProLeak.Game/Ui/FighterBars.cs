using System;
using System.Collections.Generic;
using System.Linq;
using ProLeak.Core.Ui;
using ProLeak.Game.World;
using UnityEngine;
using aag.Natives;
using aag.Natives.Api;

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
    private static readonly List<(short Tower, GameObject Back, Transform Mana, float Width)> Tracked = new();
    // The game's bars hidden now, by the unit they stand over, with the scale they had.
    private static readonly Dictionary<short, (Transform Bar, Vector3 Scale)> Hidden = new();
    // Whether each unit type's mana tells how it grew, read from the map once.
    private static readonly Dictionary<string, bool> Grows = new();

    /// <summary>
    /// An icon drawn with its bar: <paramref name="tower"/>'s, its fill <paramref name="width"/> map
    /// units across when full, on <paramref name="back"/>; filled now.
    /// </summary>
    public static void Track(short tower, GameObject back, Transform mana, float width)
    {
        Tracked.Add((tower, back, mana, width));
        Fill(tower, back, mana, width);
    }

    /// <summary>Each frame while watching: the game's bars over the units whose icon shows hidden.</summary>
    public static void Tick()
    {
        Tracked.RemoveAll(t => t.Back == null || t.Mana == null);
        var hiding = new HashSet<short>();
        foreach (var (tower, back, mana, width) in Tracked)
        {
            if (Fill(tower, back, mana, width) is not { } unit) { continue; }
            hiding.Add(unit);
            hiding.Add(tower);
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

    private static bool Progresses(string type)
    {
        if (type.Length == 0) { return false; }
        if (Grows.TryGetValue(type, out var known)) { return known; }
        var grows = false;
        try
        {
            float mana = MapApi.Get("units", type, "mp");
            var abilities = MapApi.Get("units", type, "abilities").ToStringList() ?? new List<string>();
            grows = IconBars.Progresses(mana, abilities.Where(a => !string.IsNullOrEmpty(a)).Select(a => MapApi.GetOrderString(a).ToString()));
        }
        catch (Exception e) when (e is ArgumentException || e is KeyNotFoundException || e is NullReferenceException || e is FormatException) { grows = false; }
        Grows[type] = grows;
        return grows;
    }

    // The bar as full as the unit it follows is now; that unit, or null while it has none.
    private static short? Fill(short tower, GameObject back, Transform mana, float width)
    {
        var fighter = GameWorld.FighterOf(tower);
        var unit = IconBars.Follows(tower, fighter, fighter >= 0 && GameWorld.UnitObject(fighter) != null);
        if (!GameWorld.UnitSlot(unit)) { return null; }
        var p = Snapshot.UnitProperties[unit];
        var time = Snapshot.RenderTime;
        var full = IconBars.Share(p.Mana.GetLife(time), p.Mana.GetMaxLife(time));
        var has = full != null && Progresses(GameWorld.TypeOf(unit));
        if (back.activeSelf != has) { back.SetActive(has); }
        if (mana.gameObject.activeSelf != has) { mana.gameObject.SetActive(has); }
        var scale = mana.localScale;
        var wide = Mathf.Max(0.0001f, width * System.Convert.ToSingle(full ?? 0.0));
        if (Mathf.Abs(scale.x - wide) > 0.0001f) { mana.localScale = new Vector3(wide, scale.y, scale.z); }
        return unit;
    }
}
