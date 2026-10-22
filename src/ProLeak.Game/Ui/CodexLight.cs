using System;
using System.Reflection;
using aag.Natives;
using UnityEngine;

namespace ProLeak.Game.Ui;

/// <summary>
/// The codex lights the unit it shows with a light of its own, which also lights the match. While
/// the page shows the match through the menus (ui/gamemenu.js), that light stays off: ProLeak
/// turns it off when the page says so and each time the codex shows another unit, where the
/// codex turns it on again.
/// </summary>
internal static class CodexLight
{
    private static FieldInfo? _light;
    private static bool _attached;
    private static bool _through;
    private static Action<string> _warn = _ => { };

    /// <summary>Once the game has bound its UI; warns once when the codex has changed.</summary>
    public static void Attach(Action<string> warn)
    {
        if (_attached) { return; }
        _attached = true;
        _warn = warn;
        _light = GameSurface.Field("ui.codex.light");
        var shown = GameSurface.Type("ui.codex.preview-refreshed") is { } codex
            ? ProLeak.Core.Drift.Surface.Event(codex, "ui.codex.preview-refreshed") : null;
        if (_light == null || shown == null)
        {
            _light = null;
            warn("ui: the game's codex has changed; its light shows on the match behind the menus");
            return;
        }
        SimpleEvent keep = Keep;
        shown.AddEventHandler(null, keep);
    }

    /// <summary>The page shows the match through the menus, or stops.</summary>
    public static void Through(bool on)
    {
        _through = on;
        Keep();
    }

    private static void Keep()
    {
        if (!_through || _light == null) { return; }
        try
        {
            if (_light.GetValue(null) is Light light && light != null && light.gameObject.activeSelf)
            {
                light.gameObject.SetActive(false);
            }
        }
        catch (Exception e)
        {
            _light = null;
            _warn("ui: the codex light could not be kept off the match: " + e.Message);
        }
    }
}
