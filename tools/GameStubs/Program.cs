using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using Mono.Collections.Generic;

// The game surface ProLeak.Game compiles against, as IL declarations without method bodies.
//
//   write <game assemblies dir> <game Managed dir> <stubs dir> <consumer.dll>...
//     Keeps, from each game assembly, only the types and members the consumers reference (plus what
//     the compiler needs to bind them: declaring and base types, interfaces, the virtual members a
//     consumer may override, value type fields, enum values and constants), and writes it to
//     <stubs dir>/<assembly>.il. Every other assembly (the runtime's) resolves from the Managed dir.
//   build <stubs dir> <out dir>
//     Assembles each <stubs dir>/<assembly>.il into <out dir>/<assembly>.dll.
var tools = System.Reflection.CustomAttributeExtensions
    .GetCustomAttributes<System.Reflection.AssemblyMetadataAttribute>(typeof(Program).Assembly)
    .ToDictionary(a => a.Key, a => a.Value!);
if (args.Length >= 5 && args[0] == "write")
{
    return Stubs.Write(args[1], args[2], args[3], args[4..], tools["ildasm"]);
}
if (args.Length == 3 && args[0] == "build")
{
    return Stubs.Build(args[1], args[2], tools["ilasm"]);
}
Console.Error.WriteLine("usage: GameStubs write <game assemblies dir> <game Managed dir> <stubs dir> <consumer.dll>...");
Console.Error.WriteLine("       GameStubs build <stubs dir> <out dir>");
return 2;

sealed class Stubs : IAssemblyResolver
{
    readonly Dictionary<string, AssemblyDefinition> game = new();
    readonly HashSet<IMemberDefinition> kept = new();
    readonly DefaultAssemblyResolver runtime = new();

    public AssemblyDefinition? Resolve(AssemblyNameReference name) =>
        game.TryGetValue(name.Name, out var a) ? a : runtime.Resolve(name);

    public AssemblyDefinition? Resolve(AssemblyNameReference name, ReaderParameters parameters) => Resolve(name);

    public void Dispose()
    {
        foreach (var a in game.Values)
        {
            a.Dispose();
        }
        runtime.Dispose();
    }

    public static int Write(string assembliesDir, string managedDir, string stubsDir, string[] consumers, string ildasm)
    {
        using var stubs = new Stubs();
        foreach (var d in stubs.runtime.GetSearchDirectories())
        {
            stubs.runtime.RemoveSearchDirectory(d);
        }
        stubs.runtime.AddSearchDirectory(managedDir);
        var read = new ReaderParameters { AssemblyResolver = stubs, ReadingMode = ReadingMode.Immediate };
        foreach (var path in Directory.GetFiles(assembliesDir, "*.dll").OrderBy(p => p, StringComparer.Ordinal))
        {
            var a = AssemblyDefinition.ReadAssembly(path, read);
            stubs.game[a.Name.Name] = a;
        }
        foreach (var path in consumers)
        {
            using var consumer = AssemblyDefinition.ReadAssembly(path, read);
            stubs.MarkConsumer(consumer.MainModule);
        }

        Directory.CreateDirectory(stubsDir);
        foreach (var old in Directory.GetFiles(stubsDir, "*.il"))
        {
            File.Delete(old);
        }
        var work = Directory.CreateTempSubdirectory("gamestubs");
        try
        {
            foreach (var a in stubs.game.Values)
            {
                stubs.Prune(a);
                var dll = Path.Combine(work.FullName, a.Name.Name + ".dll");
                a.Write(dll);
                var il = Path.Combine(work.FullName, a.Name.Name + ".il");
                Run(ildasm, "-utf8", "-caverbal", "-out=" + il, dll);
                File.WriteAllLines(Path.Combine(stubsDir, a.Name.Name + ".il"), Clean(File.ReadAllLines(il)));
                Console.WriteLine($"{a.Name.Name}: {a.Modules.SelectMany(m => m.GetTypes()).Count(t => t.Name != "<Module>")} types");
            }
        }
        finally
        {
            work.Delete(true);
        }
        return 0;
    }

