using System;
using System.Collections.Generic;
using System.Globalization;
using aag.Natives;
using aag.Natives.Api;
using aag.Natives.Lib.ViewObjects;
using aag.Natives.Lib.Misc;
using Assets.Api;

namespace ProLeak.Game.Ui;

/// <summary>
/// A game mode's change of legion during a local game. The server reports its price
/// (core/legion_change), and the town's Reroll button becomes Change legion at that price. A click
/// is answered with the legion menu (core/pick_legion). The game leaves that menu itself once a
/// legion is picked, except for the Mastermind, whose playstyle window it waits for. A Mastermind
/// without playstyles has none, so the server says when the pick is done (core/legion_picked).
/// </summary>
internal static class LegionChange
{
    private const string Research = "reroll_research_id";
    private const string Town = "town_unit_id";
    private const string Icon = "Icons/Mulligan.png";
    private const string Title = "Change legion";
    private const string Tooltip = "Opens the legion menu. The gold is taken when you pick another legion. "
        + "Picking Mastermind again draws 6 new fighters. Placed fighters stay on the field.";
    private const string PregameView = "pregame";
    private const string GameView = "game";

    // The button's fields before the change, by module, entity and field.
    private static readonly List<(string Module, string Entity, string Field, string Value)> Before = new();
    private static int _gold = -1;
    private static bool _buttonDue;
    private static string _viewDue = "";

    /// <summary>The server's price for a change of legion (JSON <c>{"gold":50}</c>).</summary>
    public static void Told(string data)
    {
        object? tree;
        try { tree = ProLeak.Core.Text.JsonTree.Parse(data); }
        catch (ArgumentException) { return; }
        if (tree is not IReadOnlyDictionary<string, object?> map || !map.TryGetValue("gold", out var gold)
            || !int.TryParse(gold as string, NumberStyles.None, CultureInfo.InvariantCulture, out var price))
        {
            return;
        }
        _gold = price;
        _buttonDue = true;
    }

    /// <summary>The server asks the player for a legion.</summary>
    public static void Pick() => _viewDue = PregameView;

    /// <summary>The player's pick is done: the game shows again if the legion menu still covers it.</summary>
    public static void Picked() => _viewDue = GameView;

    /// <summary>The game was left: the town's button is the game's own again.</summary>
    public static void Forget()
    {
        _gold = -1;
        _buttonDue = false;
        _viewDue = "";
        if (Before.Count == 0) { return; }
        foreach (var (module, entity, field, value) in Before) { MapApi.SetPlayerOverrideString(0, module, entity, field, value); }
        Before.Clear();
        HudApi.ForceRefreshSpecificUnitTooltipCache(Town, alsoClearActions: true);
    }

    /// <summary>Main thread, each frame: what the server asked for since the last one.</summary>
    public static void Tick()
    {
        if (_buttonDue)
        {
            _buttonDue = false;
            Button();
        }
        if (_viewDue.Length == 0) { return; }
        var view = _viewDue;
        _viewDue = "";
        if (HudApi.CurrentView == view || (view == GameView && HudApi.CurrentView != PregameView)) { return; }
        HudApi.LoadView(view);
    }

    private static void Button()
    {
        Set("researches", Research, "iconpath", Icon);
        Set("researches", Research, "goldcost", _gold.ToString(CultureInfo.InvariantCulture));
        string description = MapApi.Get("researches", Research, "description");
        if (!string.IsNullOrEmpty(description))
        {
            // The button's text in the player's language, and the English one it falls back to.
            foreach (var language in new[] { Localization.Language, SupportedLanguageType.english })
            {
                Set("descriptions", description, LocalizedStringProperties.GetProperNameField(language), Title);
                Set("descriptions", description, LocalizedStringProperties.GetDescriptionTextField(language), Tooltip);
            }
        }
        HudApi.ForceRefreshSpecificUnitTooltipCache(Town, alsoClearActions: true);
        HudApi.RefreshHudSource(HudSection.Glovebox);
    }

    private static void Set(string module, string entity, string field, string value)
    {
        if (!Before.Exists(b => b.Module == module && b.Entity == entity && b.Field == field))
        {
            string before = MapApi.Get(module, entity, field);
            Before.Add((module, entity, field, before));
        }
        MapApi.SetPlayerOverrideString(0, module, entity, field, value);
    }
}
