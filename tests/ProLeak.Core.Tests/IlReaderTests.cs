using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using ProLeak.Core.Reflection;
using Xunit;

namespace ProLeak.Core.Tests;

public class IlReaderTests
{
    // Shapes the reader meets in the game's code: a dictionary filled in place, small and large
    // integer constants, a branch and a switch.
    private static double Sample(string key, int n)
    {
        var weights = new Dictionary<string, float> { ["warg_unit_id"] = 0.25f, ["yozora_unit_id"] = 0.55f };
        var big = n > 2000 ? 88 : 3;
        switch (n)
        {
            case 1: big += 1; break;
            case 2: big += 2; break;
            case 3: big += 4; break;
            case 4: big += 8; break;
        }
        return weights.TryGetValue(key, out var w) ? w * big : 1.0;
    }

    private static IReadOnlyList<IlInstruction> Decode(string name)
    {
        var m = typeof(IlReaderTests).GetMethod(name, BindingFlags.NonPublic | BindingFlags.Static)!;
        return IlReader.Read(m.GetMethodBody()!.GetILAsByteArray()!);
    }

    [Fact]
    public void AFilledDictionaryReadsAsStringFloatAddRuns()
    {
        var il = Decode(nameof(Sample));
        var module = typeof(IlReaderTests).Module;
        var adds = new List<(string, double)>();
        for (var i = 2; i < il.Count; i++)
        {
            if (il[i].OpCode == OpCodes.Callvirt && module.ResolveMethod(il[i].Token)!.Name == "set_Item"
                && il[i - 2].OpCode == OpCodes.Ldstr && il[i - 1].OpCode == OpCodes.Ldc_R4)
            {
                adds.Add((module.ResolveString(il[i - 2].Token), Math.Round(il[i - 1].Real, 4)));
            }
        }
        Assert.Equal(new[] { ("warg_unit_id", 0.25), ("yozora_unit_id", 0.55) }, adds);
    }

    [Fact]
    public void IntegerConstantsReadInEveryForm()
    {
        var constants = Decode(nameof(Sample)).Select(i => i.IntConstant).Where(c => c != null).Select(c => c!.Value).ToList();
        Assert.Contains(2000, constants);                                                    // ldc.i4
        Assert.Contains(88, constants);                                                      // ldc.i4.s
        Assert.Contains(3, constants);                                                       // ldc.i4.3
    }

    [Fact]
    public void EveryByteBelongsToOneInstruction()
    {
        var bytes = typeof(IlReaderTests).GetMethod(nameof(Sample), BindingFlags.NonPublic | BindingFlags.Static)!.GetMethodBody()!.GetILAsByteArray()!;
        var il = IlReader.Read(bytes);
        Assert.Equal(0, il[0].Offset);
        for (var i = 1; i < il.Count; i++) { Assert.True(il[i].Offset > il[i - 1].Offset); }
        Assert.Contains(il, i => i.OpCode == OpCodes.Switch);
        Assert.Equal(OpCodes.Ret, il[il.Count - 1].OpCode);
    }

    [Fact]
    public void ACutBodyIsRefused()
    {
        var bytes = typeof(IlReaderTests).GetMethod(nameof(Sample), BindingFlags.NonPublic | BindingFlags.Static)!.GetMethodBody()!.GetILAsByteArray()!;
        var ldstr = IlReader.Read(bytes).First(i => i.OpCode == OpCodes.Ldstr);
        var cut = bytes.Take(ldstr.Offset + 3).ToArray();                                   // inside its token
        Assert.Throws<FormatException>(() => IlReader.Read(cut));
        Assert.Throws<FormatException>(() => IlReader.Read(new byte[] { 0xFE, 0xFF }));        // no such opcode
    }
}
