using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using aag.Natives;
using aag.Natives.Api;
using aag.Natives.Lib.Properties;
using HarmonyLib;
using ProLeak.Core.World;

namespace ProLeak.Game.World;

/// <summary>
/// Copies the game's player and unit tables into a <see cref="WorldFrame"/>. The only code that
/// reads those game types for the world API. Main thread, after the game has started.
/// </summary>
internal sealed class SnapshotReader
{
    private static readonly string[] KingResearches = { "king_attack_research_id", "king_regen_research_id", "king_spell_research_id" };
    private static readonly string[] KingUpgradeNames = { "attack", "regen", "spell" };

    // Globals and Game are internal game types with static initializers; reached by reflection, never at startup.
    private static readonly System.Reflection.FieldInfo? LaneRegion = GameSurface.Field("world.globals.lane-region");
    private static readonly System.Reflection.PropertyInfo? GameInstance = GameSurface.Property("world.game.z");
    private static readonly System.Reflection.FieldInfo? SelectedField = GameSurface.Field("world.game.selected");

    private readonly Func<bool> _inGame;
    private readonly Func<string, string, bool> _related;
    private readonly Func<string, IReadOnlyCollection<string>> _spellMarks;
    private readonly QuietProbe _probe = new(2);
    private UnitGenerations? _generations;
    private bool _seeding = true;
    private readonly Dictionary<string, string> _classes = new();
    private readonly Func<bool> _started;

    /// <param name="inGame">True while connected to a game server.</param>
    /// <param name="related">True when two unit types are one unit before and after an upgrade or downgrade.</param>
    /// <param name="spellMarks">The abilities a legion spell puts on the fighter it is placed on.</param>
    /// <param name="started">True once the game's HUD may be read (TabBuild).</param>
    public SnapshotReader(Func<bool> inGame, Func<string, string, bool> related, Func<string, IReadOnlyCollection<string>> spellMarks,
        Func<bool> started)
    {
        _inGame = inGame;
        _started = started;
        _related = related;
        _spellMarks = spellMarks;
    }

    /// <summary>The unit on <paramref name="id"/> died or was sold; called from the unit hooks.</summary>
    public void End(short id) => _generations?.End(id);

    // The game's playing players, or null outside a match (asked sparingly, see QuietProbe).
    private IList<ushort>? Playing()
    {
        var now = UnityEngine.Time.realtimeSinceStartup;
        if (!_probe.MayAsk(_inGame(), now)) { return null; }
        var playing = PlayerApi.GetPlayingPlayers();
        var empty = playing == null || playing.Count == 0;
        _probe.Answered(empty, now);
        return empty ? null : playing;
    }

    /// <summary>A new game or a reconnect: every unit seen from now on is new.</summary>
    public void Reset()
    {
        _generations?.Reset();
        _seeding = true;
    }

    /// <summary>
    /// Updates which ids hold a unit. Runs every frame of a game, read or not, so a unit that dies
    /// and a new one on the same id never share a generation.
    /// </summary>
    public void Track()
    {
        if (Playing() != null) { Scan(); }
    }

    private void Scan()
    {
        var props = Snapshot.UnitProperties;
        _generations ??= new UnitGenerations(props.Length, graceFrames: 60, related: _related);
        var frame = UnityEngine.Time.frameCount;
        for (short id = 0; id < props.Length; id++)
        {
            var p = props[id];
            var present = Present(p, id);
            _generations.Observe(id, present, present ? p!.UnitType.Get() ?? "" : "", frame);
        }
        _seeding = false;
    }

    // Active, or a tower the game hid for the wave (its fighter fights in its place).
    private bool Present(UnitProperties? p, short id)
    {
        if (p == null) { return false; }
        if (Snapshot.CachedActive[id]) { return (p.UnitType.Get() ?? "").Length > 0; }
        // Only a unit already present can turn into a hidden tower, except on the first scan of a
        // game, which may start in the middle of a wave.
        return (_seeding || _generations!.Present(id)) && Hidden(p) && (p.UnitType.Get() ?? "").Length > 0;
    }

