using System;
using System.Collections.Generic;
using System.Linq;
using ProLeak.Core.Text;

namespace ProLeak.Core.World;

/// <summary>One unit as the game held it in one frame.</summary>
public sealed class UnitState
{
    public short Id { get; set; }
    public string Type { get; set; } = "";
    public ushort Owner { get; set; }

    /// <summary>The player whose colour the unit wears: for a mercenary, the player who sent it.</summary>
    public ushort Color { get; set; }
    public string Class { get; set; } = "";
    public float Hp { get; set; }
    public float MaxHp { get; set; }
    public float Mana { get; set; }
    public float MaxMana { get; set; }
    public float X { get; set; }
    public float Z { get; set; }
    public bool Alive { get; set; }

    /// <summary>A placed fighter the game hides while its wave fighter fights.</summary>
    public bool Hidden { get; set; }

    /// <summary>The legion spell placed on this fighter (it carries the spell's hero ability), or "".</summary>
    public string Spell { get; set; } = "";

    /// <summary>
    /// The frame this id was first seen alive after being dead or absent. A new unit on a reused id
    /// gets a new generation; an upgrade (same unit, new type) keeps it.
    /// </summary>
    public long Generation { get; set; }

    public short Tower { get; set; } = -1;

    /// <summary>True for a wave fighter, also when this client does not hold its placed fighter (<see cref="Tower"/> is then -1).</summary>
    public bool Fights { get; set; }

    public short Fighter { get; set; } = -1;
    public short Target { get; set; } = -1;
    public IReadOnlyList<short> TargetedBy { get; set; } = Array.Empty<short>();
    public IReadOnlyList<string> Upgrades { get; set; } = Array.Empty<string>();
    public IReadOnlyList<string> Researches { get; set; } = Array.Empty<string>();
    public IReadOnlyList<string> Abilities { get; set; } = Array.Empty<string>();
    public IReadOnlyDictionary<string, int> Buffs { get; set; } = new Dictionary<string, int>();

    internal Dictionary<string, object?> ToMap() => new()
    {
        ["id"] = Id, ["type"] = Type, ["owner"] = Owner, ["class"] = Class,
        ["hp"] = Finite(Hp), ["max_hp"] = Finite(MaxHp), ["mana"] = Finite(Mana), ["max_mana"] = Finite(MaxMana),
        ["x"] = Finite(X), ["z"] = Finite(Z), ["alive"] = Alive, ["hidden"] = Hidden, ["spell"] = Spell, ["generation"] = Generation,
        ["placed"] = Tower, ["fights"] = Fights, ["wave_fighter"] = Fighter, ["target"] = Target, ["targeted_by"] = TargetedBy,
        ["upgrades"] = Upgrades, ["researches"] = Researches, ["abilities"] = Abilities, ["buffs"] = Buffs,
    };

    internal static double Finite(float v) => float.IsNaN(v) || float.IsInfinity(v) ? 0 : v;
}

