using System;
using System.Collections.Generic;
using aag.Natives;
using aag.Natives.Api;
using ProLeak.Core.Curated;
using ProLeak.Core.Events;
using ProLeak.Core.Logging;
using ProLeak.Python;

namespace ProLeak.Game.Hooks;

/// <summary>
/// Raises purchase.failed from the game's own affordability checks: the client checks a purchase
/// the player clicks before sending it and reports why it refused. Attached once the game has
/// started, since PlayerApi has a static initializer.
/// </summary>
internal static class PurchaseHooks
{
    private static ProLeakRuntime _rt = null!;

    public static void Attach(ProLeakRuntime rt)
    {
        _rt = rt;
        PlayerApi.OnRequirementFailed += (unitType, requirement, _) =>
            Failed(PlayerActionSpecs.UnitKind(MapApi.Get("units", unitType, "unitclass") ?? ""), unitType, "", requirement);
        PlayerApi.OnResearchRequirementFailed += (research, requirement, _) =>
            Failed(PlayerActionSpecs.ResearchKind(research), "", research, requirement);
    }

    private static void Failed(string kind, string type, string research, ActionRequirement requirement)
    {
        try
        {
            if (!_rt.Bus.HasHandlers("purchase.failed", Phase.Post)) { return; }
            _rt.Bus.Post("purchase.failed", new DictionaryPayload(new Dictionary<string, object?>
            {
                ["player"] = Convert.ToInt32(Assets.Api.ClientApi.GetLocalPlayer()), ["kind"] = kind, ["type"] = type, ["research"] = research,
                ["reason"] = PlayerActionSpecs.FailureReason(requirement.ToString()),
            }), _rt.Frame);
        }
        catch (Exception e) { _rt.Log.Log(LogHub.CoreSource, LogLevel.Error, "purchase.failed: " + e); }
    }
}
