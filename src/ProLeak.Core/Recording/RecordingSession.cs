using System;
using System.Collections.Generic;
using System.Globalization;

namespace ProLeak.Core.Recording;

/// <summary>A game's recording is closed: whole, or with why it is not.</summary>
public sealed class RecordingSaved
{
    public RecordingSaved(string path, long records, int waves, string? error)
    {
        Path = path;
        Records = records;
        Waves = waves;
        Error = error;
    }

    public string Path { get; }
    public long Records { get; }
    public int Waves { get; }
    /// <summary>Why the file is not whole, or null.</summary>
    public string? Error { get; }
}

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
    private readonly Action<string>? _warn;
    private Game? _game;
    private DemoWriter? _last;

    /// <summary><paramref name="warn"/> hears once per file why it stopped being written.</summary>
    public RecordingSession(bool dev, int capacity = 100_000, bool background = true, Action<string>? warn = null)
    {
        _dev = dev;
        _capacity = capacity;
        _background = background;
        _warn = warn;
    }

    /// <summary>The id of the game in progress, or null.</summary>
    public string? GameId
    {
        get { lock (_lock) { return _game?.Id; } }
    }

    /// <summary>The file of the game in progress, or null.</summary>
    public string? FilePath
    {
        get { lock (_lock) { return _game?.Path; } }
    }

    /// <summary>Why the current game's file stopped being written, or between games the last one's; or null.</summary>
    public string? LastError
    {
        get { lock (_lock) { return _game != null ? _game.Writer?.Error : _last?.Error; } }
    }

    /// <summary>A file name for a game: its local start time and its id.</summary>
    public static string FileName(DateTime local, string gameId) =>
        local.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture) + "-" + gameId + ".ltd2demo";

    /// <summary>A game's file is closed (on the writing thread).</summary>
    public event Action<RecordingSaved>? Saved;

    /// <summary>The message types the game has read short this session, read when a game's file closes.</summary>
    public Func<IReadOnlyList<string>> Broken { get; set; } = () => Array.Empty<string>();

    /// <summary>
    /// The packed game data of a map by name (<see cref="GameTables"/>), or "" when it cannot be
    /// read. Called on the writing thread, before a game's header is written.
    /// </summary>
    public Func<string, string> Tables { get; set; } = _ => "";

    /// <summary>Whether the current game already holds the format of the message type <paramref name="fullName"/>.</summary>
    public bool HasFormat(string fullName)
    {
        lock (_lock) { return _game == null || _game.Formats.ContainsKey(fullName); }
    }

    /// <summary>Keeps a message type's format for the current game's footer.</summary>
    public void Format(string fullName, ProLeak.Core.Drift.MessageFormat format)
    {
        lock (_lock) { if (_game != null) { _game.Formats[fullName] = format; } }
    }

    public void Welcome(string gameId, string path, DemoHeader header)
    {
        Game? last;
        lock (_lock)
        {
            if (_game != null && _game.Id == gameId) { return; }
            last = _game;
            _game = new Game(gameId, path, header);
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

    /// <summary>The recorded player's line of the game, from its end screen, written with the footer.</summary>
    public void Card(RecordingCard card)
    {
        lock (_lock)
        {
            if (_game != null) { _game.Card = card; }
        }
    }

    /// <summary>Each player's ratings as the loading screen had them, written with the footer.</summary>
    public void Ranks(IReadOnlyList<RecordedRank> ranks)
    {
        lock (_lock)
        {
            if (_game != null) { _game.Ranks = ranks; }
        }
    }

    /// <summary>
    /// A message by its name. In dev mode <paramref name="devLine"/> gives its decoded line, kept
    /// as a dev record right after it; outside dev mode it is never called.
    /// </summary>
    public void Add(string name, DemoRecord record, Func<string>? devLine = null)
    {
        if (name == Withheld || (record.Kind == DemoKind.Client && record.Tag == Net.MessageSchema.HandshakeTag)) { return; }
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

    /// <summary>
    /// A local game's state as wave <paramref name="wave"/> ended (its server's canonical state):
    /// kept as a record, which the file's chain covers with the client messages before it.
    /// </summary>
    public void WaveState(int wave, long tick, byte[] state)
    {
        lock (_lock)
        {
            if (_game == null || !_game.Header.Local) { return; }
            Keep(_game, new DemoRecord { Kind = DemoKind.WaveState, Tick = tick, Payload = state });
            _game.Waves = Math.Max(_game.Waves, wave);
        }
    }

    /// <summary>A message of the game could not be recorded: the file's footer counts it as dropped.</summary>
    public void Skip()
    {
        lock (_lock)
        {
            if (_game == null) { return; }
            if (_game.Writer != null) { _game.Writer.Drop(); }
            else { _game.HeldDropped++; }
        }
    }

    /// <summary>True once the last game's file is closed, within <paramref name="timeout"/>.</summary>
    public bool Wait(TimeSpan timeout)
    {
        DemoWriter? last;
        lock (_lock) { last = _last; }
        return last?.Wait(timeout) ?? true;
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
        var path = game.Path;
        game.Writer = new DemoWriter(path, game.Header, _capacity, _background,
            _warn == null ? null : message => _warn($"recording {path}: {message}; the rest of this game is not recorded"),
            w => Saved?.Invoke(new RecordingSaved(path, w.Footer.Records, w.Footer.Waves, w.Error)),
            game.Header.Local ? GameChain.Start() : null, header => header.Tables = Tables(header.Map));
        foreach (var r in game.Held) { game.Writer.Add(r); }
        game.Held.Clear();
        game.Writer.Drop(game.HeldDropped);
    }

    private void Close(Game? game)
    {
        if (game == null) { return; }
        DemoWriter writer;
        lock (_lock)
        {
            if (game.Writer == null) { Open(game); }
            writer = game.Writer!;
            _last = writer;
        }
        Dictionary<string, ProLeak.Core.Drift.MessageFormat> formats;
        lock (_lock) { formats = new Dictionary<string, ProLeak.Core.Drift.MessageFormat>(game.Formats, StringComparer.Ordinal); }
        writer.Close(new DemoFooter { Result = game.Result, Waves = game.Waves, Messages = formats, Broken = Broken(), Card = game.Card, Ranks = game.Ranks });
    }

    private sealed class Game
    {
        public Game(string id, string path, DemoHeader header)
        {
            Id = id;
            Path = path;
            Header = header;
        }

        public string Id { get; }
        public string Path { get; }
        public DemoHeader Header { get; }
        public List<DemoRecord> Held { get; } = new();
        public DemoWriter? Writer { get; set; }
        public int Waves { get; set; }
        public long HeldDropped { get; set; }
        public string Result { get; set; } = "";
        public RecordingCard? Card { get; set; }
        public IReadOnlyList<RecordedRank> Ranks { get; set; } = Array.Empty<RecordedRank>();
        public Dictionary<string, ProLeak.Core.Drift.MessageFormat> Formats { get; } = new(StringComparer.Ordinal);
    }
}
