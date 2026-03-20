using System;
using System.Collections;

namespace ProLeak.Core.GameAssets;

/// <summary>
/// A task of the game's loading screen that holds it while plugins' assets load. The loading
/// screen runs its tasks one after the other, a step each frame, and ends once every task has
/// said it finished.
/// </summary>
public static class LoadingHold
{
    /// <summary>Waits a frame at a time while <paramref name="busy"/>, then calls <paramref name="finish"/> once.</summary>
    public static IEnumerator Until(Func<bool> busy, Action finish)
    {
        while (busy()) { yield return null; }
        finish();
    }
}
