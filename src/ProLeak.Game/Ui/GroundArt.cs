using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using ProLeak.Core.Ui;
using TMPro;
using UnityEngine;

namespace ProLeak.Game.Ui;

/// <summary>
/// Draws one item of <see cref="GroundOverlay"/> in the scene: a flat box lying on the ground, its
/// top edge toward the far side of the map, holding the game's HUD pictures (quads) and text
/// (TextMeshPro). Every camera that shows its ground draws it there, at the map's scale, in its layer
/// (<see cref="GroundLayers"/>). A name card and the marks beside it lie on the floor, under the
/// units and the walls, drawn over the night; a plugin's mark shows over everything; a leak shows
/// over everything, the life bars too, in the layer they are drawn in; a fighter's icon floats in the
/// layer the life bar cameras draw, or lies under the units as a name card does
/// (<c>replay_autotab_icons: ground</c>). The kinds: a fighter's icon filling its square, the legion
/// spells placed on it at its top right (with Tab, the game's bars over its unit hidden:
/// <see cref="FighterBars"/>; Tab held, its attack and armor types against the wave at its top
/// corners: <see cref="TypeMarks"/>); a leak (LEAK over the percent in red, or the proleak emote over
/// it in white) or a clear (CLEARED in green); a player's name card (picked out: bordered in their
/// colour); a lane's sends, each count outlined in black over its icon (Tab held, each send's types
/// as a fighter's); chevrons in a colour; the game's crossed swords, white; the night over the
/// ground; a lane tinted in its player's colour and the lane of the player under the mouse, framed in
/// their colour, both under every effect (the enemy lane glow along its walls among them); a plugin's
/// text, picture or black board. Main thread.
/// </summary>
internal static class GroundArt
{
    // Above the ground, against flicker where the ground is uneven.
    private const float Lift = 0.05f;
    // Each layer of a box draws this much nearer the camera than the one under it.
    private const float Step = 0.002f;
    // The game's crossed swords, white (its HUD's attack mark).
    private const string SwordsPicture = "ui/attack_wht.png";
    // The chevrons' picture, this many pixels a side.
    private const int ChevronSide = 64;
    private static readonly Color Board = new(10f / 255f, 12f / 255f, 16f / 255f, 1f);
    private static readonly Color BoardHead = new(24f / 255f, 52f / 255f, 56f / 255f, 1f);
    private static readonly Color HeadText = new(216f / 255f, 240f / 255f, 238f / 255f, 1f);
    private static readonly Color LeakRed = new(1f, 0.2f, 0.2f, 1f);
    private static readonly Color ClearGreen = new(0.2f, 1f, 0.2f, 1f);
    // A fighter icon's mana bar, and the dark behind it.
    private static readonly Color ManaBlue = new(0.25f, 0.55f, 1f, 1f);
    private static readonly Color BarBack = new(0f, 0f, 0f, 0.85f);
    // A send still queued shows this faint, as the game's teammates block shows one.
    private const float QueuedFaint = 0.4f;
    private static readonly Color Tagline = new(0.8f, 0.8f, 0.8f, 1f);
    // The ground at night: the dark blue of the game's night, over the ground and what stands on it.
    private static readonly Color Night = new(0.02f, 0.04f, 0.14f, 0.7f);
    // A lane tinted in its player's colour, this strong.
    private const float LaneTint = 0.2f;
    // The lane of the player under the mouse: tinted this strong inside a frame in their colour,
    // this strong and this wide (map units).
    private const float LitTint = 0.16f;
    private const float LitFrame = 0.9f;
    private const float LitEdge = 0.22f;
    // A send's icon inside its black frame, and its count's outline (TextMeshPro's outline width).
    private const float SendFrame = 0.03f;
    private const float CountOutline = 0.4f;
    // A unit's types in place of its icon (Ctrl): each type's picture this part of the icon a side,
    // in its corner, cut at the diagonal; each percent this part of the icon wide and tall, in its
    // half, outlined this thick and haloed in black this far (a share of its height) each way.
    private const float TypeIcon = 0.75f;
    private const float TypeTextWide = 0.6f;
    private const float TypeTextTall = 0.3f;
    private const float TypeOutline = 0.3f;
    private const float TypeHalo = 0.07f;
    // A name card's border, this part of its height.
    private const float CardBorder = 0.05f;
    // The legion spells placed on a fighter, at its icon's top right: each this part of the icon a
    // side, framed in black this part of its own side, and this many times as large while its
    // player's legion is under the mouse.
    private const float SpellSide = 0.4f;
    private const float SpellFrame = 0.1f;
    private const float SpellGrown = 2f;

