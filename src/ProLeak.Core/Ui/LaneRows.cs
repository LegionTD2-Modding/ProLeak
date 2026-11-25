using System.Collections.Generic;

namespace ProLeak.Core.Ui;

/// <summary>
/// The rows laid on the ground at either end of each lane while a game is watched: the name cards
/// past the lane's top and the sends under its foot, each <see cref="Gap"/> from the lane (the
/// game's guild emblem under the foot is hidden while watching, which leaves the room). Past the
/// cards of a pair building together lies what the pair receives.
/// </summary>
public static class LaneRows
{
    /// <summary>Between a lane and the row at either end, in map units.</summary>
    public const float Gap = 0.4f;

    /// <summary>A name card's size: a player's own lane, and each of a pair building together.</summary>
    public const float CardWidth = 5.1f;
    public const float PairCardWidth = 3.8f;
    public const float CardDepth = 1.9f;

    /// <summary>How deep the row of a lane's sends is.</summary>
    public const float SendsDepth = 1.25f;

    /// <summary>The cards' row past a lane's top (<paramref name="laneTop"/>, toward the caves).</summary>
    public static (float Near, float Far) Cards(float laneTop) => (laneTop + Gap, laneTop + Gap + CardDepth);

    /// <summary>The sends' row under a lane's foot (<paramref name="laneFoot"/>, toward the king).</summary>
    public static (float Near, float Far) Sends(float laneFoot) => (laneFoot - Gap - SendsDepth, laneFoot - Gap);

    /// <summary>The row of what a lane receives, past its cards' row (<see cref="Cards"/>).</summary>
    public static (float Near, float Far) Received(float laneTop)
    {
        var cards = Cards(laneTop).Far;
        return (cards + Gap, cards + Gap + SendsDepth);
    }

    /// <summary>
    /// Icons of several players as one row: the icons of one image, queued or not, add up their
    /// amounts, in the order each first comes. An icon is a map of <c>image</c>, <c>amount</c> and
    /// <c>queued</c>; anything else is left out.
    /// </summary>
    public static List<object?> Merge(IEnumerable<object?> icons)
    {
        var order = new List<(string Image, bool Queued)>();
        var amounts = new Dictionary<(string Image, bool Queued), int>();
        foreach (var icon in icons)
        {
            if (icon is not IDictionary<string, object?> i || i.TryGetValue("image", out var image) is false || image is not string name) { continue; }
            var key = (name, i.TryGetValue("queued", out var queued) && queued is true);
            var amount = i.TryGetValue("amount", out var a) && a is int n ? n : 0;
            if (amounts.TryGetValue(key, out var sum)) { amounts[key] = sum + amount; }
            else
            {
                order.Add(key);
                amounts[key] = amount;
            }
        }
        var merged = new List<object?>();
        foreach (var key in order)
        {
            merged.Add(new Dictionary<string, object?> { ["image"] = key.Image, ["amount"] = amounts[key], ["queued"] = key.Queued });
        }
        return merged;
    }
}
