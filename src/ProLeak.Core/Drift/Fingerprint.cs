using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Security.Cryptography;
using System.Text;
using ProLeak.Core.Reflection;

namespace ProLeak.Core.Drift;

/// <summary>
/// Fingerprints of game members: a hash of what a member is and does, with every metadata token
/// resolved to its name, so a rebuild of unchanged source hashes the same and any change to a
/// signature, a body, a constant or a referenced member does not. A print is the same on .NET,
/// where the build records it, and in the game's Mono, where the drift check takes it again.
/// </summary>
public static class Fingerprint
{
    private const BindingFlags Declared = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static
        | BindingFlags.DeclaredOnly;

    /// <summary>A method's fingerprint: its name and signature, its IL, exception clauses and locals.</summary>
    public static string Method(MethodBase m) => Hash(MethodLines(m));

    /// <summary>
    /// A type's fingerprint: its name, base type, interfaces, fields (by name, so their order alone
    /// does not count) and its declared methods' fingerprints.
    /// </summary>
    public static string Type(Type t)
    {
        var lines = new List<string> { IlNames.Type(t), "base " + (t.BaseType == null ? "" : IlNames.Type(t.BaseType)) };
        lines.AddRange(Interfaces(t));
        lines.AddRange(t.GetFields(Declared).Select(f => (f.IsStatic ? "static " : "") + IlNames.Field(f)).OrderBy(s => s, StringComparer.Ordinal));
        lines.AddRange(t.GetMethods(Declared).Cast<MethodBase>().Concat(t.GetConstructors(Declared))
            .Select(m => IlNames.Method(m) + " " + Method(m)).OrderBy(s => s, StringComparer.Ordinal));
        return Hash(lines);
    }

    /// <summary>
    /// A type's shape, for code that names the type without calling into it: its name, base type,
    /// interfaces and fields (by name), without its methods.
    /// </summary>
    public static string Shape(Type t)
    {
        var lines = new List<string> { IlNames.Type(t), "base " + (t.BaseType == null ? "" : IlNames.Type(t.BaseType)) };
        lines.AddRange(Interfaces(t));
        lines.AddRange(t.GetFields(Declared).Select(f => (f.IsStatic ? "static " : "") + IlNames.Field(f)).OrderBy(s => s, StringComparer.Ordinal));
        return Hash(lines);
    }

    // The interfaces a type implements, less those its nearest core library base brings: each
    // runtime's System.Enum (or List, or Exception) implements its own set.
    private static IEnumerable<string> Interfaces(Type t)
    {
        var core = typeof(object).Assembly;
        var b = t.BaseType;
        while (b != null && b.Assembly != core) { b = b.BaseType; }
        var inherited = new HashSet<System.Type>(b?.GetInterfaces() ?? System.Type.EmptyTypes);
        return t.GetInterfaces().Where(i => !inherited.Contains(i)).Select(i => "implements " + IlNames.Type(i)).OrderBy(s => s, StringComparer.Ordinal);
    }

