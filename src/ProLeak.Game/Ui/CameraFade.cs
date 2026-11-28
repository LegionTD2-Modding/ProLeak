using System;
using System.Reflection;
using ProLeak.Core.Drift;
using ProLeak.Core.World;
using UnityEngine;

namespace ProLeak.Game.Ui;

/// <summary>
/// Camera changes made under the game's stream fader (StreamCameraFader.CrossFade): at the end of
/// the frame it catches the screen as it is, the change runs, and the picture caught fades out
/// over the new one in 0.4 seconds. A change asked for before the fader has caught the screen
/// joins the fade under way: the fade covers both areas and both changes run together. A change
/// asked for while one runs runs at once, under the same fade. Main thread.
/// </summary>
internal static class CameraFade
{
    private static readonly FieldInfo? Field = GameSurface.Field("overview.fader");
    private static readonly Type? FaderType = GameSurface.Type("overview.fader-type");
    private static readonly MethodInfo? CrossFade = FaderType == null ? null : Surface.Method(FaderType, "overview.fader-crossfade");

    // The changes waiting for the fader to catch the screen, and the area they fade over.
    private static Action? _waiting;
    private static ScreenArea _area;
    private static bool _running;

    /// <summary>What of the game's stream fader this game version lacks, or null.</summary>
    public static string? Missing() => Field == null || FaderType == null || CrossFade == null ? "the stream camera's fader" : null;

    /// <summary>The game's stream fader, made once as the game's stream camera makes it.</summary>
    public static object Fader()
    {
        var fader = Field!.GetValue(null);
        if (fader != null) { return fader; }
        var holder = new GameObject("StreamCameraFader");
        UnityEngine.Object.DontDestroyOnLoad(holder);
        fader = holder.AddComponent(FaderType!);
        Field.SetValue(null, fader);
        return fader;
    }

    /// <summary>Runs <paramref name="change"/> under a fade over <paramref name="area"/>; at once without the fader.</summary>
    public static void Run(ScreenArea area, Action change)
    {
        if (Missing() != null || _running)
        {
            change();
            return;
        }
        if (_waiting is { } before)
        {
            _area = ScreenArea.Around(_area, area);
            _waiting = before + change;
        }
        else
        {
            _area = area;
            _waiting = change;
        }
        var (x, y, w, h) = _area.Viewport;
        CrossFade!.Invoke(Fader(), new object[] { new Rect(x, y, w, h), new Action(Caught) });
    }

    // The fader caught the screen: the changes run under it.
    private static void Caught()
    {
        var changes = _waiting;
        _waiting = null;
        _running = true;
        try { changes?.Invoke(); }
        finally { _running = false; }
    }
}
