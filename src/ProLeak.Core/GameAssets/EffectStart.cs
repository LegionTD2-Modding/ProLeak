namespace ProLeak.Core.GameAssets;

/// <summary>
/// When an effect played on a unit starts. The game builds a unit's model a moment after the unit
/// appears (a fighter just placed has none yet as <c>unit.built</c> fires), so an effect waits for
/// it, up to <see cref="MostWait"/>; one whose unit is gone, or never shows, is dropped.
/// </summary>
public static class EffectStart
{
    public enum Step { Start, Wait, Drop }

    /// <summary>How long an effect waits for its unit's model, in seconds.</summary>
    public const float MostWait = 5f;

    public static Step Decide(bool unitExists, bool modelShown, float waited)
    {
        if (!unitExists) { return Step.Drop; }
        if (modelShown) { return Step.Start; }
        return waited < MostWait ? Step.Wait : Step.Drop;
    }
}
