using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using ProLeak.Core.Reflection;

namespace ProLeak.Core.Drift;

/// <summary>One field read by a message's <c>DeserializePayload</c>: the reader method, the field, its constants.</summary>
public sealed class ReadStep
{
    public ReadStep(string reader, string field, string fieldType, IReadOnlyList<long> args, IReadOnlyList<string>? then = null, string readerPrint = "")
    {
        ReaderPrint = readerPrint;
        Then = then ?? Array.Empty<string>();
        Reader = reader;
        Field = field;
        FieldType = fieldType;
        Args = args;
    }

    /// <summary>
    /// The reader method's canonical name (an interface method, or a static extension taking the
    /// reader); for a field set to a constant, which reads nothing, <c>=</c> and the constant.
    /// </summary>
    public string Reader { get; }
    public string Field { get; }
    public string FieldType { get; }
    /// <summary>The integer constants passed after the reader (a capped list's 22).</summary>
    public IReadOnlyList<long> Args { get; }
    /// <summary>Static methods applied in turn to what the reader returned (a list conversion), by canonical name.</summary>
    public IReadOnlyList<string> Then { get; }
    /// <summary>The reader method's fingerprint with every game method it reaches: equal prints read the same bytes the same way.</summary>
    public string ReaderPrint { get; }
    /// <summary>The step reads nothing from the payload.</summary>
    public bool Constant => Reader.StartsWith("=", StringComparison.Ordinal);
}

/// <summary>
/// A message's wire format on one game build: its tag and subject, its print (fields, both
/// serializers, every game method they reach and the network wrappers), its read layout when
/// <c>DeserializePayload</c> is a straight sequence of field reads (null when it branches, loops
/// or does anything else), and the fingerprints of the game methods it reaches.
/// </summary>
public sealed class MessageFormat
{
    private const BindingFlags Instance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    private const string WriterWrapper = "aag.Natives.Lib.Networking.Wrappers.DarkRift1WriterWrapper";
    private const string ReaderWrapper = "aag.Natives.Lib.Networking.Wrappers.DarkRift1ReaderWrapper";

    public MessageFormat(string name, byte tag, ushort subject, string print, IReadOnlyList<ReadStep>? read,
        IReadOnlyDictionary<string, string> callees)
    {
        Name = name;
        Tag = tag;
        Subject = subject;
        Print = print;
        Read = read;
        Callees = callees;
    }

    public string Name { get; }
    public byte Tag { get; }
    public ushort Subject { get; }
    public string Print { get; }
    public IReadOnlyList<ReadStep>? Read { get; }
    /// <summary>
    /// Every game method reached from the two serializers, by canonical name, with its fingerprint
    /// (computed from a loaded build; not written to surface files, which keep each step's
    /// <see cref="ReadStep.ReaderPrint"/> instead).
    /// </summary>
    public IReadOnlyDictionary<string, string> Callees { get; }

    /// <summary>The fingerprint of the game's network writer and reader wrappers, folded into every message's print.</summary>
    public static string Wire(Assembly natives)
    {
        string Of(string name) => natives.GetType(name) is { } t ? Fingerprint.Type(t) : "missing";
        return Fingerprint.Hash(new[] { Of(WriterWrapper), Of(ReaderWrapper) });
    }

    /// <summary>
    /// The prints of a game build's messages by full name, as <see cref="DriftReport"/> asks for
    /// them: null when the build has no such message, "?" when its tag or subject cannot be read.
    /// </summary>
    public static Func<string, MessageFormat, string?> PrintIn(Assembly? natives)
    {
        string? wire = null;
        return (name, recorded) =>
        {
            var type = natives?.GetType(name, throwOnError: false);
            if (natives == null || type == null) { return null; }
            var (tag, subject) = MessageConstants.Read(type);
            if (tag == null || subject == null) { return "?"; }
            wire ??= Wire(natives);
            return Of(type, Convert.ToByte(tag.Value), Convert.ToUInt16(subject.Value), wire).Print;
        };
    }

    /// <summary>The formats of a game build's messages by full name (null when it has no such message).</summary>
    public static Func<string, MessageFormat?> LiveIn(Assembly? natives)
    {
        string? wire = null;
        return name =>
        {
            var type = natives?.GetType(name, throwOnError: false);
            if (natives == null || type == null) { return null; }
            var (tag, subject) = MessageConstants.Read(type);
            if (tag == null || subject == null) { return null; }
            wire ??= Wire(natives);
            return Of(type, Convert.ToByte(tag.Value), Convert.ToUInt16(subject.Value), wire);
        };
    }

