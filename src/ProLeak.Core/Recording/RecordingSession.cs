using System;
using System.Collections.Generic;
using System.Globalization;

namespace ProLeak.Core.Recording;

/// <summary>
/// The recording of the game in progress, if any: <see cref="Welcome"/> starts a game's file (and
/// ends the last one), or continues it when the client joins the same game again after losing
/// its connection; leaving the game or <see cref="End"/> ends it. Records outside a game are
/// not kept. The header waits for the map (at most <see cref="HeldRecords"/> records), so a file
/// names its map whenever the server sends one.
/// </summary>
public sealed class RecordingSession
{
    public const int HeldRecords = 1000;

    // The session ticket is a PlayFab credential: never written in any form. Every message the
    // client sends with the handshake tag is withheld too, whatever its name, since that is where
    // the client's credentials travel.
    private const string Withheld = "AuthenticateSessionTicketMessage";
    // The player left: the quit is the game's last record.
    private const string Quit = "VoluntarilyQuitMessage";
    // The client is back on the login server: the game is over and this message is not part of it.
    private const string Login = "ClientConnectedToLoginMessage";

    private readonly object _lock = new();
    private readonly bool _dev;
    private readonly int _capacity;
    private readonly bool _background;
    private Game? _game;

    public RecordingSession(bool dev, int capacity = 100_000, bool background = true)
    {
        _dev = dev;
        _capacity = capacity;
        _background = background;
    }

    /// <summary>The file of the game in progress, or null.</summary>
    public string? FilePath
    {
        get { lock (_lock) { return _game?.Path; } }
    }

    /// <summary>Why the current game's file stopped being written, or between games the last one's; or null.</summary>
    public string? LastError
    {
        get { lock (_lock) { return _game?.Writer?.Error ?? _lastError; } }
    }

    private string? _lastError;

    /// <summary>A file name for a game: its local start time and its id.</summary>
    public static string FileName(DateTime local, string gameId) =>
        local.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture) + "-" + gameId + ".ltd2demo";

    public void Welcome(string path, DemoHeader header)
    {
        Game? last;
        lock (_lock)
        {
            last = _game;
            _game = new Game(path, header);
        }
        Close(last);
    }

    public void Map(string name)
    {
        lock (_lock)
        {
            if (_game == null || _game.Writer != null) { return; }
            _game.Header.Map = name;
            Open(_game);
        }
    }

    public void Wave(int number)
    {
        lock (_lock)
        {
            if (_game != null) { _game.Waves = Math.Max(_game.Waves, number); }
        }
    }

    public void Result(string result)
    {
        lock (_lock)
        {
            if (_game != null) { _game.Result = result; }
        }
    }

    /// <summary>
    /// A message by its name. In dev mode <paramref name="devLine"/> gives its decoded line, kept
    /// as a dev record right after it; outside dev mode it is never called.
    /// </summary>
    public void Add(string name, DemoRecord record, Func<string>? devLine = null)
    {
        if (name == Withheld) { return; }
        if (name == Login)
        {
            End();
            return;
        }
        lock (_lock)
        {
            if (_game == null) { return; }
            Keep(_game, record);
            if (_dev && devLine != null) { Keep(_game, new DemoRecord { Kind = DemoKind.Dev, Tick = record.Tick, Dev = devLine() }); }
        }
        if (name == Quit) { End(); }
    }

    public void End()
    {
        Game? last;
        lock (_lock)
        {
            last = _game;
            _game = null;
        }
        Close(last);
    }

    private void Keep(Game game, DemoRecord record)
    {
        if (game.Writer != null)
        {
            game.Writer.Add(record);
            return;
        }
        game.Held.Add(record);
        if (game.Held.Count >= HeldRecords) { Open(game); }
    }

    private void Open(Game game)
    {
        game.Header.Dev = _dev;
        game.Writer = new DemoWriter(game.Path, game.Header, _capacity, _background);
        foreach (var r in game.Held) { game.Writer.Add(r); }
        game.Held.Clear();
    }

    private void Close(Game? game)
    {
        if (game == null) { return; }
        lock (_lock)
        {
            if (game.Writer == null) { Open(game); }
        }
        game.Writer!.Close(new DemoFooter { Result = game.Result, Waves = game.Waves });
        _lastError = game.Writer.Error;
    }

    private sealed class Game
    {
        public Game(string path, DemoHeader header)
        {
            Path = path;
            Header = header;
        }

        public string Path { get; }
        public DemoHeader Header { get; }
        public List<DemoRecord> Held { get; } = new();
        public DemoWriter? Writer { get; set; }
        public int Waves { get; set; }
        public string Result { get; set; } = "";
    }
}
