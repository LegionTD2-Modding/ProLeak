using System;
using System.Collections.Generic;
using System.Linq;

namespace ProLeak.Core.GameAssets;

/// <summary>The paths a plugin names the game's assets by, and the plugin's own assets' paths.</summary>
public static class AssetPaths
{
    /// <summary>Where a plugin's loaded sound sits among the game's: <c>ProLeak/sounds/</c>, its plugin and its handle.</summary>
    public const string PluginSounds = "ProLeak/sounds/";

    /// <summary>A model of a plugin's bundle: <c>bundle:</c>, the bundle's handle, <c>:</c> and the asset's name.</summary>
    public const string BundlePrefix = "bundle:";

    /// <summary>A UI sound by its name: <c>ui:</c> and the name.</summary>
    public const string UiPrefix = "ui:";

    /// <summary>A unit type's own model, as the game previews it: <c>unit:</c> and the unit type.</summary>
    public const string UnitPrefix = "unit:";

    /// <summary>The unit type a unit model path names, or null for any other path.</summary>
    public static string? UnitType(string path)
    {
        if (!path.StartsWith(UnitPrefix, StringComparison.Ordinal)) { return null; }
        var type = path.Substring(UnitPrefix.Length);
        return type.Length > 0 && type.All(c => (c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || c == '_') ? type : null;
    }

    public static string PluginSound(string owner, long sound) => PluginSounds + owner + "/" + sound.ToString(System.Globalization.CultureInfo.InvariantCulture);

    public static string BundleModel(long bundle, string name) => BundlePrefix + bundle.ToString(System.Globalization.CultureInfo.InvariantCulture) + ":" + name;

    /// <summary>
    /// The scene of <paramref name="scenes"/> (a bundle's scene paths) that <paramref name="name"/>
    /// names, in any case, as the bundle spells it; or null.
    /// </summary>
    public static string? Scene(IEnumerable<string> scenes, string name) =>
        scenes.FirstOrDefault(s => string.Equals(s, name, StringComparison.Ordinal))
        ?? scenes.FirstOrDefault(s => string.Equals(s, name, StringComparison.OrdinalIgnoreCase));

    /// <summary>The bundle handle and asset name of a bundle model path, or null.</summary>
    public static (long Bundle, string Name)? Bundle(string path)
    {
        if (!path.StartsWith(BundlePrefix, StringComparison.Ordinal)) { return null; }
        var rest = path.Substring(BundlePrefix.Length);
        var colon = rest.IndexOf(':');
        return colon > 0 && long.TryParse(rest.Substring(0, colon), System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out var h)
            && colon < rest.Length - 1
            ? (h, rest.Substring(colon + 1))
            : null;
    }

    /// <summary>Whether the path is a plugin's own asset (never one players buy).</summary>
    public static bool IsPlugins(string path) =>
        path.StartsWith(PluginSounds, StringComparison.Ordinal) || path.StartsWith(BundlePrefix, StringComparison.Ordinal);

    /// <summary>Why <paramref name="path"/> names no asset of the game, or null.</summary>
    public static string? Refusal(string path)
    {
        if (string.IsNullOrEmpty(path) || path.Contains("..") || path.Contains("\\") || path.StartsWith("/", StringComparison.Ordinal) || path.EndsWith("/", StringComparison.Ordinal))
        {
            return $"'{path}' is no path of the game's assets (such as Sounds/Music/Menu or Models/Doodads/...)";
        }
        return null;
    }

    /// <summary>Why <paramref name="path"/> names no effect of the game, or null.</summary>
    public static string? EffectRefusal(string path) =>
        Refusal(path) ?? (path.StartsWith("Particles/", StringComparison.Ordinal) && path.EndsWith(".pkfx", StringComparison.Ordinal)
            ? null
            : $"'{path}' is no effect of the game (such as Particles/VFX/Environment/FallingSnow.pkfx)");
}

/// <summary>
/// What plugins changed of the game's assets, each target held by one plugin until it lets go or
/// unloads: a path, a doodad, an effect, the lighting. The value is what the target takes, 0
/// when it needs none.
/// </summary>
public sealed class Replacements
{
    private readonly Dictionary<string, (string Owner, long Value)> _held = new(StringComparer.Ordinal);

    /// <summary>The plugin holding <paramref name="target"/>, or null.</summary>
    public string? Holder(string target) => _held.TryGetValue(target, out var h) ? h.Owner : null;

    /// <summary>
    /// <paramref name="owner"/> gives <paramref name="target"/> <paramref name="value"/>; another
    /// plugin's hold is refused with its name. The plugin's own one is replaced.
    /// </summary>
    public void Hold(string owner, string target, long value)
    {
        if (Holder(target) is { } other && other != owner) { throw new InvalidOperationException($"{target} is already changed by {other}"); }
        _held[target] = (owner, value);
    }

    /// <summary>Lets go of the target; false when <paramref name="owner"/> did not hold it.</summary>
    public bool Release(string owner, string target)
    {
        if (Holder(target) != owner) { return false; }
        _held.Remove(target);
        return true;
    }

    public IReadOnlyList<string> HeldBy(string owner) => _held.Where(kv => kv.Value.Owner == owner).Select(kv => kv.Key).ToList();

    public IReadOnlyList<string> Using(long value) => _held.Where(kv => kv.Value.Value == value).Select(kv => kv.Key).ToList();
}