    private static readonly Dictionary<string, Texture2D?> Pictures = new(StringComparer.Ordinal);
    private static Mesh? _quad;
    private static readonly Dictionary<GroundLayer, Material> Flats = new();
    private static readonly Dictionary<bool, Mesh> Halves = new();
    private static MaterialPropertyBlock? _block;

    // The depth test of the shaders below (UI/Default, TextMeshPro): CompareFunction.LessEqual, Always.
    private const float DepthTested = 4f;
    private const float Undepth = 8f;

    /// <summary>The game's UI folder (AeonGT), where the HUD's pictures are read from.</summary>
    public static string Root { get; set; } = "";

    /// <summary>The item drawn: its root object, or null for an item that draws nothing.</summary>
    public static GameObject? Draw(IReadOnlyDictionary<string, object?> item)
    {
        if (!item.TryGetValue("corners", out var c) || c is not IReadOnlyList<object?> corners || corners.Count != 4) { return null; }
        var points = corners.Select(Point).ToList();
        var w = Number(item, "width");
        var h = Number(item, "height");
        if (!(w > 0f) || !(h > 0f)) { return null; }
        var centre = (points[0] + points[1] + points[2] + points[3]) / 4f;
        var kind = item.TryGetValue("kind", out var k) ? k as string ?? "" : "";
        var mode = GroundLayers.Of(kind);
        var data = item.TryGetValue("data", out var d) && d is IReadOnlyDictionary<string, object?> map ? map : new Dictionary<string, object?>();
        var root = new GameObject("ProLeak.Ground." + kind);
        // The life bars are in the floating layer in the overview, and the HUD camera's out of it.
        root.layer = mode switch
        {
            GroundLayer.Floating => PaneFloats.Layer,
            GroundLayer.OverBars => data.TryGetValue("overview", out var o) && o is true ? PaneFloats.Layer : PaneFloats.HudLayer,
            _ => 0,
        };
        root.transform.position = new Vector3(centre.x, points.Max(p => p.y) + Lift, centre.z);
        root.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        var box = new Box(root.transform, w, h, item.ContainsKey("opacity") ? Number(item, "opacity") : 1f, mode);
        switch (kind)
        {
            case "fighter": Fighter(box, data); break;
            case "leak": Leak(box, data); break;
            case "card": Card(box, data); break;
            case "text": Text(box, data); break;
            case "image": box.Picture(Texture(Str(data, "src")), 0f, 0f, w, h); break;
            case "chevrons": box.Picture(ChevronPicture(), 0f, 0f, w, h, Tint(data)); break;
            case "swords": box.Picture(Texture(HudPictures.Path(SwordsPicture), solid: true), 0f, 0f, w, h); break;
            case "sends": Sends(box, data); break;
            case "board": BoardOf(box, data); break;
            case "night": box.Fill(Night, 0f, 0f, w, h); break;
            case "tint": box.Fill(Tint(data) with { a = LaneTint }, 0f, 0f, w, h); break;
            case "lit": Lit(box, Tint(data)); break;
            default: break;
        }
        return root;
    }

