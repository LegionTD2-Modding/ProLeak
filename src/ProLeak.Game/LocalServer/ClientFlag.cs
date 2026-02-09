using System;

namespace ProLeak.Game.LocalServer;

/// <summary>
/// A client setting a local game sets for its length: the first <see cref="Apply"/> keeps the
/// live value, which <see cref="Restore"/> puts back.
/// </summary>
public sealed class ClientFlag
{
    private readonly Func<bool> _get;
    private readonly Action<bool> _set;
    private bool? _live;

    public ClientFlag(Func<bool> get, Action<bool> set)
    {
        _get = get;
        _set = set;
    }

    public void Apply(bool value)
    {
        _live ??= _get();
        _set(value);
    }

    public void Restore()
    {
        if (_live is not { } live) { return; }
        _live = null;
        _set(live);
    }
}
