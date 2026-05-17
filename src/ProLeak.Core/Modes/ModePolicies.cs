using System;
using System.Collections.Generic;

namespace ProLeak.Core.Modes;

/// <summary>
/// The rules a game mode can replace, each one decision of the server. Unset, or returning null,
/// the server decides as the official game does. Units are their ids, players their slots.
/// </summary>
public sealed class ModePolicies
{
    /// <summary>(slot, the income it would pay): the gold paid when a wave is cleared.</summary>
    public Func<int, int, int?>? Income;
    /// <summary>(unit, killer, the bounty it would pay): the gold a kill pays.</summary>
    public Func<short, short, int, int?>? Bounty;
    /// <summary>(slot, its gather rate): the workers' mythium rate, 1 as the game.</summary>
    public Func<int, float, float?>? MythiumRate;
    /// <summary>(slot, unit type, x, z): whether the player may place the unit there.</summary>
    public Func<int, string, float, float, bool?>? CanBuild;
    /// <summary>(slot, unit type, its gold cost): what placing it costs.</summary>
    public Func<int, string, int, int?>? Cost;
    /// <summary>(wave, lane): the unit types that come down the lane, in order.</summary>
    public Func<int, int, IReadOnlyList<string>?>? WaveUnits;
    /// <summary>(wave, its build seconds): the build phase before the wave.</summary>
    public Func<int, int, int?>? BuildSeconds;
    /// <summary>(the wave cleared, the next one): the next wave; 0 ends the game.</summary>
    public Func<int, int, int?>? NextWave;
    /// <summary>(unit): the points it walks, in order, instead of its lane's route.</summary>
    public Func<short, IReadOnlyList<(float X, float Z)>?>? Route;
    /// <summary>(the lane that cleared its wave): whether its fighters warp to their side's catch area.</summary>
    public Func<int, bool?>? Warps;
    /// <summary>(attacker, target, the damage it would deal): the damage dealt.</summary>
    public Func<short, short, float, float?>? Damage;
    /// <summary>(unit, the units it could attack): the one it attacks.</summary>
    public Func<short, IReadOnlyList<short>, short?>? Target;
    /// <summary>(slot, mercenary type, its stock): how many the player can hire now.</summary>
    public Func<int, string, int, int?>? Stock;
    /// <summary>(the sender's slot, the lane it would go to): where a mercenary is sent.</summary>
    public Func<int, int, int?>? Delivery;
    /// <summary>(slot, the legion spells offered): the ones offered instead.</summary>
    public Func<int, IReadOnlyList<string>, IReadOnlyList<string>?>? SpellOffer;
    /// <summary>(unit): whether a corridor gate waits for it and sends it through when it opens.</summary>
    public Func<short, bool?>? GateHolds;
    /// <summary>(whether it is the west side's gate, the units it waits for): whether it opens now.</summary>
    public Func<bool, IReadOnlyList<short>, bool?>? GateOpens;

    private static readonly Dictionary<string, string> Names = new(StringComparer.Ordinal)
    {
        [nameof(Income)] = "income", [nameof(Bounty)] = "bounty", [nameof(MythiumRate)] = "mythium_rate",
        [nameof(CanBuild)] = "can_build", [nameof(Cost)] = "cost",
        [nameof(WaveUnits)] = "units", [nameof(BuildSeconds)] = "build_seconds", [nameof(NextWave)] = "next_wave",
        [nameof(Route)] = "route", [nameof(Warps)] = "warps",
        [nameof(Damage)] = "damage", [nameof(Target)] = "target",
        [nameof(Stock)] = "stock", [nameof(Delivery)] = "delivery",
        [nameof(SpellOffer)] = "offer",
        [nameof(GateHolds)] = "holds", [nameof(GateOpens)] = "opens",
    };

    /// <summary>The policy's name in the Python API (<c>MythiumRate</c> is <c>mythium_rate</c>).</summary>
    public static string NameOf(string field) =>
        Names.TryGetValue(field, out var name) ? name : throw new ArgumentException($"no policy {field}", nameof(field));

    /// <summary>Each system's policies, by their Python names.</summary>
    public static readonly IReadOnlyDictionary<string, string[]> BySystem = new Dictionary<string, string[]>(StringComparer.Ordinal)
    {
        ["economy"] = new[] { "income", "bounty", "mythium_rate" },
        ["building"] = new[] { "can_build", "cost" },
        ["waves"] = new[] { "units", "build_seconds", "next_wave" },
        ["movement"] = new[] { "route", "warps" },
        ["combat"] = new[] { "damage", "target" },
        ["mercenaries"] = new[] { "stock", "delivery" },
        ["spells"] = new[] { "offer" },
        ["gates"] = new[] { "holds", "opens" },
    };
}