    public static MessageFormat Of(Type message, byte tag, ushort subject, string wire = "")
    {
        var serialize = message.GetMethod("SerializePayload", Instance);
        var deserialize = message.GetMethod("DeserializePayload", Instance);
        var callees = Reached(new MethodBase?[] { serialize, deserialize });
        var lines = new List<string>
        {
            "message " + IlNames.Type(message),
            "tag " + tag.ToString(CultureInfo.InvariantCulture),
            "subject " + subject.ToString(CultureInfo.InvariantCulture),
        };
        lines.AddRange(message.GetFields(Instance).Where(f => !f.IsStatic).Select(f => "field " + f.Name + ":" + IlNames.Type(f.FieldType)));
        lines.Add("serialize " + (serialize == null ? "none" : Fingerprint.Method(serialize)));
        lines.Add("deserialize " + (deserialize == null ? "none" : Fingerprint.Method(deserialize)));
        lines.AddRange(callees.OrderBy(kv => kv.Key, StringComparer.Ordinal).Select(kv => "calls " + kv.Key + " " + kv.Value));
        lines.Add("wire " + wire);
        return new MessageFormat(message.Name, tag, subject, Fingerprint.Hash(lines), Layout(deserialize), callees);
    }

    // The game methods reached from the roots, transitively; the framework's own are left out.
    private static Dictionary<string, string> Reached(IEnumerable<MethodBase?> roots)
    {
        var found = new Dictionary<string, string>(StringComparer.Ordinal);
        var queue = new Queue<MethodBase>(roots.Where(r => r != null).Select(r => r!));
        var seen = new HashSet<string>(queue.Select(IlNames.Method), StringComparer.Ordinal);
        while (queue.Count > 0)
        {
            var m = queue.Dequeue();
            foreach (var callee in Called(m))
            {
                var name = IlNames.Method(callee);
                if (!seen.Add(name) || Framework(callee.Module.Assembly) || callee.GetMethodBody() == null) { continue; }
                found[name] = Fingerprint.Method(callee);
                queue.Enqueue(callee);
            }
        }
        return found;
    }

    private static IEnumerable<MethodBase> Called(MethodBase m)
    {
        var il = m.GetMethodBody()?.GetILAsByteArray();
        if (il == null) { yield break; }
        var typeArgs = m.DeclaringType != null && m.DeclaringType.IsGenericType ? m.DeclaringType.GetGenericArguments() : null;
        var methodArgs = m.IsGenericMethod ? m.GetGenericArguments() : null;
        foreach (var ins in IlReader.Read(il))
        {
            if (ins.OpCode.OperandType != OperandType.InlineMethod) { continue; }
            MethodBase? callee;
            try { callee = m.Module.ResolveMethod(ins.Token, typeArgs, methodArgs); }
            catch (Exception) { continue; }
            if (callee != null) { yield return callee; }
        }
    }

    private static bool Framework(Assembly a)
    {
        var name = a.GetName().Name ?? "";
        return name == "mscorlib" || name == "netstandard" || name == "System" || name.StartsWith("System.", StringComparison.Ordinal)
            || name.StartsWith("Microsoft.", StringComparison.Ordinal) || name == "UnityEngine" || name.StartsWith("UnityEngine.", StringComparison.Ordinal);
    }

    // DeserializePayload as a straight run of "this.field = reader.Read...(constants)"; null otherwise.
    private static IReadOnlyList<ReadStep>? Layout(MethodInfo? deserialize)
    {
        var il = deserialize?.GetMethodBody()?.GetILAsByteArray();
        if (deserialize == null || il == null) { return null; }
        var code = IlReader.Read(il).Where(i => i.OpCode != OpCodes.Nop).ToList();
        var typeArgs = deserialize.DeclaringType != null && deserialize.DeclaringType.IsGenericType ? deserialize.DeclaringType.GetGenericArguments() : null;
        var steps = new List<ReadStep>();
        var at = 0;
        bool Is(OpCode op) => at < code.Count && code[at].OpCode == op;
        while (at < code.Count)
        {
            if (Is(OpCodes.Ret)) { return at == code.Count - 1 ? steps : null; }
            if (!Is(OpCodes.Ldarg_0)) { return null; }
            at++;
            if (Constant(deserialize.Module, code[at]) is { } literal)
            {
                at++;
                if (!Is(OpCodes.Stfld) || Resolve(deserialize, code[at], typeArgs) is not FieldInfo set) { return null; }
                at++;
                steps.Add(new ReadStep("= " + literal, set.Name, IlNames.Type(set.FieldType), Array.Empty<long>()));
                continue;
            }
            if (!Is(OpCodes.Ldarg_1)) { return null; }
            at++;
            if (Is(OpCodes.Ldind_Ref) || Is(OpCodes.Ldobj)) { at++; }
            var args = new List<long>();
            while (at < code.Count)
            {
                if (code[at].IntConstant is { } c) { args.Add(c); }
                else if (code[at].OpCode == OpCodes.Ldc_I8) { args.Add(code[at].Integer); }
                else { break; }
                at++;
            }
            if (!Is(OpCodes.Call) && !Is(OpCodes.Callvirt)) { return null; }
            if (Resolve(deserialize, code[at], typeArgs) is not MethodBase reader) { return null; }
            at++;
            // A conversion of what was read: static methods of one argument, applied in turn.
            var then = new List<string>();
            while (Is(OpCodes.Call) && Resolve(deserialize, code[at], typeArgs) is MethodBase conversion && conversion.IsStatic
                && conversion.GetParameters().Length == 1)
            {
                then.Add(IlNames.Method(conversion));
                at++;
            }
            if (!Is(OpCodes.Stfld) || Resolve(deserialize, code[at], typeArgs) is not FieldInfo field) { return null; }
            at++;
            steps.Add(new ReadStep(IlNames.Method(reader), field.Name, IlNames.Type(field.FieldType), args, then, ReaderPrintOf(reader)));
        }
        return null;
    }

