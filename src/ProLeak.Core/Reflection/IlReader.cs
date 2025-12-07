using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;

namespace ProLeak.Core.Reflection;

/// <summary>One decoded IL instruction: its opcode and operand.</summary>
public sealed class IlInstruction
{
    internal IlInstruction(int offset, OpCode opCode, long integer, double real, int[] targets)
    {
        Offset = offset;
        OpCode = opCode;
        Integer = integer;
        Real = real;
        Targets = targets;
    }

    public int Offset { get; }
    public OpCode OpCode { get; }
    /// <summary>An integer operand: a constant, a branch target, a local index or a metadata token.</summary>
    public long Integer { get; }
    /// <summary>A metadata token operand (string, method, field, type), as the module resolves it.</summary>
    public int Token => Convert.ToInt32(Integer);
    /// <summary>A floating-point operand (<c>ldc.r4</c>, <c>ldc.r8</c>).</summary>
    public double Real { get; }
    /// <summary>A switch's branch targets.</summary>
    public IReadOnlyList<int> Targets { get; }

    /// <summary>The value an <c>ldc.i4</c> form pushes, or null for any other instruction.</summary>
    public int? IntConstant
    {
        get
        {
            var v = OpCode.Value;
            if (v == OpCodes.Ldc_I4_M1.Value) { return -1; }
            if (v >= OpCodes.Ldc_I4_0.Value && v <= OpCodes.Ldc_I4_8.Value) { return v - OpCodes.Ldc_I4_0.Value; }
            if (v == OpCodes.Ldc_I4_S.Value || v == OpCodes.Ldc_I4.Value) { return Convert.ToInt32(Integer); }
            return null;
        }
    }
}

/// <summary>Decodes a method body's IL bytes into instructions.</summary>
public static class IlReader
{
    private const byte TwoBytePrefix = 0xFE;
    private static readonly Dictionary<short, OpCode> Codes = Table();

    private static Dictionary<short, OpCode> Table()
    {
        var codes = new Dictionary<short, OpCode>();
        foreach (var f in typeof(OpCodes).GetFields(BindingFlags.Public | BindingFlags.Static))
        {
            if (f.GetValue(null) is OpCode op) { codes[op.Value] = op; }
        }
        return codes;
    }

    /// <summary>The instructions in order. A body that ends inside an instruction or holds an unknown opcode is a FormatException.</summary>
    public static IReadOnlyList<IlInstruction> Read(byte[] il)
    {
        var list = new List<IlInstruction>();
        var at = 0;
        while (at < il.Length)
        {
            var start = at;
            short value = il[at++];
            if (value == TwoBytePrefix)
            {
                Need(il, at, 1);
                // Two-byte opcodes carry the prefix as their high byte (OpCode.Value is 0xFExx).
                value = BitConverter.ToInt16(new[] { il[at++], TwoBytePrefix }, 0);
            }
            if (!Codes.TryGetValue(value, out var op)) { throw new FormatException($"unknown opcode at IL_{start:x4}"); }
            long integer = 0;
            double real = 0;
            var targets = Array.Empty<int>();
            switch (op.OperandType)
            {
                case OperandType.InlineNone:
                    break;
                case OperandType.ShortInlineBrTarget:
                    Need(il, at, 1);
                    integer = at + 1 + Signed(il[at]);
                    at += 1;
                    break;
                case OperandType.ShortInlineI:
                    Need(il, at, 1);
                    integer = op.Value == OpCodes.Ldc_I4_S.Value ? Signed(il[at]) : il[at];
                    at += 1;
                    break;
                case OperandType.ShortInlineVar:
                    Need(il, at, 1);
                    integer = il[at];
                    at += 1;
                    break;
                case OperandType.InlineVar:
                    Need(il, at, 2);
                    integer = BitConverter.ToUInt16(il, at);
                    at += 2;
                    break;
                case OperandType.InlineBrTarget:
                    Need(il, at, 4);
                    integer = at + 4 + BitConverter.ToInt32(il, at);
                    at += 4;
                    break;
                case OperandType.ShortInlineR:
                    Need(il, at, 4);
                    real = BitConverter.ToSingle(il, at);
                    at += 4;
                    break;
                case OperandType.InlineR:
                    Need(il, at, 8);
                    real = BitConverter.ToDouble(il, at);
                    at += 8;
                    break;
                case OperandType.InlineI8:
                    Need(il, at, 8);
                    integer = BitConverter.ToInt64(il, at);
                    at += 8;
                    break;
                case OperandType.InlineSwitch:
                    Need(il, at, 4);
                    var count = BitConverter.ToInt32(il, at);
                    at += 4;
                    if (count < 0) { throw new FormatException($"a switch at IL_{start:x4} has a negative count"); }
                    Need(il, at, 4L * count);
                    var end = at + 4 * count;
                    targets = new int[count];
                    for (var i = 0; i < count; i++) { targets[i] = end + BitConverter.ToInt32(il, at + 4 * i); }
                    at = end;
                    break;
                default:
                    // Tokens and 32-bit constants (InlineI, InlineField, InlineMethod, InlineString, InlineSig, InlineTok, InlineType).
                    Need(il, at, 4);
                    integer = BitConverter.ToInt32(il, at);
                    at += 4;
                    break;
            }
            list.Add(new IlInstruction(start, op, integer, real, targets));
        }
        return list;
    }

    private static int Signed(byte b) => b > sbyte.MaxValue ? b - 256 : b;

    private static void Need(byte[] il, int at, long bytes)
    {
        if (at + bytes > il.Length) { throw new FormatException($"the body ends inside the instruction before byte {at}"); }
    }
}