    public static int Build(string stubsDir, string outDir, string ilasm)
    {
        Directory.CreateDirectory(outDir);
        var sources = Directory.GetFiles(stubsDir, "*.il").OrderBy(p => p, StringComparer.Ordinal).ToArray();
        if (sources.Length == 0)
        {
            Console.Error.WriteLine($"GameStubs: no .il files in {stubsDir}");
            return 1;
        }
        foreach (var il in sources)
        {
            var dll = Path.Combine(outDir, Path.GetFileNameWithoutExtension(il) + ".dll");
            Run(ilasm, "-dll", "-quiet", "-nologo", "-deterministic", "-output=" + dll, il);
        }
        Console.WriteLine($"GameStubs: built {sources.Length} assemblies into {outDir}");
        return 0;
    }

    static void Run(string tool, params string[] arguments)
    {
        var start = new ProcessStartInfo(tool) { RedirectStandardOutput = true, RedirectStandardError = true };
        foreach (var a in arguments)
        {
            start.ArgumentList.Add(a);
        }
        using var p = Process.Start(start)!;
        var stdout = p.StandardOutput.ReadToEndAsync();
        var stderr = p.StandardError.ReadToEnd();
        p.WaitForExit();
        if (p.ExitCode != 0)
        {
            throw new InvalidOperationException($"{Path.GetFileName(tool)} exited {p.ExitCode}: {stdout.Result}{stderr}");
        }
    }

    // ildasm's banner and section comments; the declarations stay as written.
    static IEnumerable<string> Clean(string[] lines) =>
        lines.Where(l => !l.TrimStart().StartsWith("//", StringComparison.Ordinal) && l.Trim().Length > 0)
             .Select(l => l.TrimEnd());

    bool IsGame(TypeReference t)
    {
        var scope = t.Scope switch
        {
            AssemblyNameReference a => a.Name,
            ModuleDefinition m => m.Assembly.Name.Name,
            _ => null,
        };
        return scope != null && game.ContainsKey(scope);
    }

    void MarkConsumer(ModuleDefinition consumer)
    {
        foreach (var t in consumer.GetTypeReferences())
        {
            MarkType(t);
        }
        foreach (var r in consumer.GetMemberReferences())
        {
            var declaring = r.DeclaringType?.GetElementType();
            if (declaring == null || !IsGame(declaring))
            {
                MarkType(r.DeclaringType);
                continue;
            }
            switch (r)
            {
                case MethodReference m:
                    MarkMethod(m.Resolve() ?? throw Unresolved(r));
                    break;
                case FieldReference f:
                    MarkField(f.Resolve() ?? throw Unresolved(r));
                    break;
            }
        }
        // A consumer type deriving from or implementing a game type may override any of its virtual members.
        foreach (var t in consumer.GetTypes())
        {
            for (var b = t.BaseType; b != null && IsGame(b.GetElementType()); )
            {
                var d = b.Resolve() ?? throw Unresolved(b);
                foreach (var m in d.Methods.Where(m => m.IsVirtual && !m.IsFinal && Visible(m)))
                {
                    MarkMethod(m);
                }
                b = d.BaseType;
            }
            foreach (var i in t.Interfaces.Select(i => i.InterfaceType).Where(i => IsGame(i.GetElementType())))
            {
                MarkInterface(i.Resolve() ?? throw Unresolved(i));
            }
        }
    }

    static Exception Unresolved(MemberReference r) =>
        new InvalidOperationException($"cannot resolve {r.FullName} in the stripped game assemblies");

    void MarkInterface(TypeDefinition i)
    {
        foreach (var m in i.Methods)
        {
            MarkMethod(m);
        }
        foreach (var inner in i.Interfaces)
        {
            if (IsGame(inner.InterfaceType.GetElementType()))
            {
                MarkInterface(inner.InterfaceType.Resolve() ?? throw Unresolved(inner.InterfaceType));
            }
        }
    }

    void MarkType(TypeReference? t)
    {
        switch (t)
        {
            case null:
            case GenericParameter:
                return;
            case GenericInstanceType g:
                MarkType(g.ElementType);
                foreach (var a in g.GenericArguments)
                {
                    MarkType(a);
                }
                return;
            case RequiredModifierType r:
                MarkType(r.ModifierType);
                MarkType(r.ElementType);
                return;
            case OptionalModifierType o:
                MarkType(o.ModifierType);
                MarkType(o.ElementType);
                return;
            case FunctionPointerType f:
                MarkType(f.ReturnType);
                foreach (var p in f.Parameters)
                {
                    MarkType(p.ParameterType);
                }
                return;
            case TypeSpecification s:
                MarkType(s.ElementType);
                return;
        }
        if (IsGame(t))
        {
            MarkTypeDefinition(t.Resolve() ?? throw Unresolved(t));
        }
    }

