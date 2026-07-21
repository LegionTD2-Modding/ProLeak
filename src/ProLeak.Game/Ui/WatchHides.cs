using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace ProLeak.Game.Ui;

/// <summary>
/// What the game shows that a watched game hides: the guild emblem it stands under the foot of
/// each lane (GuildEmblems; the lane's sends lie there, <see cref="ProLeak.Core.Ui.LaneRows"/>), and
/// the yellow arrow it raises over each tower of the recorded player that gold can upgrade
/// (HudUpgradeAvailable). Both show again once the game is no longer watched. The orange arrow a
/// targeted legion spell stands over each tower its player may pick (a buff whose effect is
/// <see cref="ClickMe"/>) never shows while watching, nor the line the game floats over a lane's
/// flag at its foot when the mouse rests on it ("Name's lane"; the boards and name cards say whose
/// lane it is). Main thread.
/// </summary>
internal static class WatchHides
{
    private static readonly FieldInfo? Emblems = GameSurface.Field("watch.guild-emblems");
    private static readonly FieldInfo? Arrows = GameSurface.Field("watch.upgrade-arrows");

    /// <summary>Each frame while watching: every emblem and arrow the game stood is hidden (it can stand one at any time).</summary>
    public static void Tick() => Show(false);

    /// <summary>The game is no longer watched: they show again.</summary>
    public static void End() => Show(true);

    private static void Show(bool shown)
    {
        var emblems = Emblems?.GetValue(null) as GameObject[] ?? new GameObject[0];
        var arrows = Arrows?.GetValue(null) is IDictionary saved ? saved.Values.OfType<GameObject>() : Enumerable.Empty<GameObject>();
        foreach (var mark in emblems.Concat(arrows))
        {
            if (mark != null && mark.activeSelf != shown) { mark.SetActive(shown); }
        }
    }
}
