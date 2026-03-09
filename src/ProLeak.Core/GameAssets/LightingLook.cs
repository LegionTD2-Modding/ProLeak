using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using ProLeak.Core.Text;

namespace ProLeak.Core.GameAssets;

/// <summary>
/// The map's lighting as a plugin sets it: the game's theme (<c>day</c>, <c>night</c> or <c>fade</c>),
/// whether it stays when the game changes theme, the main light's colour and intensity, and the
/// ambient light.
/// A field left null keeps the game's own.
/// </summary>
public sealed class LightingLook
{
    public static readonly IReadOnlyList<string> Themes = new[] { "day", "night", "fade" };

    public string? Theme { get; set; }
    /// <summary>The theme stays whatever theme the game asks for.</summary>
    public bool Lock { get; set; }
    /// <summary>The main light's colour, red, green and blue from 0 to 1.</summary>
    public IReadOnlyList<float>? Color { get; set; }
    /// <summary>The main light's intensity, 0 to 10.</summary>
    public float? Intensity { get; set; }
    /// <summary>The ambient light's colour, red, green and blue from 0 to 1.</summary>
    public IReadOnlyList<float>? Ambient { get; set; }

    private static readonly string[] Fields = { "theme", "lock", "color", "intensity", "ambient" };

    /// <summary>A look from a JSON object of these fields; anything else or a refused value throws with the reason.</summary>
    public static LightingLook Parse(string json)
    {
        if (JsonTree.Parse(json) is not IReadOnlyDictionary<string, object?> obj) { throw new ArgumentException("the lighting is a JSON object"); }
        foreach (var key in obj.Keys)
        {
            if (Array.IndexOf(Fields, key) < 0) { throw new ArgumentException($"the lighting has no '{key}' (it has {string.Join(", ", Fields)})"); }
        }
        var look = new LightingLook();
        if (obj.TryGetValue("theme", out var theme) && theme != null)
        {
            look.Theme = theme as string is { } t && Themes.Contains(t) ? t : throw new ArgumentException($"the lighting's theme is {string.Join(" or ", Themes)}, got {theme}");
        }
        look.Lock = obj.TryGetValue("lock", out var l) && l as string == "true";
        if (look.Lock && look.Theme == null) { throw new ArgumentException("locking the lighting needs its theme"); }
        look.Color = Rgb(obj, "color");
        look.Ambient = Rgb(obj, "ambient");
        if (obj.TryGetValue("intensity", out var i) && i != null)
        {
            look.Intensity = float.TryParse(i as string, NumberStyles.Float, CultureInfo.InvariantCulture, out var f) && f >= 0 && f <= 10
                ? f
                : throw new ArgumentException($"the lighting's intensity is 0 to 10, got {i}");
        }
        return look;
    }

    private static IReadOnlyList<float>? Rgb(IReadOnlyDictionary<string, object?> obj, string key)
    {
        if (!obj.TryGetValue(key, out var v) || v == null) { return null; }
        var parts = v as IReadOnlyList<object?> ?? throw new ArgumentException($"the lighting's {key} is [red, green, blue]");
        var rgb = parts.Select(p => float.TryParse(p as string, NumberStyles.Float, CultureInfo.InvariantCulture, out var f) && f >= 0 && f <= 1 ? f : -1f).ToList();
        return rgb.Count == 3 && rgb.All(c => c >= 0) ? rgb : throw new ArgumentException($"the lighting's {key} is [red, green, blue], each 0 to 1, got {Json.Write(v)}");
    }
}
