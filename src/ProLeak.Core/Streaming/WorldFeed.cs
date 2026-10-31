using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using ProLeak.Core.Text;
using ProLeak.Core.World;

namespace ProLeak.Core.Streaming;

/// <summary>
/// The world as the leak stream shares it: the whole state (<c>world</c>) when a game is first
/// sent, then what changed (<c>world.update</c>), then <c>world.end</c> once no game is shown.
/// A unit whose generation changed (an id the game gave to a new unit) is sent whole. Positions
/// are rounded to 0.01 and health to 0.1, so a unit standing still sends nothing.
/// </summary>
public sealed class WorldFeed
{
    // The game's unit classes, as the world API names their kinds.
    private static readonly IReadOnlyDictionary<string, string> Kinds = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["ai_fighter"] = "fighter", ["ai_attacker"] = "mercenary", ["ai_creature"] = "wave",
        ["ai_worker"] = "worker", ["ai_king"] = "king",
    };

    private Dictionary<string, object?> _game = new();
    private readonly Dictionary<ushort, Dictionary<string, object?>> _players = new();
    private readonly Dictionary<short, Dictionary<string, object?>> _units = new();
    private string _teams = "";
    private bool _mapEmpty;
    private bool _sending;
    private bool _whole = true;

    /// <summary>The next frame is sent whole: a new game, or a client that has no state yet.</summary>
    public void Reset() => _whole = true;

    /// <summary>
    /// The message for <paramref name="now"/>, or null when there is nothing to send.
    /// <paramref name="regions"/> is read only for a whole state.
    /// </summary>
    public string? Next(WorldFrame? now, Func<IReadOnlyDictionary<string, IReadOnlyList<float>>> regions, bool full, string time)
    {
        if (now == null)
        {
            if (!_sending) { return null; }
            _sending = false;
            _whole = true;
            Forget();
            return Json.Write(new Dictionary<string, object?> { ["type"] = "world.end", ["time"] = time });
        }
        var game = Game(now);
        var players = now.Players.ToDictionary(p => p.Slot, Player);
        var units = new Dictionary<short, Dictionary<string, object?>>();
        foreach (var u in now.Units) { units[u.Id] = Unit(u); }
        var teams = now.Teams.Select(t => Box(new Dictionary<string, object?> { ["id"] = t.Id, ["players"] = t.Players, ["king"] = t.King })).ToList();
        var teamsJson = Json.Write(teams);
        if (full || _whole || !_sending)
        {
            Keep(game, players, units, teamsJson);
            _sending = true;
            _whole = false;
            var map = Map(regions());
            _mapEmpty = map.Count == 0;
            return Json.Write(new Dictionary<string, object?>
            {
                ["type"] = "world", ["frame"] = now.Frame, ["time"] = time, ["game"] = game,
                ["map"] = new Dictionary<string, object?> { ["regions"] = map },
                ["players"] = players.Values.Select(Box).ToList(),
                ["teams"] = teams,
                ["units"] = units.Values.Select(Box).ToList(),
            });
        }
        var message = new Dictionary<string, object?> { ["type"] = "world.update", ["frame"] = now.Frame, ["time"] = time };
        var changed = false;
        // A game shown before its map has loaded has no regions yet: they go out once it has.
        if (_mapEmpty && Map(regions()) is { Count: > 0 } loaded)
        {
            message["map"] = new Dictionary<string, object?> { ["regions"] = loaded };
            _mapEmpty = false;
            changed = true;
        }
        if (Changes(_game, game) is { } g)
        {
            message["game"] = g;
            changed = true;
        }
        var playerChanges = new Dictionary<string, object?>();
        foreach (var kv in players)
        {
            var delta = _players.TryGetValue(kv.Key, out var before) ? Changes(before, kv.Value) : kv.Value;
            if (delta != null) { playerChanges[kv.Key.ToString(CultureInfo.InvariantCulture)] = delta; }
        }
        if (playerChanges.Count > 0)
        {
            message["players"] = playerChanges;
            changed = true;
        }
        if (teamsJson != _teams)
        {
            message["teams"] = teams;
            changed = true;
        }
        var unitChanges = new Dictionary<string, object?>();
        foreach (var kv in units)
        {
            var whole = !_units.TryGetValue(kv.Key, out var before) || !Same(before["gen"], kv.Value["gen"]);
            var delta = whole ? kv.Value : Changes(before!, kv.Value);
            if (delta != null) { unitChanges[kv.Key.ToString(CultureInfo.InvariantCulture)] = delta; }
        }
        if (unitChanges.Count > 0)
        {
            message["units"] = unitChanges;
            changed = true;
        }
        var gone = _units.Keys.Where(id => !units.ContainsKey(id)).OrderBy(id => id).Select(id => Box(id)).ToList();
        if (gone.Count > 0)
        {
            message["gone"] = gone;
            changed = true;
        }
        Keep(game, players, units, teamsJson);
        return changed ? Json.Write(message) : null;
    }

    private void Keep(Dictionary<string, object?> game, Dictionary<ushort, Dictionary<string, object?>> players,
        Dictionary<short, Dictionary<string, object?>> units, string teams)
    {
        _game = game;
        _players.Clear();
        foreach (var kv in players) { _players[kv.Key] = kv.Value; }
        _units.Clear();
        foreach (var kv in units) { _units[kv.Key] = kv.Value; }
        _teams = teams;
    }

    private void Forget()
    {
        _game = new Dictionary<string, object?>();
        _players.Clear();
        _units.Clear();
        _teams = "";
    }

    private static Dictionary<string, object?> Map(IReadOnlyDictionary<string, IReadOnlyList<float>> regions) =>
        regions.ToDictionary(kv => kv.Key, kv => Box(kv.Value.Select(Round2).ToList()));

    private static Dictionary<string, object?> Game(WorldFrame w) => new()
    {
        ["wave"] = w.Wave, ["phase"] = w.Phase, ["countdown"] = w.Countdown, ["paused"] = w.CountdownPaused,
        ["enemies"] = new Dictionary<string, object?> { ["west"] = w.EnemiesWest, ["east"] = w.EnemiesEast },
        ["view"] = w.View.Select(Round2).ToList(),
    };

    private static Dictionary<string, object?> Player(PlayerState p) => new()
    {
        ["slot"] = p.Slot, ["name"] = p.Name, ["team"] = p.Team,
        ["gold"] = Known(p, p.Gold), ["mythium"] = Known(p, p.Mythium), ["income"] = Known(p, p.Income),
        ["workers"] = Known(p, Round1(p.Workers)), ["food"] = Known(p, p.Food), ["food_cap"] = Known(p, p.FoodCap),
        ["value"] = Known(p, p.Value),
        ["connected"] = p.Connected, ["afk"] = p.Afk, ["legion"] = p.Legion, ["mastermind"] = p.Mastermind, ["rolls"] = p.Rolls,
        ["spell"] = p.Spell, ["rerolls"] = Rerolls(p), ["attacking"] = p.Attacking, ["defending"] = p.Defending,
        ["leaked"] = p.Leaked.ToDictionary(kv => Key(kv.Key), kv => Box(Round1(kv.Value))),
        ["sent"] = p.MercsSent.ToDictionary(kv => Key(kv.Key), kv => Box(kv.Value)),
        ["received"] = p.MercsReceived.ToDictionary(kv => Key(kv.Key), kv => Box(kv.Value)),
        ["king_upgrades"] = p.KingUpgrades.ToDictionary(kv => kv.Key, kv => Box(kv.Value)),
        ["king_sent"] = p.KingUpgradesSent.ToDictionary(kv => Key(kv.Key), kv => Box(kv.Value)),
        ["king_received"] = p.KingUpgradesReceived.ToDictionary(kv => Key(kv.Key), kv => Box(kv.Value)),
        ["lane"] = p.Lane.Select(Round2).ToList(),
        ["rating"] = p.Rating,
        ["rank"] = new Dictionary<string, object?> { ["icon"] = p.RankIcon, ["division"] = p.RankDivision, ["color"] = p.RankColor },
        ["avatar"] = p.Avatar, ["image"] = p.Image,
        ["build"] = p.Build.Select(b => Box(new Dictionary<string, object?> { ["type"] = b.Type, ["x"] = Round2(b.X), ["z"] = Round2(b.Z) })).ToList(),
    };

    // The re-rolls a player used (the game counts those left of the most), null without a count.
    private static object? Rerolls(PlayerState p) => p.RerollsMax < 0 || p.RerollsRemaining < 0 ? null
        : new Dictionary<string, object?> { ["used"] = p.RerollsMax - p.RerollsRemaining, ["left"] = p.RerollsRemaining, ["max"] = p.RerollsMax };

    // One of the player's economy numbers, or null when the game keeps it from the local player.
    private static object? Known<T>(PlayerState p, T value) => p.Secret ? null : Box(value);

    private static Dictionary<string, object?> Unit(UnitState u) => new()
    {
        ["id"] = u.Id, ["gen"] = u.Generation, ["type"] = u.Type, ["kind"] = Kind(u), ["owner"] = u.Owner, ["color"] = u.Color,
        ["x"] = Round2(u.X), ["z"] = Round2(u.Z), ["hp"] = Round1(u.Hp), ["max_hp"] = Round1(u.MaxHp),
        ["alive"] = u.Alive, ["hidden"] = u.Hidden, ["placed"] = u.Tower, ["fighter"] = u.Fighter, ["target"] = u.Target,
        ["mana"] = Round1(u.Mana), ["max_mana"] = Round1(u.MaxMana), ["spell"] = u.Spell,
        ["buffs"] = u.Buffs.OrderBy(kv => kv.Key, StringComparer.Ordinal).ToDictionary(kv => kv.Key, kv => Box(kv.Value)),
    };

    /// <summary>The world API's kind of a unit: a fighter fighting for a placed one is a wave fighter.</summary>
    public static string Kind(UnitState u)
    {
        var kind = Kinds.TryGetValue(u.Class, out var k) ? k : "other";
        return kind == "fighter" && u.Tower >= 0 ? "wave_fighter" : kind;
    }

    private static object? Box<T>(T value) => value;

    private static string Key(int n) => n.ToString(CultureInfo.InvariantCulture);

    private static double Round2(float v) => Math.Round(UnitState.Finite(v), 2);

    private static double Round1(float v) => Math.Round(UnitState.Finite(v), 1);

    // The fields of `now` that differ from `before`; null when none does.
    private static Dictionary<string, object?>? Changes(Dictionary<string, object?> before, Dictionary<string, object?> now)
    {
        Dictionary<string, object?>? delta = null;
        foreach (var kv in now)
        {
            if (before.TryGetValue(kv.Key, out var old) && Same(old, kv.Value)) { continue; }
            delta ??= new Dictionary<string, object?>();
            delta[kv.Key] = kv.Value;
        }
        return delta;
    }

    private static bool Same(object? a, object? b)
    {
        if (a == null || b == null) { return a == null && b == null; }
        if (a is string || a is bool || a.GetType().IsPrimitive) { return a.Equals(b); }
        return Json.Write(a) == Json.Write(b);
    }
}
