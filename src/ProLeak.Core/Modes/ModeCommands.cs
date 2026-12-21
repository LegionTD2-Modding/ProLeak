using System;
using System.Collections.Generic;
using System.Linq;

namespace ProLeak.Core.Modes;

/// <summary>When the debug commands (the cheats) work on a mode's server.</summary>
public enum CheatRule
{
    /// <summary>Never: <c>-debug</c> is refused and each cheat answers that debug mode is off.</summary>
    Off,
    /// <summary>Once a player allowed to cheat types <c>-debug</c>, as in an official custom game.</summary>
    Debug,
    /// <summary>From the start, as in a custom game the game hosts itself.</summary>
    On,
}

/// <summary>
/// The chat commands of a mode's server: when the cheats work, who may use them, and which
/// commands the mode switched off. A command switched off does nothing, as an unknown one.
/// </summary>
public sealed class ModeCommands
{
    /// <summary>The cheats: they work only while debug mode is on.</summary>
    public static readonly IReadOnlyList<string> Cheats = new[]
    {
        "greedisgood", "builder", "wave", "gold", "income", "mythium", "supply", "workers", "nodouble", "goldall", "mythiumall", "start", "clear", "clearwest", "cleareast", "win", "lose", "heal", "healwest", "healeast", "autoheal", "smite", "powerup", "maphack", "mana", "lockwave",
        "sethp", "setdamage", "setaspd", "stacks", "playback", "blitz", "eg", "bigbattle", "mob", "disablecoop",
    };

    /// <summary>
    /// The commands that answer what a player asks and that the Codex leaves out: the ratings, a
    /// wave's units, an attack or defense type, and the waves of a kind.
    /// </summary>
    public static readonly IReadOnlyList<string> Hidden = new[]
    {
        "ratings", "next", "info", "pierce", "piercing", "impact", "magic", "pure", "swift", "natural", "arcane", "fortified", "immaterial", "ranged", "air", "flying", "boss", "miniboss",
    };

    /// <summary>Every command the server answers, the cheats and the hidden ones among them.</summary>
    public static readonly IReadOnlyList<string> Names = new[] { "debug", "ready", "ff", "abandon", "keep", "kills", "dps", "lifetime", "save", "saveplayer", "load", "reload", "loadbest", "skip" }.Concat(Hidden).Concat(Cheats).ToList();

    private readonly HashSet<string> _off = new(StringComparer.Ordinal);

    /// <summary>When the cheats work: once <c>-debug</c> is typed, unless the mode says otherwise.</summary>
    public CheatRule Rule { get; set; } = CheatRule.Debug;

    /// <summary>(slot): whether the player may use the cheats and <c>-debug</c>; unset or null, every player may.</summary>
    public Func<int, bool?>? Allowed;

    /// <summary>Whether the command answers; a name not in <see cref="Names"/> throws.</summary>
    public bool IsOn(string name) => !_off.Contains(Known(name));

    /// <summary>Switches a command on or off; a name not in <see cref="Names"/> throws.</summary>
    public void Switch(string name, bool on)
    {
        if (on) { _off.Remove(Known(name)); }
        else { _off.Add(Known(name)); }
    }

    private static string Known(string name) =>
        name != null && Names.Contains(name, StringComparer.Ordinal)
            ? name
            : throw new ArgumentException($"there is no command '{name}'; the commands are {string.Join(", ", Names)}", nameof(name));
}