/// <summary>One player as the game held it in one frame.</summary>
public sealed class PlayerState
{
    public ushort Slot { get; set; }
    public string Name { get; set; } = "";
    public int Team { get; set; }
    public int Gold { get; set; }
    public int Mythium { get; set; }
    public int Income { get; set; }
    public float Workers { get; set; }
    public int Food { get; set; }
    public int FoodCap { get; set; }
    public int Value { get; set; }
    public bool Connected { get; set; }
    public bool Afk { get; set; }
    public ushort Attacking { get; set; }
    public ushort Defending { get; set; }
    public string Legion { get; set; } = "";
    public string Mastermind { get; set; } = "";
    public string Spell { get; set; } = "";
    /// <summary>The legion spells offered to the player, as the game last sent them.</summary>
    public IReadOnlyList<string> SpellChoices { get; set; } = Array.Empty<string>();
    public IReadOnlyList<string> Rolls { get; set; } = Array.Empty<string>();
    public IReadOnlyDictionary<string, int> KingUpgrades { get; set; } = new Dictionary<string, int>();
    public IReadOnlyDictionary<int, IReadOnlyList<string>> MercsSent { get; set; } = new Dictionary<int, IReadOnlyList<string>>();
    public IReadOnlyDictionary<int, IReadOnlyList<string>> MercsReceived { get; set; } = new Dictionary<int, IReadOnlyList<string>>();
    /// <summary>By wave, the king upgrades (research ids) the player bought, as the lane they attack is shown them.</summary>
    public IReadOnlyDictionary<int, IReadOnlyList<string>> KingUpgradesSent { get; set; } = new Dictionary<int, IReadOnlyList<string>>();
    /// <summary>By wave, the king upgrades the player's attacker bought, as the game shows them to this player.</summary>
    public IReadOnlyDictionary<int, IReadOnlyList<string>> KingUpgradesReceived { get; set; } = new Dictionary<int, IReadOnlyList<string>>();
    public IReadOnlyDictionary<int, float> Leaked { get; set; } = new Dictionary<int, float>();
    public IReadOnlyList<short> Selected { get; set; } = Array.Empty<short>();

    /// <summary>
    /// True when the game keeps this player's economy from the local player (an enemy, while the
    /// local player plays rather than watches): its gold, mythium, income, workers, supply and value
    /// are not the player's.
    /// </summary>
    public bool Secret { get; set; }

    /// <summary>
    /// For a player the game keeps their lane from: their fighters as the game's scoreboard (Tab) last
    /// showed them, at the start of their last fight. Empty for the others.
    /// </summary>
    public IReadOnlyList<BuildSpot> Build { get; set; } = Array.Empty<BuildSpot>();

    /// <summary>The rerolls the player made (<see cref="GameIds.Rerolls"/>), -1 for a player the game keeps their roll from.</summary>
    public int Rerolls { get; set; } = -1;

    /// <summary>The player's rating as the game's loading screen showed it, 0 when it showed none.</summary>
    public int Rating { get; set; }
    /// <summary>The game's rank icon for the rating (<c>icons/Ranks/Gold.png</c>), its division (<c>II</c>, "" above the divisions) and its colour (<c>e3bd59</c>).</summary>
    public string RankIcon { get; set; } = "";
    public string RankDivision { get; set; } = "";
    public string RankColor { get; set; } = "";
    /// <summary>The player's avatar and picture (the legion or playstyle icon) as the game names them, under its HUD images.</summary>
    public string Avatar { get; set; } = "";
    public string Image { get; set; } = "";

    /// <summary>The lane rectangle: x0, z0, x1, z1.</summary>
    public IReadOnlyList<float> Lane { get; set; } = Array.Empty<float>();

    internal Dictionary<string, object?> ToMap() => new()
    {
        ["slot"] = Slot, ["name"] = Name, ["team"] = Team, ["gold"] = Gold, ["mythium"] = Mythium, ["income"] = Income,
        ["workers"] = UnitState.Finite(Workers), ["food"] = Food, ["food_cap"] = FoodCap, ["value"] = Value,
        ["connected"] = Connected, ["afk"] = Afk, ["attacking"] = Attacking, ["defending"] = Defending,
        ["legion"] = Legion, ["mastermind"] = Mastermind, ["spell"] = Spell, ["spell_choices"] = SpellChoices, ["rolls"] = Rolls,
        ["king_upgrades"] = KingUpgrades,
        ["mercs_sent"] = ByWave(MercsSent), ["mercs_received"] = ByWave(MercsReceived),
        ["leaked"] = Leaked.ToDictionary(kv => kv.Key.ToString(System.Globalization.CultureInfo.InvariantCulture),
            kv => Boxed(UnitState.Finite(kv.Value))),
        ["selected"] = Selected, ["lane"] = Lane.Select(UnitState.Finite).ToList(),
    };

