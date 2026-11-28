using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using ProLeak.Core.Text;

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
/// its own, and the 2v2 overview's two panes keep their own in each view (<see cref="View"/>). Every
/// view's settings are kept in a file (<see cref="Load"/>) across starts. Outside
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

    private const string Signed = "+0.00;-0.00;0.00";
    private const string Degrees = "+0;-0;0";

    /// <summary>The settings, in the tool's order.</summary>
    public static readonly IReadOnlyList<Knob> Knobs = new[]
    {
        new Knob("width", "Width", NarrowView.Share, 0.3, 2.0, 0.02, "0.00"),
        new Knob("height", "Height", 1.0, 0.3, 2.0, 0.02, "0.00"),
        new Knob("lift", "Lift", 0.0, -1.0, 1.0, 0.02, Signed),
        new Knob("distance", "Distance", 1.0, 0.3, 3.0, 0.02, "0.00"),
        new Knob("king", "Toward king", 1.0, -20.0, 20.0, 0.25, Signed),
        new Knob("x", "Move x", 0.0, -30.0, 30.0, 0.25, Signed),
        new Knob("y", "Move y", 0.0, -30.0, 30.0, 0.25, Signed),
        new Knob("z", "Move z", 0.0, -30.0, 30.0, 0.25, Signed),
        new Knob("pitch", "Pitch", 0.0, -90.0, 90.0, 1.0, Degrees),
        new Knob("yaw", "Yaw", 0.0, -180.0, 180.0, 1.0, Degrees),
        new Knob("roll", "Roll", 0.0, -180.0, 180.0, 1.0, Degrees),
    };

    /// <summary>
    /// The views that keep settings of their own: the overview, and the overview looking straight
    /// down, each for the 4v4 quarters and for the 2v2 overview's two panes.
    /// </summary>
    public const string Perspective = "perspective";
    public const string Orthographic = "orthographic";
    public const string Perspective2v2 = "perspective-2v2";
    public const string Orthographic2v2 = "orthographic-2v2";

    /// <summary>The steps one press turns: one, or ten (the tool's outer buttons).</summary>
    public static readonly IReadOnlyList<int> Presses = new[] { -10, -1, 1, 10 };

    /// <summary>The wheel's zoom: a notch in takes this share off how far the panes stand, a notch out adds it.</summary>
    public const double ZoomStep = 0.06;

    /// <summary>The wheel's bounds: the closest and the farthest the panes stand.</summary>
    public const double Closest = 0.6;
    public const double Farthest = 1.6;

    // The panes start three notches of the wheel out.
    private const double ZoomStart = (1.0 + ZoomStep) * (1.0 + ZoomStep) * (1.0 + ZoomStep);

    private const string ZoomKey = "zoom";
    private const string ZoomFormat = "0.00";

    /// <summary>The overview's one tool.</summary>
    public static PaneTuning Shared { get; } = new();

    private readonly Dictionary<string, Dictionary<string, double>> _views = new(StringComparer.Ordinal)
    {
        [Perspective] = Starts(), [Orthographic] = Starts(), [Perspective2v2] = Starts(), [Orthographic2v2] = Starts(),
    };
    private string? _path;

    private static Dictionary<string, double> Starts() => Knobs.ToDictionary(k => k.Key, k => k.Start, StringComparer.Ordinal);

    private static string Name(bool orthographic) => View(orthographic, twoVsTwo: false);

    /// <summary>The view whose settings the panes take: looking straight down or not, the 2v2 overview's two panes or the 4v4 quarters.</summary>
    public static string View(bool orthographic, bool twoVsTwo) => (orthographic, twoVsTwo) switch
    {
        (false, false) => Perspective,
        (true, false) => Orthographic,
        (false, true) => Perspective2v2,
        _ => Orthographic2v2,
    };

    /// <summary>The settings of the 4v4 overview (<paramref name="orthographic"/>: looking straight down).</summary>
    public Settings Of(bool orthographic) => Of(Name(orthographic));

    /// <summary>The settings of <paramref name="view"/> (<see cref="View"/>).</summary>
    public Settings Of(string view) => new(_views[view]);

    /// <summary>
    /// How far the panes stand, multiplied, as the wheel has it: both views share it, and it lasts
    /// the session (the file keeps the settings only).
    /// </summary>
    public double Zoom { get; private set; } = ZoomStart;

    /// <summary>The wheel turned <paramref name="notches"/> (up: closer), in any game: the zoom within its bounds.</summary>
    public void Wheel(double notches) => Zoom = Math.Max(Closest, Math.Min(Farthest, Zoom * (1.0 - ZoomStep * notches)));

    /// <summary>Whether <c>-cameras</c> asked for the tool this game.</summary>
    public bool Asked { get; private set; }

    /// <summary>
    /// <c>-cameras</c>: the tool shows for this game, or goes. False, and nothing changes, outside
    /// developer mode (<paramref name="dev"/>).
    /// </summary>
    public bool Ask(bool dev)
    {
        if (!dev) { return false; }
        Asked = !Asked;
        return true;
    }

    /// <summary>The game watched ended: the tool waits for <c>-cameras</c> again.</summary>
    public void GameOver() => Asked = false;

    /// <summary>Whether the tool shows: in developer mode, once asked for this game, while the panes it turns show.</summary>
    public bool Shown(bool dev, bool panes) => dev && Asked && panes;

    /// <summary>
    /// Turns setting <paramref name="key"/> of the view (<paramref name="orthographic"/>) by
    /// <paramref name="steps"/> (one of <see cref="Presses"/>), within its bounds, or every setting
    /// of that view back to its start (<paramref name="key"/> "reset", which takes the zoom back too),
    /// then keeps both views in the file. Key "zoom" turns the wheel's zoom a notch a step (plus:
    /// farther). False, and nothing turns, outside developer mode (<paramref name="dev"/>), before
    /// <c>-cameras</c>, or for a key or step it does not know.
    /// </summary>
    public bool Turn(bool dev, bool orthographic, string key, int steps) => Turn(dev, Name(orthographic), key, steps);

    /// <summary>As <see cref="Turn(bool, bool, string, int)"/>, for <paramref name="view"/> (<see cref="View"/>).</summary>
    public bool Turn(bool dev, string view, string key, int steps)
    {
        if (!dev || !Asked || !_views.TryGetValue(view, out var values)) { return false; }
        if (key == "reset")
        {
            foreach (var k in Knobs) { values[k.Key] = k.Start; }
            Zoom = ZoomStart;
            Save();
            return true;
        }
        if (key == ZoomKey && Presses.Contains(steps))
        {
            for (var i = 0; i < Math.Abs(steps); i++) { Wheel(-Math.Sign(steps)); }
            return true;
        }
        var knob = Knobs.FirstOrDefault(k => k.Key == key);
        if (knob == null || !Presses.Contains(steps)) { return false; }
        values[key] = Bound(knob, Math.Round(values[key] + steps * knob.Step, 4));
        Save();
        return true;
    }

    private static double Bound(Knob knob, double value) => Math.Max(knob.Least, Math.Min(knob.Most, value));

    /// <summary>The view's settings as the tool lists them, the wheel's zoom after Distance: key, name, value as written.</summary>
    public List<object?> Listed(bool orthographic) => Listed(Name(orthographic));

    /// <summary>As <see cref="Listed(bool)"/>, for <paramref name="view"/> (<see cref="View"/>).</summary>
    public List<object?> Listed(string view) => Read(view).Select<(string Key, string Label, string Value), object?>(r => new Dictionary<string, object?>
    {
        ["key"] = r.Key, ["label"] = r.Label, ["value"] = r.Value,
    }).ToList();

    /// <summary>The view's settings on one line, for the log: <c>perspective width 0.80 height 1.00 ...</c>.</summary>
    public string Line(bool orthographic) => Line(Name(orthographic));

    /// <summary>As <see cref="Line(bool)"/>, for <paramref name="view"/> (<see cref="View"/>).</summary>
    public string Line(string view) =>
        view + " " + string.Join(" ", Read(view).Select(r => r.Key + " " + r.Value))
        + " stretch " + Of(view).Stretch.ToString("0.00", CultureInfo.InvariantCulture);

    // Each setting of the view as written, the wheel's zoom after Distance.
    private IEnumerable<(string Key, string Label, string Value)> Read(string view)
    {
        var values = _views[view];
        foreach (var k in Knobs)
        {
            yield return (k.Key, k.Label, Written(k, values[k.Key]));
            if (k.Key == "distance") { yield return (ZoomKey, "Zoom", Zoom.ToString(ZoomFormat, CultureInfo.InvariantCulture)); }
        }
    }

    private static string Written(Knob k, double value) => value.ToString(k.Format, CultureInfo.InvariantCulture);

    /// <summary>
    /// The settings kept at <paramref name="path"/>, which every turn writes from now on. A file
    /// missing or unreadable leaves the starts; a setting it lacks, or does not know, keeps its
    /// start; one out of bounds is brought within them.
    /// </summary>
    public void Load(string path)
    {
        _path = path;
        try
        {
            if (!File.Exists(path) || JsonTree.Parse(File.ReadAllText(path)) is not IReadOnlyDictionary<string, object?> file) { return; }
            foreach (var view in _views)
            {
                if (!file.TryGetValue(view.Key, out var v) || v is not IReadOnlyDictionary<string, object?> saved) { continue; }
                foreach (var k in Knobs)
                {
                    if (saved.TryGetValue(k.Key, out var raw) && Number(raw) is { } n) { view.Value[k.Key] = Bound(k, n); }
                }
            }
        }
        catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is ArgumentException || e is FormatException)
        {
            // Unreadable: the starts.
        }
    }

    // A number as the file holds it (the reader gives numbers as their text).
    private static double? Number(object? raw)
    {
        var text = raw switch
        {
            string s => s,
            double d => d.ToString("R", CultureInfo.InvariantCulture),
            long l => l.ToString(CultureInfo.InvariantCulture),
            _ => null,
        };
        return text != null && double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var n) && !double.IsNaN(n) && !double.IsInfinity(n)
            ? n
            : null;
    }

    private void Save()
    {
        if (_path == null) { return; }
        try
        {
            var dir = Path.GetDirectoryName(_path);
            if (!string.IsNullOrEmpty(dir)) { Directory.CreateDirectory(dir); }
            var tmp = _path + ".tmp";
            File.WriteAllText(tmp, Json.Write(_views.ToDictionary<KeyValuePair<string, Dictionary<string, double>>, string, object?>(v => v.Key,
                v => v.Value.ToDictionary<KeyValuePair<string, double>, string, object?>(kv => kv.Key, kv => kv.Value))));
            if (File.Exists(_path)) { File.Delete(_path); }
            File.Move(tmp, _path);
        }
        catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
        {
            // Kept in memory for this session.
        }
    }

    /// <summary>One view's settings, read.</summary>
    public sealed class Settings
    {
        private readonly IReadOnlyDictionary<string, double> _values;

        internal Settings(IReadOnlyDictionary<string, double> values) => _values = values;

        /// <summary>A setting now.</summary>
        public double this[string key] => _values[key];

        public double Width => _values["width"];
        public double Height => _values["height"];
        public double Lift => _values["lift"];
        public double Distance => _values["distance"];
        public double TowardKing => _values["king"];
        public double X => _values["x"];
        public double Y => _values["y"];
        public double Z => _values["z"];
        public double Pitch => _values["pitch"];
        public double Yaw => _values["yaw"];
        public double Roll => _values["roll"];

        /// <summary>Whether the cameras move or turn from where the overview puts them.</summary>
        public bool Posed => X != 0.0 || Y != 0.0 || Z != 0.0 || Pitch != 0.0 || Yaw != 0.0 || Roll != 0.0;

        /// <summary>How much wider than its own proportions the picture shows (1: as it is).</summary>
        public double Stretch => Width > 0.0 ? Height / Width : 1.0;
    }
}