    /// <summary>The first 8 bytes of the SHA-256 of the lines, as 16 lowercase hex characters.</summary>
    public static string Hash(IEnumerable<string> lines)
    {
        var text = string.Join("\n", lines);
        using var sha = SHA256.Create();
        var bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(text));
        var sb = new StringBuilder(16);
        for (var i = 0; i < 8; i++) { sb.Append(bytes[i].ToString("x2", CultureInfo.InvariantCulture)); }
        var hash = sb.ToString();
        if (_captured != null && _capturedSeen!.Add(hash)) { _captured.Add(new KeyValuePair<string, string>(hash, text)); }
        return hash;
    }

    [ThreadStatic] private static List<KeyValuePair<string, string>>? _captured;
    [ThreadStatic] private static HashSet<string>? _capturedSeen;

    /// <summary>
    /// Runs <paramref name="print"/> and returns what it gave with every hash it took on the way,
    /// each with the lines hashed (in the order first taken), so two runtimes' prints can be told apart.
    /// </summary>
    public static (T Result, IReadOnlyList<KeyValuePair<string, string>> Hashes) Capture<T>(Func<T> print)
    {
        var (outer, outerSeen) = (_captured, _capturedSeen);
        var captured = new List<KeyValuePair<string, string>>();
        (_captured, _capturedSeen) = (captured, new HashSet<string>(StringComparer.Ordinal));
        try { return (print(), captured); }
        finally { (_captured, _capturedSeen) = (outer, outerSeen); }
    }

    private static List<string> MethodLines(MethodBase m)
    {
        var lines = new List<string> { (m.IsStatic ? "static " : "") + (m.IsVirtual ? "virtual " : "") + IlNames.Method(m) };
        var body = m.GetMethodBody();
        var il = body?.GetILAsByteArray();
        if (body == null || il == null) { return lines; }
        var code = IlReader.Read(il);
        var index = new Dictionary<int, int>();
        for (var i = 0; i < code.Count; i++) { index[code[i].Offset] = i; }
        index[il.Length] = code.Count;
        int At(int offset) => index.TryGetValue(offset, out var i) ? i : -1;
        var typeArgs = m.DeclaringType != null && m.DeclaringType.IsGenericType ? m.DeclaringType.GetGenericArguments() : null;
        var methodArgs = m.IsGenericMethod ? m.GetGenericArguments() : null;
        foreach (var ins in code)
        {
            lines.Add(ins.OpCode.Name + " " + Operand(m.Module, ins, At, typeArgs, methodArgs));
        }
        foreach (var c in body.ExceptionHandlingClauses)
        {
            var filter = c.Flags == ExceptionHandlingClauseOptions.Filter ? At(c.FilterOffset).ToString(CultureInfo.InvariantCulture) : "";
            var caught = c.Flags == ExceptionHandlingClauseOptions.Clause ? Safe(() => IlNames.Type(c.CatchType!)) : "";
            lines.Add(string.Join(" ", "clause", c.Flags.ToString(), At(c.TryOffset), At(c.TryOffset + c.TryLength),
                At(c.HandlerOffset), At(c.HandlerOffset + c.HandlerLength), filter, caught));
        }
        lines.AddRange(body.LocalVariables.Select(l => "local " + Safe(() => IlNames.Type(l.LocalType))));
        return lines;
    }

    private static string Operand(Module module, IlInstruction ins, Func<int, int> at, Type[]? typeArgs, Type[]? methodArgs)
    {
        var inv = CultureInfo.InvariantCulture;
        switch (ins.OpCode.OperandType)
        {
            case OperandType.InlineNone:
                return "";
            case OperandType.ShortInlineBrTarget:
            case OperandType.InlineBrTarget:
                return "@" + at(Convert.ToInt32(ins.Integer)).ToString(inv);
            case OperandType.InlineSwitch:
                return string.Join(",", ins.Targets.Select(t => "@" + at(t).ToString(inv)));
            // A constant's bits: runtimes print the same float with different digits.
            case OperandType.ShortInlineR:
                return "0x" + BitConverter.ToInt32(BitConverter.GetBytes(Convert.ToSingle(ins.Real)), 0).ToString("X8", inv);
            case OperandType.InlineR:
                return "0x" + BitConverter.DoubleToInt64Bits(ins.Real).ToString("X16", inv);
            case OperandType.InlineString:
                return Safe(() => "\"" + module.ResolveString(ins.Token) + "\"", ins.Token);
            case OperandType.InlineMethod:
            case OperandType.InlineField:
            case OperandType.InlineType:
            case OperandType.InlineTok:
                return Safe(() => Member(module.ResolveMember(ins.Token, typeArgs, methodArgs)), ins.Token);
            case OperandType.InlineSig:
                return Unresolved(ins.Token);
            default:
                return ins.Integer.ToString(inv);
        }
    }

    private static string Member(MemberInfo? member) => member switch
    {
        Type t => IlNames.Type(t),
        MethodBase mb => IlNames.Method(mb),
        FieldInfo f => IlNames.Field(f),
        null => "?",
        _ => member.Name,
    };

    // A token that cannot be resolved counts by its table only, so its number never enters the hash.
    private static string Unresolved(int token) => "?" + ((token >> 24) & 0xFF).ToString("x2", CultureInfo.InvariantCulture);

    private static string Safe(Func<string> name, int token)
    {
        try { return name(); }
        catch (Exception) { return Unresolved(token); }
    }

    private static string Safe(Func<string> name)
    {
        try { return name(); }
        catch (Exception) { return "?"; }
    }
}