    private static bool Hidden(UnitProperties p) => (p.Flags.Get() & TargetFilter.Hidden) != 0;

    public WorldFrame? Read(long frame) => Read(frame, ReadUnits);

    /// <summary>The world without its units: the players, teams (with their kings), wave and phase.</summary>
    public WorldFrame? ReadHeader(long frame) => Read(frame, ReadKings);

    /// <summary>One unit now, null when none stands on <paramref name="id"/> or no game runs.</summary>
    public UnitState? ReadUnit(short id)
    {
        if (id < 0 || id >= Snapshot.UnitProperties.Length || Playing() == null) { return null; }
        Scan();
        if (!_generations!.Present(id)) { return null; }
        var unit = ReadOne(id, Snapshot.RenderTime);
        // A placed legion spell shows on the fighter it is placed on (MarkSpells).
        if (unit.Owner >= 1 && unit.Owner <= 8 && (Snapshot.PlayerProperties[unit.Owner].PowerupSelected.Get() ?? "") is { Length: > 0 } spell)
        {
            var marks = _spellMarks(spell);
            if (marks.Count > 0 && unit.Abilities.Any(marks.Contains)) { unit.Spell = spell; }
        }
        return unit;
    }

    private WorldFrame? Read(long frame, Func<List<UnitState>> readUnits)
    {
        var playing = Playing();
        if (playing == null) { return null; }
        Scan();
        var units = readUnits();
        var teams = Teams(playing, units);
        var me = Assets.Api.ClientApi.GetLocalPlayer();
        var selected = Selected();
        var world = new WorldFrame
        {
            Frame = frame,
            Wave = Assets.Api.HudApi.GetWaveNumber(),
            // The client never receives the server's match phase; the game sets this flag on the
            // spawning event (and on the day theme sent after a reconnect) and clears it at intermission.
            Phase = VisibilityApi.CachedIsBattlePhase ? "fight" : "build",
            Countdown = WorldFrame.CountdownAt(Assets.Features.Hud.WaveTimer.endTick, Snapshot.RenderTime),
            CountdownPaused = Assets.Features.Hud.WaveTimer.IsPaused,
            EnemiesWest = Assets.Api.HudApi.WestEnemiesRemaining,
            EnemiesEast = Assets.Api.HudApi.EastEnemiesRemaining,
            View = View(),
            Players = playing.Select(p => ReadPlayer(p, teams, p == me ? selected : Array.Empty<short>(), me, _started())).ToList(),
            Teams = teams,
            Units = units,
        };
        world.FillSentFromReceived();
        MarkSpells(world);
        return world;
    }

    // A placed legion spell shows as the spell's hero abilities on one of its owner's fighters.
    private void MarkSpells(WorldFrame world)
    {
        foreach (var p in world.Players)
        {
            if (p.Spell.Length == 0) { continue; }
            var marks = _spellMarks(p.Spell);
            if (marks.Count == 0) { continue; }
            foreach (var u in world.Units)
            {
                if (u.Owner == p.Slot && u.Abilities.Any(marks.Contains)) { u.Spell = p.Spell; }
            }
        }
    }

    private List<UnitState> ReadUnits()
    {
        var list = new List<UnitState>();
        var props = Snapshot.UnitProperties;
        var t = Snapshot.RenderTime;
        for (short id = 0; id < props.Length; id++)
        {
            if (_generations!.Present(id)) { list.Add(ReadOne(id, t)); }
        }
        return list;
    }

    // The kings alone: what the teams need of the units.
    private List<UnitState> ReadKings()
    {
        var list = new List<UnitState>();
        var props = Snapshot.UnitProperties;
        var t = Snapshot.RenderTime;
        for (short id = 0; id < props.Length; id++)
        {
            if (_generations!.Present(id) && ClassOf(props[id].UnitType.Get() ?? "") == "ai_king") { list.Add(ReadOne(id, t)); }
        }
        return list;
    }

