using System.Collections.Generic;

namespace ProLeak.Game.Ui;

/// <summary>
/// The fighters each player of the team a recording never saw build sets out for each wave, from
/// the recording's end screen: in a replay's build phase Tab shows them on that team's lanes before
/// the wave starts, as the recorded team's are shown as they are placed. Main thread.
/// </summary>
internal static class PlannedBuilds
{
    private static IReadOnlyDictionary<(int Wave, int Player), IReadOnlyList<(float X, float Y, string Type)>> _plans =
        new Dictionary<(int, int), IReadOnlyList<(float, float, string)>>();

    /// <summary>A replay's plans: each fighter at its place in its lane (map units from the lane's bottom-left corner).</summary>
    public static void Set(IReadOnlyDictionary<(int Wave, int Player), IReadOnlyList<(float X, float Y, string Type)>> plans) => _plans = plans;

    public static void Clear() => _plans = new Dictionary<(int, int), IReadOnlyList<(float, float, string)>>();

    /// <summary>The player's fighters for the wave, or null when the replay does not hold them (or the player's team was seen).</summary>
    public static IReadOnlyList<(float X, float Y, string Type)>? For(ushort player, int wave) =>
        _plans.TryGetValue((wave, player), out var plan) ? plan : null;
}
