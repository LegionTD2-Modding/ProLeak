using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using ProLeak.Core.Curated;
using ProLeak.Core.Events;
using ProLeak.Core.Net;

// Writes the event catalog from refs/ (stripped assemblies plus messages.tsv), and the game modes'
// server events beside it as server-events.json; no game needed.
if (args.Length != 2)
{
    Console.Error.WriteLine("usage: CatalogDump <refs dir> <out.json>");
    return 2;
}
var refs = Path.GetFullPath(args[0]);
var paths = Directory.GetFiles(refs, "*.dll").Concat(Directory.GetFiles(RuntimeEnvironment.GetRuntimeDirectory(), "*.dll"));
using var mlc = new MetadataLoadContext(new PathAssemblyResolver(paths));
var natives = mlc.LoadFromAssemblyPath(Path.Combine(refs, "Natives.dll"));
var messages = File.ReadAllLines(Path.Combine(refs, "messages.tsv"))
    .Where(l => l.Length > 0 && !l.StartsWith("#"))
    .Select(l => l.Split('\t'))
    .Select(p => new MessageInfo(natives.GetType(p[0], throwOnError: true)!, byte.Parse(p[1]), ushort.Parse(p[2])))
    .ToList();
var specs = MessageSchema.Events(messages, CosmeticTable.Default).Concat(CuratedEvents.Specs);
Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(args[1]))!);
File.WriteAllText(args[1], CatalogWriter.Write(specs));
var server = ProLeak.Core.Modes.ServerEvents.Registry().All;
File.WriteAllText(Path.Combine(Path.GetDirectoryName(Path.GetFullPath(args[1]))!, "server-events.json"), CatalogWriter.Write(server));
Console.WriteLine($"CatalogDump: {specs.Count()} events, {server.Count} server events");
return 0;