    // A lane tinted in its player's colour inside a frame of that colour.
    private static void Lit(Box box, Color color)
    {
        var (w, h) = (box.Width, box.Height);
        var edge = Mathf.Min(LitEdge, Mathf.Min(w, h) / 4f);
        box.Fill(color with { a = LitTint }, edge, edge, w - 2f * edge, h - 2f * edge);
        var frame = color with { a = LitFrame };
        box.Fill(frame, 0f, 0f, w, edge);
        box.Fill(frame, 0f, h - edge, w, edge);
        box.Fill(frame, 0f, edge, edge, h - 2f * edge);
        box.Fill(frame, w - edge, edge, edge, h - 2f * edge);
    }

    private static void Fighter(Box box, IReadOnlyDictionary<string, object?> data)
    {
        var edge = box.Height * 0.06f;
        // Its spells shown larger (its player's legion under the mouse): framed black, then white inside.
        var grown = data.TryGetValue("grown", out var g) && g is true;
        box.Fill(!grown && data.TryGetValue("opener", out var o) && o is true ? Color.white : Color.black, 0f, 0f, box.Width, box.Height);
        var types = data.TryGetValue("types", out var t) ? t as IReadOnlyDictionary<string, object?> : null;
        if (types == null)
        {
            var inset = grown ? 2f * edge : edge;
            if (grown) { box.Fill(Color.white, edge, edge, box.Width - 2f * edge, box.Height - 2f * edge); }
            box.Picture(Texture(HudPictures.Path(Str(data, "image"))), inset, inset, box.Width - 2f * inset, box.Height - 2f * inset);
            if (data.TryGetValue("spells", out var s) && s is IReadOnlyList<object?> spells) { Spells(box, spells.OfType<string>().ToList(), grown); }
        }
        else
        {
            // The frame's halves in each type's colour.
            box.Half(null, Shade(types, "attack"), 0f, 0f, box.Width, box.Height, upper: true);
            box.Half(null, Shade(types, "armor"), 0f, 0f, box.Width, box.Height, upper: false);
            Types(box, types, edge);
        }
        if (data.ContainsKey("unit"))
        {
            // The game's bars over the unit hide while its icon shows (FighterBars).
            var unit = Convert.ToInt16(Number(data, "unit"), CultureInfo.InvariantCulture);
            var wide = box.Width - 2f * edge;
            var manaTall = box.Height * IconBars.ManaTall;
            var back = box.Fill(BarBack, edge, edge, wide, manaTall);
            var mana = box.Fill(ManaBlue, edge, edge, wide, manaTall);
            FighterBars.Track(unit, back, mana.transform, wide);
        }
    }

    // The legion spells placed on a fighter, side by side from its icon's top right corner leftward,
    // each framed in black. Grown, the strip is larger and reaches a little past the icon's top and
    // right (SpellPlace), each spell framed black, then white inside.
    private static void Spells(Box box, IReadOnlyList<string> spells, bool grown)
    {
        var place = SpellPlace.Of(box.Width, box.Height, box.Height * SpellSide, spells.Count, grown ? SpellGrown : 1f);
        var frame = place.Side * SpellFrame;
        var inset = grown ? 2f * frame : frame;
        for (var i = 0; i < spells.Count; i++)
        {
            var x = place.Right - (i + 1) * place.Side;
            box.Fill(Color.black, x, place.Bottom, place.Side, place.Side);
            if (grown) { box.Fill(Color.white, x + frame, place.Bottom + frame, place.Side - 2f * frame, place.Side - 2f * frame); }
            box.Picture(Texture(HudPictures.Path(spells[i])), x + inset, place.Bottom + inset, place.Side - 2f * inset, place.Side - 2f * inset);
        }
    }

