using System;

namespace ProLeak.Python;

/// <summary>
/// The plugin C# is running Python code for: set around each event handler, UI message, plugin
/// load and release. Empty for anything Python schedules on its own (timers, tasks).
/// </summary>
public sealed class CallerScope
{
    [ThreadStatic] private static string? _current;

    public string? Current => _current;

    public IDisposable Enter(string owner)
    {
        var previous = _current;
        _current = owner;
        return new Exit(previous);
    }

    private sealed class Exit : IDisposable
    {
        private readonly string? _previous;
        private bool _done;

        public Exit(string? previous) => _previous = previous;

        public void Dispose()
        {
            if (_done) { return; }
            _done = true;
            _current = _previous;
        }
    }
}
