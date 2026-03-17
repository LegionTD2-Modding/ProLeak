using System.Linq;
using ProLeak.Core.Runtime;
using Xunit;

namespace ProLeak.Core.Tests;

public class PrecompileTests
{
    [Fact]
    public void EveryMethodWithABodyCompilesAndTheRestAreSkipped()
    {
        var core = typeof(Precompile).Assembly;
        var (compiled, failed) = Precompile.Assembly(core);
        Assert.Equal(0, failed);
        // Generic definitions, abstract and interface methods have no body of their own to compile.
        var withBodies = core.GetTypes().Where(t => !t.ContainsGenericParameters)
            .SelectMany(t => t.GetMethods(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public
                | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.DeclaredOnly))
            .Count(m => !m.IsAbstract && !m.ContainsGenericParameters);
        Assert.True(compiled >= withBodies, $"{compiled} compiled, {withBodies} methods with bodies");
        Assert.Contains(core.GetTypes(), t => t.ContainsGenericParameters);
    }

    private sealed class Probe
    {
        public int Value;
    }

    private static int Sample()
    {
        var probes = new System.Collections.Generic.List<Probe> { new() { Value = 2 } };
        return probes.Where(p => p.Value > 1).Count();
    }

    [Fact]
    public void TheScanFindsTheGenericCallsAMethodMakesWithItsOwnTypes()
    {
        var calls = Precompile.GenericCalls(typeof(PrecompileTests).GetMethod(nameof(Sample), System.Reflection.BindingFlags.NonPublic
            | System.Reflection.BindingFlags.Static)!).Select(m => m.DeclaringType!.Name + "." + m.Name + (m.IsGenericMethod ? "<" + m.GetGenericArguments()[0].Name + ">" : "")).ToList();
        Assert.Contains("List`1..ctor", calls);
        Assert.Contains("List`1.Add", calls);
        Assert.Contains("Enumerable.Where<Probe>", calls);
        Assert.Contains("Enumerable.Count<Probe>", calls);
        Assert.Contains("Func`2..ctor", calls);
    }
}