    private UnitState ReadOne(short id, long t)
    {
        var p = Snapshot.UnitProperties[id];
        var type = p.UnitType.Get() ?? "";
        var pos = p.Position.CurrentPosition;
        return new UnitState
        {
            Id = id,
            Type = type,
            Owner = p.Owner.Get(),
            Color = p.Color.Get(),
            Class = ClassOf(type),
            Hp = p.Hp.GetLife(t),
            MaxHp = p.Hp.GetMaxLife(t),
            Mana = p.Mana.GetLife(t),
            MaxMana = p.Mana.GetMaxLife(t),
            X = pos.x,
            Z = pos.z,
            Alive = GameIds.Alive((p.Flags.Get() & TargetFilter.Dead) != 0, p.Hp.GetLife(t), p.Hp.GetMaxLife(t)),
            // The game hides a tower while its fighter fights; the client may keep it active,
            // so the fighter's back-link counts too.
            Hidden = !Snapshot.CachedActive[id] || Hidden(p) || GameWorld.FighterOf(id) >= 0,
            Generation = _generations!.Of(id),
            Tower = GameWorld.TowerOf(id),
            Fights = GameWorld.Fights(id),
            Fighter = GameWorld.FighterOf(id),
            Target = p.AttackTarget.Get(),
            TargetedBy = p.AttackTargetedBy.Get()?.ToList() ?? new List<short>(),
            Upgrades = p.Upgrades?.ToList() ?? new List<string>(),
            Researches = p.Researches?.ToList() ?? new List<string>(),
            Abilities = p.ExtraAbilities.Get()?.ToList() ?? new List<string>(),
            Buffs = p.Buffs.UniqueBuffTypes.ToDictionary(b => b, b => p.Buffs.GetCount(b)),
        };
    }

    private string ClassOf(string type)
    {
        if (!_classes.TryGetValue(type, out var cls))
        {
            cls = MapApi.Get("units", type, "unitclass") ?? "";
            _classes[type] = cls;
        }
        return cls;
    }

    private static List<TeamState> Teams(IList<ushort> playing, List<UnitState> units)
    {
        var teams = new List<TeamState>();
        foreach (var p in playing)
        {
            if (teams.Any(t => t.Players.Contains(p))) { continue; }
            var members = playing.Where(o => o == p || PlayerApi.IsPlayerAlly(p, o)).ToList();
            var king = units.FirstOrDefault(u => u.Class == "ai_king" && members.Any(m => m == u.Owner || PlayerApi.IsPlayerAlly(m, u.Owner)));
            teams.Add(new TeamState { Id = teams.Count, Players = members, King = king?.Id ?? GameWorld.NoUnit });
        }
        return teams;
    }

    // The area last asked of the server (ServerViewTap), else the camera's, which the game sends.
    private static IReadOnlyList<float> View()
    {
        if (Net.ServerViewTap.Sent is { Count: 4 } sent) { return sent; }
        var a = Assets.Features.Gameplay.AreaOfInterest.GetAreaOfInterest();
        if (a.Width <= 0f) { return Array.Empty<float>(); }
        return new[] { a.BottomLeft.x, a.BottomLeft.z, a.TopRight.x, a.TopRight.z };
    }