    // In place of a unit's icon (inside its frame, <paramref name="edge"/> wide): its attack type
    // over the top-left half and its armor type over the bottom-right half, split from the top
    // right corner to the bottom left, each with how it fares against the wave over it, signed,
    // from red through white to green (TypeMarks). A unit that deals no damage leaves the attack
    // half dark, its frame black.
    private static void Types(Box box, IReadOnlyDictionary<string, object?> types, float edge)
    {
        var (x, y, w, h) = (edge, edge, box.Width - 2f * edge, box.Height - 2f * edge);
        var attack = Str(types, "attack");
        box.Half(null, Color.black, x, y, w, h, upper: true);
        if (attack.Length > 0) { box.Half(Texture(HudPictures.Path(attack)), Color.white, x, y, w, h, upper: true); }
        var armor = Str(types, "armor");
        if (armor.Length > 0) { box.Half(Texture(HudPictures.Path(armor)), Color.white, x, y, w, h, upper: false); }
        var (tw, th) = (w * TypeTextWide, h * TypeTextTall);
        Percent(box, types, "attack", x, y + h - th, tw, th, TextAlignmentOptions.TopLeft);
        // Clear of the mana bar along the foot.
        Percent(box, types, "armor", x + w - tw, y + box.Height * IconBars.ManaTall, tw, th, TextAlignmentOptions.BottomRight);
    }

    private static void Percent(Box box, IReadOnlyDictionary<string, object?> types, string key, float x, float y, float w, float h, TextAlignmentOptions align)
    {
        var text = Str(types, key + "Text");
        if (text.Length == 0 || !ColorUtility.TryParseHtmlString(Str(types, key + "Color"), out var color)) { return; }
        box.Text(text, color, x, y, w, h, inset: 0f, outline: TypeOutline, align: align, halo: TypeHalo);
    }

    // A type's colour (its percent's), black without the type.
    private static Color Shade(IReadOnlyDictionary<string, object?> types, string key) =>
        Str(types, key).Length > 0 && ColorUtility.TryParseHtmlString(Str(types, key + "Color"), out var c) ? c : Color.black;

    // A lane's sends and king upgrades, side by side in the middle of the box, each with how many
    // over its corner in a thick black outline, those still queued faded, as the game's teammates
    // block shows them.
    private static void Sends(Box box, IReadOnlyDictionary<string, object?> data)
    {
        var icons = data.TryGetValue("icons", out var i) && i is IReadOnlyList<object?> list ? list.OfType<IReadOnlyDictionary<string, object?>>().ToList()
            : new List<IReadOnlyDictionary<string, object?>>();
        if (icons.Count == 0) { return; }
        var gap = box.Height * 0.1f;
        var side = Mathf.Min(box.Height, (box.Width - gap * (icons.Count - 1)) / icons.Count);
        var x = (box.Width - icons.Count * side - (icons.Count - 1) * gap) / 2f;
        foreach (var icon in icons)
        {
            var queued = icon.TryGetValue("queued", out var q) && q is true;
            var faint = new Color(1f, 1f, 1f, queued ? QueuedFaint : 1f);
            box.Fill(new Color(0f, 0f, 0f, queued ? QueuedFaint : 1f), x, (box.Height - side) / 2f, side, side);
            var inset = side * SendFrame;
            box.Picture(Texture(HudPictures.Path(Str(icon, "image"))), x + inset, (box.Height - side) / 2f + inset, side - 2f * inset, side - 2f * inset, faint);
            var amount = Convert.ToInt32(Number(icon, "amount"), CultureInfo.InvariantCulture);
            if (amount > 1)
            {
                box.Text(amount.ToString(CultureInfo.InvariantCulture), Color.white, x + side * 0.5f, (box.Height - side) / 2f, side * 0.5f, side * 0.45f,
                    inset: 0f, outline: CountOutline);
            }
            x += side + gap;
        }
    }

