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

    public static void Install(Harmony harmony, ProLeakRuntime rt, Ui.Nameplates plates, IReadOnlyCollection<ProLeak.Core.Hooks.HookTarget> unresolved)
    {
        _rt = rt;
        _plates = plates;
        var api = AccessTools.TypeByName("Assets.Api.UnitApi");
        if (unresolved.All(h => h.Id != "unit.activate"))
        {
            harmony.Patch(AccessTools.Method(api, "ForceActivateUnit"), postfix: new HarmonyMethod(typeof(UnitHooks), nameof(Activated)));
        }
        if (unresolved.All(h => h.Id != "unit.kill"))
        {
            harmony.Patch(AccessTools.Method(api, "KillUnit"), postfix: new HarmonyMethod(typeof(UnitHooks), nameof(Killed)));
        }
    }

    private static void Activated(short unit, bool newUnit)
    {
        try
        {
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

    private static void Killed(short unit, short killer, int bounty, ushort bountyReceiver)
    {
        try
        {
            _plates?.OnUnitDied(unit);
            if (!_rt.Bus.HasHandlers("unit.died", Phase.Post)) { return; }
            _rt.Bus.Post("unit.died", new DictionaryPayload(new Dictionary<string, object?>
            {
                ["unit"] = (int)unit, ["killer"] = (int)killer, ["bounty"] = bounty, ["bounty_receiver"] = (int)bountyReceiver,
            }), _rt.Frame);
        }
        catch (Exception e) { _rt.Log.Log(LogHub.CoreSource, LogLevel.Error, "unit.died: " + e); }
    }
}
