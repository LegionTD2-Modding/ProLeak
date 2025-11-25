using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Reflection.Emit;
using HarmonyLib;
using ProLeak.Game.LocalServer;
using Xunit;

namespace ProLeak.Game.Tests;

public class LoopbackPatchTests
{
    private static readonly System.Reflection.FieldInfo Any = typeof(IPAddress).GetField(nameof(IPAddress.Any))!;
    private static readonly System.Reflection.FieldInfo Loopback = typeof(IPAddress).GetField(nameof(IPAddress.Loopback))!;

    [Fact]
    public void TheListenerAddressBecomesLoopback()
    {
        var code = new List<CodeInstruction>
        {
            new(OpCodes.Ldstr, "#### Server boot ####"),
            new(OpCodes.Ldsfld, Any),
            new(OpCodes.Ldc_I4, 47700),
        };
        var rewritten = LoopbackPatch.Rewrite(code, out var replaced);
        Assert.Equal(1, replaced);
        Assert.Equal(3, rewritten.Count);
        Assert.True(rewritten[1].LoadsField(Loopback));
        Assert.DoesNotContain(rewritten, i => i.LoadsField(Any));
        Assert.Equal("#### Server boot ####", rewritten[0].operand);
    }

    [Fact]
    public void CodeWithoutTheAddressIsLeftAsItIsAndSaysSo()
    {
        var code = new List<CodeInstruction> { new(OpCodes.Ldc_I4, 47700), new(OpCodes.Ret) };
        var rewritten = LoopbackPatch.Rewrite(code, out var replaced);
        Assert.Equal(0, replaced);
        Assert.Equal(code.Select(i => i.opcode), rewritten.Select(i => i.opcode));
    }
}
