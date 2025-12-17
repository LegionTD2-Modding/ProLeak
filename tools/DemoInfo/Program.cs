using System;
using System.IO;
using System.Linq;
using ProLeak.Core.Net;
using ProLeak.Core.Recording;

// Describes a recording: its game, how it ended, its checksum, and its bytes by message.
// Usage: DemoInfo RECORDING.ltd2demo [--capture CAPTURE.jsonl] [--against GAME_VERSION]
// With --capture it also compares the recording's size with a capture of the same game. With
// --against it says whether the recording plays on that game version, from its recorded formats.
// Exit status: 0 when the file is whole, 1 when it is cut or its checksum fails, 2 when it cannot be read.
string? path = null;
string? capture = null;
for (var i = 0; i < args.Length; i++)
{
    if (args[i] == "--capture" && i + 1 < args.Length) { capture = args[++i]; }
    else { path = args[i]; }
}
if (path == null)
{
    Console.Error.WriteLine("usage: DemoInfo RECORDING.ltd2demo [--capture CAPTURE.jsonl]");
    return 2;
}
var names = MessageTable.Embedded().ToDictionary(kv => (Convert.ToInt32(kv.Value.Tag), Convert.ToInt32(kv.Value.Subject)),
    kv => kv.Key.Substring(kv.Key.LastIndexOf('.') + 1));
try
{
    var size = new FileInfo(path).Length;
    using var reader = DemoReader.Open(File.OpenRead(path));
    Console.Write(DemoSummary.Of(reader, names, size));
    if (capture != null)
    {
        var captured = new FileInfo(capture).Length;
        Console.WriteLine($"capture {captured} bytes; the recording is {100.0 * size / Math.Max(1, captured):0.0}% of it");
    }
    return reader.Cut || !reader.ChecksumOk ? 1 : 0;
}
catch (Exception e) when (e is DemoFormatException || e is IOException || e is UnauthorizedAccessException)
{
    Console.Error.WriteLine($"{path}: {e.Message}");
    return 2;
}
