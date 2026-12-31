using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using ProLeak.Core.Text;

namespace ProLeak.Core.Ui;

/// <summary>
/// What a plugin may lay on the map's ground: a text, a picture or a black board, centred on a map
/// point, a size in map units, or a line from a unit or a point to another, to the unit's target or
/// to what the mouse points at. Each is checked here and given in the form it is drawn in; every text stays text.
/// </summary>
public static class GroundMarkSpec
{
    public const double MostSize = 64;
    public const int MostText = 200;
    public const int MostColumns = 16;
    public const int MostRows = 24;
    public const int MostCell = 40;

    public static readonly IReadOnlyList<string> Kinds = new[] { "text", "image", "board", "line" };

    private static readonly Regex Color = new("^#[0-9a-fA-F]{6}$", RegexOptions.CultureInvariant);
    private static readonly Regex GamePath = new(@"^(?!.*\.\.)[A-Za-z0-9_ ./-]+\.(png|jpg)$", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);

    /// <summary>Null when a mark of this place, size and opacity can be drawn, else why.</summary>
    public static string? Place(double x, double z, double width, double depth, double opacity)
    {
        if (double.IsNaN(x) || double.IsInfinity(x) || double.IsNaN(z) || double.IsInfinity(z)) { return "a ground mark's centre is a map point"; }
        if (!(width > 0 && width <= MostSize) || !(depth > 0 && depth <= MostSize))
        {
            return $"a ground mark's width and depth are above 0 and at most {MostSize.ToString(CultureInfo.InvariantCulture)} map units";
        }
        if (!(opacity >= 0 && opacity <= 1)) { return "a ground mark's opacity is from 0 to 1"; }
        return null;
    }

    /// <summary>
    /// The data of a mark of <paramref name="kind"/> as the page draws it, from the plugin's JSON:
    /// text {text, color, size}; image {image (a game HUD image)} or {file (in the plugin's
    /// folder)}, given to the page as {src}, <paramref name="share"/> handing a plugin file to the
    /// page; board {columns: [title], rows: [[text or {text, color}]]}; line {from, to, color, walls},
    /// each end {unit} or {x, z}, the line's far end also {target} for the first end's target or
    /// {mouse} for what the mouse points at, and walls true for the way around the map's walls. Or
    /// why it is refused.
    /// </summary>
    public static (Dictionary<string, object?>? Data, string? Error) Data(string kind, string json, Func<string, string> share)
    {
        if (!Kinds.Contains(kind)) { return (null, $"a ground mark is one of {string.Join(", ", Kinds)}, not {kind}"); }
        IReadOnlyDictionary<string, object?> d;
        try
        {
            if (JsonTree.Parse(json) is not IReadOnlyDictionary<string, object?> map) { return (null, "a ground mark's data is a JSON object"); }
            d = map;
        }
        catch (ArgumentException e) { return (null, e.Message); }
        try
        {
            return kind switch
            {
                "text" => (Text(d), null),
                "image" => (Image(d, share), null),
                "line" => (Line(d), null),
                _ => (Board(d), null),
            };
        }
        catch (ArgumentException e) { return (null, e.Message); }
    }

    private static Dictionary<string, object?> Text(IReadOnlyDictionary<string, object?> d)
    {
        var text = d.TryGetValue("text", out var t) && t is string s ? s : throw new ArgumentException("a ground text has a text");
        if (text.Length > MostText) { throw new ArgumentException($"a ground text is at most {MostText} characters"); }
        var size = 1.0;
        if (d.TryGetValue("size", out var z) && z != null
            && (!double.TryParse(z as string, NumberStyles.Float, CultureInfo.InvariantCulture, out size) || !(size > 0 && size <= 4)))
        {
            throw new ArgumentException("a ground text's size is above 0 and at most 4");
        }
        return new Dictionary<string, object?> { ["text"] = text, ["color"] = ColorOf(d), ["size"] = size };
    }

    private static Dictionary<string, object?> Image(IReadOnlyDictionary<string, object?> d, Func<string, string> share)
    {
        if (d.TryGetValue("image", out var i) && i is string game)
        {
            if (!GamePath.IsMatch(game)) { throw new ArgumentException($"a game image is a PNG or JPG path inside the game's HUD images: {game}"); }
            return new Dictionary<string, object?> { ["src"] = "hud/img/" + game };
        }
        if (d.TryGetValue("file", out var f) && f is string file) { return new Dictionary<string, object?> { ["src"] = share(file) }; }
        throw new ArgumentException("a ground image names a game image or a file of the plugin");
    }

