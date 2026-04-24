using System.Collections.Generic;
using Assets.States.Components;
using UnityEngine;

namespace ProLeak.Game.Ui;

/// <summary>
/// The sends' icons the game shows by each lane (under it in its stream view, over its cave
/// otherwise) are hidden while a game is watched: the boards list every player's sends. Main thread.
/// </summary>
internal static class SendIcons
{
    private static readonly HashSet<Renderer> Hidden = new();

    /// <summary>While watching: icons the game made since are hidden too.</summary>
    public static void Tick()
    {
        foreach (var icon in Object.FindObjectsOfType<MercenaryIconHandler>())
        {
            if (icon.GetComponent<Renderer>() is not { } renderer || !renderer.enabled) { continue; }
            renderer.enabled = false;
            Hidden.Add(renderer);
        }
    }

    /// <summary>The game is no longer watched: the icons are the game's again.</summary>
    public static void End()
    {
        foreach (var renderer in Hidden)
        {
            if (renderer != null) { renderer.enabled = true; }
        }
        Hidden.Clear();
    }
}
