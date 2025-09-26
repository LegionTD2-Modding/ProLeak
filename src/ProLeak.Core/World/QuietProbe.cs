namespace ProLeak.Core.World;

/// <summary>
/// Decides when to ask the game for its playing players. The game rebuilds that list, and writes
/// a log line per player slot, on every call that finds it empty, which is every call outside a
/// match. So the reader asks only on a game server, and after an empty answer waits before asking
/// again.
/// </summary>
public sealed class QuietProbe
{
    private readonly double _retrySeconds;
    private double _nextAsk = double.NegativeInfinity;

    public QuietProbe(double retrySeconds) => _retrySeconds = retrySeconds;

    public bool MayAsk(bool inGame, double now) => inGame && now >= _nextAsk;

    public void Answered(bool empty, double now) => _nextAsk = empty ? now + _retrySeconds : double.NegativeInfinity;
}
