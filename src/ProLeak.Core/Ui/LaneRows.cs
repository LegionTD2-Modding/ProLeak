namespace ProLeak.Core.Ui;

/// <summary>
/// The rows laid on the ground at either end of each lane while a game is watched: the name cards
/// past the lane's top and the sends under its foot, each <see cref="Gap"/> from the lane (the
/// game's guild emblem under the foot is hidden while watching, which leaves the room).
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
}
