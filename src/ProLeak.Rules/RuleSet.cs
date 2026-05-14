using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace ProLeak.Rules;

/// <summary>
/// One rule of the game's server: a method of a type, named <c>Type.Method</c> (nested types
/// joined by <c>+</c>), with every overload and the code the compiler made from it (lambdas,
/// iterators, local functions).
/// </summary>
public sealed class Rule
{
    internal Rule(string name, IReadOnlyList<string> il)
    {
        Name = name;
        Il = il;
        using var sha = SHA256.Create();
        Hash = string.Concat(sha.ComputeHash(Encoding.UTF8.GetBytes(string.Join("\n", il))).Select(b => b.ToString("x2", System.Globalization.CultureInfo.InvariantCulture)));
    }

    public string Name { get; }

    /// <summary>The normalized IL lines of all its methods, in a stable order.</summary>
    public IReadOnlyList<string> Il { get; }

    /// <summary>SHA-256 of <see cref="Il"/>, as lowercase hex.</summary>
    public string Hash { get; }
}

/// <summary>
/// The rules in a build of the game's server DLL (<c>server_triggers.dll</c>), read without
/// loading or running it: the DLL references assemblies only the game's servers have.
/// </summary>
public sealed class RuleSet
{
    // The assemblies of the host the rules run on.
    private static readonly HashSet<string> HostAssemblies = new(StringComparer.Ordinal) { "GameServer", "GameServerApi" };
    private const string Snapshot = "aag.Natives.Snapshot";

    private readonly ModuleDefinition _module;

    private RuleSet(ModuleDefinition module)
    {
        _module = module;
        var lines = new Dictionary<string, List<List<string>>>(StringComparer.Ordinal);
        var hosts = new SortedSet<string>(StringComparer.Ordinal);
        var typeNames = new SortedSet<string>(StringComparer.Ordinal);
        var shared = new SortedSet<string>(StringComparer.Ordinal);
        foreach (var type in module.GetTypes())
        {
            var user = UserType(type);
            if (user == null || user.Name == "<Module>") { continue; }
            if (user == type && !typeNames.Add(TypeName(user))) { shared.Add(TypeName(user)); }
            foreach (var m in type.Methods)
            {
                var owner = OwnerMethod(m, type, user);
                if (owner == null) { continue; }
                var name = TypeName(user) + "." + owner;
                if (!lines.TryGetValue(name, out var list)) { lines[name] = list = new List<List<string>>(); }
                list.Add(IlText.Lines(m));
                if (!m.HasBody) { continue; }
                foreach (var ins in m.Body.Instructions)
                {
                    if (ins.Operand is MemberReference r && r.DeclaringType is { } declaring && IsHost(declaring))
                    {
                        hosts.Add(declaring.FullName + "::" + r.Name);
                    }
                }
            }
        }
        Rules = lines.ToDictionary(kv => kv.Key,
            kv => new Rule(kv.Key, kv.Value.OrderBy(l => l[0], StringComparer.Ordinal).ThenBy(l => string.Join("\n", l), StringComparer.Ordinal)
                .SelectMany(l => l).ToList()), StringComparer.Ordinal);
        HostCalls = hosts;
        TypeNames = typeNames;
        SharedTypeNames = shared;
    }

    /// <summary>Every rule by name.</summary>
    public IReadOnlyDictionary<string, Rule> Rules { get; }

    /// <summary>The host members the rules call, as <c>Type::Member</c>.</summary>
    public IReadOnlyCollection<string> HostCalls { get; }

    /// <summary>The rules' own types, by rule type name.</summary>
    public IReadOnlyCollection<string> TypeNames { get; }

    /// <summary>The rule type names two types of different namespaces share: their rules are merged under one name.</summary>
    public IReadOnlyCollection<string> SharedTypeNames { get; }

    public static RuleSet Read(Stream dll)
    {
        var copy = new MemoryStream();
        dll.CopyTo(copy);
        copy.Position = 0;
        return new RuleSet(ModuleDefinition.ReadModule(copy, new ReaderParameters { ReadSymbols = false }));
    }

    public static RuleSet Read(string path)
    {
        using var file = File.OpenRead(path);
        return Read(file);
    }

    /// <summary>
    /// The values the static fields of <paramref name="typeFullName"/> start with: each field set
    /// by its static constructor from a single constant, each constant, and each field the
    /// constructor leaves at its default. A field set any other way is in <see cref="Unreadable"/>.
    /// </summary>
    public IReadOnlyDictionary<string, object> Initials(string typeFullName) => Start(typeFullName).Values;

    /// <summary>The static fields of <paramref name="typeFullName"/> whose start value is not a constant, with why.</summary>
    public IReadOnlyDictionary<string, string> Unreadable(string typeFullName) => Start(typeFullName).Unread;

