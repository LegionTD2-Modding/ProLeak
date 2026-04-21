using System.Collections.Generic;
using System.Linq;
using Assets.Api;
using aag.Natives;
using aag.Natives.Api;

namespace ProLeak.Game.Ui;

/// <summary>
/// During each fight of a watched game, crossed swords at both sides of every lane, in the colour of
/// the player sending to it, where the game marks the lane its own player sends to (GridOverlay's
/// enemy lane glow). Main thread.
/// </summary>
internal static class GroundSwords
{
    private const string Owner = "swords";
    private const float Size = 1.6f;
    private const string Fight = "day";

    public static void End() => GroundOverlay.Set(Owner, new List<object?>());

    // White chevrons either side of a sender's name card, or on the floor of their cave while none lies there.
    public static void Tick()
    {
        var items = new List<object?>();
        if (HudApi.HudTheme == Fight)
        {
            var playing = PlayerApi.GetPlayingPlayers().ToList();
            foreach (var attacker in playing)
            {
                var defender = WatchHud.Defender(attacker);
                if (!playing.Contains(defender)) { continue; }
                var lane = SquareApi.GetRegion("Lane" + defender).Area;
                if (lane.Width <= 0f) { continue; }
                var data = new Dictionary<string, object?> { ["color"] = "#" + Snapshot.PlayerProperties[attacker].Color.Hex };
                items.Add(GroundOverlay.At("swords", lane.TopLeft.x, lane.Center.z, Size, Size, data));
                items.Add(GroundOverlay.At("swords", lane.TopRight.x, lane.Center.z, Size, Size, data));
            }
        }
        GroundOverlay.Set(Owner, items);
    }
}
