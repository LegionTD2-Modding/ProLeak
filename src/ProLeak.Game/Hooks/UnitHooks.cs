using System.Linq;
using System;
using System.Collections.Generic;
using HarmonyLib;
using ProLeak.Core.Curated;
using ProLeak.Core.Events;
using ProLeak.Core.Logging;
using ProLeak.Game.World;
using ProLeak.Python;

namespace ProLeak.Game.Hooks;

internal static class UnitHooks
{
    private static ProLeakRuntime _rt = null!;
    private static Ui.Nameplates? _plates;

    private static readonly TowerLedger Towers = new();
    private static Func<object> _game = () => Towers;

    /// <param name="game">An object that changes with each game (the connection snapshot).</param>
    /// <param name="worldChanged">Drops the world read earlier in this frame.</param>
    /// <param name="unitEnded">Told when a unit dies or is sold, so a new unit on its id is a new one.</param>
    public static void Attach(ProLeakRuntime rt, Ui.Nameplates plates, Func<object> game)
    {
        _rt = rt;
        _plates = plates;
        _game = game;
    }

    public static void Patch(Harmony harmony, ProLeak.Core.Hooks.HookTarget target)
    {
        var method = AccessTools.Method(AccessTools.TypeByName(target.TypeName), target.MethodName);
        var postfix = target.Id switch
        {
            "unit.activate" => nameof(Activated),
            "unit.kill" => nameof(Killed),
            "tower.built" => nameof(TowerPlaced),
            "hud.name" => nameof(NameShown),
            "tower.removed" => nameof(TowerRemoved),
            _ => throw new ArgumentException("not a unit hook: " + target.Id),
        };
        harmony.Patch(method, postfix: new HarmonyMethod(typeof(UnitHooks), postfix));
    }

    private static void Activated(short unit, bool newUnit)
    {
        try
        {
            _plates?.OnUnitActivated(unit, newUnit);
            Towers.Activated(unit, newUnit);
            if (!newUnit || !_rt.Bus.HasHandlers("unit.spawned", Phase.Post)) { return; }
            var d = GameWorld.Describe(unit);
            if (d == null) { return; }
            _rt.Bus.Post("unit.spawned", new DictionaryPayload(new Dictionary<string, object?>
            {
                ["unit"] = d["id"], ["type"] = d["type"], ["owner"] = d["owner"], ["x"] = d["x"], ["z"] = d["z"],
            }), _rt.Frame);
        }
        catch (Exception e) { _rt.Log.Log(LogHub.CoreSource, LogLevel.Error, "unit.spawned: " + e); }
    }

    private static void TowerPlaced(short unit, aag.Natives.Lib.Primitives.Point point, string unitType, ushort player)
    {
        try
        {
            if (!Towers.Announce(unit, _game())) { return; }
            if (!_rt.Bus.HasHandlers("tower.built", Phase.Post)) { return; }
            _rt.Bus.Post("tower.built", new DictionaryPayload(new Dictionary<string, object?>
            {
                ["player"] = (int)player, ["unit"] = (int)unit, ["type"] = unitType, ["x"] = point.x, ["z"] = point.z,
            }), _rt.Frame);
        }
        catch (Exception e) { _rt.Log.Log(LogHub.CoreSource, LogLevel.Error, "tower.built: " + e); }
    }

    // The game hid a unit for good: sold, removed, out of view, or every unit on a snapshot reset
    // (tick -1). The same test as the game's own OnTowerRemoved picks the placed fighters.
    private static void TowerRemoved(short arg)
    {
        try
        {
            Towers.Removed(arg);
            _plates?.OnUnitDied(arg);
            if (!_rt.Bus.HasHandlers("tower.sold", Phase.Post)) { return; }
            var d = GameWorld.Describe(arg);
            _rt.Bus.Post("tower.sold", new DictionaryPayload(new Dictionary<string, object?>
            {
                ["player"] = d?["owner"] ?? -1, ["unit"] = (int)arg, ["type"] = d?["type"] ?? "",
            }), _rt.Frame);
        }
        catch (Exception e) { _rt.Log.Log(LogHub.CoreSource, LogLevel.Error, "tower.removed: " + e); }
    }

    // The target frame shows this name when the player selects a unit.
    private static void NameShown(short unit, Assets.States.Objects.HudUnitProperties __result)
    {
        try
        {
            if (_plates != null && __result != null) { __result.name = _plates.DecorateName(__result.name ?? "", unit); }
        }
        catch (Exception e) { _rt.Log.Log(LogHub.CoreSource, LogLevel.Error, "unit name: " + e); }
    }

    private static void Killed(short unit, short killer, int bounty, ushort bountyReceiver)
    {
        try
        {
            _plates?.OnUnitDied(unit);
            Towers.Removed(unit);
            var tower = GameWorld.TowerOf(unit);
            if (tower >= 0 && _rt.Bus.HasHandlers("fighter.died", Phase.Post))
            {
                var t = GameWorld.Describe(tower);
                _rt.Bus.Post("fighter.died", new DictionaryPayload(new Dictionary<string, object?>
                {
                    ["unit"] = (int)unit, ["tower"] = (int)tower, ["player"] = t?["owner"] ?? -1,
                    ["wave"] = Assets.Api.HudApi.GetWaveNumber(),
                }), _rt.Frame);
            }
            if (!_rt.Bus.HasHandlers("unit.died", Phase.Post)) { return; }
            _rt.Bus.Post("unit.died", new DictionaryPayload(new Dictionary<string, object?>
            {
                ["unit"] = (int)unit, ["killer"] = (int)killer, ["bounty"] = bounty, ["bounty_receiver"] = (int)bountyReceiver,
                ["tower"] = (int)GameWorld.TowerOf(unit),
            }), _rt.Frame);
        }
        catch (Exception e) { _rt.Log.Log(LogHub.CoreSource, LogLevel.Error, "unit.died: " + e); }
    }
}