    private static void Leak(Box box, IReadOnlyDictionary<string, object?> data)
    {
        var percent = Convert.ToInt32(Number(data, "percent"), CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture) + "%";
        var upper = box.Height * 0.58f;
        if (data.TryGetValue("cleared", out var cleared) && cleared is true)
        {
            // A lane's result (LeakMarks): its large line (LEAK, the pro leak emote or CLEARED) over its
            // small one (the percent, the time, the fighters still standing), in the result's colour. A mark
            // with one line alone stands it in the middle, as tall as the large line.
            box.Text("CLEARED", ClearGreen, 0f, (box.Height - upper) / 2f, box.Width, upper);
            return;
        }
        if (data.TryGetValue("pro", out var p) && p is true)
        {
            // The emote at its own shape, as high as LEAK stands.
            var emote = Texture(HudPictures.Path("emotesbig/proleak.png"));
            var tall = upper * 0.95f;
            var wide = emote != null && emote.height > 0 ? Mathf.Min(box.Width, tall * emote.width / emote.height) : tall;
            box.Picture(emote, (box.Width - wide) / 2f, box.Height - tall, wide, tall);
            box.Text(percent, Color.white, 0f, 0f, box.Width, box.Height - upper);
            return;
        }
        box.Text("LEAK", LeakRed, 0f, box.Height - upper, box.Width, upper);
        box.Text(percent, LeakRed, 0f, 0f, box.Width, box.Height - upper);
    }

    // As the loading screen shows a player: avatar, name in their colour, guild or tagline,
    // straight on the floor. The flag is left out: the game's flags are SVG files, which a texture
    // cannot read.
    private static void Card(Box box, IReadOnlyDictionary<string, object?> data)
    {
        var w = box.Width;
        var h = box.Height;
        // Bordered (every lane shown), on the boards' black inside a border in the player's colour.
        var edge = data.TryGetValue("bordered", out var b) && b is true ? h * CardBorder : 0f;
        if (edge > 0f)
        {
            box.Fill(Tint(data), 0f, 0f, w, h);
            box.Fill(Board, edge, edge, w - 2f * edge, h - 2f * edge);
        }
        var pad = h * 0.08f + edge;
        var side = h - 2f * pad;
        box.Picture(Texture(HudPictures.Path(Str(data, "image"))), pad, pad, side, side);
        var left = pad * 2f + side;
        var right = w - pad;
        box.Text(Str(data, "name"), Tint(data), left, h * 0.45f, right - left, h * 0.45f, alignLeft: true);
        var under = Str(data, "guild");
        box.Text(under.Length > 0 ? under : Str(data, "tagline"), Tagline, left, pad, right - left, h * 0.3f, alignLeft: true);
    }

    private static void Text(Box box, IReadOnlyDictionary<string, object?> data)
    {
        var size = Number(data, "size");
        var scale = size > 0f ? size : 1f;
        var color = ColorUtility.TryParseHtmlString(Str(data, "color"), out var c) ? c : Color.white;
        var h = Mathf.Min(box.Height, box.Height * 0.66f * scale);
        box.Text(Str(data, "text"), color, 0f, (box.Height - h) / 2f, box.Width, h);
    }

    // A black board: the column titles, then each row, sharing the box's height.
    private static void BoardOf(Box box, IReadOnlyDictionary<string, object?> data)
    {
        var columns = data.TryGetValue("columns", out var c) && c is IReadOnlyList<object?> cl ? cl : Array.Empty<object?>();
        var rows = data.TryGetValue("rows", out var r) && r is IReadOnlyList<object?> rl ? rl : Array.Empty<object?>();
        if (columns.Count == 0) { return; }
        var line = box.Height / (rows.Count + 1);
        var width = box.Width / columns.Count;
        box.Fill(BoardHead, 0f, box.Height - line, box.Width, line);
        box.Fill(Board, 0f, 0f, box.Width, box.Height - line);
        for (var i = 0; i < columns.Count; i++)
        {
            box.Text(Convert.ToString(columns[i], CultureInfo.InvariantCulture) ?? "", HeadText, i * width, box.Height - line, width, line, inset: 0.15f);
        }
        for (var row = 0; row < rows.Count; row++)
        {
            if (rows[row] is not IReadOnlyList<object?> cells) { continue; }
            for (var i = 0; i < columns.Count && i < cells.Count; i++)
            {
                var (text, color) = cells[i] is IReadOnlyDictionary<string, object?> m
                    ? (Str(m, "text"), ColorUtility.TryParseHtmlString(Str(m, "color"), out var cc) ? cc : Color.white)
                    : (Convert.ToString(cells[i], CultureInfo.InvariantCulture) ?? "", Color.white);
                box.Text(text, color, i * width, box.Height - (row + 2) * line, width, line, inset: 0.15f);
            }
        }
    }

