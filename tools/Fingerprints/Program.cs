using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.Loader;
using System.Security.Cryptography;
using ProLeak.Core.Drift;
using ProLeak.Core.Hooks;
using ProLeak.Core.Net;

// Records the game surface ProLeak depends on, from the real game assemblies (with their method
// bodies) and ProLeak.Game's own IL: refs/assemblies.json, refs/fingerprints.json, refs/types.json
// and catalog/history/<game version>.json. With --dump, also the drift dump of every recorded
// member and message on this runtime (DriftDump), to compare with the game's.
if (!(args.Length == 4 || (args.Length == 6 && args[4] == "--dump")))
{
    Console.Error.WriteLine("usage: Fingerprints <game Managed dir> <ProLeak.Game.dll> <refs dir> <catalog dir> [--dump <file>]");
    return 2;
}
var managed = Path.GetFullPath(args[0]);
var proleakPath = Path.GetFullPath(args[1]);
var refs = Path.GetFullPath(args[2]);
var catalog = Path.GetFullPath(args[3]);
var version = File.ReadAllText(Path.Combine(refs, "VERSION")).Trim();
string[] gameAssemblies = { "Assembly-CSharp", "Assembly-CSharp-firstpass", "Natives", "GameData", "CoherentUIGTNet", "DarkRift1", "PlayFab" };
string[] typedAssemblies = { "Assembly-CSharp", "Assembly-CSharp-firstpass", "Natives", "GameData" };
var nuget = Environment.GetEnvironmentVariable("NUGET_PACKAGES")
    ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".nuget", "packages");

var context = new AssemblyLoadContext("fingerprints", isCollectible: true);
context.Resolving += (c, name) =>
{
    foreach (var dir in new[] { managed, Path.GetDirectoryName(proleakPath)! })
    {
        var path = Path.Combine(dir, name.Name + ".dll");
        if (File.Exists(path)) { return c.LoadFromAssemblyPath(path); }
    }
    // ProLeak's own packages (BepInEx, HarmonyX), which the build does not copy.
    var hit = Directory.Exists(nuget)
        ? Directory.EnumerateFiles(nuget, name.Name + ".dll", SearchOption.AllDirectories).OrderBy(p => p, StringComparer.Ordinal).FirstOrDefault()
        : null;
    return hit == null ? null : c.LoadFromAssemblyPath(hit);
};
Assembly Game(string name) => context.LoadFromAssemblyPath(Path.Combine(managed, name + ".dll"));
bool IsGame(Assembly a) => gameAssemblies.Contains(a.GetName().Name ?? "");
// Hook parameters may be Unity types, which are not game assemblies but are looked up the same way.
Type? ByName(string name) => gameAssemblies.Concat(new[] { "UnityEngine.CoreModule", "UnityEngine" }).Select(Game)
    .Select(a => a.GetType(name, throwOnError: false)).FirstOrDefault(t => t != null)
    ?? Type.GetType(name, throwOnError: false);

var errors = new List<string>();
var members = new Dictionary<string, SurfaceMember>(StringComparer.Ordinal);
void Add(MemberInfo member, IEnumerable<string> features)
{
    var described = SurfaceScan.Describe(member, features.ToList());
    if (members.TryGetValue(described.Key, out var known))
    {
        described = SurfaceScan.Describe(member, known.Features.Union(described.Features).OrderBy(f => f, StringComparer.Ordinal).ToList());
    }
    members[described.Key] = described;
}

var proleak = context.LoadFromAssemblyPath(proleakPath);
foreach (var (user, member) in SurfaceScan.References(proleak, IsGame, errors))
{
    var features = FeatureMap.FeaturesOf(user);
    if (features == null) { errors.Add($"{user}: no FeatureMap rule covers it"); continue; }
    Add(member, features);
}
foreach (var e in Surface.Entries.Where(e => e.Assembly != "mscorlib"))
{
    var type = Surface.TypeIn(Game(e.Assembly), e.Id);
    MemberInfo? member = type == null ? null : e.Kind switch
    {
        SurfaceKind.Type => type,
        SurfaceKind.Field => Surface.Field(type, e.Id),
        SurfaceKind.Property => Surface.Property(type, e.Id),
        SurfaceKind.Method => Surface.Method(type, e.Id),
        SurfaceKind.Event => Surface.Event(type, e.Id),
        _ => null,
    };
    if (member == null) { errors.Add($"surface entry {e.Id}: not found in {e.Assembly}"); continue; }
    Add(member, e.Features);
}
foreach (var target in HookTable.All)
{
    var method = SurfaceScan.Hook(target, ByName);
    if (method == null) { errors.Add($"hook {target.Id}: {target} not found"); continue; }
    Add(method, new[] { "hook." + target.Id });
}

var natives = Game("Natives");
var wire = MessageFormat.Wire(natives);
var messages = new Dictionary<string, MessageFormat>(StringComparer.Ordinal);
foreach (var kv in MessageTable.Parse(File.ReadAllText(Path.Combine(refs, "messages.tsv"))))
{
    var type = natives.GetType(kv.Key, throwOnError: false);
    if (type == null) { errors.Add($"message {kv.Key}: not in Natives"); continue; }
    messages[kv.Key] = MessageFormat.Of(type, kv.Value.Tag, kv.Value.Subject, wire);
}

var types = new Dictionary<string, string>(StringComparer.Ordinal);
foreach (var name in typedAssemblies)
{
    Type[] all;
    try { all = Game(name).GetTypes(); }
    catch (ReflectionTypeLoadException e) { all = e.Types.Where(t => t != null).Select(t => t!).ToArray(); }
    foreach (var t in all.Where(t => t.FullName != null && !t.FullName.Contains('<')))
    {
        try { types[t.FullName!] = Fingerprint.Type(t); }
        catch (Exception e) { errors.Add($"type {t.FullName}: {e.GetBaseException().Message}"); }
    }
}

if (errors.Count > 0)
{
    Console.Error.WriteLine("Fingerprints:\n  " + string.Join("\n  ", errors));
    return 1;
}
var hashes = gameAssemblies.ToDictionary(n => n + ".dll", n => Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(Path.Combine(managed, n + ".dll")))).ToLowerInvariant());
var file = new SurfaceFile(version, hashes, members, messages, types);
File.WriteAllText(Path.Combine(refs, "assemblies.json"), SurfaceFile.Write(file, members: false, messages: false, types: false));
File.WriteAllText(Path.Combine(refs, "fingerprints.json"), SurfaceFile.Write(file, assemblies: false, types: false));
File.WriteAllText(Path.Combine(refs, "types.json"), SurfaceFile.Write(file, assemblies: false, members: false, messages: false));
Directory.CreateDirectory(Path.Combine(catalog, "history"));
File.WriteAllText(Path.Combine(catalog, "history", version + ".json"), SurfaceFile.Write(file, members: false, types: false));
Console.WriteLine($"Fingerprints: game {version}, {members.Count} members, {messages.Count} messages, {types.Count} types");
if (args.Length == 6)
{
    File.WriteAllText(args[5], DriftDump.Write(file, n => gameAssemblies.Contains(n) ? Game(n) : null, onlyDiffering: false));
    Console.WriteLine("Fingerprints: drift dump written to " + args[5]);
}
context.Unload();
return 0;
