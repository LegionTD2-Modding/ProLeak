using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using ProLeak.Core.Text;

namespace ProLeak.Core.Logging;

/// <summary>Who sent a captured message.</summary>
public enum CaptureSide
{
    Server,
    Client,
}

/// <summary>The first line of a capture: what game it records.</summary>
public sealed class CaptureHeader
{
    public int Format { get; set; } = CaptureFormat.Version;
    /// <summary>The installed game version (<c>gameversion.txt</c>).</summary>
    public string GameVersion { get; set; } = "";
    /// <summary>The map the server named, or empty when none came.</summary>
    public string Map { get; set; } = "";
    public string Queue { get; set; } = "";
    /// <summary>The local player's index in <see cref="SlotIds"/>, or -1.</summary>
    public int Slot { get; set; } = -1;
    public IReadOnlyList<string> SlotIds { get; set; } = Array.Empty<string>();
    public string ProLeakVersion { get; set; } = "";
    /// <summary>The game ran on ProLeak's local server.</summary>
    public bool Local { get; set; }
    /// <summary>The builder unit type of each legion, in the order <c>-builder N</c> counts them.</summary>
    public IReadOnlyList<string> BuilderTypes { get; set; } = Array.Empty<string>();
}

/// <summary>The last line of a complete capture, from ProLeak's view of the game.</summary>
public sealed class CaptureFooter
{
    /// <summary>The game's result as the game names it, or empty when no result came.</summary>
    public string Result { get; set; } = "";
    /// <summary>The highest wave number shown.</summary>
    public int Waves { get; set; }
    /// <summary>Lines lost because the writer fell behind.</summary>
    public long Dropped { get; set; }
}

/// <summary>One captured message.</summary>
public sealed class CaptureLine
{
    /// <summary>Milliseconds since the recording opened.</summary>
    public long T { get; set; }
    public long Frame { get; set; }
    /// <summary>The client's estimate of the server clock when the line was taken.</summary>
    public long Tick { get; set; }
    public CaptureSide From { get; set; }
    public int Tag { get; set; }
    public int Subject { get; set; }
    public string Name { get; set; } = "";
    /// <summary>The message's fields as <see cref="JsonTree"/> reads them, or null.</summary>
    public IReadOnlyDictionary<string, object?>? Message { get; set; }
}

/// <summary>A capture that cannot be read: the message says why.</summary>
public sealed class CaptureFormatException : Exception
{
    public CaptureFormatException(string message) : base(message) { }
}

/// <summary>
/// Capture format 2, one JSON object per line: <c>{"header":{...}}</c>, then one line per message
/// (<c>t</c>, <c>frame</c>, <c>tick</c>, <c>from</c>, <c>tag</c>, <c>subject</c>, <c>name</c>,
/// <c>msg</c>), then <c>{"footer":{...}}</c> when the game ended cleanly.
/// </summary>
public static class CaptureFormat
{
    public const int Version = 2;

    public static string Header(CaptureHeader h) => Json.Write(new Dictionary<string, object?>
    {
        ["header"] = new Dictionary<string, object?>
        {
            ["format"] = h.Format, ["game_version"] = h.GameVersion, ["map"] = h.Map, ["queue"] = h.Queue,
            ["slot"] = h.Slot, ["slot_ids"] = h.SlotIds.ToList(), ["proleak_version"] = h.ProLeakVersion, ["local"] = h.Local,
            ["builder_types"] = h.BuilderTypes.ToList(),
        },
    });

    /// <summary>A message line; <paramref name="messageJson"/> is spliced in as written.</summary>
    public static string Message(long t, long frame, long tick, CaptureSide from, int tag, int subject, string name, string messageJson)
    {
        var head = Json.Write(new Dictionary<string, object?>
        {
            ["t"] = t, ["frame"] = frame, ["tick"] = tick, ["from"] = Side(from), ["tag"] = tag, ["subject"] = subject, ["name"] = name,
        });
        return head.Substring(0, head.Length - 1) + ",\"msg\":" + messageJson + "}";
    }

    // Messages whose fields are never written: the session ticket is a PlayFab credential.
    private static readonly HashSet<string> Withheld = new(StringComparer.Ordinal) { "AuthenticateSessionTicketMessage" };

