using System;
using System.Reflection;
using ProLeak.Core.Drift;
using Xunit;

namespace ProLeak.Game.Tests;

// A patch body that throws turns its feature off and never breaks the game's own method.
public class PatchGuardTests
{
    public static class Target
    {
        public static int Calls;

        public static int Twice(int v)
        {
            Calls++;
            return v * 2;
        }

        public static int Thrice(int v) => v * 3;
    }

    public static class Bodies
    {
        public static int Ran;

        [PatchBody]
        public static void Throws(MethodBase __originalMethod)
        {
            if (!PatchGuard.Active(__originalMethod)) { return; }
            Ran++;
            try { throw new InvalidOperationException("boom"); }
            catch (Exception e) { PatchGuard.Fail(__originalMethod, e); }
        }

        public static void Unmarked() { }
    }

    private static FeatureStates States() => new(new DriftReport("26.10a", "26.10a", false, Array.Empty<DriftItem>()), id => new[] { id });

    // HarmonyX cannot patch inside the .NET 10 test host, so the body is called as Harmony would call it.
    [Fact]
    public void AThrowingBodyFailsItsFeatureAndNeverThrowsIntoTheGame()
    {
        var states = States();
        var told = new System.Collections.Generic.List<string>();
        var original = typeof(Target).GetMethod(nameof(Target.Twice))!;
        PatchGuard.States = states;
        PatchGuard.Told = (m, _) => told.Add(m);
        PatchGuard.Own(original, "hook.test");
        try
        {
            Bodies.Throws(original);
            Assert.Equal(FeatureState.Failed, states.State("hook.test"));
            Assert.Contains("boom", states.Reason("hook.test"));
            Assert.Single(told);
            // Once failed, the body stands aside.
            Bodies.Throws(original);
            Assert.Equal(1, Bodies.Ran);
            Assert.Single(told);
        }
        finally
        {
            PatchGuard.States = null;
            PatchGuard.Told = null;
        }
    }

    [Fact]
    public void AFeatureFailedElsewhereStopsItsBodies()
    {
        var states = States();
        var original = typeof(Target).GetMethod(nameof(Target.Thrice))!;
        PatchGuard.States = states;
        PatchGuard.Own(original, "hook.other");
        try
        {
            Assert.True(PatchGuard.Active(original));
            states.Fail("hook.other", "a watchdog");
            Assert.False(PatchGuard.Active(original));
        }
        finally { PatchGuard.States = null; }
    }

    [Fact]
    public void AnUnmarkedBodyIsRefusedAndAMarkedOnePasses()
    {
        var e = Assert.Throws<ArgumentException>(() => Patches.Check(typeof(Bodies).GetMethod(nameof(Bodies.Unmarked))));
        Assert.Contains("PatchBody", e.Message);
        Patches.Check(typeof(Bodies).GetMethod(nameof(Bodies.Throws)), null);
    }
}
