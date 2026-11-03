using System.Linq;
using System;
using System.Reflection;
using System.Collections.Generic;
using HarmonyLib;
using ProLeak.Core.Curated;
using ProLeak.Core.Events;
using ProLeak.Core.Logging;
using ProLeak.Core.World;
using ProLeak.Game.World;
using ProLeak.Python;

namespace ProLeak.Game.Hooks;

internal static class UnitHooks
{
    private static ProLeakRuntime _rt = null!;
    private static Ui.Nameplates? _plates;

    private static readonly TowerLedger Towers = new();
    private static Func<object> _game = () => Towers;
    private static Action _worldChanged = () => { };
    private static Action<short> _unitEnded = _ => { };

    /// <summary>A unit was killed (not merely removed at the end of a wave).</summary>
    public static Action<short> Died { get; set; } = _ => { };

    /// <summary>A unit is leaving the game: killed, or hidden for good (sold, removed, out of view).</summary>
    public static Action<short> Leaving { get; set; } = _ => { };

    /// <param name="game">An object that changes with each game (the connection snapshot).</param>
    /// <param name="worldChanged">Drops the world read earlier in this frame.</param>
    /// <param name="unitEnded">Told when a unit dies or is sold, so a new unit on its id is a new one.</param>
    public static void Attach(ProLeakRuntime rt, Ui.Nameplates plates, Func<object> game, Action worldChanged, Action<short> unitEnded)
    {
        _unitEnded = unitEnded;
        _rt = rt;
        _plates = plates;
        _game = game;
        _worldChanged = worldChanged;
    }

    public static void Patch(Harmony harmony, ProLeak.Core.Hooks.HookTarget target)
    {
        var method = GameSurface.Hook(target) ?? throw new ArgumentException($"{target} not found");
        var postfix = target.Id switch
        {
            "unit.activate" => nameof(Activated),
            "unit.kill" => nameof(Killed),
            "unit.built" => nameof(TowerPlaced),
            "hud.name" => nameof(NameShown),
            "unit.removed" => nameof(TowerRemoved),
            _ => throw new ArgumentException("not a unit hook: " + target.Id),
        };
        Patches.Install(harmony, method, "hook." + target.Id, postfix: new HarmonyMethod(typeof(UnitHooks), postfix));
    }

    [PatchBody]
    private static void Activated(short unit, long tick, bool newUnit, MethodBase __originalMethod)
    {
        if (!PatchGuard.Active(__originalMethod)) { return; }
        try
        {
            _plates?.OnUnitActivated(unit);
            if (newUnit) { _worldChanged(); }
            if (!newUnit || !_rt.Bus.HasHandlers("unit.spawned", Phase.Post)) { return; }
            // Where the server put it: a reused id still holds its previous unit at render time.
            var d = GameWorld.Describe(unit, tick);
            if (d == null) { return; }
            _rt.Bus.Post("unit.spawned", new DictionaryPayload(new Dictionary<string, object?>
            {
                ["unit"] = d["id"], ["type"] = d["type"], ["owner"] = d["owner"], ["x"] = d["x"], ["z"] = d["z"],
            }), _rt.Frame);
        }
        catch (Exception e) { PatchGuard.Fail(__originalMethod, e); }
    }

    [PatchBody]
    private static void TowerPlaced(short unit, aag.Natives.Lib.Primitives.Point point, string unitType, ushort player, MethodBase __originalMethod)
    {
        if (!PatchGuard.Active(__originalMethod)) { return; }
        try
        {
            if (!Towers.Announce(unit, _game())) { return; }
            _worldChanged();
            if (!_rt.Bus.HasHandlers("unit.built", Phase.Post)) { return; }
            _rt.Bus.Post("unit.built", new DictionaryPayload(new Dictionary<string, object?>
            {
                ["player"] = Convert.ToInt32(player), ["unit"] = Convert.ToInt32(unit), ["type"] = unitType, ["x"] = point.x, ["z"] = point.z,
            }), _rt.Frame);
        }
        catch (Exception e) { PatchGuard.Fail(__originalMethod, e); }
    }