    /// <summary>
    /// A message line for a decoded message, its fields written by <see cref="ObjectJson"/>. A
    /// message that carries a credential (the session ticket, and anything the client sends with
    /// the handshake tag, whatever its name) is written with no fields.
    /// </summary>
    public static string Message(long t, long frame, long tick, CaptureSide from, int tag, int subject, object message)
    {
        var name = message.GetType().Name;
        var withheld = Withheld.Contains(name) || (from == CaptureSide.Client && tag == Net.MessageSchema.HandshakeTag);
        return Message(t, frame, tick, from, tag, subject, name, withheld ? "{}" : ObjectJson.Write(message));
    }

    public static string Footer(CaptureFooter f) => Json.Write(new Dictionary<string, object?>
    {
        ["footer"] = new Dictionary<string, object?> { ["result"] = f.Result, ["waves"] = f.Waves, ["dropped"] = f.Dropped },
    });

    internal static string Side(CaptureSide side) => side == CaptureSide.Server ? "server" : "client";
}

/// <summary>
/// One game's capture file. Lines that come before the map is known wait (at most
/// <see cref="HeldLines"/>) so the header, which names the map, stays the first line.
/// </summary>
public sealed class CaptureRecording
{
    public const int HeldLines = 1000;

    private readonly object _lock = new();
    private readonly CaptureLog _log;
    private readonly CaptureHeader _header;
    private List<string>? _held = new();
    private int _waves;
    private string _result = "";
    private bool _closed;

    public CaptureRecording(string path, CaptureHeader header, int capacity = 100_000, bool background = true)
    {
        _header = header;
        _log = new CaptureLog(path, capacity, background);
    }

    public string FilePath => _log.FilePath;

    /// <summary>The server named the map: the header is written with it, then the waiting lines.</summary>
    public void Map(string name)
    {
        lock (_lock)
        {
            if (_held == null || _closed) { return; }
            _header.Map = name;
            WriteHeader();
        }
    }

    /// <summary>Any thread. Ignored once closed.</summary>
    public void Add(string line)
    {
        lock (_lock)
        {
            if (_closed) { return; }
            if (_held == null)
            {
                _log.Add(line);
                return;
            }
            _held.Add(line);
            if (_held.Count >= HeldLines) { WriteHeader(); }
        }
    }

    public void Wave(int number)
    {
        lock (_lock) { _waves = Math.Max(_waves, number); }
    }

    public void Result(string result)
    {
        lock (_lock) { _result = result; }
    }

    /// <summary>Writes the header if still waiting, then the footer, and closes the file.</summary>
    public void Close()
    {
        lock (_lock)
        {
            if (_closed) { return; }
            _closed = true;
            if (_held != null) { WriteHeader(); }
        }
        _log.Stop(dropped => CaptureFormat.Footer(new CaptureFooter { Result = _result, Waves = _waves, Dropped = dropped }));
    }

    private void WriteHeader()
    {
        var held = _held!;
        _held = null;
        _log.Add(CaptureFormat.Header(_header));
        foreach (var line in held) { _log.Add(line); }
    }
}

/// <summary>
/// Reads a format 2 capture as a stream. The header is read on open; <see cref="Lines"/> yields
/// the messages and, once enumerated, sets <see cref="Footer"/> (null when the file was cut) and
/// <see cref="BadLines"/> (1-based numbers of lines that are not JSON, skipped).
/// </summary>
public sealed class CaptureReader
{
    private readonly TextReader _text;
    private readonly List<int> _bad = new();
    private int _number = 1;

    private CaptureReader(TextReader text, CaptureHeader header)
    {
        _text = text;
        Header = header;
    }

    public CaptureHeader Header { get; }
    public CaptureFooter? Footer { get; private set; }
    public bool Cut => Footer == null;
    public IReadOnlyList<int> BadLines => _bad;

    public static CaptureReader Open(TextReader text)
    {
        var first = text.ReadLine() ?? throw new CaptureFormatException("the capture is empty");
        var header = Object(first) is { } line && line.TryGetValue("header", out var h) && h is IReadOnlyDictionary<string, object?> fields
            ? fields
            : throw new CaptureFormatException("the first line is no capture header: not a format 2 capture");
        var format = Int(fields, "format");
        if (format != CaptureFormat.Version)
        {
            throw new CaptureFormatException($"the capture is format {format}; this reader reads format {CaptureFormat.Version}");
        }
        return new CaptureReader(text, new CaptureHeader
        {
            Format = format, GameVersion = JsonTree.Str(fields, "game_version") ?? "", Map = JsonTree.Str(fields, "map") ?? "",
            Queue = JsonTree.Str(fields, "queue") ?? "", Slot = Int(fields, "slot"),
            SlotIds = Strings(fields, "slot_ids"),
            BuilderTypes = Strings(fields, "builder_types"),
            ProLeakVersion = JsonTree.Str(fields, "proleak_version") ?? "",
            Local = JsonTree.Str(fields, "local") == "true",
        });
    }

