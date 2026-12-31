using System;
using System.Collections.Generic;
using System.Linq;
using aag.Natives;
using aag.Natives.Api;
using aag.Natives.Lib.Misc;
using aag.Natives.Lib.Networking.Common;
using aag.Natives.Lib.Networking.Messages;
using Assets.Api;
using Assets.Features.Hud;
using ProLeak.Core.Ui;
using UnityEngine;

namespace ProLeak.Game.Ui;

/// <summary>
/// In debug mode, a right click on a fighter of the bottom bar opens every fighter, those on it
/// greyed out (ui/barpicker.js), and a click on another puts it in that place (<see cref="BarSwap"/>). A right click
/// on anything else there stays the game's ping. Main thread.
/// </summary>
internal static class BarPicker
{
    private const string Id = "core/bar";

    private static readonly BarSwap Swap = new();
    // The page shows the list.
    private static bool _open;
    // The server's answer, loaded back on the next frame.
    private static string? _saved;

    /// <summary>A message for the game's page (JSON).</summary>
    public static event Action<string>? ToUi;

    /// <summary>A right click on place <paramref name="place"/> of the bar: the page hears the fighters to show, or none when the click is the game's.</summary>
    public static void Open(int place)
    {
        var bar = Bar();
        if (bar == null || place < 1 || place > bar.Count)
        {
            Send("bar.units", place);
            return;
        }
        if (!WaveTimer.IsActive)
        {
            Tell("must_be_used_during_build_phase");
            return;
        }
        var player = ClientApi.GetLocalPlayer();
        var units = new List<object?>();
        var tiers = MapApi.GetBuildableTypes(returnClone: true);
        // The legions in the game's order, the fighters only the Mastermind has last.
        var legions = tiers.SelectMany(t => t).Select(LegionOf).Distinct().Select<string, object?>(legion =>
        {
            string name = MapApi.Get("legions", legion, "name");
            string icon = MapApi.Get("legions", legion, "iconpath");
            return new Dictionary<string, object?> { ["legion"] = legion, ["name"] = name, ["image"] = icon };
        }).ToList();
        for (var tier = 0; tier < tiers.Length; tier++)
        {
            foreach (var type in tiers[tier])
            {
                string icon = MapApi.Get(player, "units", type, "iconpath");
                string role = MapApi.Get("units", type, "inforole");
                units.Add(new Dictionary<string, object?>
                {
                    ["unit"] = type, ["row"] = tier, ["legion"] = LegionOf(type), ["image"] = icon, ["role"] = role == "role_none" ? "" : role,
                    ["taken"] = bar.Contains(type),
                });
            }
        }
        _open = true;
        Send("bar.units", place, ("units", units), ("legions", legions));
    }

    /// <summary>The mouse is on fighter <paramref name="type"/> of the list: the page hears the texts of the tooltip the bar would show for it.</summary>
    public static void Tip(int place, string type)
    {
        if (Bar() is not { } bar || place < 1 || place > bar.Count || !Pool().Contains(type)) { return; }
        // Without the texts of the waves to come, which the bar prepares for its own fighters.
        var p = HudActions.HudActionProperties.CreateFromUnit(place, place, type, Localization.Fetch("deploy") + " ",
            HudApi.GetWaveNumber(), HudApi.GetNextWaveNumber(), skipCacheOthers: true);
        Send("bar.tip", place, ("unit", type), ("header", p.header), ("subheader", p.subheader), ("description", p.description),
            ("long_description", p.longDescription));
    }

    /// <summary>Fighter <paramref name="type"/> of the list is clicked for place <paramref name="place"/>.</summary>
    public static void Pick(int place, string type)
    {
        _open = false;
        if (Bar() is not { } bar) { return; }
        if (!WaveTimer.IsActive)
        {
            Tell("must_be_used_during_build_phase");
            return;
        }
        if (Swap.Ask(place, type, bar, Pool())) { HudApi.SendInGameChatMessage(BarSwap.Save); }
    }

    /// <summary>A message from the server: whether it is the build asked for here, which the game must not see.</summary>
    public static bool Takes(GenericMessage message)
    {
        if (!Swap.Waiting || message is not SavedTowerBuildMessage saved) { return false; }
        _saved = saved.serializedBuild ?? "";
        return true;
    }

    /// <summary>Each frame: a build answered goes back with the new bar, and a click on the game or a fight closes the list.</summary>
    public static void Tick()
    {
        if (_saved is { } saved)
        {
            _saved = null;
            var build = Swap.Answered(saved);
            if (build == null) { Say("ProLeak could not read the saved build, so the fighter bar stays as it is."); }
            else if (!WaveTimer.IsActive) { Tell("must_be_used_during_build_phase"); }
            else
            {
                // The server says the wave it loads, which stays the same.
                SandboxRefunds.Quiet("Set wave to ");
                NetworkApi.SendMessage(new LoadSavedTowerBuildMessage { serializedBuild = build });
            }
        }
        else if (Swap.Waiting && Swap.Wait(Time.unscaledDeltaTime, Snapshot.RefreshRate <= 0f))
        {
            Say("The server did not answer, so the fighter bar stays as it is.");
        }
        if (!_open) { return; }
        var clicked = Input.GetMouseButtonDown(0) || Input.GetMouseButtonDown(1);
        if (WaveTimer.IsActive && WatchHud.DebugShown && !(clicked && !OverHud)) { return; }
        _open = false;
        Send("bar.close", 0);
    }

    /// <summary>The game was left.</summary>
    public static void Forget()
    {
        Swap.Forget();
        _saved = null;
        _open = false;
    }

    // True when the property cannot be read, so that a click never closes the list by mistake.
    private static bool OverHud => MouseAim.OverHud;

    private static string LegionOf(string type) => MapApi.Get("units", type, "legion");

    private static List<string> Pool() => MapApi.GetBuildableTypesCombined(returnClone: true);

    // The fighters on the player's bar, or null when it shows something else (a selected fighter's
    // upgrades) or the player may not change it.
    private static List<string>? Bar()
    {
        if (!WatchHud.DebugShown || ClientApi.IsSpectator()) { return null; }
        var unit = HudApi.GetHudSourceUnit(HudSection.Dashboard);
        if (!ValidationApi.UnitExists(unit) || Snapshot.UnitProperties[unit].Owner.Get() != ClientApi.GetLocalPlayer()) { return null; }
        var bar = Snapshot.UnitProperties[unit].BuildingsBuilt.Get(Snapshot.RenderTime).Where(t => !string.IsNullOrEmpty(t)).ToList();
        return bar.Count >= 1 && bar.Count <= BarSwap.Places ? bar : null;
    }

    // One of the game's own texts.
    private static void Tell(string key) => Say(Localization.Fetch(key));

    private static void Say(string text) => HudApi.WriteGameChatOutput("|c(ffff33):" + text + "|r");

    private static void Send(string op, int place, params (string Key, object? Value)[] fields)
    {
        var message = new Dictionary<string, object?> { ["op"] = op, ["id"] = Id, ["place"] = place };
        foreach (var (key, value) in fields) { message[key] = value; }
        ToUi?.Invoke(ProLeak.Core.Text.Json.Write(message));
    }
}
