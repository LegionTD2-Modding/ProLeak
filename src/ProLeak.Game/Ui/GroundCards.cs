using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Assets.Api;
using Assets.Features.Hud;
using ProLeak.Core.Ui;
using ProLeak.Core.World;
using UnityEngine;
using aag.Natives;
using aag.Natives.Api;
using aag.Natives.Lib.Properties;
using aag.Natives.Lib.ViewObjects;

namespace ProLeak.Game.Ui;

/// <summary>
/// Past the top of each lane while a game is watched (<see cref="LaneRows"/>), on the ground, the
/// name card the loading screen showed of the player building there (both of a pair building
/// together, side by side; <see cref="LaneCards"/>), laid on the map (<see cref="GroundOverlay"/>). As
/// <see cref="HoverLanes.Card"/> has it: whole and bordered in the player's colour when picked out,
/// faint and plain otherwise, and with the mouse on a name, only the cards of that player and of
/// the two lanes tied to theirs. Main thread.
/// </summary>
internal static class GroundCards
{
    /// <summary>The cards' owner in <see cref="GroundOverlay"/>.</summary>
    public const string Owner = "cards";
    // A card's size on the ground, this far past the lane's top, in map units.
    private const float Width = 6f;
    private const float PairWidth = 4.5f;
    private const float Depth = 2.25f;
    private const float PastTop = 1.5f;
    // How often the cards follow who builds where.
    private const float FollowSeconds = 1f;

    private static readonly FieldInfo? Stickers = GameSurface.Field("watch.loading-stickers");
    private static float _next;
    // Each player's card laid on its box, picked out and not.
    private static readonly List<(ushort Player, Dictionary<string, object?> Faint, Dictionary<string, object?> Picked, GroundBox Box)> Laid = new();

    public static void End()
    {
        _next = 0f;
        Laid.Clear();
        GroundOverlay.Set(Owner, new List<object?>());
    }

    /// <summary>Each frame while watching: each card as it shows now; each second they follow who builds where.</summary>
    public static void Tick()
    {
        if (Time.unscaledTime >= _next)
        {
            _next = Time.unscaledTime + FollowSeconds;
            Lay();
        }
        GroundOverlay.Set(Owner, Laid.Select(c => (c, Show(c.Player))).Where(s => s.Item2 != CardShow.Hidden)
            .Select(s => s.Item2 == CardShow.Picked ? s.c.Picked : s.c.Faint).ToList());
    }

    /// <summary>Where the cards shown lie.</summary>
    public static IReadOnlyList<GroundBox> Shown() => Laid.Where(c => Show(c.Player) != CardShow.Hidden).Select(c => c.Box).ToList();

    /// <summary>Where <paramref name="player"/>'s card lies, or null when none is laid.</summary>
    public static GroundBox? BoxOf(int player)
    {
        foreach (var c in Laid)
        {
            if (c.Player == player) { return c.Box; }
        }
        return null;
    }

    private static CardShow Show(ushort player) =>
        HoverLanes.Card(player, WatchHud.MouseOn, WatchHud.EveryLaneAsked, p => WatchHud.Defender(System.Convert.ToUInt16(p)));

    // Where each player's card lies, by who builds on which lane.
    private static void Lay()
    {
        var stickers = Stickers?.GetValue(null) as LoadingStickerProperties[];
        Laid.Clear();
        foreach (var kv in LaneCards.Of(PlayerApi.GetPlayingPlayers(), Partner, BuiltOn).OrderBy(kv => kv.Key))
        {
            var lane = SquareApi.GetRegion("Lane" + kv.Key).Area;
            if (lane.Width <= 0f) { continue; }
            var width = kv.Value.Count > 1 ? PairWidth : Width;
            var left = lane.Center.x - width * kv.Value.Count / 2f;
            var near = lane.TopRight.z + PastTop;
            for (var i = 0; i < kv.Value.Count; i++)
            {
                var x = left + i * width;
                var box = new GroundBox(x, near, x + width, near + Depth);
                var card = Card(kv.Value[i], stickers);
                Laid.Add((kv.Value[i], Looked(card, box, picked: false), Looked(card, box, picked: true), box));
            }
        }
    }

    // A card laid on its box, whole and bordered picked out, else faint and plain.
    private static Dictionary<string, object?> Looked(Dictionary<string, object?> card, GroundBox box, bool picked)
    {
        var (opacity, bordered) = picked ? (1f, true) : (HoverLanes.FaintCard, false);
        return GroundOverlay.Item("card", box.Left, box.Near, box.Right, box.Far, new Dictionary<string, object?>(card) { ["bordered"] = bordered }, opacity);
    }

    /// <summary>The card the loading screen showed of a player, or null when it never drew one.</summary>
    internal static LoadingStickerProperties? Sticker(ushort player) =>
        Stickers?.GetValue(null) is LoadingStickerProperties[] stickers && player < stickers.Length ? stickers[player] : null;

    private static ushort? Partner(ushort player) =>
        Snapshot.PlayerProperties[player].IsDualBuilding.Get() && player < PlayerProperties.CrossPartner.Length ? PlayerProperties.CrossPartner[player] : null;

    private static bool BuiltOn(ushort lane, ushort a, ushort b) => SpectatorOverview.BuiltOn(SquareApi.GetRegion("Lane" + lane).Area, a, b);

    // A player's card as the loading screen had it; the name without the game's markup, the player's own colour.
    private static Dictionary<string, object?> Card(ushort player, LoadingStickerProperties[]? stickers)
    {
        var s = stickers != null && player < stickers.Length ? stickers[player] : null;
        return new Dictionary<string, object?>
        {
            ["name"] = StyledName.Plain(string.IsNullOrEmpty(s?.name) ? Scoreboard.GetName(player) : s!.name),
            ["tagline"] = StyledName.Plain(s?.tagline), ["image"] = s?.image ?? Snapshot.PlayerProperties[player].Image.Get(),
            ["countryCode"] = s?.countryCode ?? "", ["rating"] = s?.rating ?? 0, ["avatarStacks"] = s?.avatarStacks ?? 0,
            ["guild"] = StyledName.Plain(s?.guild),
            ["color"] = "#" + Snapshot.PlayerProperties[player].Color.Hex,
        };
    }
}