    public IEnumerable<CaptureLine> Lines()
    {
        string? text;
        while ((text = _text.ReadLine()) != null)
        {
            _number++;
            if (text.Length == 0) { continue; }
            var o = Object(text);
            if (o == null)
            {
                _bad.Add(_number);
                continue;
            }
            if (o.TryGetValue("footer", out var f) && f is IReadOnlyDictionary<string, object?> footer)
            {
                Footer = new CaptureFooter
                {
                    Result = JsonTree.Str(footer, "result") ?? "", Waves = Int(footer, "waves"), Dropped = Long(footer, "dropped"),
                };
                yield break;
            }
            yield return new CaptureLine
            {
                T = Long(o, "t"), Frame = Long(o, "frame"), Tick = Long(o, "tick"),
                From = JsonTree.Str(o, "from") == CaptureFormat.Side(CaptureSide.Client) ? CaptureSide.Client : CaptureSide.Server,
                Tag = Int(o, "tag"), Subject = Int(o, "subject"), Name = JsonTree.Str(o, "name") ?? "",
                Message = o.TryGetValue("msg", out var m) ? m as IReadOnlyDictionary<string, object?> : null,
            };
        }
    }

    private static IReadOnlyList<string> Strings(IReadOnlyDictionary<string, object?> o, string key) =>
        o.TryGetValue(key, out var v) && v is IReadOnlyList<object?> list ? list.Select(i => i as string ?? "").ToList() : Array.Empty<string>();

    private static IReadOnlyDictionary<string, object?>? Object(string line)
    {
        try { return JsonTree.Parse(line) as IReadOnlyDictionary<string, object?>; }
        catch (ArgumentException) { return null; }
    }

    private static long Long(IReadOnlyDictionary<string, object?> o, string key) =>
        long.TryParse(JsonTree.Str(o, key), NumberStyles.Integer, CultureInfo.InvariantCulture, out var v) ? v : 0;

    private static int Int(IReadOnlyDictionary<string, object?> o, string key) =>
        int.TryParse(JsonTree.Str(o, key), NumberStyles.Integer, CultureInfo.InvariantCulture, out var v) ? v : 0;
}

/// <summary>
/// The capture of the game in progress, if any: <see cref="Welcome"/> starts a game's file (and
/// ends the last one); leaving the game or <see cref="End"/> ends it. Lines outside a game are not
/// recorded.
/// </summary>
public sealed class CaptureSession
{
    private readonly object _lock = new();
    private readonly int _capacity;
    private readonly bool _background;
    private CaptureRecording? _game;

    public CaptureSession(int capacity = 100_000, bool background = true)
    {
        _capacity = capacity;
        _background = background;
    }

    /// <summary>The file of the game in progress, or null.</summary>
    public string? FilePath
    {
        get { lock (_lock) { return _game?.FilePath; } }
    }

    public void Welcome(string path, CaptureHeader header)
    {
        CaptureRecording? last;
        lock (_lock)
        {
            last = _game;
            _game = new CaptureRecording(path, header, _capacity, _background);
        }
        last?.Close();
    }

    public void Map(string name) => Current()?.Map(name);
    public void Wave(int number) => Current()?.Wave(number);
    public void Result(string result) => Current()?.Result(result);
    public void Add(string line) => Current()?.Add(line);

    // The player left: the quit is the game's last line.
    private const string Quit = "VoluntarilyQuitMessage";
    // The client is back on the login server: the game is over and this line is not part of it.
    private const string Login = "ClientConnectedToLoginMessage";

    /// <summary>
    /// A message line by its message name. Leaving the game ends it: the quit is recorded as its
    /// last line, and reaching the login server ends it before that line.
    /// </summary>
    public void Add(string name, string line)
    {
        if (name == Login)
        {
            End();
            return;
        }
        Add(line);
        if (name == Quit) { End(); }
    }

    public void End()
    {
        CaptureRecording? last;
        lock (_lock)
        {
            last = _game;
            _game = null;
        }
        last?.Close();
    }

    private CaptureRecording? Current()
    {
        lock (_lock) { return _game; }
    }
}
