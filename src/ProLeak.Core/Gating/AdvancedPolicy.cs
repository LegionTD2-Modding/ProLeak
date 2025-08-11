using System;
using System.Linq;
using ProLeak.Core.Net;

namespace ProLeak.Core.Gating;

public sealed class AdvancedRefusedException : InvalidOperationException
{
    public AdvancedRefusedException(string reason) : base(reason) { }
}

/// <summary>What advanced.patch and advanced.type may touch, decided at each call and each invocation.</summary>
public static class AdvancedPolicy
{
    private static readonly string[] Infrastructure = { "ProLeak.", "HarmonyLib.", "BepInEx.", "Python.Runtime.", "MonoMod." };

    public static string? Refusal(string typeFullName, string? method, ServerKind kind, CosmeticTable cosmetics)
    {
        if (Infrastructure.Any(p => typeFullName.StartsWith(p, StringComparison.Ordinal)))
        {
            return $"{typeFullName} is part of the mod loader and cannot be reached from plugins";
        }
        var cosmetic = method == null ? cosmetics.IsDeniedType(typeFullName) : cosmetics.IsDeniedMethod(typeFullName, method);
        if (cosmetic && kind != ServerKind.Local)
        {
            return $"{typeFullName}{(method == null ? "" : ":" + method)} touches cosmetics; allowed on local servers only";
        }
        return null;
    }
}