    // The item's colour, white without one.
    private static Color Tint(IReadOnlyDictionary<string, object?> data) => ColorUtility.TryParseHtmlString(Str(data, "color"), out var c) ? c : Color.white;

    // Two chevrons pointing down, white, drawn once.
    private static Texture2D ChevronPicture()
    {
        const string key = "chevrons";
        if (Pictures.TryGetValue(key, out var known) && known != null) { return known; }
        var mask = Chevrons.Mask(ChevronSide);
        var pixels = new Color32[mask.Length];
        // A texture's rows run from the bottom.
        for (var y = 0; y < ChevronSide; y++)
        {
            for (var x = 0; x < ChevronSide; x++) { pixels[(ChevronSide - 1 - y) * ChevronSide + x] = new Color32(255, 255, 255, mask[y * ChevronSide + x]); }
        }
        var texture = new Texture2D(ChevronSide, ChevronSide, TextureFormat.RGBA32, mipChain: true) { wrapMode = TextureWrapMode.Clamp, name = "ProLeak.Ground." + key };
        texture.SetPixels32(pixels);
        texture.Apply(updateMipmaps: true);
        Pictures[key] = texture;
        return texture;
    }

    // A picture of the game's UI folder, read once (when solid, its copy with every pixel of any
    // opacity fully opaque, made once: SolidPixels); null when it cannot be read.
    private static Texture2D? Texture(string path, bool solid = false)
    {
        var key = solid ? "solid:" + path : path;
        if (Pictures.TryGetValue(key, out var known)) { return known; }
        Texture2D? texture = null;
        var file = Path.GetFullPath(Path.Combine(Root, path));
        var inside = Root.Length > 0 && file.StartsWith(Path.GetFullPath(Root), StringComparison.Ordinal);
        if (inside && !path.Contains("..") && File.Exists(file))
        {
            texture = new Texture2D(2, 2, TextureFormat.RGBA32, mipChain: true) { wrapMode = TextureWrapMode.Clamp, name = "ProLeak.Ground." + path };
            if (!texture.LoadImage(File.ReadAllBytes(file)))
            {
                UnityEngine.Object.Destroy(texture);
                texture = null;
            }
            else if (solid)
            {
                var pixels = texture.GetPixels32();
                var rgba = new byte[pixels.Length * 4];
                for (var i = 0; i < pixels.Length; i++) { (rgba[i * 4], rgba[i * 4 + 1], rgba[i * 4 + 2], rgba[i * 4 + 3]) = (pixels[i].r, pixels[i].g, pixels[i].b, pixels[i].a); }
                AlphaStretch.Solid(rgba);
                for (var i = 0; i < pixels.Length; i++) { pixels[i].a = rgba[i * 4 + 3]; }
                texture.SetPixels32(pixels);
                texture.Apply(updateMipmaps: true);
            }
        }
        Pictures[key] = texture;
        return texture;
    }

    private static Vector3 Point(object? corner) => corner is IReadOnlyList<object?> p && p.Count == 3
        ? new Vector3(Convert.ToSingle(p[0], CultureInfo.InvariantCulture), Convert.ToSingle(p[1], CultureInfo.InvariantCulture), Convert.ToSingle(p[2], CultureInfo.InvariantCulture))
        : Vector3.zero;

    private static float Number(IReadOnlyDictionary<string, object?> d, string key) =>
        d.TryGetValue(key, out var v) && v != null ? Convert.ToSingle(v, CultureInfo.InvariantCulture) : 0f;

