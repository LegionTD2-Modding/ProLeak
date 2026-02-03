using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.Loader;
using ProLeak.Core.Drift;
using Xunit;

namespace ProLeak.Core.Tests;

public class DriftDumpTests
{
    private static readonly Assembly A = new AssemblyLoadContext("DriftDumpA", isCollectible: true)
        .LoadFromAssemblyPath(Path.Combine(AppContext.BaseDirectory, "DriftA.dll"));

    [Fact]
    public void ACaptureKeepsTheLinesOfEveryHashAndRestoresTheOuterOne()
    {
        var (outer, outerHashes) = Fingerprint.Capture(() =>
        {
            var (inner, innerHashes) = Fingerprint.Capture(() => Fingerprint.Hash(new[] { "a", "b" }));
            Assert.Equal(new[] { new KeyValuePair<string, string>(inner, "a\nb") }, innerHashes);
            return Fingerprint.Hash(new[] { "c" });
        });
        Assert.Equal(new[] { new KeyValuePair<string, string>(outer, "c") }, outerHashes);
        // Outside a capture nothing is kept.
        Assert.Equal(Fingerprint.Hash(new[] { "c" }), outer);
    }

    [Fact]
    public void ADumpShowsTheLinesBehindEachDifferingPrint()
    {
        var sample = SurfaceScan.Describe(A.GetType("Fixtures.Sample", throwOnError: true)!, Array.Empty<string>());
        var stale = new SurfaceMember(sample.Kind, sample.Assembly, "Fixtures.Sample", "", sample.Canonical, "0000000000000000", sample.Features);
        Assembly? Loaded(string name) => name == sample.Assembly ? A : null;

        var same = DriftDump.Write(new SurfaceFile("g", members: new Dictionary<string, SurfaceMember> { [sample.Key] = sample }), Loaded, onlyDiffering: true);
        Assert.StartsWith("game g, 1 members, 0 messages, 0 differing\n", same);
        Assert.DoesNotContain("== " + sample.Key, same);

        var dump = DriftDump.Write(new SurfaceFile("g", members: new Dictionary<string, SurfaceMember> { [stale.Key] = stale }), Loaded, onlyDiffering: true);
        Assert.StartsWith("game g, 1 members, 0 messages, 1 differing\n", dump);
        Assert.Contains("== " + stale.Key + "\nrecorded 0000000000000000\nlive " + sample.Print + "\n", dump);
        // The type's own hash, with the lines it was taken from (its name first).
        Assert.Contains("# " + sample.Print + "\n" + IlNames.Type(A.GetType("Fixtures.Sample")!) + "\n", dump);
    }
}
