using System;
using System.Collections.Generic;
using System.Globalization;
using ProLeak.Core.Text;

namespace ProLeak.Core.GameAssets;

/// <summary>
/// What a plugin changed of a map decoration (a doodad): whether it shows, where it stands (map
/// x and z, height y above the map's zero), its turn in degrees, its size against its own, the
/// effect it shows, and the game's selection ring under it. A field left null keeps the doodad's own.
/// </summary>
public sealed class DoodadLook
{
    /// <summary>The largest size a doodad may take, against its own.</summary>
    public const double MostScale = 10;

    public bool? Visible { get; set; }
    public double? X { get; set; }
    public double? Y { get; set; }
    public double? Z { get; set; }
    public double? Turn { get; set; }
    public double? Scale { get; set; }
    /// <summary>An effect path, or empty for none.</summary>
    public string? Effect { get; set; }

    private static readonly string[] Fields = { "visible", "x", "y", "z", "turn", "scale", "effect" };

    /// <summary>A look from a JSON object of these fields; anything else or a refused value throws with the reason.</summary>
    public static DoodadLook Parse(string json)
    {
        if (JsonTree.Parse(json) is not IReadOnlyDictionary<string, object?> obj) { throw new ArgumentException("a doodad's look is a JSON object"); }
        foreach (var key in obj.Keys)
        {
            if (Array.IndexOf(Fields, key) < 0) { throw new ArgumentException($"a doodad has no '{key}' (it has {string.Join(", ", Fields)})"); }
        }
        double? Number(string key)
        {
            if (!obj.TryGetValue(key, out var v) || v == null) { return null; }
            return double.TryParse(v as string, NumberStyles.Float, CultureInfo.InvariantCulture, out var d) && !double.IsNaN(d) && !double.IsInfinity(d)
                ? d
                : throw new ArgumentException($"a doodad's {key} is a number, got {v}");
        }
        var look = new DoodadLook
        {
            X = Number("x"), Y = Number("y"), Z = Number("z"), Turn = Number("turn"), Scale = Number("scale"),
        };
        if (obj.TryGetValue("visible", out var visible) && visible != null)
        {
            look.Visible = visible as string switch
            {
                "true" => true,
                "false" => false,
                _ => throw new ArgumentException($"a doodad's visible is true or false, got {visible}"),
            };
        }
        if (look.Scale is { } s && (s <= 0 || s > MostScale)) { throw new ArgumentException($"a doodad's scale is above 0 and at most {MostScale}, got {s}"); }
        if (obj.TryGetValue("effect", out var effect) && effect != null)
        {
            look.Effect = effect as string ?? throw new ArgumentException("a doodad's effect is a path");
            if (look.Effect.Length > 0 && AssetPaths.EffectRefusal(look.Effect) is { } refusal) { throw new ArgumentException(refusal); }
        }
        return look;
    }

    /// <summary>This look with <paramref name="change"/>'s fields laid over it.</summary>
    public DoodadLook With(DoodadLook change) => new()
    {
        Visible = change.Visible ?? Visible, X = change.X ?? X, Y = change.Y ?? Y, Z = change.Z ?? Z, Turn = change.Turn ?? Turn,
        Scale = change.Scale ?? Scale, Effect = change.Effect ?? Effect,
    };
}
