using System;
using System.Reflection;
using Assets.Api;
using ProLeak.Core.Ui;
using ProLeak.Game.GameAssets;

namespace ProLeak.Game.Ui;

/// <summary>
/// A spectator hears the victory music and announcer when the game ends in the overview
/// (<see cref="EndSounds"/>), whichever side the recorded player was on.
/// </summary>
internal static class SpectatorEndSounds
{
    /// <summary>The game's music and HUD sounds, stepped in front of once the game has started.</summary>
    public static void Patch(LatePatches late)
    {
        late.Prefix("watch.end-music", "camera", typeof(SpectatorEndSounds), nameof(MusicPrefix));
        late.Prefix("watch.hud-sound", "camera", typeof(SpectatorEndSounds), nameof(SoundPrefix));
    }

    [PatchBody]
    private static void MusicPrefix(ref string sfxPath, MethodBase __originalMethod) => Hear(ref sfxPath, __originalMethod);

    [PatchBody]
    private static void SoundPrefix(ref string name, MethodBase __originalMethod) => Hear(ref name, __originalMethod);

    private static void Hear(ref string sound, MethodBase original)
    {
        if (!PatchGuard.Active(original)) { return; }
        try
        {
            sound = EndSounds.Heard(sound, ClientApi.IsSpectator() && SpectatorOverview.Shown);
        }
        catch (Exception e)
        {
            PatchGuard.Fail(original, e);
        }
    }
}
