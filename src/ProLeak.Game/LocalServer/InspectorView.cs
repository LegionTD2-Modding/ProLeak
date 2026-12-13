using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Assets.Api;
using Assets.Features.Dev;
using Assets.States.Components;
using ProLeak.Core.Ui;
using UnityEngine;
using UnityEngine.UI;
using aag.Natives.Lib.Primitives;

namespace ProLeak.Game.LocalServer;

/// <summary>
/// The game's steering inspector (SyncInspector), which a local game shows on -inspector. The
/// shipped game registers the inspector's pins, lines, facing arrows and properties
/// (PropertyInspector) but never moves the pins, fills its two panels or draws a line. As it shows,
/// its Property Inspector and Legend panels open (the game's own debug view for them, which the
/// backquote key otherwise reaches only on its third press), and they close as it hides. While it
/// shows, each frame puts every pin where it points (the pin's own Render, lifted onto the ground),
/// writes the two panels while they are open, and lays each line and arrow on the ground as a strip.
/// The game clears its lists on hide and leaves the pins standing: a pin no list holds is removed.
/// Main thread.
/// </summary>
internal static class InspectorView
{
    private const float LineWidth = 0.08f;
    private const string PanelTitle = "Property Inspector";
    private const string LegendTitle = "Legend";

    private static readonly PropertyInfo? Enabled = GameSurface.Property("local-server.inspector.enabled");
    private static readonly FieldInfo? Properties = GameSurface.Field("local-server.inspector.properties");
    private static readonly FieldInfo? Positions = GameSurface.Field("local-server.inspector.positions");
    private static readonly FieldInfo? Lines = GameSurface.Field("local-server.inspector.lines");
    private static readonly FieldInfo? Arrows = GameSurface.Field("local-server.inspector.arrows");
    private static readonly FieldInfo? PropertyName = GameSurface.Field("local-server.inspector.property-name");
    private static readonly FieldInfo? PropertyValue = GameSurface.Field("local-server.inspector.property-value");
    private static readonly MethodInfo? Render = GameSurface.Method("local-server.inspector.position-render");
    private static readonly FieldInfo? PositionGet = GameSurface.Field("local-server.inspector.position-get");
    private static readonly FieldInfo? PositionColor = GameSurface.Field("local-server.inspector.position-color");
    private static readonly FieldInfo? Pin = GameSurface.Field("local-server.inspector.position-pin");
    private static readonly FieldInfo? LineGet = GameSurface.Field("local-server.inspector.line-get");
    private static readonly FieldInfo? LineColor = GameSurface.Field("local-server.inspector.line-color");
    private static readonly FieldInfo? ArrowRay = GameSurface.Field("local-server.inspector.arrow-ray");
    private static readonly FieldInfo? ArrowColor = GameSurface.Field("local-server.inspector.arrow-color");
    private static readonly FieldInfo? ArrowLength = GameSurface.Field("local-server.inspector.arrow-length");
    private static readonly FieldInfo? Views = GameSurface.Field("local-server.inspector.views");
    private static readonly FieldInfo? FrameTitle = GameSurface.Field("local-server.inspector.frame-title");

    private static bool Ready =>
        Enabled != null && Properties != null && Positions != null && Lines != null && Arrows != null && PropertyName != null
        && PropertyValue != null && Render != null && PositionGet != null && PositionColor != null && Pin != null && LineGet != null
        && LineColor != null && ArrowRay != null && ArrowColor != null && ArrowLength != null && Views != null && FrameTitle != null;

    private static readonly HashSet<GameObject> Pins = new();
    private static readonly Dictionary<string, GameObject> Strips = new(StringComparer.Ordinal);
    private static readonly InspectorPanels Panels = new();
    private static DebugFrame? _panel;
    private static DebugFrame? _legend;
    // The game's action that opens the two panels (its debug view for them).
    private static Action? _openPanels;