    // The game hid a unit for good: sold, removed, out of view, or every unit on a snapshot reset
    // (tick -1). The same test as the game's own OnTowerRemoved picks the placed fighters.
    [PatchBody]
    private static void TowerRemoved(short unit, long tick, MethodBase __originalMethod)
    {
        if (!PatchGuard.Active(__originalMethod)) { return; }
        try
        {
            if (!GameWorld.UnitSlot(unit)) { return; }
            Leaving(unit);
            if (tick < 0)
            {
                // A snapshot reset ends every unit, tagged or not.
                _unitEnded(unit);
                Towers.Removed(unit);
                _plates?.OnUnitDied(unit);
            }
            var p = aag.Natives.Snapshot.UnitProperties[unit];
            var type = p.UnitType.Get() ?? "";
            if (type.Length == 0 || (p.Flags.Get() & aag.Natives.TargetFilter.Building) == 0
                || aag.Natives.Api.MapApi.Get("units", type, "unitclass") != "ai_fighter")
            {
                return;
            }
            Towers.Removed(unit);
            _plates?.OnUnitDied(unit);
            _unitEnded(unit);
            _worldChanged();
            if (!_rt.Bus.HasHandlers("unit.sold", Phase.Post)) { return; }
            var owner = p.Owner.Get();
            var me = Assets.Api.ClientApi.GetLocalPlayer();
            if (!GameIds.IsSale(tick, owner == me || aag.Natives.Api.PlayerApi.IsPlayerAlly(me, owner))) { return; }
            _rt.Bus.Post("unit.sold", new DictionaryPayload(new Dictionary<string, object?>
            {
                ["player"] = Convert.ToInt32(owner), ["unit"] = Convert.ToInt32(unit), ["type"] = type,
            }), _rt.Frame);
        }
        catch (Exception e) { PatchGuard.Fail(__originalMethod, e); }
    }

    // The target frame shows this name when the player selects a unit.
    [PatchBody]
    private static void NameShown(short unit, Assets.States.Objects.HudUnitProperties __result, MethodBase __originalMethod)
    {
        if (!PatchGuard.Active(__originalMethod)) { return; }
        try
        {
            if (_plates != null && __result != null) { __result.name = _plates.DecorateName(__result.name ?? "", unit); }
        }
        catch (Exception e) { PatchGuard.Fail(__originalMethod, e); }
    }

    [PatchBody]
    private static void Killed(short unit, short killer, int bounty, ushort bountyReceiver, MethodBase __originalMethod)
    {
        if (!PatchGuard.Active(__originalMethod)) { return; }
        try
        {
            Leaving(unit);
            _plates?.OnUnitDied(unit);
            Died(unit);
            Towers.Removed(unit);
            _unitEnded(unit);
            _worldChanged();
            var tower = GameWorld.TowerOf(unit);
            if (tower >= 0 && _rt.Bus.HasHandlers("fighter.died", Phase.Post))
            {
                var t = GameWorld.Describe(tower);
                _rt.Bus.Post("fighter.died", new DictionaryPayload(new Dictionary<string, object?>
                {
                    ["unit"] = Convert.ToInt32(unit), ["placed"] = Convert.ToInt32(tower), ["player"] = t?["owner"] ?? -1,
                    ["wave"] = Assets.Api.HudApi.GetWaveNumber(),
                }), _rt.Frame);
            }
            if (!_rt.Bus.HasHandlers("unit.died", Phase.Post)) { return; }
            _rt.Bus.Post("unit.died", new DictionaryPayload(new Dictionary<string, object?>
            {
                ["unit"] = Convert.ToInt32(unit), ["killer"] = Convert.ToInt32(killer), ["bounty"] = bounty,
                ["bounty_receiver"] = Convert.ToInt32(bountyReceiver), ["placed"] = Convert.ToInt32(GameWorld.TowerOf(unit)),
            }), _rt.Frame);
        }
        catch (Exception e) { PatchGuard.Fail(__originalMethod, e); }
    }
}
