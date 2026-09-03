using System;
using System.Reflection;
using ProLeak.Game.GameAssets;

namespace ProLeak.Game.Recording;

/// <summary>
/// A replay jump made quietly. While it loads, the game plays none of its sounds in the world: at
/// a point, from a unit, a unit's "what" and death lines, and the global ones. A jump takes away
/// and makes again every unit and every buff on the board at once, and each would play its sound
/// (a buff's effect sounds as it comes and as it goes): hundreds in a frame or two, each clip
/// loaded and placed only to be muted. Music and the interface's sounds still play. While it
/// loads, the board is also made without the game's fades and spare models (<see cref="ClientBoard"/>).
/// Main thread.
/// </summary>
internal static class JumpQuiet
{
    private static readonly string[] Sounds =
    {
        "playback.quiet.sound-at-point", "playback.quiet.clip-at-point", "playback.quiet.loud-clip-at-point",
        "playback.quiet.unit-sound", "playback.quiet.what-sound", "playback.quiet.death-sound", "playback.quiet.global-sound",
    };

    /// <summary>A jump began to load, or has loaded (or playback stopped).</summary>
    public static void Set(bool on)
    {
        if (ClientBoard.Jump.Loading != on) { ClientBoard.Load(on); }
    }

    /// <summary>The game's world sounds, stepped in front of once the game has started.</summary>
    public static void Patch(LatePatches late)
    {
        foreach (var sound in Sounds) { late.Prefix(sound, "playback", typeof(JumpQuiet), nameof(SoundPrefix)); }
    }

    [PatchBody]
    private static bool SoundPrefix(MethodBase __originalMethod)
    {
        if (!PatchGuard.Active(__originalMethod)) { return true; }
        try { return ClientBoard.Jump.SoundsPlay; }
        catch (Exception e)
        {
            PatchGuard.Fail(__originalMethod, e);
            return true;
        }
    }
}
