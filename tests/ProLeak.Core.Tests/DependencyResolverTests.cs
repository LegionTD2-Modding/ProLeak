using System.Collections.Generic;
using System.Linq;
using ProLeak.Core.Manifest;
using ProLeak.Core.Versioning;
using Xunit;

namespace ProLeak.Core.Tests;

public class DependencyResolverTests
{
    private static readonly SemVer Core = SemVer.Parse("0.1.0");

    private static PluginManifest M(string id, string version = "1.0.0", string core = ">=0.1,<0.2", params string[] deps)
    {
        SemVerRange.TryParse(core, out var range);
        var depends = deps.Select(d =>
        {
            var parts = d.Split(' ');
            SemVerRange.TryParse(parts.Length > 1 ? parts[1] : ">=0", out var r);
            return new Dependency(parts[0], r);
        }).ToList();
        return new PluginManifest(id, id, SemVer.Parse(version), "t", "", range, "main.py", depends, null,
            new List<SettingSpec>());
    }

    [Fact]
    public void OrdersDependenciesFirstAndTiesById()
    {
        var r = DependencyResolver.Resolve(new[] { M("c", deps: "a"), M("b"), M("a") }, Core);
        Assert.Empty(r.Refused);
        Assert.Equal(new[] { "a", "b", "c" }, r.Order.Select(m => m.Id));
    }

    [Fact]
    public void RefusesCoreVersionOutOfRange()
    {
        var r = DependencyResolver.Resolve(new[] { M("a", core: ">=0.2") }, Core);
        Assert.Equal(RefusalKind.CoreVersion, r.Refused["a"].Kind);
    }

    [Fact]
    public void ADevBuildRunsThePluginsOfTheReleaseItLeadsTo()
    {
        var dev = SemVer.Parse("0.3.2-dev");
        Assert.Empty(DependencyResolver.Resolve(new[] { M("a", core: ">=0.3.2") }, dev).Refused);
        Assert.Equal(RefusalKind.CoreVersion, DependencyResolver.Resolve(new[] { M("a", core: ">=0.3.3") }, dev).Refused["a"].Kind);
        Assert.Equal(RefusalKind.CoreVersion, DependencyResolver.Resolve(new[] { M("a", core: "<0.3.2") }, dev).Refused["a"].Kind);
    }

    [Fact]
    public void RefusesMissingDependencyAndItsDependents()
    {
        var r = DependencyResolver.Resolve(new[] { M("a", deps: "x"), M("b", deps: "a"), M("c") }, Core);
        Assert.Equal(RefusalKind.MissingDependency, r.Refused["a"].Kind);
        Assert.Equal(RefusalKind.DependencyRefused, r.Refused["b"].Kind);
        Assert.Contains("a", r.Refused["b"].Reason);
        Assert.Equal(new[] { "c" }, r.Order.Select(m => m.Id));
    }

    [Fact]
    public void RefusesDependencyVersionOutOfRange()
    {
        var r = DependencyResolver.Resolve(new[] { M("a", "1.0.0"), M("b", deps: "a >=2.0") }, Core);
        Assert.Equal(RefusalKind.DependencyVersion, r.Refused["b"].Kind);
        Assert.Equal(new[] { "a" }, r.Order.Select(m => m.Id));
    }

    [Fact]
    public void RefusesEveryMemberOfACycleAndDependents()
    {
        var r = DependencyResolver.Resolve(new[] { M("a", deps: "b"), M("b", deps: "a"), M("c", deps: "a"), M("d") }, Core);
        Assert.Equal(RefusalKind.Cycle, r.Refused["a"].Kind);
        Assert.Equal(RefusalKind.Cycle, r.Refused["b"].Kind);
        Assert.Equal(RefusalKind.DependencyRefused, r.Refused["c"].Kind);
        Assert.Equal(new[] { "d" }, r.Order.Select(m => m.Id));
    }

    [Fact]
    public void SelfDependencyIsACycle()
    {
        var r = DependencyResolver.Resolve(new[] { M("a", deps: "a") }, Core);
        Assert.Equal(RefusalKind.Cycle, r.Refused["a"].Kind);
    }

    [Fact]
    public void DependentsAreReturnedDeepestFirst()
    {
        var all = new[] { M("a"), M("b", deps: "a"), M("c", deps: "b"), M("d") };
        Assert.Equal(new[] { "c", "b" }, DependencyResolver.DependentsOf("a", all));
    }
}
