using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;

// Reads the constant Tag and Subject of every network message from the game's Natives.dll.
// Runs on the original assembly, before its method bodies are stripped.
if (args.Length != 2)
{
    Console.Error.WriteLine("usage: MessageTable <Natives.dll> <out.tsv>");
    return 2;
}

const string Generic = "aag.Natives.Lib.Networking.Common.GenericMessage";
var natives = Path.GetFullPath(args[0]);
// The game's Managed folder carries its own mscorlib and netstandard; resolve from it alone.
var paths = Directory.GetFiles(Path.GetDirectoryName(natives)!, "*.dll");
using var mlc = new MetadataLoadContext(new PathAssemblyResolver(paths));
var asm = mlc.LoadFromAssemblyPath(natives);

var rows = new List<string>();
var failures = new List<string>();
foreach (var t in asm.GetTypes().Where(IsMessage).OrderBy(t => t.FullName, StringComparer.Ordinal))
{
    var (tag, subject) = ProLeak.Core.Drift.MessageConstants.Read(t);
    if (tag == null || subject == null)
    {
        failures.Add(t.FullName!);
        continue;
    }
    rows.Add($"{t.FullName}\t{tag}\t{subject}");
}
if (failures.Count > 0)
{
    Console.Error.WriteLine("MessageTable: no constant Tag/Subject in:\n  " + string.Join("\n  ", failures));
    return 1;
}
File.WriteAllText(args[1], "# class\ttag\tsubject\n" + string.Join("\n", rows) + "\n");
Console.WriteLine($"MessageTable: {rows.Count} messages");
return 0;

static bool IsMessage(Type t)
{
    if (!t.IsClass || t.IsAbstract) { return false; }
    for (var b = t.BaseType; b != null; b = b.BaseType)
    {
        if (b.FullName == Generic) { return true; }
    }
    return false;
}
