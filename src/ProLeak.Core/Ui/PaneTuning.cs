using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace ProLeak.Core.Ui;

/// <summary>
/// Developer mode's camera tool for the overview's lane panes, shown for one game once
/// <c>-cameras</c> asks for it: each setting turned a step (or ten) at a time, live, within its
/// bounds. Width and Height are the shares of each pane's view kept (<see cref="NarrowView"/>;
/// past 1, more than the camera sees; equal shares keep the picture's own proportions), Lift moves
/// the picture up within its pane (a share of half its height), Distance multiplies how far each
/// camera stands from its lane, Toward king moves what each pane looks at that far toward its king,
/// Move x, y and z move every pane camera along the map's axes (map units), and Pitch, Yaw and
/// Roll turn it about its own axes (degrees). The overview looking straight down keeps settings of
/// its own. Both views' settings are kept in a file (<see cref="Load"/>) across starts. Outside
/// developer mode, or before <c>-cameras</c>, nothing turns. The mouse wheel's zoom
/// (<see cref="Zoom"/>) turns in every game, and the tool lists and turns it too.
/// </summary>
public sealed class PaneTuning
{
    /// <summary>One setting: its key, its name in the tool, where it starts, its bounds and step.</summary>
    public sealed class Knob
    {
        public Knob(string key, string label, double start, double least, double most, double step, string format)
        {
            Key = key;
            Label = label;
            Start = start;
            Least = least;
            Most = most;
            Step = step;
            Format = format;
        }

        public string Key { get; }
        public string Label { get; }
        public double Start { get; }
        public double Least { get; }
        public double Most { get; }
        public double Step { get; }
        public string Format { get; }
    }

    /// <summary>The settings, in the tool's order.</summary>
    public static readonly IReadOnlyList<Knob> Knobs = new[]
    {
        new Knob("width", "Width", NarrowView.Share, 0.5, 1.0, 0.02, "0.00"),
        new Knob("height", "Height", 1.0, 0.5, 1.0, 0.02, "0.00"),
        new Knob("lift", "Lift", 0.0, -0.5, 0.5, 0.02, "+0.00;-0.00;0.00"),
        new Knob("distance", "Distance", 1.0, 0.6, 1.6, 0.02, "0.00"),
        new Knob("king", "Toward king", 1.0, -6.0, 6.0, 0.25, "+0.00;-0.00;0.00"),
    };

    /// <summary>The overview's one tool.</summary>
    public static PaneTuning Shared { get; } = new();

    private readonly Dictionary<string, double> _values = Knobs.ToDictionary(k => k.Key, k => k.Start, StringComparer.Ordinal);

    /// <summary>A setting now.</summary>
    public double this[string key] => _values[key];

    public double Width => _values["width"];
    public double Height => _values["height"];
    public double Lift => _values["lift"];
    public double Distance => _values["distance"];
    public double TowardKing => _values["king"];

    /// <summary>Whether the cameras move or turn from where the overview puts them.</summary>
    public bool Turn(bool dev, string key, int steps)
    {
        if (!dev) { return false; }
        if (key == "reset")
        {
            foreach (var k in Knobs) { _values[k.Key] = k.Start; }
            return true;
        }
        var knob = Knobs.FirstOrDefault(k => k.Key == key);
        if (knob == null || (steps != 1 && steps != -1)) { return false; }
        var turned = Math.Round(_values[key] + steps * knob.Step, 4);
        _values[key] = Math.Max(knob.Least, Math.Min(knob.Most, turned));
        return true;
    }

    /// <summary>How much wider than its own proportions the picture shows (1: as it is).</summary>
    public double Stretch => Width > 0.0 ? Height / Width : 1.0;

    /// <summary>The settings as the tool lists them: key, name, value as written.</summary>
    public List<object?> Listed() => Knobs.Select<Knob, object?>(k => new Dictionary<string, object?>
    {
        ["key"] = k.Key, ["label"] = k.Label, ["value"] = _values[k.Key].ToString(k.Format, CultureInfo.InvariantCulture),
    }).ToList();

    /// <summary>The settings on one line, for the log: <c>width 0.80 height 1.00 ...</c>.</summary>
    public string Line() => string.Join(" ", Knobs.Select(k => k.Key + " " + _values[k.Key].ToString(k.Format, CultureInfo.InvariantCulture)))
        + " stretch " + Stretch.ToString("0.00", CultureInfo.InvariantCulture);
}
