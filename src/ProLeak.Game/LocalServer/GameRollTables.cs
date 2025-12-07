using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using ProLeak.Core.Reflection;
using ProLeak.Server;

namespace ProLeak.Game.LocalServer;

/// <summary>
/// Reads the Mastermind draw's tables from the game's own code, where they live as method locals
/// rather than data: the pick weights (<c>PickRoll</c>), the role weights
/// (<c>PickWeightedRandomUnit</c>) and the skip rules (the draw's constructor). A local server
/// reads them once when it is made and keeps them for its session.
/// </summary>
internal static class GameRollTables
{
    /// <summary>The game's draw class.</summary>
    public const string BuilderType = "aag.Natives.Lib.Misc.MastermindBuilderV2";
    private const BindingFlags Declared = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
    private const string UnitSuffix = "_unit_id";

    /// <summary>
    /// The tables of the draw class, each table that cannot be read left empty and named in
    /// <paramref name="problems"/>. <paramref name="variantName"/> names a playstyle by its index.
    /// </summary>
    public static RollTables Read(Type builder, Func<int, string?> variantName, List<string> problems)
    {
        var module = builder.Module;
        string Str(int token) => module.ResolveString(token);
        string Member(int token)
        {
            try { return module.ResolveMember(token)?.Name ?? ""; }
            catch (Exception e) when (e is ArgumentException || e is TypeLoadException || e is System.IO.FileNotFoundException || e is BadImageFormatException)
            {
                return "";
            }
        }
        IReadOnlyList<IlInstruction>? Body(MethodBase? m, string what)
        {
            var bytes = m?.GetMethodBody()?.GetILAsByteArray();
            if (bytes == null)
            {
                problems.Add($"{what}: not found");
                return null;
            }
            try { return IlReader.Read(bytes); }
            catch (FormatException e)
            {
                problems.Add($"{what}: {e.Message}");
                return null;
            }
        }
        MethodBase? Largest(IEnumerable<MethodBase> ms) => ms.OrderByDescending(m => m.GetParameters().Length).FirstOrDefault();

        var pick = Body(Largest(builder.GetMethods(Declared).Where(m => m.Name == "PickRoll")), "pick weights");
        var role = Body(Largest(builder.GetMethods(Declared).Where(m => m.Name == "PickWeightedRandomUnit")), "role weights");
        var ctor = Body(Largest(builder.GetConstructors(Declared)), "skip rules");
        IReadOnlyDictionary<string, double> Table(IReadOnlyList<IlInstruction>? il, string what)
        {
            var table = il == null ? new Dictionary<string, double>() : Weights(il, Str, Member);
            if (il != null && table.Count == 0) { problems.Add($"{what}: no table in the method"); }
            return table;
        }
        var skips = ctor == null ? new List<RollSkipRule>() : SkipRules(ctor, Str, Member, variantName, problems);
        if (ctor != null && skips.Count == 0) { problems.Add("skip rules: none in the constructor"); }
        return new RollTables(Table(pick, "pick weights"), Table(role, "role weights"), skips);
    }

    /// <summary>A dictionary filled in place: each <c>ldstr</c>, float constant, <c>Add</c>.</summary>
    public static IReadOnlyDictionary<string, double> Weights(IReadOnlyList<IlInstruction> il, Func<int, string> str, Func<int, string> member)
    {
        var table = new Dictionary<string, double>(StringComparer.Ordinal);
        for (var i = 2; i < il.Count; i++)
        {
            if (IsCall(il[i]) && member(il[i].Token) == "Add" && il[i - 2].OpCode == OpCodes.Ldstr
                && (il[i - 1].OpCode == OpCodes.Ldc_R4 || il[i - 1].OpCode == OpCodes.Ldc_R8))
            {
                table[str(il[i - 2].Token)] = Math.Round(il[i - 1].Real, 6);
            }
        }
        return table;
    }

    /// <summary>
    /// Each <c>Rng.Proc(percent)</c> that adds fighters to the draw's skipped set, with the
    /// conditions read before it: the map (<c>CurrentMap == "..."</c>), the Elo
    /// (<c>GameElo &lt; n</c>) and the playstyle (<c>ChosenVariant == n</c>). The fighters are
    /// the unit ids added after the roll, or the string array a loop walks.
    /// </summary>
    public static List<RollSkipRule> SkipRules(IReadOnlyList<IlInstruction> il, Func<int, string> str, Func<int, string> member,
        Func<int, string?> variantName, List<string> problems)
    {
        var rules = new List<RollSkipRule>();
        string? map = null;
        int? eloBelow = null;
        string? variant = null;
        int? percent = null;
        var units = new List<string>();
        var array = new List<string>();
        var inArray = false;
        for (var i = 0; i < il.Count; i++)
        {
            var op = il[i].OpCode;
            if (op == OpCodes.Newarr)
            {
                inArray = true;
                array = new List<string>();
                continue;
            }
            if (inArray && op == OpCodes.Ldstr) { array.Add(str(il[i].Token)); }
            if (inArray && (op == OpCodes.Stloc || op == OpCodes.Stloc_S || (op.Value >= OpCodes.Stloc_0.Value && op.Value <= OpCodes.Stloc_3.Value)
                || op == OpCodes.Stfld))
            {
                inArray = false;
            }
            if (IsCall(il[i]) && member(il[i].Token) == "get_CurrentMap" && i + 2 < il.Count && il[i + 1].OpCode == OpCodes.Ldstr
                && IsCall(il[i + 2]) && member(il[i + 2].Token) == "op_Equality")
            {
                map = str(il[i + 1].Token);
            }
            if (op == OpCodes.Ldsfld && member(il[i].Token) == "GameElo" && i + 2 < il.Count && il[i + 1].IntConstant is { } elo)
            {
                var branch = il[i + 2].OpCode;
                if (branch == OpCodes.Bge || branch == OpCodes.Bge_S || branch == OpCodes.Bge_Un || branch == OpCodes.Bge_Un_S) { eloBelow = elo; }
                else { problems.Add($"skip rules: an Elo test at IL_{il[i].Offset:x4} of a shape ProLeak does not read ({branch.Name})"); }
            }
            if (op == OpCodes.Ldfld && member(il[i].Token) == "ChosenVariant" && i + 1 < il.Count && il[i + 1].IntConstant is { } v)
            {
                variant = variantName(v);
            }
            if (IsCall(il[i]) && member(il[i].Token) == "Proc" && i > 0 && il[i - 1].IntConstant is { } p)
            {
                percent = p;
                units = new List<string>();
            }
            if (percent != null && op == OpCodes.Ldstr && str(il[i].Token) is { } s && s.EndsWith(UnitSuffix, StringComparison.Ordinal))
            {
                units.Add(s);
            }
            if (percent != null && IsCall(il[i]) && member(il[i].Token) == "Add")
            {
                var skipped = units.Count > 0 ? units : array.Where(a => a.EndsWith(UnitSuffix, StringComparison.Ordinal)).ToList();
                if (skipped.Count > 0 && percent >= 0 && percent <= 100) { rules.Add(new RollSkipRule(skipped, percent.Value, map, eloBelow, variant)); }
                else { problems.Add($"skip rules: a roll at IL_{il[i].Offset:x4} without fighters or with chance {percent}"); }
                (map, eloBelow, variant, percent, units) = (null, null, null, null, new List<string>());
            }
        }
        return rules;
    }

    private static bool IsCall(IlInstruction i) => i.OpCode == OpCodes.Call || i.OpCode == OpCodes.Callvirt;
}
