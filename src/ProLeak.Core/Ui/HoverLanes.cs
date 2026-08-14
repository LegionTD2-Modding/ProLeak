using System;
using System.Collections.Generic;
using System.Linq;
using ProLeak.Core.World;

namespace ProLeak.Core.Ui;

/// <summary>
/// The lanes marked while the mouse rests on one player's name: the lane the player sends to
/// glows (the game's enemy lane glow along its walls, and its crossed swords over the cave), white
/// crossed swords either side of its name card, and white chevrons either side of the name card of
/// each other player sending to the player (<see cref="BesideCard"/>). While no one, or every
/// player, is asked for, no lane is marked. The marks show in the overview only; the standard view shows what the
/// recording holds instead (the recorded player's own glow and swords), which the overview never
/// shows.
/// </summary>
public static class HoverLanes
{
    /// <summary>
    /// The lane that glows (or null) and the lanes that show chevrons, for <paramref name="hovered"/>
    /// (0 for none) among the players <paramref name="playing"/>, each sending to
    /// <paramref name="defender"/>'s lane, in the overview or not (<paramref name="overview"/>).
    /// </summary>
    public static (int? Glow, IReadOnlyList<int> Senders) Of(int hovered, IReadOnlyCollection<int> playing, Func<int, int> defender, bool overview)
    {
        if (!overview || !playing.Contains(hovered)) { return (null, Array.Empty<int>()); }
        var target = defender(hovered);
        int? glow = target != hovered && playing.Contains(target) ? target : null;
        // The player sent to who also sends back (one player a team) shows the swords alone.
        return (glow, playing.Where(p => p != hovered && p != glow && defender(p) == hovered).OrderBy(p => p).ToList());
    }

    /// <summary>How far past the map's lanes the night reaches on every side, in map units: out of any view.</summary>
    public const float Everywhere = 300f;

    /// <summary>
    /// The night over <paramref name="ground"/> with the <paramref name="lit"/> boxes left out (the
    /// lanes in the day, the name cards shown), as boxes that neither overlap one another nor the lit
    /// ones: the bands across the ground between the lit boxes' edges, each joined to its neighbours
    /// left and right, then to the band above when it spans the same ground.
    /// </summary>
    public static IReadOnlyList<GroundBox> Night(GroundBox ground, IReadOnlyList<GroundBox> lit)
    {
        var holes = lit.Select(h => new GroundBox(Math.Max(h.Left, ground.Left), Math.Max(h.Near, ground.Near), Math.Min(h.Right, ground.Right), Math.Min(h.Far, ground.Far)))
            .Where(h => h.Right > h.Left && h.Far > h.Near).ToList();
        var xs = Cuts(ground.Left, ground.Right, holes.SelectMany(h => new[] { h.Left, h.Right }));
        var zs = Cuts(ground.Near, ground.Far, holes.SelectMany(h => new[] { h.Near, h.Far }));
        var shades = new List<GroundBox>();
        var above = new List<GroundBox>();
        for (var j = 0; j + 1 < zs.Count; j++)
        {
            float near = zs[j], far = zs[j + 1];
            var band = new List<GroundBox>();
            float? start = null;
            for (var i = 0; i + 1 < xs.Count; i++)
            {
                float x = (xs[i] + xs[i + 1]) / 2f, z = (near + far) / 2f;
                var dark = !holes.Any(h => x > h.Left && x < h.Right && z > h.Near && z < h.Far);
                if (dark && start == null) { start = xs[i]; }
                if (!dark && start is { } from) { band.Add(new GroundBox(from, near, xs[i], far)); start = null; }
            }
            if (start is { } rest) { band.Add(new GroundBox(rest, near, xs[xs.Count - 1], far)); }
            var next = new List<GroundBox>();
            foreach (var box in band)
            {
                var under = above.FindIndex(u => u.Left == box.Left && u.Right == box.Right);
                if (under >= 0) { next.Add(new GroundBox(box.Left, above[under].Near, box.Right, far)); above.RemoveAt(under); }
                else { next.Add(box); }
            }
            shades.AddRange(above);
            above = next;
        }
        shades.AddRange(above);
        return shades;
    }

    // The edges inside [from, to], with both ends, in order.
    private static List<float> Cuts(float from, float to, IEnumerable<float> edges) =>
        edges.Where(e => e > from && e < to).Concat(new[] { from, to }).Distinct().OrderBy(e => e).ToList();