    private static string Str(IReadOnlyDictionary<string, object?> d, string key) =>
        d.TryGetValue(key, out var v) && v != null ? Convert.ToString(v, CultureInfo.InvariantCulture) ?? "" : "";

    private static Mesh Quad()
    {
        if (_quad != null) { return _quad; }
        _quad = new Mesh { name = "ProLeak.Ground.Quad" };
        _quad.vertices = new[] { new Vector3(0f, 0f, 0f), new Vector3(1f, 0f, 0f), new Vector3(1f, 1f, 0f), new Vector3(0f, 1f, 0f) };
        _quad.uv = new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f) };
        _quad.triangles = new[] { 0, 2, 1, 0, 3, 2 };
        _quad.RecalculateBounds();
        return _quad;
    }

    // Half of the unit square, cut from the top-right corner to the bottom-left (the quad's own two
    // triangles): the top-left half or the bottom-right. A picture on it fills TypeIcon of the square
    // a side, in that half's corner, its far corner cut off.
    private static Mesh Half(bool upper)
    {
        if (Halves.TryGetValue(upper, out var known) && known != null) { return known; }
        var corners = upper
            ? new[] { new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f) }
            : new[] { new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(1f, 0f) };
        var origin = upper ? new Vector2(0f, 1f - TypeIcon) : new Vector2(1f - TypeIcon, 0f);
        var mesh = new Mesh { name = "ProLeak.Ground.Half." + (upper ? "Upper" : "Lower") };
        mesh.vertices = corners.Select(c => new Vector3(c.x, c.y, 0f)).ToArray();
        mesh.uv = corners.Select(c => (c - origin) / TypeIcon).ToArray();
        mesh.triangles = new[] { 0, 1, 2 };
        mesh.RecalculateBounds();
        Halves[upper] = mesh;
        return mesh;
    }

    private static Material Flat(GroundLayer mode)
    {
        if (Flats.TryGetValue(mode, out var known) && known != null) { return known; }
        var material = new Material(Shader.Find("UI/Default")) { name = "ProLeak.Ground." + mode };
        Depth(material, mode);
        Flats[mode] = material;
        return material;
    }

    private static void Depth(Material material, GroundLayer mode)
    {
        material.SetFloat("unity_GUIZTestMode", GroundLayers.DepthTested(mode) ? DepthTested : Undepth);
        material.renderQueue = GroundLayers.Queue(mode);
    }

    /// <summary>A box of the given size in map units, its origin at its bottom-left corner, its parts laid in order, each over the last.</summary>
    private sealed class Box
    {
        private readonly Transform _root;
        private readonly float _opacity;
        private readonly GroundLayer _mode;
        private int _order;

        public Box(Transform root, float width, float height, float opacity, GroundLayer mode)
        {
            _root = root;
            _mode = mode;
            Width = width;
            Height = height;
            _opacity = Mathf.Clamp01(opacity);
        }

        public float Width { get; }
        public float Height { get; }

        private GameObject Part(string name, float x, float y)
        {
            var go = new GameObject(name) { layer = _root.gameObject.layer };
            go.transform.SetParent(_root, worldPositionStays: false);
            go.transform.localPosition = new Vector3(x - Width / 2f, y - Height / 2f, -Step * ++_order);
            go.transform.localRotation = Quaternion.identity;
            return go;
        }

        public GameObject Fill(Color color, float x, float y, float w, float h) => Quad(null, color, x, y, w, h);

        public void Picture(Texture2D? texture, float x, float y, float w, float h) => Picture(texture, x, y, w, h, Color.white);

        public void Picture(Texture2D? texture, float x, float y, float w, float h, Color tint)
        {
            if (texture != null) { Quad(texture, tint, x, y, w, h); }
        }

        /// <summary>A picture (or, without one, a colour) over half the rectangle: its top-left half (<paramref name="upper"/>) or its bottom-right (GroundArt.Half).</summary>
        public void Half(Texture2D? texture, Color tint, float x, float y, float w, float h, bool upper) => Quad(texture, tint, x, y, w, h, GroundArt.Half(upper));

        private GameObject Quad(Texture2D? texture, Color color, float x, float y, float w, float h, Mesh? mesh = null)
        {
            var go = Part("Quad", x, y);
            go.transform.localScale = new Vector3(w, h, 1f);
            go.AddComponent<MeshFilter>().sharedMesh = mesh != null ? mesh : GroundArt.Quad();
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = Flat(_mode);
            r.sortingOrder = _order;
            var block = _block ??= new MaterialPropertyBlock();
            block.Clear();
            block.SetTexture("_MainTex", texture != null ? texture : Texture2D.whiteTexture);
            block.SetColor("_Color", new Color(color.r, color.g, color.b, color.a * _opacity));
            r.SetPropertyBlock(block);
            return go;
        }

        // Text as Label lays it, with a halo: as many copies in black around it, each moved that share
        // of its height.
        public void Text(string text, Color color, float x, float y, float w, float h, bool alignLeft = false, float inset = 0.05f, float outline = 0.2f,
            TextAlignmentOptions? align = null, float halo = 0f)
        {
            if (text.Length == 0) { return; }
            var main = Label(text, color, x, y, w, h, alignLeft, inset, outline, align, null);
            if (halo <= 0f) { return; }
            // A black halo: the text again in black, moved a little each way, behind it. It edges the
            // glyphs whatever the font's shader draws of an outline.
            main.ForceMeshUpdate();
            var size = main.fontSize;
            var d = h * halo;
            foreach (var (dx, dy) in Around)
            {
                Label(text, Color.black, x + dx * d, y + dy * d, w, h, alignLeft, inset, outline, align, size);
            }
            // Over its halo.
            main.transform.localPosition = main.transform.localPosition with { z = -Step * ++_order };
            main.sortingOrder = _order;
            Depth(main.fontMaterial, _mode);
            main.fontMaterial.renderQueue += _order;
        }

        // Eight ways around a point, a unit away.
        private static readonly (float X, float Y)[] Around =
        {
            (1f, 0f), (-1f, 0f), (0f, 1f), (0f, -1f), (0.71f, 0.71f), (-0.71f, 0.71f), (0.71f, -0.71f), (-0.71f, -0.71f),
        };

        // Text fitted to its rectangle (less an inset on each side, a share of its height), bold,
        // outlined in black (a share of the glyphs' size, as TextMeshPro's outline width); at
        // <paramref name="size"/> when given.
        private TextMeshPro Label(string text, Color color, float x, float y, float w, float h, bool alignLeft, float inset, float outline,
            TextAlignmentOptions? align, float? size)
        {
            var pad = h * inset;
            var go = Part("Text", x + w / 2f, y + h / 2f);
            var tmp = go.AddComponent<TextMeshPro>();
            tmp.rectTransform.sizeDelta = new Vector2(Mathf.Max(0.01f, w - 2f * pad), Mathf.Max(0.01f, h - 2f * pad));
            tmp.text = text;
            tmp.richText = false;
            tmp.enableWordWrapping = false;
            tmp.overflowMode = TextOverflowModes.Ellipsis;
            if (size is { } fixedSize)
            {
                tmp.enableAutoSizing = false;
                tmp.fontSize = fixedSize;
            }
            else
            {
                tmp.enableAutoSizing = true;
                tmp.fontSizeMin = 0.05f;
                tmp.fontSizeMax = 200f;
            }
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = align ?? (alignLeft ? TextAlignmentOptions.MidlineLeft : TextAlignmentOptions.Midline);
            tmp.color = new Color(color.r, color.g, color.b, color.a * _opacity);
            tmp.outlineWidth = outline;
            tmp.outlineColor = new Color32(0, 0, 0, 255);
            tmp.sortingOrder = _order;
            Depth(tmp.fontMaterial, _mode);
            tmp.fontMaterial.renderQueue += _order;
            return tmp;
        }
    }
}
