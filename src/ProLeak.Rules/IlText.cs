using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace ProLeak.Rules;

/// <summary>
/// A method's IL as text lines that a rebuild of the same source writes the same: member
/// references by name, branch targets as instruction indices, constants in invariant culture,
/// and the numbers the compiler puts in the names of lambdas, iterators and closures left out.
/// </summary>
public static class IlText
{
    private static readonly Regex Generated = new(@"<([^>]*)>([a-zA-Z]+)__[0-9_]+", RegexOptions.Compiled);
    private static readonly Regex LocalFunction = new(@"\|[0-9_]+", RegexOptions.Compiled);
    private static readonly Regex DisplayClass = new(@"<>c__DisplayClass[0-9_]+", RegexOptions.Compiled);
    private static readonly Regex Cached = new(@"<>9__[0-9_]+", RegexOptions.Compiled);

    /// <summary>A name with the compiler's ordinals taken out.</summary>
    public static string Normalize(string name)
    {
        var text = DisplayClass.Replace(name, "<>c__DisplayClass");
        text = Cached.Replace(text, "<>9__");
        text = Generated.Replace(text, "<$1>$2__");
        return LocalFunction.Replace(text, "|");
    }

    /// <summary>The method's signature line, then one line per instruction, its locals and its handlers.</summary>
    public static List<string> Lines(MethodDefinition m)
    {
        var lines = new List<string> { "method " + Normalize(m.FullName) };
        if (!m.HasBody) { return lines; }
        var body = m.Body;
        // A nop does nothing (debug builds are full of them): a branch to one counts as a branch
        // to the next instruction that does something.
        var index = new Dictionary<Instruction, int>();
        var kept = 0;
        for (var i = body.Instructions.Count - 1; i >= 0; i--)
        {
            if (body.Instructions[i].OpCode.Code != Code.Nop) { kept++; }
        }
        var next = kept;
        for (var i = body.Instructions.Count - 1; i >= 0; i--)
        {
            if (body.Instructions[i].OpCode.Code != Code.Nop) { next--; }
            index[body.Instructions[i]] = next;
        }
        string At(Instruction? ins) => ins != null && index.TryGetValue(ins, out var i) ? "@" + i.ToString(CultureInfo.InvariantCulture) : "@end";
        foreach (var ins in body.Instructions.Where(i => i.OpCode.Code != Code.Nop))
        {
            lines.Add(ins.OpCode.Name + Operand(ins.Operand, At));
        }
        lines.AddRange(body.Variables.Select(v => "local " + Normalize(v.VariableType.FullName)));
        lines.AddRange(body.ExceptionHandlers.Select(h => string.Join(" ", "handler", h.HandlerType.ToString(), At(h.TryStart), At(h.TryEnd),
            At(h.HandlerStart), At(h.HandlerEnd), h.FilterStart == null ? "" : At(h.FilterStart), h.CatchType == null ? "" : Normalize(h.CatchType.FullName))));
        return lines;
    }

    private static string Operand(object? operand, System.Func<Instruction?, string> at) => operand switch
    {
        null => "",
        Instruction target => " " + at(target),
        Instruction[] targets => " " + string.Join(",", targets.Select(at)),
        string s => " \"" + s + "\"",
        float f => " " + f.ToString("R", CultureInfo.InvariantCulture),
        double d => " " + d.ToString("R", CultureInfo.InvariantCulture),
        System.IFormattable n => " " + n.ToString(null, CultureInfo.InvariantCulture),
        MemberReference r => " " + Normalize(r.FullName),
        VariableDefinition v => " V" + v.Index.ToString(CultureInfo.InvariantCulture),
        ParameterDefinition p => " A" + p.Index.ToString(CultureInfo.InvariantCulture),
        CallSite c => " callsite " + Normalize(c.FullName),
        _ => " " + operand,
    };
}