    // A reader method with every game method it reaches; a framework method or an interface
    // method counts by its signature (the wrappers behind the interface are in the wire print).
    public static string ReaderPrintOf(MethodBase reader)
    {
        var lines = new List<string> { Framework(reader.Module.Assembly) ? IlNames.Method(reader) : Fingerprint.Method(reader) };
        lines.AddRange(Reached(new MethodBase?[] { reader }).OrderBy(kv => kv.Key, StringComparer.Ordinal).Select(kv => kv.Key + " " + kv.Value));
        return Fingerprint.Hash(lines);
    }

    /// <summary>
    /// A reader method in a game build by the canonical name a read step records (an interface
    /// method of the network reader, or a static extension); null when the build has none.
    /// </summary>
    public static MethodBase? FindReader(Assembly natives, string canonical)
    {
        var sep = canonical.IndexOf("::", StringComparison.Ordinal);
        if (sep <= 0) { return null; }
        var type = natives.GetType(canonical.Substring(0, sep), throwOnError: false);
        return type?.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly)
            .FirstOrDefault(m => IlNames.Method(m) == canonical);
    }

    /// <summary>
    /// The bytes the game's writer writes for the default value a plain read returns (0, false,
    /// an empty string), for a field a recording does not have.
    /// </summary>
    public static byte[] DefaultBytes(Assembly natives, ReadStep step)
    {
        if (FindReader(natives, step.Reader) is not MethodInfo reader) { throw new InvalidOperationException($"this game has no {step.Reader}"); }
        var value = reader.ReturnType == typeof(string) ? "" : reader.ReturnType.IsValueType ? Activator.CreateInstance(reader.ReturnType) : null;
        var writerType = natives.GetType(WriterWrapper, throwOnError: false) ?? throw new InvalidOperationException($"this game has no {WriterWrapper}");
        var write = writerType.GetMethod("Write", new[] { reader.ReturnType }) ?? throw new InvalidOperationException($"the game's writer cannot write {reader.ReturnType.Name}");
        var writer = Activator.CreateInstance(writerType, nonPublic: true) ?? throw new InvalidOperationException("the game's writer could not be made");
        write.Invoke(writer, new[] { value });
        if (writerType.GetProperty("BaseWriter", Instance)?.GetValue(writer) is not System.IO.BinaryWriter binary || binary.BaseStream is not System.IO.MemoryStream stream)
        {
            throw new InvalidOperationException("the game's writer does not write to memory");
        }
        binary.Flush();
        return stream.ToArray();
    }

    private static MemberInfo? Resolve(MethodBase m, IlInstruction ins, Type[]? typeArgs)
    {
        try { return m.Module.ResolveMember(ins.Token, typeArgs, null); }
        catch (Exception) { return null; }
    }

    // A constant pushed for a field: a number, a string or null, as text.
    private static string? Constant(Module module, IlInstruction ins)
    {
        var inv = CultureInfo.InvariantCulture;
        if (ins.IntConstant is { } i) { return i.ToString(inv); }
        if (ins.OpCode == OpCodes.Ldc_I8) { return ins.Integer.ToString(inv); }
        if (ins.OpCode == OpCodes.Ldc_R4 || ins.OpCode == OpCodes.Ldc_R8) { return ins.Real.ToString("R", inv); }
        if (ins.OpCode == OpCodes.Ldnull) { return "null"; }
        if (ins.OpCode == OpCodes.Ldstr)
        {
            try { return "\"" + module.ResolveString(ins.Token) + "\""; }
            catch (Exception) { return null; }
        }
        return null;
    }
}
