using System;
using System.Collections.Generic;
using System.Linq;
using ProLeak.Core.Config;
using ProLeak.Core.Text;

namespace ProLeak.Python;

/// <summary>
/// The Record games setting (<c>record:</c>). A game uses the value it had when its server
/// welcomed the client (<see cref="Arm"/>), so turning it on or off applies from the next game.
/// </summary>
public sealed class RecordControl
{
    private readonly CoreConfig _config;
    private readonly string _configPath;
    private readonly object _lock = new();
    private bool _armed;

    public RecordControl(CoreConfig config, string configPath, string folder)
    {
        _config = config;
        _configPath = configPath;
        Folder = folder;
    }

    /// <summary>Where recordings go.</summary>
    public string Folder { get; }

    /// <summary>The setting.</summary>
    public bool On
    {
        get { lock (_lock) { return _config.Record; } }
    }

    /// <summary>Whether the game in progress records.</summary>
    public bool Armed
    {
        get { lock (_lock) { return _armed; } }
    }

    /// <summary>The recorder's current file, set by the game side.</summary>
    public Func<string?>? CurrentFile { get; set; }

    /// <summary>Why the recorder stopped writing, set by the game side.</summary>
    public Func<string?>? LastError { get; set; }

    /// <summary>What a shared recording keeps of the players' names and account ids.</summary>
    public ProLeak.Core.Recording.ShareKeep ShareKeep
    {
        get { lock (_lock) { return _config.ShareKeep; } }
    }

    /// <summary>Saves what a shared recording keeps.</summary>
    public void SetShareKeep(ProLeak.Core.Recording.ShareKeep keep)
    {
        lock (_lock)
        {
            if (_config.ShareKeep == keep) { return; }
            _config.ShareKeep = keep;
            _config.Save(_configPath);
        }
    }

    /// <summary>Saves the setting; the game in progress keeps the value it started with.</summary>
    public void Set(bool on)
    {
        lock (_lock)
        {
            if (_config.Record == on) { return; }
            _config.Record = on;
            _config.Save(_configPath);
        }
    }

    /// <summary>
    /// A game server welcomed the client to game <paramref name="gameId"/>: that game records when
    /// the setting was on at its first welcome. A repeated welcome to the same game keeps that
    /// decision, so turning the setting on never starts a file in the middle of a game.
    /// </summary>
    public bool Arm(string gameId)
    {
        lock (_lock)
        {
            if (gameId != _armedGame)
            {
                _armedGame = gameId;
                _armed = _config.Record;
            }
            return _armed;
        }
    }

    private string? _armedGame;

    public string StatusJson() => Json.Write(new Dictionary<string, object?>
    {
        ["on"] = On, ["folder"] = Folder, ["file"] = CurrentFile?.Invoke(), ["error"] = LastError?.Invoke(),
        ["share_keep"] = ProLeak.Core.Recording.ShareKeeps.Names(ShareKeep).ToList(),
    });
}
