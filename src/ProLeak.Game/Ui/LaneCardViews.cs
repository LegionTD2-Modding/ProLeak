using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Assets.Api;
using Assets.Features.Hud;
using Coherent.UIGT;
using ProLeak.Core.World;
using UnityEngine;
using aag.Natives;
using aag.Natives.Api;
using aag.Natives.Lib.Primitives;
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
internal static class LaneCardViews
{
    private const string Page = "proleak/lanecard.html";
    // A card's size on the ground, this far past the lane's top, in map units.
    private const float BelowFoot = 2.5f;
    // How often the cards follow who builds where.
    private const float FollowSeconds = 1f;

    private static readonly FieldInfo? Stickers = GameSurface.Field("watch.loading-stickers");
    private static readonly Dictionary<ushort, (GroundView View, string Shown)> Views = new();
    private static float _next;

    public static void End()
    {
        foreach (var v in Views.Values) { v.View.Destroy(); }
        Views.Clear();
        _next = 0f;
    }

    /// <summary>Each frame while watching: each card as it shows now; each second they follow who builds where.</summary>
    public static void Tick()
    {
        foreach (var v in Views.Values) { v.View.Tick(); }
        if (Time.unscaledTime < _next) { return; }
        _next = Time.unscaledTime + FollowSeconds;
        var stickers = Stickers?.GetValue(null) as LoadingStickerProperties[];
        var lanes = LaneCards.Of(PlayerApi.GetPlayingPlayers(), Partner, BuiltOn);
        foreach (var gone in Views.Keys.Where(k => !lanes.ContainsKey(k)).ToList())
        {
            Views[gone].View.Destroy();
            Views.Remove(gone);
        }
        foreach (var kv in lanes)
        {
            var json = ProLeak.Core.Text.Json.Write(kv.Value.Select<ushort, object?>(p => Card(p, stickers)).ToList());
            if (Views.TryGetValue(kv.Key, out var had) && had.Shown == json && !had.View.Gone)
            {
                had.View.Place(Foot(kv.Key));
                continue;
            }
            var view = had.View is { Gone: false } ? had.View : GroundView.Create("ProLeak Lane Card", Page);
            if (view == null) { continue; }
            view.Place(Foot(kv.Key));
            view.Say(v => v.TriggerEvent("proleakCards", json));
            Views[kv.Key] = (view, json);
        }
    }

    private static Vector3 Foot(ushort lane)
    {
        var area = SquareApi.GetRegion("Lane" + lane).Area;
        return EnvironmentApi.GetRenderPosition(new Point(area.Center.x, area.BottomLeft.z - BelowFoot));
    }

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
            ["countryCode"] = s?.countryCode ?? "", ["rating"] = s?.rating ?? 0, ["lastSeasonRating"] = s?.lastSeasonRating ?? 0,
            ["avatarStacks"] = s?.avatarStacks ?? 0, ["showRanks"] = s?.showRanks ?? false, ["guild"] = StyledName.Plain(s?.guild),
            ["color"] = "#" + Snapshot.PlayerProperties[player].Color.Hex,
        };
    }
}