    private (Dictionary<string, object> Values, Dictionary<string, string> Unread) Start(string typeFullName)
    {
        var values = new Dictionary<string, object>(StringComparer.Ordinal);
        var unread = new Dictionary<string, string>(StringComparer.Ordinal);
        var type = _module.GetTypes().FirstOrDefault(t => t.FullName == typeFullName);
        if (type == null) { return (values, unread); }
        foreach (var f in type.Fields.Where(f => f.IsStatic))
        {
            if (f.HasConstant) { values[f.Name] = f.Constant; }
            else if (Default(f.FieldType) is { } d) { values[f.Name] = d; }
        }
        var cctor = type.Methods.FirstOrDefault(m => m.IsConstructor && m.IsStatic && m.HasBody);
        if (cctor == null) { return (values, unread); }
        Instruction? previous = null;
        foreach (var ins in cctor.Body.Instructions)
        {
            if (ins.OpCode == OpCodes.Stsfld && ins.Operand is FieldReference field && field.DeclaringType.FullName == typeFullName)
            {
                var value = previous == null ? null : Constant(previous, field.FieldType);
                if (value == null || unread.ContainsKey(field.Name))
                {
                    values.Remove(field.Name);
                    unread[field.Name] = "its start value is not a constant";
                }
                else { values[field.Name] = value; }
            }
            previous = ins;
        }
        return (values, unread);
    }

    private static object? Default(TypeReference t) => t.FullName switch
    {
        "System.Boolean" => false,
        "System.Int32" => 0,
        "System.Int64" => 0L,
        "System.Single" => 0f,
        "System.Double" => 0d,
        _ => null,
    };

    private static object? Constant(Instruction ins, TypeReference field)
    {
        int? integer = ins.OpCode.Code switch
        {
            Code.Ldc_I4_M1 => -1, Code.Ldc_I4_0 => 0, Code.Ldc_I4_1 => 1, Code.Ldc_I4_2 => 2, Code.Ldc_I4_3 => 3, Code.Ldc_I4_4 => 4,
            Code.Ldc_I4_5 => 5, Code.Ldc_I4_6 => 6, Code.Ldc_I4_7 => 7, Code.Ldc_I4_8 => 8,
            Code.Ldc_I4_S => Convert.ToInt32(ins.Operand, System.Globalization.CultureInfo.InvariantCulture),
            Code.Ldc_I4 => Convert.ToInt32(ins.Operand, System.Globalization.CultureInfo.InvariantCulture),
            _ => null,
        };
        return field.FullName switch
        {
            "System.Boolean" when integer is 0 or 1 => integer == 1,
            "System.Int32" when integer != null => integer.Value,
            "System.Single" when ins.OpCode.Code == Code.Ldc_R4 => ins.Operand,
            "System.Double" when ins.OpCode.Code == Code.Ldc_R8 => ins.Operand,
            "System.Int64" when ins.OpCode.Code == Code.Ldc_I8 => ins.Operand,
            "System.String" when ins.OpCode.Code == Code.Ldstr => ins.Operand,
            _ => null,
        };
    }

    private static bool IsHost(TypeReference t) =>
        t.FullName == Snapshot || HostAssemblies.Contains(t.Scope is AssemblyNameReference a ? a.Name : t.Scope?.Name ?? "");

    private static bool IsGenerated(string name) => name.StartsWith("<", StringComparison.Ordinal);

    // The nearest type the source declares: a compiler-made type belongs to the one around it.
    private static TypeDefinition? UserType(TypeDefinition type)
    {
        var t = type;
        while (t != null && IsGenerated(t.Name)) { t = t.DeclaringType; }
        return t;
    }

    // The method of the source a compiled method belongs to; null for the compiler's own plumbing
    // (a closure class's constructor).
    private static string? OwnerMethod(MethodDefinition m, TypeDefinition type, TypeDefinition user)
    {
        if (IsGenerated(m.Name)) { return Inside(m.Name); }
        for (var t = type; t != null && t != user; t = t.DeclaringType)
        {
            if (IsGenerated(t.Name) && Inside(t.Name) is { Length: > 0 } owner) { return owner; }
        }
        return type == user ? m.Name : null;
    }

    private static string? Inside(string name)
    {
        var end = name.IndexOf('>');
        return end > 1 ? name.Substring(1, end - 1) : null;
    }

    /// <summary>A type's rule name: its simple name, nested types joined by <c>+</c>.</summary>
    public static string TypeName(TypeDefinition t) => t.DeclaringType == null ? t.Name : TypeName(t.DeclaringType) + "+" + t.Name;
}