    private static Dictionary<string, object?> ByWave(IReadOnlyDictionary<int, IReadOnlyList<string>> lists) =>
        lists.ToDictionary(kv => kv.Key.ToString(System.Globalization.CultureInfo.InvariantCulture), kv => Boxed(kv.Value));

    private static object? Boxed<T>(T value) => value;
}

/// <summary>A fighter of a player's last build: its type and its tile's centre.</summary>
public sealed class BuildSpot
{
    public string Type { get; set; } = "";
    public float X { get; set; }
    public float Z { get; set; }
}

/// <summary>A team and its king.</summary>
public sealed class TeamState
{
    public int Id { get; set; }
    public IReadOnlyList<ushort> Players { get; set; } = Array.Empty<ushort>();
    public short King { get; set; } = -1;

    internal Dictionary<string, object?> ToMap() => new() { ["id"] = Id, ["players"] = Players, ["king"] = King };
}

/// <summary>Everything the world API reads in one frame.</summary>
public sealed class WorldFrame
{
    public long Frame { get; set; }
    public int Wave { get; set; }

    /// <summary>"build", "fight" or "none".</summary>
    public string Phase { get; set; } = "none";

    /// <summary>The seconds the game's wave timer shows, and whether it stands still.</summary>
    public int Countdown { get; set; }
    public bool CountdownPaused { get; set; }

    /// <summary>
    /// The seconds the wave timer shows at <paramref name="renderTime"/> for a timer ending at
    /// <paramref name="endTick"/> (both in milliseconds), rounded as the game rounds them; 0
    /// without a timer or once it ran out.
    /// </summary>
    public static int CountdownAt(long endTick, long renderTime) =>
        endTick <= 0 || renderTime > endTick ? 0 : Convert.ToInt32(Math.Round((endTick - renderTime) / 1000.0, 0, MidpointRounding.AwayFromZero));

    /// <summary>
    /// The area the game's camera asks the server for (x0, z0, x1, z1): the server keeps the units
    /// inside it up to date, and hides the others from the client. Empty when unknown.
    /// </summary>
    public IReadOnlyList<float> View { get; set; } = Array.Empty<float>();

    /// <summary>The enemies left on the west and the east side in a fight, as the game's header counts them.</summary>
    public int EnemiesWest { get; set; }
    public int EnemiesEast { get; set; }

    public IReadOnlyList<PlayerState> Players { get; set; } = Array.Empty<PlayerState>();
    public IReadOnlyList<TeamState> Teams { get; set; } = Array.Empty<TeamState>();
    public IReadOnlyList<UnitState> Units { get; set; } = Array.Empty<UnitState>();

    /// <summary>
    /// Sets each player's sent mercenaries to what the player they attack received: the client is
    /// told only what each player receives.
    /// </summary>
    public void FillSentFromReceived()
    {
        foreach (var p in Players)
        {
            var target = Players.FirstOrDefault(t => t.Slot == p.Attacking && t.Slot != p.Slot);
            p.MercsSent = target?.MercsReceived ?? new Dictionary<int, IReadOnlyList<string>>();
            p.KingUpgradesSent = target?.KingUpgradesReceived ?? new Dictionary<int, IReadOnlyList<string>>();
        }
    }

    /// <summary>The same world with no units: what a plugin reads of the players, teams, wave and phase.</summary>
    public WorldFrame WithoutUnits() => new() { Frame = Frame, Wave = Wave, Phase = Phase, Players = Players, Teams = Teams };

    public string ToJson() => Json.Write(new Dictionary<string, object?>
    {
        ["frame"] = Frame, ["wave"] = Wave, ["phase"] = Phase,
        ["players"] = Players.Select(p => p.ToMap()).ToList(),
        ["teams"] = Teams.Select(t => t.ToMap()).ToList(),
        ["units"] = Units.Select(u => u.ToMap()).ToList(),
    });
}
