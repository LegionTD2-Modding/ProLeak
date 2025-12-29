using System;
using System.Reflection;

namespace ProLeak.Core.Drift;

/// <summary>
/// A message class's tag and subject, read from its IL without making one (constructors touch game
/// state): constant getters, or the two constants a <c>SimpleNetworkMessage</c> subclass passes to
/// its base constructor.
/// </summary>
public static class MessageConstants
{
    private const BindingFlags Declared = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

    public static (int? Tag, int? Subject) Read(Type t)
    {
        var tag = Constant(t, "get_Tag");
        var subject = Constant(t, "get_Subject");
        return tag == null && subject == null ? BaseCtorArguments(t) : (tag, subject);
    }

    // Accepts the shapes a constant getter compiles to: one ldc.i4 form followed by ret.
    private static int? Constant(Type t, string getter)
    {
        var il = t.GetMethod(getter, Declared)?.GetMethodBody()?.GetILAsByteArray();
        if (il == null) { return null; }
        var c = Ldc(il, 0);
        return c != null && il.Length > c.Value.Next && il[c.Value.Next] == 0x2A ? c.Value.Value : null;   // ret
    }

    // ldarg.0, ldc.i4 <tag>, ldc.i4 <subject>, call (after any field initialisers).
    private static (int?, int?) BaseCtorArguments(Type t)
    {
        var il = t.GetConstructor(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, Type.EmptyTypes, null)?.GetMethodBody()?.GetILAsByteArray();
        if (il == null) { return (null, null); }
        for (var i = 0; i + 3 < il.Length; i++)
        {
            if (il[i] != 0x02) { continue; }                                     // ldarg.0
            var tag = Ldc(il, i + 1);
            var subject = tag == null ? null : Ldc(il, tag.Value.Next);
            if (subject != null && subject.Value.Next < il.Length && il[subject.Value.Next] == 0x28)   // call
            {
                return (tag!.Value.Value, subject.Value.Value);
            }
        }
        return (null, null);
    }

    private static (int Value, int Next)? Ldc(byte[] il, int at)
    {
        if (at >= il.Length) { return null; }
        var op = il[at];
        if (op >= 0x16 && op <= 0x1E) { return (op - 0x16, at + 1); }                                   // ldc.i4.0 .. ldc.i4.8
        if (op == 0x15) { return (-1, at + 1); }                                                         // ldc.i4.m1
        if (op == 0x1F && at + 1 < il.Length) { return (il[at + 1] < 0x80 ? il[at + 1] : il[at + 1] - 0x100, at + 2); } // ldc.i4.s
        if (op == 0x20 && at + 4 < il.Length) { return (BitConverter.ToInt32(il, at + 1), at + 5); }    // ldc.i4
        return null;
    }
}
