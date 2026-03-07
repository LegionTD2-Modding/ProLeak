using System;
using System.Collections.Generic;
using System.Linq;

namespace ProLeak.Core.Cosmetics;

/// <summary>
/// The game sounds a plugin may put its own sound in place of: music, the effect, buff, aura and
/// legion spell sounds, the environment and the announcer's campaign and tutorial lines. A unit's
/// sounds (its voice, its attacks, its gear) come with the units and the skins the game sells, so
/// they stay the game's. Any other path is refused.
/// </summary>
public static class SoundRules
{
    /// <summary>The folders of the game's sound bank whose sounds may be replaced.</summary>
    public static readonly IReadOnlyList<string> Folders = new[]
    {
        "Sounds/Music/", "Sounds/Effects/", "Sounds/Buffs/", "Sounds/Auras/", "Sounds/Powerups/", "Sounds/Mastermind/",
        "Sounds/Environment/", "Sounds/Extras/", "Sounds/Campaign/", "Sounds/Tutorial/",
    };

    /// <summary>The folders of the units' own sounds.</summary>
    public static readonly IReadOnlyList<string> UnitFolders = new[] { "Sounds/Units/", "Sounds/Missiles/", "Sounds/Equips/" };

    /// <summary>Why a plugin may not replace the game sound at <paramref name="path"/>, or null when it may.</summary>
    public static string? Refusal(string path)
    {
        if (string.IsNullOrEmpty(path) || path.Contains("..") || path.Contains("\\") || path.StartsWith("/", StringComparison.Ordinal))
        {
            return $"'{path}' is no path in the game's sound bank (such as Sounds/Music/Menu)";
        }
        if (UnitFolders.Any(f => path.StartsWith(f, StringComparison.Ordinal)))
        {
            return $"{path} is a unit's sound: units and their skins keep the sounds the game gives them";
        }
        return Folders.Any(f => path.StartsWith(f, StringComparison.Ordinal) && path.Length > f.Length)
            ? null
            : $"{path} is not in a folder whose sounds can be replaced ({string.Join(", ", Folders)})";
    }
}

/// <summary>
/// The game sounds plugins replaced, each held by one plugin until it lets go or unloads. A target
/// is a sound bank path, or <c>ui:</c> and a UI sound's name.
/// </summary>
public sealed class SoundReplacements
{
    private readonly Dictionary<string, (string Owner, long Sound)> _held = new(StringComparer.Ordinal);

    /// <summary>The plugin holding <paramref name="target"/>, or null.</summary>
    public string? Holder(string target) => _held.TryGetValue(target, out var h) ? h.Owner : null;

    /// <summary>
    /// <paramref name="owner"/> puts <paramref name="sound"/> in place of <paramref name="target"/>;
    /// another plugin's replacement is refused with its name. The plugin's own one is replaced.
    /// </summary>
    public void Hold(string owner, string target, long sound)
    {
        if (Holder(target) is { } other && other != owner) { throw new InvalidOperationException($"{target} is already replaced by {other}"); }
        _held[target] = (owner, sound);
    }

    /// <summary>Lets go of the target; false when <paramref name="owner"/> did not hold it.</summary>
    public bool Release(string owner, string target)
    {
        if (Holder(target) != owner) { return false; }
        _held.Remove(target);
        return true;
    }

    /// <summary>The targets <paramref name="owner"/> holds.</summary>
    public IReadOnlyList<string> HeldBy(string owner) => _held.Where(kv => kv.Value.Owner == owner).Select(kv => kv.Key).ToList();

    /// <summary>The targets holding <paramref name="sound"/>.</summary>
    public IReadOnlyList<string> Using(long sound) => _held.Where(kv => kv.Value.Sound == sound).Select(kv => kv.Key).ToList();
}
