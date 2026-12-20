using System;
using ProLeak.Core.Distribution;

namespace ProLeak.Core.Lobby;

/// <summary>
/// The lobby's installs through the <see cref="Distributor"/>. A player who accepts one wants the
/// plugin running, so a copy they had disabled is enabled once it is the registry's approved one.
/// </summary>
public sealed class LobbyInstaller : ILobbyInstaller
{
    private readonly Func<Distributor?> _distributor;
    private readonly Func<string, bool> _disabled;
    private readonly Action<string> _enable;
    // The last request went to the distributor: an approved copy to enable has no install to follow.
    private bool _installs;

    /// <param name="disabled">Whether this computer has a disabled copy of a plugin.</param>
    /// <param name="enable">Enables a disabled plugin.</param>
    public LobbyInstaller(Func<Distributor?> distributor, Func<string, bool> disabled, Action<string> enable)
    {
        _distributor = distributor;
        _disabled = disabled;
        _enable = enable;
    }

    public bool? Approved(string plugin) => _distributor() is { } d ? d.Approves(plugin) : false;

    public void LookUp(string plugin) => _distributor()?.LookUp(plugin);

    public string? Install(string plugin)
    {
        if (_distributor() is not { } d) { return "the plugin registry is not available"; }
        _installs = !(_disabled(plugin) && d.HoldsApproved(plugin));
        return _installs ? d.Install(plugin) : null;
    }

    public void Finish(string plugin)
    {
        if (_disabled(plugin) && _distributor()?.HoldsApproved(plugin) == true) { _enable(plugin); }
    }

    public (bool Busy, string? Error) State(string plugin) =>
        _installs && _distributor() is { } d ? (d.Installing(plugin), d.Installing(plugin) ? null : d.InstallError(plugin)) : (false, null);
}