    private static PlayerState ReadPlayer(ushort slot, List<TeamState> teams, IReadOnlyList<short> selected, ushort me, bool started)
    {
        var p = Snapshot.PlayerProperties[slot];
        // The player's legion is a builder unit; its data names the legion.
        var builder = p.LegionUnitType.Get() ?? "";
        string named = builder.Length > 0 ? MapApi.Get("units", builder, "legion") ?? "" : "";
        var legion = named.Length > 0 ? named : builder;
        var lane = Lane(slot);
        // The rating the loading screen showed: a bot's from the game, a player's from their profile.
        var stickers = Assets.Features.Hud.HudLoadingScreen.lastLoadingStickerProperties;
        var rating = stickers != null && slot < stickers.Length && stickers[slot] != null ? stickers[slot].rating : 0;
        // As the game's scoreboard: an enemy's economy is kept from a player, never from a spectator.
        var secret = !Assets.Api.ClientApi.IsSpectator() && PlayerApi.IsPlayerEnemy(me, slot);
        return new PlayerState
        {
            Secret = secret,
            // The game sends a player every roll's changes, an enemy's roll only to a spectator.
            Rerolls = secret ? -1 : GameIds.Rerolls(p.Rolls.Values),
            Build = secret ? TabBuild.Spots(slot, started) : Array.Empty<BuildSpot>(),
            Rating = rating,
            RankIcon = Extensions.GetRatingImage(rating) ?? "",
            RankDivision = Extensions.GetRatingDivisionNumeral(rating) ?? "",
            RankColor = Extensions.GetRatingColor(rating) ?? "",
            Avatar = p.Avatar ?? "",
            Image = p.Image.Get() ?? "",
            Slot = slot,
            Name = p.Name.Get() ?? "",
            Team = teams.FindIndex(t => t.Players.Contains(slot)),
            Gold = p.Gold.Get(),
            Mythium = p.Mythium.Get(),
            Income = p.Income.Get(),
            Workers = p.Workers.Get(),
            Food = p.FoodUsed.Get(),
            FoodCap = p.FoodCap.Get(),
            Value = p.Value.Get(),
            Connected = p.IsConnected.Get(),
            Afk = p.Afk.Get(),
            Attacking = GameIds.Attacked(slot, p.DefenderPlayer.Get()),
            Defending = GameIds.Attacker(slot, p.AttackerPlayer.Get()),
            Legion = legion,
            Mastermind = GameIds.Mastermind(p.ChosenVariant.ToString()),
            Spell = p.PowerupSelected.Get() ?? "",
            SpellChoices = p.PowerupChoices.Get()?.ToList() ?? new List<string>(),
            Rolls = p.Rolls.Get()?.ToList() ?? new List<string>(),
            KingUpgrades = Enumerable.Range(0, KingResearches.Length)
                .ToDictionary(i => KingUpgradeNames[i], i => PlayerApi.GetResearchLevel(slot, KingResearches[i])),
            MercsReceived = ByWave(p.MercenariesReceivedPerWave),
            KingUpgradesReceived = ByWave(p.OpponentKingUpgradesPerWave),
            Leaked = p.LeakedPercentPerWave.ToDictionary(kv => kv.Key, kv => kv.Value),
            Selected = selected,
            Lane = lane,
        };
    }

    private static Dictionary<int, IReadOnlyList<string>> ByWave(Dictionary<int, List<string>> lists) =>
        lists.ToDictionary<KeyValuePair<int, List<string>>, int, IReadOnlyList<string>>(kv => kv.Key, kv => kv.Value.ToList());

    private static IReadOnlyList<float> Lane(ushort slot)
    {
        if (LaneRegion?.GetValue(null) is not Array regions
            || slot >= regions.Length || regions.GetValue(slot) is not aag.Natives.Lib.Primitives.Region region)
        {
            return Array.Empty<float>();
        }
        var a = region.Area;
        return new[] { a.BottomLeft.x, a.BottomLeft.z, a.TopRight.x, a.TopRight.z };
    }

    private static IReadOnlyList<short> Selected()
    {
        var game = GameInstance?.GetValue(null);
        if (game == null) { return Array.Empty<short>(); }
        var member = SelectedField?.GetValue(game);
        return member is IEnumerable items ? items.OfType<short>().ToList() : Array.Empty<short>();
    }
}