    private static Dictionary<string, object?> Line(IReadOnlyDictionary<string, object?> d) => new()
    {
        ["from"] = End(d, "from", far: false), ["to"] = End(d, "to", far: true), ["color"] = ColorOf(d),
        ["walls"] = d.TryGetValue("walls", out var walls) && walls is "true",
    };

    // A line's end: a unit {unit: id}, a map point {x, z}, or for its far end the first end's
    // target {target: true} or what the mouse points at {mouse: true}.
    private static Dictionary<string, object?> End(IReadOnlyDictionary<string, object?> d, string key, bool far)
    {
        var kinds = $"a ground line's {key} is a unit, a map point{(far ? ", the target or the mouse" : "")}";
        if (!d.TryGetValue(key, out var e) || e is not IReadOnlyDictionary<string, object?> end)
        {
            throw new ArgumentException(kinds);
        }
        if (end.TryGetValue("unit", out var u) && u is string unit)
        {
            return short.TryParse(unit, NumberStyles.Integer, CultureInfo.InvariantCulture, out var id) && id >= 0
                ? new Dictionary<string, object?> { ["unit"] = id }
                : throw new ArgumentException($"a ground line's {key} unit is a unit id");
        }
        foreach (var followed in far ? new[] { "target", "mouse" } : Array.Empty<string>())
        {
            if (end.TryGetValue(followed, out var f) && f is "true") { return new Dictionary<string, object?> { [followed] = true }; }
        }
        if (end.TryGetValue("x", out var x) && end.TryGetValue("z", out var z) && Finite(x, out var px) && Finite(z, out var pz))
        {
            return new Dictionary<string, object?> { ["x"] = px, ["z"] = pz };
        }
        throw new ArgumentException(kinds);
    }

    private static bool Finite(object? value, out double number) =>
        double.TryParse(value as string, NumberStyles.Float, CultureInfo.InvariantCulture, out number) && !double.IsNaN(number) && !double.IsInfinity(number);

    private static Dictionary<string, object?> Board(IReadOnlyDictionary<string, object?> d)
    {
        if (!d.TryGetValue("columns", out var c) || c is not IReadOnlyList<object?> columns || columns.Count == 0 || columns.Count > MostColumns)
        {
            throw new ArgumentException($"a ground board has 1 to {MostColumns} columns");
        }
        var rows = d.TryGetValue("rows", out var r) && r is IReadOnlyList<object?> list ? list : Array.Empty<object?>();
        if (rows.Count > MostRows) { throw new ArgumentException($"a ground board has at most {MostRows} rows"); }
        return new Dictionary<string, object?>
        {
            ["columns"] = columns.Select<object?, object?>(CellText).ToList(),
            ["rows"] = rows.Select<object?, object?>(row => row is IReadOnlyList<object?> cells && cells.Count <= MostColumns
                ? cells.Select<object?, object?>(Cell).ToList()
                : throw new ArgumentException($"a ground board's row is a list of at most {MostColumns} cells")).ToList(),
        };
    }

    // A cell: its text, or {text, color}.
    private static object? Cell(object? value) => new Dictionary<string, object?>
    {
        ["text"] = CellText(value), ["color"] = value is IReadOnlyDictionary<string, object?> map ? ColorOf(map) : null,
    };

    private static string CellText(object? value)
    {
        var text = value switch
        {
            null => "",
            string s => s,
            IReadOnlyDictionary<string, object?> m => m.TryGetValue("text", out var t) ? t as string ?? "" : "",
            _ => throw new ArgumentException("a board cell is a text or {text, color}"),
        };
        return text.Length <= MostCell ? text : throw new ArgumentException($"a board cell is at most {MostCell} characters");
    }

    private static string? ColorOf(IReadOnlyDictionary<string, object?> d)
    {
        if (!d.TryGetValue("color", out var c) || c == null) { return null; }
        return c is string s && Color.IsMatch(s) ? s.ToLowerInvariant() : throw new ArgumentException("a colour is #rrggbb");
    }
}