    void MarkTypeDefinition(TypeDefinition d)
    {
        if (!kept.Add(d))
        {
            return;
        }
        if (d.DeclaringType != null)
        {
            MarkTypeDefinition(d.DeclaringType);
        }
        MarkType(d.BaseType);
        foreach (var i in d.Interfaces)
        {
            MarkType(i.InterfaceType);
        }
        MarkGenericParameters(d.GenericParameters);
        // A delegate's Invoke signature decides which methods convert to it.
        if (d.BaseType?.FullName == "System.MulticastDelegate")
        {
            foreach (var m in d.Methods)
            {
                MarkMethod(m);
            }
        }
        foreach (var f in d.Fields)
        {
            // Enum values and constants are copied into the caller; value type fields decide definite assignment.
            if (d.IsEnum || (Visible(f) && (f.IsLiteral || (d.IsValueType && !f.IsStatic))))
            {
                MarkField(f);
            }
        }
    }

    void MarkGenericParameters(Collection<GenericParameter> parameters)
    {
        foreach (var p in parameters)
        {
            foreach (var c in p.Constraints)
            {
                MarkType(c);
            }
        }
    }

    void MarkMethod(MethodDefinition m)
    {
        if (!kept.Add(m))
        {
            return;
        }
        MarkTypeDefinition(m.DeclaringType);
        MarkType(m.ReturnType);
        foreach (var p in m.Parameters)
        {
            MarkType(p.ParameterType);
        }
        MarkGenericParameters(m.GenericParameters);
        if (m.IsGetter || m.IsSetter)
        {
            foreach (var p in m.DeclaringType.Properties.Where(p => p.GetMethod == m || p.SetMethod == m))
            {
                kept.Add(p);
                MarkType(p.PropertyType);
                if (p.GetMethod != null && Visible(p.GetMethod)) { MarkMethod(p.GetMethod); }
                if (p.SetMethod != null && Visible(p.SetMethod)) { MarkMethod(p.SetMethod); }
            }
        }
        if (m.IsAddOn || m.IsRemoveOn)
        {
            foreach (var e in m.DeclaringType.Events.Where(e => e.AddMethod == m || e.RemoveMethod == m))
            {
                kept.Add(e);
                MarkType(e.EventType);
                if (e.AddMethod != null) { MarkMethod(e.AddMethod); }
                if (e.RemoveMethod != null) { MarkMethod(e.RemoveMethod); }
            }
        }
    }

    // What another assembly can name: ProLeak never binds to private or internal game members.
    static bool Visible(MethodDefinition m) => m.IsPublic || m.IsFamily || m.IsFamilyOrAssembly;

    static bool Visible(FieldDefinition f) => f.IsPublic || f.IsFamily || f.IsFamilyOrAssembly;

    void MarkField(FieldDefinition f)
    {
        if (!kept.Add(f))
        {
            return;
        }
        MarkTypeDefinition(f.DeclaringType);
        MarkType(f.FieldType);
    }

    void Prune(AssemblyDefinition a)
    {
        // Attributes and overrides are filtered before any type goes, while their references still resolve.
        foreach (var t in a.Modules.SelectMany(m => m.GetTypes()).Where(kept.Contains))
        {
            foreach (var p in AttributeProviders(t))
            {
                FilterAttributes(p.CustomAttributes);
            }
            foreach (var m in t.Methods)
            {
                for (var i = m.Overrides.Count - 1; i >= 0; i--)
                {
                    var o = m.Overrides[i];
                    if (IsGame(o.DeclaringType.GetElementType()) && !kept.Contains(o.Resolve()))
                    {
                        m.Overrides.RemoveAt(i);
                    }
                }
            }
        }
        FilterAttributes(a.CustomAttributes);
        a.SecurityDeclarations.Clear();
        foreach (var module in a.Modules)
        {
            module.Resources.Clear();
            FilterAttributes(module.CustomAttributes);
            PruneTypes(module.Types, keepModuleType: true);
            for (var i = module.ExportedTypes.Count - 1; i >= 0; i--)
            {
                var target = module.ExportedTypes[i].Resolve();
                if (target == null || !kept.Contains(target))
                {
                    module.ExportedTypes.RemoveAt(i);
                }
            }
        }
    }

