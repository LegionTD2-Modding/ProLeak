using ProLeak.Core.Gating;
using ProLeak.Core.Net;
using Xunit;

namespace ProLeak.Core.Tests;

public class AdvancedPolicyTests
{
    private static readonly CosmeticTable T = CosmeticTable.Parse("types: [Game.Skins]\nmethods: [\"Game.Player:set_Avatar\"]\n");

    [Theory]
    [InlineData("ProLeak.Core.Gating.Gate", null)]
    [InlineData("HarmonyLib.Harmony", null)]
    [InlineData("BepInEx.Paths", null)]
    [InlineData("Python.Runtime.PythonEngine", null)]
    public void InfrastructureIsRefusedEvenOnLocal(string type, string? method) =>
        Assert.NotNull(AdvancedPolicy.Refusal(type, method, ServerKind.Local, T));

    [Theory]
    [InlineData("Game.Skins", null)]
    [InlineData("Game.Skins", "Apply")]
    [InlineData("Game.Player", "set_Avatar")]
    public void CosmeticsRefusedOutsideLocalAndAllowedOnLocal(string type, string? method)
    {
        Assert.NotNull(AdvancedPolicy.Refusal(type, method, ServerKind.OfficialCasual, T));
        Assert.NotNull(AdvancedPolicy.Refusal(type, method, ServerKind.Unknown, T));
        Assert.Null(AdvancedPolicy.Refusal(type, method, ServerKind.Local, T));
    }

    [Fact]
    public void OrdinaryGameTypesPass()
    {
        Assert.Null(AdvancedPolicy.Refusal("Assets.Api.CameraApi", "SetPosition", ServerKind.OfficialCasual, T));
        Assert.Null(AdvancedPolicy.Refusal("Game.Player", "get_Avatar", ServerKind.OfficialCasual, T));
    }
}
