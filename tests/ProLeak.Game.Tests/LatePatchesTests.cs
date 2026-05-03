using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using ProLeak.Game.GameAssets;
using Xunit;

namespace ProLeak.Game.Tests;

// The asset patches wait for the game to start, and one that fails switches off only its feature:
// patching EnvironmentApi at startup ran its static initializer, which failed and stopped ProLeak.
// HarmonyX cannot patch inside the .NET 10 test host, so the patch runs the method's static
// initializer as Harmony's compile does and notes what it was asked to patch.
public class LatePatchesTests
{
    // As EnvironmentApi at startup: its static initializer fails.
    private static class NotReadyYet
    {
        private static readonly string Loaded = Load();

        private static string Load() => throw new NullReferenceException("a resource the game has not loaded yet");

        public static string Theme(string theme) => theme + Loaded;
    }

    private static class Ready
    {
        public static void Theme(string theme) { }
    }

    private static class Prefixes
    {
        public static void Before() { }
    }

    private static Action<MethodBase, string, Type, string, string?> AsHarmony(List<string> patched) => (method, feature, owner, prefix, finalizer) =>
    {
        RuntimeHelpers.RunClassConstructor(method.DeclaringType!.TypeHandle);
        patched.Add(feature);
    };

    private static MethodBase? Resolve(string surface) => surface switch
    {
        "not-ready" => typeof(NotReadyYet).GetMethod(nameof(NotReadyYet.Theme)),
        "ready" => typeof(Ready).GetMethod(nameof(Ready.Theme)),
        _ => null,
    };

    [Fact]
    public void NothingIsPatchedBeforeTheGameStarts()
    {
        var warned = new List<string>();
        var patched = new List<string>();
        var late = new LatePatches(Resolve, warned.Add);
        late.Prefix("not-ready", "assets.lighting", typeof(Prefixes), nameof(Prefixes.Before));
        late.Prefix("ready", "assets.effects", typeof(Prefixes), nameof(Prefixes.Before));
        Assert.Empty(patched);
        Assert.Empty(warned);
        late.Install(AsHarmony(patched));
        // A patch asked for after the start goes in at once.
        late.Prefix("ready", "assets.music", typeof(Prefixes), nameof(Prefixes.Before));
        Assert.Equal(new[] { "assets.effects", "assets.music" }, patched);
    }

    [Fact]
    public void APatchThatFailsSwitchesOffOnlyItsFeature()
    {
        var warned = new List<string>();
        var patched = new List<string>();
        var late = new LatePatches(Resolve, warned.Add);
        late.Prefix("not-ready", "assets.lighting", typeof(Prefixes), nameof(Prefixes.Before));
        late.Prefix("missing", "assets.music", typeof(Prefixes), nameof(Prefixes.Before));
        late.Prefix("ready", "assets.effects", typeof(Prefixes), nameof(Prefixes.Before));
        late.Install(AsHarmony(patched));
        Assert.Contains(warned, w => w.StartsWith("assets: not-ready could not be patched; assets.lighting is off", StringComparison.Ordinal));
        Assert.Contains("assets: the game has no missing; assets.music is off", warned);
        Assert.Equal(new[] { "assets.effects" }, patched);
    }

    [Fact]
    public void AMethodFoundOnceTheGameStartedIsPatchedOrItsFeatureGoesOff()
    {
        var warned = new List<string>();
        var patched = new List<string>();
        var late = new LatePatches(Resolve, warned.Add);
        var asked = 0;
        late.Found("ready handler", () => { asked++; return typeof(Ready).GetMethod(nameof(Ready.Theme)); }, "watch.pings", typeof(Prefixes),
            nameof(Prefixes.Before));
        late.Found("missing handler", () => null, "watch.other", typeof(Prefixes), nameof(Prefixes.Before));
        Assert.Equal(0, asked);
        late.Install(AsHarmony(patched));
        Assert.Equal(new[] { "watch.pings" }, patched);
        Assert.Contains("assets: the game has no missing handler; watch.other is off", warned);
    }

    [Fact]
    public void AssetCodePatchesTheGameOnlyThroughLatePatches()
    {
        var dir = Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "src", "ProLeak.Game", "GameAssets");
        var patching = Directory.GetFiles(dir, "*.cs").Where(f => File.ReadAllText(f).Contains("Patches.Install(")).Select(Path.GetFileName);
        Assert.Equal(new[] { "LatePatches.cs" }, patching);
    }
}
