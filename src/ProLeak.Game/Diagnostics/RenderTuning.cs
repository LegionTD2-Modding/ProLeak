using ProLeak.Core.Diagnostics;
using ProLeak.Game.Ui;
using UnityEngine;

namespace ProLeak.Game.Diagnostics;

/// <summary>
/// The rendering changes the performance monitor switches during a game (Ctrl+Alt and a digit, see
/// <see cref="RenderTunes"/>), so one session measures a wave with and without each. A switch lasts
/// for the session; the settings stay as they are. Main thread.
/// </summary>
internal static class RenderTuning
{
    /// <summary>The changes on now.</summary>
    public static RenderTune On => PaneSavings.On ? RenderTune.Panes : RenderTune.None;

    /// <summary>Each frame of a game: the keys that switch a change.</summary>
    public static void Tick(System.Action<string> log)
    {
        if (!(Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl))) { return; }
        if (!(Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt))) { return; }
        foreach (var (tune, name, digit) in RenderTunes.All)
        {
            if (!Input.GetKeyDown(KeyCode.Alpha0 + digit)) { continue; }
            if (tune == RenderTune.Panes) { PaneSavings.Flip(); }
            var line = name + ((On & tune) != 0 ? " on" : " off");
            log("TUNE " + line);
            // The player sees the switch take, in the chat (local, never sent).
            SpectatorChat.Say("perf " + line + " (Ctrl+Alt+" + digit + ")");
        }
    }

    /// <summary>Whether a light lights the scene as it renders (a baked light lives in the lightmaps).</summary>
    public static bool Realtime(Light light)
    {
        var baking = light.bakingOutput;
        return !(baking.isBaked && baking.lightmapBakeType == LightmapBakeType.Baked);
    }
}
