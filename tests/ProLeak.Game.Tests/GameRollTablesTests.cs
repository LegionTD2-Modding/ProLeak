using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using ProLeak.Core.Reflection;
using ProLeak.Game.LocalServer;
using ProLeak.Server;
using Xunit;

namespace ProLeak.Game.Tests;

public class GameRollTablesTests
{
    // A small assembler for the shapes the game's release build makes; tokens are indexes into
    // the strings and member names below.
    private sealed class Il
    {
        private readonly List<byte> _bytes = new();
        public readonly List<string> Strings = new() { "" };
        public readonly List<string> Members = new() { "" };

        public Il Op(OpCode op)
        {
            if (op.Size == 2) { _bytes.Add(0xFE); }
            _bytes.Add(BitConverter.GetBytes(op.Value)[0]);
            return this;
        }

        public Il Str(string s) => Op(OpCodes.Ldstr).Token(Strings, s);
        public Il Call(string member) => Op(OpCodes.Call).Token(Members, member);
        public Il Field(OpCode op, string member) => Op(op).Token(Members, member);
        public Il I4(int v) => Op(OpCodes.Ldc_I4).Raw(BitConverter.GetBytes(v));
        public Il R4(float v) => Op(OpCodes.Ldc_R4).Raw(BitConverter.GetBytes(v));
        public Il Branch(OpCode op) => Op(op).Raw(op.OperandType == OperandType.ShortInlineBrTarget ? new byte[1] : new byte[4]);

        private Il Token(List<string> table, string value)
        {
            table.Add(value);
            return Raw(BitConverter.GetBytes(table.Count - 1));
        }

        private Il Raw(byte[] bytes)
        {
            _bytes.AddRange(bytes);
            return this;
        }

        public IReadOnlyList<IlInstruction> Read() => IlReader.Read(_bytes.ToArray());
    }

    private static Il Weights() => new Il()
        .Op(OpCodes.Dup).Str("warg_unit_id").R4(0.25f).Call("Add")
        .Op(OpCodes.Dup).Str("proton_unit_id").R4(0.1f).Call("Add")
        .Op(OpCodes.Ret);

    // As the game's constructor: Fiesta on 2v2 (50%), the classic map's array loop (75%), Elo under 2000 (88%).
    private static Il Skips(OpCode eloBranch) => new Il()
        .Field(OpCodes.Ldfld, "ChosenVariant").Op(OpCodes.Ldc_I4_7).Branch(OpCodes.Bne_Un_S)
        .Call("get_CurrentMap").Str("legiontd2_2v2").Call("op_Equality").Branch(OpCodes.Brfalse_S)
        .Str("Fiesta --> 50% chance").Call("LogVerbose")
        .I4(50).Call("Proc").Branch(OpCodes.Brfalse_S)
        .Field(OpCodes.Ldfld, "ForcedSkipTypes").Str("seedling_unit_id").Call("Add").Op(OpCodes.Pop)
        .Call("get_CurrentMap").Str("legiontd2").Call("op_Equality").Branch(OpCodes.Brfalse_S)
        .Op(OpCodes.Ldc_I4_3).Field(OpCodes.Newarr, "String")
        .Op(OpCodes.Dup).Op(OpCodes.Ldc_I4_0).Str("seedling_unit_id").Op(OpCodes.Stelem_Ref)
        .Op(OpCodes.Dup).Op(OpCodes.Ldc_I4_1).Str("eggsack_unit_id").Op(OpCodes.Stelem_Ref)
        .Op(OpCodes.Stloc_0)
        .Op(OpCodes.Ldloc_0).Op(OpCodes.Ldelem_Ref).Op(OpCodes.Stloc_2)
        .I4(75).Call("Proc").Branch(OpCodes.Brfalse_S)
        .Str("Proc for ").Op(OpCodes.Ldloc_2).Call("Add").Op(OpCodes.Pop)
        .Field(OpCodes.Ldsfld, "GameElo").I4(2000).Branch(eloBranch)
        .I4(88).Call("Proc").Branch(OpCodes.Brfalse_S)
        .Str("crab_warlock_unit_id").Call("Add").Op(OpCodes.Pop)
        .Op(OpCodes.Ret);

    private static string? Variant(int i) => i == 7 ? "Fiesta" : null;

    [Fact]
    public void AFilledDictionaryIsAWeightTable()
    {
        var il = Weights();
        var table = GameRollTables.Weights(il.Read(), t => il.Strings[t], t => il.Members[t]);
        Assert.Equal(new Dictionary<string, double> { ["warg_unit_id"] = 0.25, ["proton_unit_id"] = 0.1 }, table);
    }

    [Fact]
    public void EachRollIsASkipRuleWithItsConditions()
    {
        var il = Skips(OpCodes.Bge_S);
        var problems = new List<string>();
        var rules = GameRollTables.SkipRules(il.Read(), t => il.Strings[t], t => il.Members[t], Variant, problems);
        Assert.Empty(problems);
        Assert.Equal(3, rules.Count);
        string Row(RollSkipRule r) => $"{string.Join("+", r.Units)} {r.Percent} map={r.Map} elo<{r.EloBelow} variant={r.Variant}";
        Assert.Equal(new[]
        {
            "seedling_unit_id 50 map=legiontd2_2v2 elo< variant=Fiesta",
            "seedling_unit_id+eggsack_unit_id 75 map=legiontd2 elo< variant=",
            "crab_warlock_unit_id 88 map= elo<2000 variant=",
        }, rules.Select(Row));
    }

    [Fact]
    public void AnEloTestOfAnotherShapeIsAProblem()
    {
        var il = Skips(OpCodes.Blt_S);
        var problems = new List<string>();
        var rules = GameRollTables.SkipRules(il.Read(), t => il.Strings[t], t => il.Members[t], Variant, problems);
        Assert.Contains(problems, p => p.Contains("Elo test"));
        Assert.Null(rules[2].EloBelow);
    }
}
