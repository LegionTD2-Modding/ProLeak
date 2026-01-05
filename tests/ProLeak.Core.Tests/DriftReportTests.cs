using System;
using System.Collections.Generic;
using System.Linq;
using ProLeak.Core.Drift;
using Xunit;

namespace ProLeak.Core.Tests;

public class DriftReportTests
{
    private static readonly SurfaceFile Assemblies = new("26.10a", new Dictionary<string, string> { ["Natives.dll"] = "aa", ["Assembly-CSharp.dll"] = "bb" });

    private static SurfaceFile Surface() => new("26.10a", members: new Dictionary<string, SurfaceMember>
    {
        ["method N::A():System.Void"] = new("method", "Natives", "N", "A", "N::A():System.Void", "p1", new[] { "world" }),
        ["method N::B():System.Void"] = new("method", "Natives", "N", "B", "N::B():System.Void", "p2", new[] { "recorder" }),
        ["method G::C():System.Void"] = new("method", "Assembly-CSharp", "G", "C", "G::C():System.Void", "p3", new[] { "ui" }),
    }, messages: new Dictionary<string, MessageFormat>
    {
        ["aag.Wave"] = new("Wave", 2, 7, "w1", null, new Dictionary<string, string>()),
        ["aag.Hire"] = new("Hire", 1, 3, "h1", null, new Dictionary<string, string>()),
    });

    private static DriftReport Compare(string running, IReadOnlyDictionary<string, string?> hashes, Func<SurfaceMember, string?>? member = null,
        Func<string, MessageFormat, string?>? message = null, Action? parsed = null) =>
        DriftReport.Compare(Assemblies, () =>
        {
            parsed?.Invoke();
            return Surface();
        }, running, hashes, member ?? (m => m.Print), message ?? ((n, f) => f.Print));

    [Fact]
    public void EqualFilesAreTheSameWithoutReadingTheSurface()
    {
        var read = false;
        var r = Compare("26.10a", new Dictionary<string, string?> { ["Natives.dll"] = "aa", ["Assembly-CSharp.dll"] = "bb" }, parsed: () => read = true);
        Assert.True(r.Same);
        Assert.Empty(r.Items);
        Assert.False(read);
        Assert.Single(r.LogLines());
    }

    [Fact]
    public void OnlyTheDifferingAssemblysMembersAreCompared()
    {
        var asked = new List<string>();
        var r = Compare("26.10b", new Dictionary<string, string?> { ["Natives.dll"] = "zz", ["Assembly-CSharp.dll"] = "bb" },
            member: m =>
            {
                asked.Add(m.Name);
                return m.Name == "A" ? "changed" : m.Name == "B" ? null : m.Print;
            });
        Assert.Equal(new[] { "A", "B" }, asked.OrderBy(a => a));
        Assert.False(r.Same);
        Assert.True(r.FilesDiffer);
        Assert.Equal(ItemStatus.Changed, r.Items.Single(i => i.Name == "N::A():System.Void").Status);
        Assert.Equal(ItemStatus.Missing, r.Items.Single(i => i.Name == "N::B():System.Void").Status);
        Assert.Equal(new[] { "N::A():System.Void" }, r.For("world").Select(i => i.Name));
        Assert.Empty(r.For("ui"));
    }

    [Fact]
    public void AnUnreadableFileCountsAsChanged()
    {
        var r = Compare("26.10a", new Dictionary<string, string?> { ["Natives.dll"] = null, ["Assembly-CSharp.dll"] = "bb" });
        Assert.All(r.Items, i => Assert.Equal((ItemStatus.Changed, "Natives.dll could not be read"), (i.Status, i.Detail)));
        Assert.Contains(r.Items, i => i.Name == "N::A():System.Void");
        Assert.Contains(r.Items, i => i.Kind == "message");
    }

    [Fact]
    public void AMessageThatChangedSwitchesOffItsEvent()
    {
        var r = Compare("26.10b", new Dictionary<string, string?> { ["Natives.dll"] = "zz", ["Assembly-CSharp.dll"] = "bb" },
            message: (n, f) => n == "aag.Wave" ? "w2" : n == "aag.Hire" ? null : f.Print);
        var wave = r.Items.Single(i => i.Name == "aag.Wave");
        Assert.Equal((ItemStatus.Changed, "message"), (wave.Status, wave.Kind));
        Assert.Equal(new[] { "net.in.Wave" }, wave.Features);
        Assert.Equal(new[] { "net.out.Hire" }, r.Items.Single(i => i.Name == "aag.Hire").Features);
        Assert.Equal(ItemStatus.Missing, r.Items.Single(i => i.Name == "aag.Hire").Status);
    }

    [Fact]
    public void TheSameVersionWithOtherFilesIsDrift()
    {
        var r = Compare("26.10a", new Dictionary<string, string?> { ["Natives.dll"] = "zz", ["Assembly-CSharp.dll"] = "bb" });
        Assert.True(r.FilesDiffer);
        Assert.False(r.Same);
        Assert.Empty(r.Items);
        Assert.Contains("files differ", r.LogLines()[0]);
    }

    [Fact]
    public void TheLogNamesEachChangeAndSumsUp()
    {
        var r = Compare("26.10b", new Dictionary<string, string?> { ["Natives.dll"] = "zz", ["Assembly-CSharp.dll"] = "bb" }, member: m => m.Name == "A" ? "x" : m.Print);
        var lines = r.LogLines();
        Assert.StartsWith("built for game 26.10a, running 26.10b", lines[0]);
        Assert.Contains(lines, l => l.Contains("changed: method N::A():System.Void") && l.Contains("world"));
    }

    [Fact]
    public void AComparisonThatFailsTurnsEverythingOffWithTheReason()
    {
        var r = DriftReport.Failed("26.10a", "26.10b", "boom");
        Assert.False(r.Same);
        var states = new FeatureStates(r, id => new[] { id });
        Assert.Equal(FeatureState.Changed, states.State("world"));
        Assert.Contains("boom", states.Reason("world"));
        Assert.Null(states.Force("world"));
        Assert.True(states.Allowed("world"));
    }
}