    /// <summary>Each frame of a local game: the inspector drawn while it shows. <paramref name="warn"/> hears what cannot be shown.</summary>
    public static void Tick(Action<string> warn)
    {
        if (!Ready) { return; }
        var change = Panels.Step(SyncInspector.Enabled);
        if (!SyncInspector.Enabled)
        {
            if (change == InspectorPanelChange.Close) { HidePanels(); }
            if (Pins.Count > 0 || Strips.Count > 0) { Clear(); }
            return;
        }
        FindPanels();
        if (change == InspectorPanelChange.Open)
        {
            if (_openPanels != null) { _openPanels(); }
            else { warn("the game's Property Inspector and Legend panels were not found"); }
        }
        var legend = new List<(string Name, string Hex)>();
        var held = new HashSet<GameObject>();
        foreach (var (name, position) in Entries(Positions!))
        {
            if (Pin!.GetValue(position) is not GameObject pin) { continue; }
            held.Add(pin);
            Pins.Add(pin);
            Place(pin, position);
            if (PositionColor!.GetValue(position) is Func<Rgb> color && Read(color) is { } rgb) { legend.Add((name, Hex(rgb))); }
        }
        foreach (var gone in Pins.Where(p => !held.Contains(p)).ToList())
        {
            Pins.Remove(gone);
            if (gone != null) { UnityEngine.Object.Destroy(gone); }
        }
        var laid = new HashSet<string>(StringComparer.Ordinal);
        foreach (var (name, line) in Entries(Lines!))
        {
            if (LineColor!.GetValue(line) is not Rgb color) { continue; }
            legend.Add((name, Hex(color)));
            var at = LineGet!.GetValue(line) is Func<Line> get ? Read(get) : null;
            Lay("line " + name, color, at is { } l && l != Line.Zero ? (l.Start, l.End) : null);
            laid.Add("line " + name);
        }
        foreach (var (name, arrow) in Entries(Arrows!))
        {
            if (ArrowColor!.GetValue(arrow) is not Rgb color || ArrowLength!.GetValue(arrow) is not float length) { continue; }
            legend.Add((name, Hex(color)));
            var at = ArrowRay!.GetValue(arrow) is Func<Arrow> ray ? Read(ray) : null;
            Lay("arrow " + name, color, at is { } a && a != Arrow.Zero ? (a.Point, a.GetEndpoint(length)) : null);
            laid.Add("arrow " + name);
        }
        foreach (var strip in Strips.Where(s => !laid.Contains(s.Key)).Select(s => s.Value)) { strip.SetActive(false); }
        if (_panel != null && _panel.IsActive())
        {
            _panel.SetText(InspectorText.Panel(Entries(Properties!).Select(p =>
                (PropertyName!.GetValue(p.Value) as string ?? p.Name, (PropertyValue!.GetValue(p.Value) is Func<string> value ? ReadText(value) : null) ?? "-"))));
        }
        if (_legend != null && _legend.IsActive()) { _legend.SetText(InspectorText.Legend(legend)); }
    }

    /// <summary>The local game ended: the inspector goes off, as the server's hide would put it, and its marks with it.</summary>
    public static void Close()
    {
        if (!Ready) { return; }
        if (SyncInspector.Enabled)
        {
            Enabled!.SetValue(null, false);
            ClientApi.UninspectAll();
        }
        HidePanels();
        Panels.Closed();
        Clear();
    }

    private static void HidePanels()
    {
        _panel?.SetActive(false);
        _legend?.SetActive(false);
    }

    private static void Clear()
    {
        foreach (var pin in Pins.Where(p => p != null)) { UnityEngine.Object.Destroy(pin); }
        Pins.Clear();
        foreach (var strip in Strips.Values.Where(s => s != null)) { UnityEngine.Object.Destroy(strip); }
        Strips.Clear();
    }

    // The pin where its position points, standing on the ground; hidden while the point is missing
    // (no unit, a goal not set) or off the map.
    private static void Place(GameObject pin, object position)
    {
        var point = PositionGet!.GetValue(position) is Func<Vector3> get ? Read(get) : null;
        var ground = point is { } p && (p.x != 0f || p.z != 0f) ? Ground(new Point(p.x, p.z)) : null;
        if (ground is not { } g)
        {
            pin.SetActive(false);
            return;
        }
        pin.SetActive(true);
        Render!.Invoke(position, null);
        pin.transform.position = g;
    }

    private static void Lay(string key, Rgb color, (Point From, Point To)? ends)
    {
        if (!Strips.TryGetValue(key, out var strip) || strip == null)
        {
            strip = Ui.GroundLines.NewStrip(color.Color);
            Strips[key] = strip;
        }
        Ui.GroundLines.Lay(strip, ends is { } e ? Ground(e.From) : null, ends is { } f ? Ground(f.To) : null, LineWidth);
    }

    // Where a map point stands in the scene; null off the map (GetRenderPosition gives zero there).
    private static Vector3? Ground(Point point)
    {
        var at = EnvironmentApi.GetRenderPosition(point);
        return at == Vector3.zero ? null : at;
    }

    // The game's two inspector panels and the action that opens them, from the debug views it
    // registered (the backquote key cycles them).
    private static void FindPanels()
    {
        if (_panel != null && _legend != null && _openPanels != null) { return; }
        if (Views!.GetValue(null) is not IDictionary views) { return; }
        foreach (var shown in views.Values.OfType<Action>())
        {
            if (shown.Target is not { } owner) { continue; }
            foreach (var field in owner.GetType().GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
            {
                if (field.GetValue(owner) is not DebugFrame frame || FrameTitle!.GetValue(frame) is not Text title) { continue; }
                if (title.text.Contains(PanelTitle)) { _panel = frame; }
                else if (title.text.Contains(LegendTitle)) { _legend = frame; }
                else { continue; }
                _openPanels = shown;
            }
        }
    }

    // A dictionary of the inspector's, by name, in the order the game added them.
    private static List<(string Name, object Value)> Entries(FieldInfo field)
    {
        var entries = new List<(string, object)>();
        if (field.GetValue(null) is not IDictionary d) { return entries; }
        foreach (DictionaryEntry e in d)
        {
            if (e.Key is string name && e.Value is { } value) { entries.Add((name, value)); }
        }
        return entries;
    }

    private static string Hex(Rgb rgb) => ColorUtility.ToHtmlStringRGB(rgb.Color);

    // The game's own getters read units that may be gone or not shown yet: such a read gives nothing.
    private static T? Read<T>(Func<T> read) where T : struct
    {
        try { return read(); }
        catch (Exception) { return null; }
    }

    private static string? ReadText(Func<string> read)
    {
        try { return read(); }
        catch (Exception) { return null; }
    }
}
