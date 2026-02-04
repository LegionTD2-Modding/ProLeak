using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.Loader;
using ProLeak.Core.Drift;
using Xunit;

namespace ProLeak.Core.Tests;

// Two builds of the same sources (DriftA, DriftB): B declares other types first, so its tokens are
// numbered differently, and changes Body's constant, Sig's signature and the order of the fields.
public class FingerprintTests
{
    private static readonly Assembly A = Load("DriftA");
    private static readonly Assembly B = Load("DriftB");

    private static Assembly Load(string name)
    {
        var path = Path.Combine(AppContext.BaseDirectory, name + ".dll");
        return new AssemblyLoadContext(name, isCollectible: true).LoadFromAssemblyPath(path);
    }

    private static Type Sample(Assembly a) => a.GetType("Fixtures.Sample", throwOnError: true)!;

    private static MethodInfo M(Assembly a, string type, string name) =>
        a.GetType(type, throwOnError: true)!.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly)
            .Single(m => m.Name == name);

    [Fact]
    public void TheSameSourceHashesTheSameWhateverTheTokens()
    {
        Assert.Equal(Fingerprint.Method(M(A, "Fixtures.Sample", "Same")), Fingerprint.Method(M(B, "Fixtures.Sample", "Same")));
        Assert.Equal(Fingerprint.Method(M(A, "Fixtures.Helper", "Twice")), Fingerprint.Method(M(B, "Fixtures.Helper", "Twice")));
    }

    [Fact]
    public void AChangedBodyOrSignatureHashesDifferently()
    {
        Assert.NotEqual(Fingerprint.Method(M(A, "Fixtures.Sample", "Body")), Fingerprint.Method(M(B, "Fixtures.Sample", "Body")));
        Assert.NotEqual(Fingerprint.Method(M(A, "Fixtures.Sample", "Sig")), Fingerprint.Method(M(B, "Fixtures.Sample", "Sig")));
        Assert.NotEqual(Fingerprint.Type(Sample(A)), Fingerprint.Type(Sample(B)));
    }

    [Fact]
    public void ATypeHashesItsFieldsByNameSoTheirOrderAloneDoesNotCount()
    {
        Assert.Equal(new[] { "a", "b" }, Sample(A).GetFields().Select(f => f.Name));
        Assert.Equal(new[] { "b", "a" }, Sample(B).GetFields().Select(f => f.Name));
        Assert.Equal(Fingerprint.Type(A.GetType("Fixtures.Helper")!), Fingerprint.Type(B.GetType("Fixtures.Helper")!));
    }

    [Fact]
    public void NamesCarryGenericsWithoutAssemblies()
    {
        Assert.Equal("Fixtures.Box<!0>::Map<!!0>(!0,System.Func<!0,!!0>):!!0", IlNames.Method(M(A, "Fixtures.Box`1", "Map")));
        Assert.Equal("Fixtures.Sample::Sig(System.Int32):System.Int32", IlNames.Method(M(A, "Fixtures.Sample", "Sig")));
        Assert.Equal("Fixtures.Sample::a:System.Int32", IlNames.Field(Sample(A).GetField("a")!));
        Assert.Equal("System.Collections.Generic.List<System.Int32>", IlNames.Type(typeof(System.Collections.Generic.List<int>)));
        Assert.Equal("System.Int32[]&", IlNames.Type(typeof(int[]).MakeByRefType()));
    }

    [Fact]
    public void AMethodWithoutABodyHashesItsSignature()
    {
        var area = M(A, "Fixtures.Shape", "Area");
        Assert.Equal(Fingerprint.Method(area), Fingerprint.Method(M(B, "Fixtures.Shape", "Area")));
        Assert.Equal(16, Fingerprint.Method(area).Length);
    }

    // The lines behind a type's or a method's print.
    private static string Lines(Func<string> print)
    {
        var (hash, hashes) = Fingerprint.Capture(print);
        return hashes.Single(kv => kv.Key == hash).Value;
    }

    [Fact]
    public void ATypeLeavesOutTheInterfacesItsCoreLibraryBaseBringsAndKeepsItsOwn()
    {
        var kind = A.GetType("Fixtures.Kind", throwOnError: true)!;
        Assert.DoesNotContain("implements", Lines(() => Fingerprint.Type(kind)));
        Assert.DoesNotContain("implements", Lines(() => Fingerprint.Shape(kind)));
        var ranked = A.GetType("Fixtures.Ranked", throwOnError: true)!;
        Assert.Contains("implements System.IComparable", Lines(() => Fingerprint.Type(ranked)));
    }

    [Fact]
    public void FloatConstantsAreWrittenAsTheirBits()
    {
        Assert.Contains("ldc.r8 0x3CB0000000000000", Lines(() => Fingerprint.Method(M(A, "Fixtures.Constants", "Epsilon"))));
        Assert.Contains("ldc.r4 0x3C23D70A", Lines(() => Fingerprint.Method(M(A, "Fixtures.Constants", "Hundredth"))));
    }
}