    /// <summary>
    /// The pane showing <paramref name="hovered"/>'s king in place of their lane (their pair has
    /// finished the wave), which the night leaves alone, or null while their lane shows.
    /// </summary>
    public static ScreenArea? DayPane(int hovered, IEnumerable<(ScreenArea Area, IReadOnlyCollection<int> Players, bool King)> panes)
    {
        foreach (var pane in panes)
        {
            if (pane.King && pane.Players.Contains(hovered)) { return pane.Area; }
        }
        return null;
    }

    /// <summary>A name card shown for a player not picked out, this faint.</summary>
    public const float FaintCard = 0.4f;

    /// <summary>
    /// How <paramref name="player"/>'s name card shows. With the mouse on a name
    /// (<paramref name="mouseOn"/>, 0 for none): that player's picked out, the cards of the player
    /// they send to and of each player sending to them faint, every other card hidden. With the
    /// mouse on none: every card picked out while every lane is asked for
    /// (<paramref name="everyLane"/>: Tab, or autotab), else every card faint.
    /// </summary>
    public static CardShow Card(int player, int mouseOn, bool everyLane, Func<int, int> defender)
    {
        if (mouseOn > 0)
        {
            if (player == mouseOn) { return CardShow.Picked; }
            return defender(mouseOn) == player || defender(player) == mouseOn ? CardShow.Faint : CardShow.Hidden;
        }
        return everyLane ? CardShow.Picked : CardShow.Faint;
    }

    /// <summary>The side of a mark beside a name card (chevrons, crossed swords), in map units.</summary>
    public const float MarkSide = 1.3f;

    /// <summary>
    /// Where the two marks of <see cref="MarkSide"/> lie beside a name card lying on
    /// <paramref name="card"/>: one to its left, one to its right, each centred on the card's
    /// depth; a side where it would lie over one of the <paramref name="others"/> cards shown has none.
    /// </summary>
    public static IReadOnlyList<GroundBox> BesideCard(GroundBox card, IReadOnlyList<GroundBox> others)
    {
        var z = (card.Near + card.Far) / 2f;
        var sides = new[]
        {
            new GroundBox(card.Left - MarkGap - MarkSide, z - MarkSide / 2f, card.Left - MarkGap, z + MarkSide / 2f),
            new GroundBox(card.Right + MarkGap, z - MarkSide / 2f, card.Right + MarkGap + MarkSide, z + MarkSide / 2f),
        };
        return sides.Where(m => !others.Any(o => o.Left < m.Right && m.Left < o.Right && o.Near < m.Far && m.Near < o.Far)).ToList();
    }

    // Between a card and a mark beside it, in map units.
    private const float MarkGap = 0.15f;

    /// <summary>How long the lane of the player under the mouse takes to breathe in and out, in seconds.</summary>
    public const double BreathSeconds = 2.4;

    /// <summary>The faintest the lane of the player under the mouse gets as it breathes, of its whole strength.</summary>
    public const float LeastBreath = 0.45f;

    /// <summary>
    /// The strength of the lane of the player under the mouse, <paramref name="seconds"/> after the
    /// mouse came on their name: whole at once, then easing down to <see cref="LeastBreath"/> and back
    /// up, every <see cref="BreathSeconds"/>.
    /// </summary>
    public static float Breath(double seconds)
    {
        var wave = 0.5 + 0.5 * Math.Cos(2.0 * Math.PI * Math.Max(0.0, seconds) / BreathSeconds);
        return Convert.ToSingle(LeastBreath + (1.0 - LeastBreath) * wave);
    }

    /// <summary>Whether the recorded player's own lane glow and swords show: in the standard view only.</summary>
    public static bool RecordedShown(bool overview) => !overview;
}

/// <summary>How a name card shows (<see cref="HoverLanes.Card"/>).</summary>
public enum CardShow
{
    Hidden,
    Faint,
    Picked,
}

/// <summary>A box on the map's ground: x from Left to Right, z from Near to Far (the caves' side).</summary>
public readonly struct GroundBox
{
    public GroundBox(float left, float near, float right, float far)
    {
        Left = left;
        Near = near;
        Right = right;
        Far = far;
    }

    public float Left { get; }
    public float Near { get; }
    public float Right { get; }
    public float Far { get; }
}
