namespace ProLeak.Core.Ui;

/// <summary>
/// When the towers filed again after a replay's jump have settled: the game shows and hides the
/// towers' models over several frames, so the towers are read every <see cref="StepSeconds"/>
/// until two reads in a row agree, no sooner than <see cref="LeastSeconds"/> after the jump. Past
/// <see cref="MostSeconds"/> the reads stop as they are.
/// </summary>
public sealed class RefileWatch
{
    public const float StepSeconds = 0.25f;
    public const float LeastSeconds = 0.5f;
    public const float MostSeconds = 5f;

    private float _start;
    private float _next;
    private string? _last;

    /// <summary>A jump landed: the towers are read again until they settle.</summary>
    public bool Active { get; private set; }

    /// <summary>The last reads gave up without agreeing (<see cref="MostSeconds"/> passed).</summary>
    public bool GaveUp { get; private set; }

    public void Begin(float now)
    {
        Active = true;
        GaveUp = false;
        _start = now;
        _next = now;
        _last = null;
    }

    /// <summary>Whether a read is due at <paramref name="now"/>.</summary>
    public bool Due(float now) => Active && now >= _next;

    /// <summary>A read gave <paramref name="towers"/> (any text that changes when they do) at <paramref name="now"/>.</summary>
    public void Read(float now, string towers)
    {
        if (!Active) { return; }
        var agrees = towers == _last;
        _last = towers;
        _next = now + StepSeconds;
        if (agrees && now - _start >= LeastSeconds) { Active = false; }
        else if (now - _start >= MostSeconds)
        {
            Active = false;
            GaveUp = true;
        }
    }

    public void End()
    {
        Active = false;
        _last = null;
    }
}
