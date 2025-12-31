using System;
using System.Collections.Generic;
using ProLeak.Core.Drift;

namespace ProLeak.Core.Manifest;

/// <summary>
/// What a plugin needs (worked out from its imports and the event names it writes out) against the
/// running game: a need that is off on this game version (changed and not run anyway, missing, or
/// failed) keeps the plugin from loading until it runs again. A name ProLeak does not know is left
/// to fail when the plugin uses it.
/// </summary>
public static class PluginRequirements
{
    public static Refusal? Check(IEnumerable<string> requires, Func<string, bool> known, FeatureStates? states)
    {
        foreach (var name in requires)
        {
            if (!known(name)) { return new Refusal(RefusalKind.UnknownRequirement, $"requires: {name} is not an event, an action or a ProLeak feature"); }
            if (states == null || states.Allowed(name)) { continue; }
            var running = states.Report.Running;
            var how = states.State(name) switch
            {
                FeatureState.Missing => $"which is missing in game {running}",
                FeatureState.Failed => "which failed this session",
                _ => $"which changed in game {running}",
            };
            return new Refusal(RefusalKind.GameChanged, $"needs {name}, {how}");
        }
        return null;
    }
}
