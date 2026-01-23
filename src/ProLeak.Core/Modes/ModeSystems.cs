using System;
using System.Collections.Generic;

namespace ProLeak.Core.Modes;

/// <summary>
/// The systems of the local server a game mode can switch off, each on by default. The session
/// (connection, loading, clock, pause) always runs and is not listed.
/// </summary>
public sealed class ModeSystems
{
    public static readonly IReadOnlyList<string> Names = new[]
    {
        "economy", "building", "waves", "movement", "combat", "mercenaries", "spells", "notices", "bots", "gates",
    };

    private readonly Dictionary<string, bool> _on = new(StringComparer.Ordinal);

    public ModeSystems()
    {
        foreach (var name in Names) { _on[name] = true; }
    }

    /// <summary>The system's switch; a name not in <see cref="Names"/> throws.</summary>
    public bool this[string name]
    {
        get => _on.TryGetValue(name, out var on) ? on : throw Unknown(name);
        set
        {
            if (!_on.ContainsKey(name)) { throw Unknown(name); }
            _on[name] = value;
        }
    }

    public bool Economy => this["economy"];
    public bool Building => this["building"];
    public bool Waves => this["waves"];
    public bool Movement => this["movement"];
    public bool Combat => this["combat"];
    public bool Mercenaries => this["mercenaries"];
    public bool Spells => this["spells"];
    public bool Notices => this["notices"];
    public bool Bots => this["bots"];
    public bool Gates => this["gates"];

    private static ArgumentException Unknown(string name) =>
        new($"there is no system '{name}' to switch; the systems are {string.Join(", ", Names)}", nameof(name));
}
