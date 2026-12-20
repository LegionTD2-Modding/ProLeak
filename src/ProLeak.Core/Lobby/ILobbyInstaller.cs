namespace ProLeak.Core.Lobby;

/// <summary>Installs a plugin the lobby's leader asks for, from the plugin registry.</summary>
public interface ILobbyInstaller
{
    /// <summary>Whether the registry approves a plugin; null while that is not known.</summary>
    bool? Approved(string plugin);

    /// <summary>Asks the registry about a plugin, unless it is being asked already.</summary>
    void LookUp(string plugin);

    /// <summary>Starts installing (or updating) a plugin. Null, or why it cannot start.</summary>
    string? Install(string plugin);

    /// <summary>Whether the install is still running, and why it failed.</summary>
    (bool Busy, string? Error) State(string plugin);

    /// <summary>The install ended well: a copy the player had disabled is enabled, if it is the approved one.</summary>
    void Finish(string plugin);
}