    static IEnumerable<ICustomAttributeProvider> AttributeProviders(TypeDefinition t)
    {
        yield return t;
        foreach (var p in t.GenericParameters) { yield return p; }
        foreach (var f in t.Fields) { yield return f; }
        foreach (var p in t.Properties) { yield return p; }
        foreach (var e in t.Events) { yield return e; }
        foreach (var m in t.Methods)
        {
            yield return m;
            yield return m.MethodReturnType;
            foreach (var p in m.Parameters) { yield return p; }
            foreach (var p in m.GenericParameters) { yield return p; }
        }
    }

    void PruneTypes(Collection<TypeDefinition> types, bool keepModuleType = false)
    {
        for (var i = types.Count - 1; i >= 0; i--)
        {
            var t = types[i];
            if (keepModuleType && t.Name == "<Module>")
            {
                t.Methods.Clear();
                t.Fields.Clear();
                continue;
            }
            if (!kept.Contains(t))
            {
                types.RemoveAt(i);
                continue;
            }
            PruneType(t);
        }
    }

    void PruneType(TypeDefinition t)
    {
        t.SecurityDeclarations.Clear();
        Remove(t.Methods);
        Remove(t.Fields);
        Remove(t.Properties);
        Remove(t.Events);
        foreach (var p in t.Properties)
        {
            if (p.GetMethod != null && !kept.Contains(p.GetMethod)) { p.GetMethod = null; }
            if (p.SetMethod != null && !kept.Contains(p.SetMethod)) { p.SetMethod = null; }
        }
        foreach (var m in t.Methods)
        {
            m.SecurityDeclarations.Clear();
            if (m.HasBody)
            {
                var body = new MethodBody(m);
                body.GetILProcessor().Emit(OpCodes.Ldnull);
                body.GetILProcessor().Emit(OpCodes.Throw);
                m.Body = body;
            }
        }
        PruneTypes(t.NestedTypes);
    }

    void Remove<T>(Collection<T> members) where T : IMemberDefinition
    {
        for (var i = members.Count - 1; i >= 0; i--)
        {
            if (!kept.Contains(members[i]))
            {
                members.RemoveAt(i);
            }
        }
    }

    // The attributes that change what the compiler binds, emits or warns about.
    static readonly HashSet<string> Binding = new()
    {
        "System.AttributeUsageAttribute", "System.FlagsAttribute", "System.ObsoleteAttribute",
        "System.ParamArrayAttribute", "System.Diagnostics.ConditionalAttribute",
        "System.Reflection.DefaultMemberAttribute",
        "System.Runtime.InteropServices.DefaultParameterValueAttribute",
        "System.Runtime.InteropServices.OptionalAttribute",
    };

    static bool Binds(TypeReference attribute) =>
        Binding.Contains(attribute.FullName)
        || attribute.Namespace == "System.Diagnostics.CodeAnalysis"
        || (attribute.Namespace == "System.Runtime.CompilerServices" && attribute.Name != "InternalsVisibleToAttribute");

    void FilterAttributes(Collection<CustomAttribute> attributes)
    {
        for (var i = attributes.Count - 1; i >= 0; i--)
        {
            var a = attributes[i];
            var types = new List<TypeReference> { a.AttributeType };
            types.AddRange(a.ConstructorArguments.SelectMany(ArgumentTypes));
            types.AddRange(a.Fields.Concat(a.Properties).SelectMany(n => ArgumentTypes(n.Argument)));
            if (IsGame(a.AttributeType) || !Binds(a.AttributeType) || types.Any(t => IsGame(t.GetElementType())))
            {
                attributes.RemoveAt(i);
            }
        }
    }

    static IEnumerable<TypeReference> ArgumentTypes(CustomAttributeArgument a)
    {
        yield return a.Type;
        if (a.Value is TypeReference t)
        {
            yield return t;
        }
        if (a.Value is CustomAttributeArgument inner)
        {
            foreach (var x in ArgumentTypes(inner))
            {
                yield return x;
            }
        }
        if (a.Value is CustomAttributeArgument[] items)
        {
            foreach (var x in items.SelectMany(ArgumentTypes))
            {
                yield return x;
            }
        }
    }
}
