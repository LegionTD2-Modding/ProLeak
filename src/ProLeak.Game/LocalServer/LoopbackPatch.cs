using System.Collections.Generic;
using System.Net;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;

namespace ProLeak.Game.LocalServer;

/// <summary>
/// DarkRift 1's server listens on every address (<c>IPAddress.Any</c>). The local server is for
/// this machine only, so the address its bootstrap loads becomes <c>IPAddress.Loopback</c>.
/// </summary>
internal static class LoopbackPatch
{
    private const string Bootstrap = "DarkRift1.DarkRiftServer:FinishBootstrapping";
    private static readonly FieldInfo Any = typeof(IPAddress).GetField(nameof(IPAddress.Any))!;
    private static readonly FieldInfo Loopback = typeof(IPAddress).GetField(nameof(IPAddress.Loopback))!;
    private static int _replaced;
    private static bool? _installed;

    /// <summary>Once per process: true when the server's bootstrap now listens on loopback.</summary>
    public static bool Install(Harmony harmony)
    {
        if (_installed is { } done) { return done; }
        var method = AccessTools.Method(Bootstrap);
        if (method == null)
        {
            _installed = false;
            return false;
        }
        harmony.Patch(method, transpiler: new HarmonyMethod(typeof(LoopbackPatch), nameof(Transpiler)));
        if (_replaced != 1)
        {
            harmony.Unpatch(method, HarmonyPatchType.Transpiler, harmony.Id);
        }
        _installed = _replaced == 1;
        return _installed.Value;
    }

    private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> code) => Rewrite(code, out _replaced);

    /// <summary>The code with every load of <c>IPAddress.Any</c> loading <c>IPAddress.Loopback</c>.</summary>
    internal static List<CodeInstruction> Rewrite(IEnumerable<CodeInstruction> code, out int replaced)
    {
        replaced = 0;
        var result = new List<CodeInstruction>();
        foreach (var i in code)
        {
            if (i.LoadsField(Any))
            {
                result.Add(new CodeInstruction(OpCodes.Ldsfld, Loopback) { labels = i.labels, blocks = i.blocks });
                replaced++;
            }
            else
            {
                result.Add(i);
            }
        }
        return result;
    }
}
