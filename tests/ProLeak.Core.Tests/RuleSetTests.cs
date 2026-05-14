using System;
using System.IO;
using System.Linq;
using ProLeak.Rules;
using Xunit;

namespace ProLeak.Core.Tests;

// Two builds of a stand-in rules DLL (tests/Fixtures/RulesA and RulesB): the same shared code,
// and one case per difference the reader must see or ignore.
public class RuleSetTests
{
    internal static readonly Lazy<RuleSet> A = new(() => RuleSet.Read(Path.Combine(AppContext.BaseDirectory, "rules_a.dll")));
    internal static readonly Lazy<RuleSet> B = new(() => RuleSet.Read(Path.Combine(AppContext.BaseDirectory, "rules_b.dll")));
    internal const string Globals = "server_triggers.Variables.Globals";

    [Fact]
    public void IdenticalSourceBuildsHashTheSame()
    {
        Assert.Equal(A.Value.Rules["Same.Unchanged"].Hash, B.Value.Rules["Same.Unchanged"].Hash);
        Assert.Equal(A.Value.Rules["Changing.Iterate"].Hash, B.Value.Rules["Changing.Iterate"].Hash);
    }

    [Fact]
    public void ALiteralChangeChangesTheHash() =>
        Assert.NotEqual(A.Value.Rules["Changing.Literal"].Hash, B.Value.Rules["Changing.Literal"].Hash);

    [Fact]
    public void ALambdaBodyChangeChangesItsOwner() =>
        Assert.NotEqual(A.Value.Rules["Changing.Lambda"].Hash, B.Value.Rules["Changing.Lambda"].Hash);

    [Fact]
    public void ALambdaAddedElsewhereLeavesItsNeighbourUnchanged() =>
        Assert.Equal(A.Value.Rules["Changing.Neighbour"].Hash, B.Value.Rules["Changing.Neighbour"].Hash);

    [Fact]
    public void AnIteratorFoldsIntoItsMethod()
    {
        Assert.DoesNotContain(A.Value.Rules.Keys, n => n.Contains("<"));
        Assert.Contains(A.Value.Rules["Changing.Iterate"].Il, l => l.Contains("MoveNext"));
    }

    [Fact]
    public void HostCallsAreNamedWithoutTheHostAssembly()
    {
        Assert.False(File.Exists(Path.Combine(AppContext.BaseDirectory, "GameServer.dll")));
        Assert.Contains("RulesHost.Aeon::DoThing", A.Value.HostCalls);
    }

    // A method returning 1 after a branch, written with or without the nops a debug build adds.
    private static System.Collections.Generic.List<string> Branching(bool nops)
    {
        var module = Mono.Cecil.ModuleDefinition.ReadModule(Path.Combine(AppContext.BaseDirectory, "rules_a.dll"));
        var type = new Mono.Cecil.TypeDefinition("server_triggers", "Nops", Mono.Cecil.TypeAttributes.Public, module.TypeSystem.Object);
        module.Types.Add(type);
        var m = new Mono.Cecil.MethodDefinition("One", Mono.Cecil.MethodAttributes.Public | Mono.Cecil.MethodAttributes.Static, module.TypeSystem.Int32);
        type.Methods.Add(m);
        var il = m.Body.GetILProcessor();
        var target = il.Create(Mono.Cecil.Cil.OpCodes.Nop);
        var one = il.Create(Mono.Cecil.Cil.OpCodes.Ldc_I4_1);
        if (nops) { il.Append(il.Create(Mono.Cecil.Cil.OpCodes.Nop)); }
        il.Append(il.Create(Mono.Cecil.Cil.OpCodes.Br, nops ? target : one));
        if (nops) { il.Append(target); }
        il.Append(one);
        il.Append(il.Create(Mono.Cecil.Cil.OpCodes.Ret));
        return IlText.Lines(m);
    }

    [Fact]
    public void NopsChangeNothing() => Assert.Equal(Branching(nops: false), Branching(nops: true));

    [Fact]
    public void TypesSharingASimpleNameAreNamed() => Assert.Equal(new[] { "Twin" }, A.Value.SharedTypeNames);

    [Fact]
    public void NestedTypesJoinWithPlus() => Assert.Contains("Outer+Inner.Method", A.Value.Rules.Keys);

    [Fact]
    public void LiteralInitialsAreRead()
    {
        var values = A.Value.Initials(Globals);
        Assert.Equal(0.5f, values["F"]);
        Assert.Equal(7, values["I"]);
        Assert.Equal(true, values["T"]);
        Assert.Equal(false, values["Fa"]);
        Assert.Equal("seven", values["S"]);
        Assert.Equal(4, values["Computed"]);
    }

    [Fact]
    public void ConstFieldsAreRead() => Assert.Equal(9, A.Value.Initials(Globals)["C"]);

    [Fact]
    public void AComputedInitialIsUnreadable()
    {
        Assert.False(B.Value.Initials(Globals).ContainsKey("Computed"));
        Assert.Contains("Computed", B.Value.Unreadable(Globals).Keys);
        Assert.Contains("E", A.Value.Unreadable(Globals).Keys);
    }
}

public class RuleChangesTests
{
    private static RuleChanges Changes(RuleSet a, RuleSet b) => RuleChanges.Compare(a, b, new[] { RuleSetTests.Globals });

    [Fact]
    public void ARebuildReportsNothing() => Assert.True(Changes(RuleSetTests.A.Value, RuleSetTests.A.Value).None);

    [Fact]
    public void FixtureChangesAreListed()
    {
        var c = Changes(RuleSetTests.A.Value, RuleSetTests.B.Value);
        Assert.Equal(new[] { "Changing.Lambda", "Changing.Literal" }, c.Changed.Select(x => x.Rule).Where(r => r.StartsWith("Changing.")));
        Assert.Contains("Changing.Added", c.Added);
        Assert.Contains("MoreHosting.Call", c.Added);
        Assert.Empty(c.Removed);
        Assert.Contains(c.Tuning, t => t.Field == "Moving" && Equals(t.Before, 1f) && Equals(t.After, 2f));
        Assert.Contains(c.Tuning, t => t.Field == "Computed" && Equals(t.Before, 4) && t.After == null);
    }

    [Fact]
    public void TheDiffShowsTheChangedLiteral()
    {
        var diff = Changes(RuleSetTests.A.Value, RuleSetTests.B.Value).Changed.Single(x => x.Rule == "Changing.Literal").Diff;
        Assert.Contains("-ldc.r4 0.94", diff);
        Assert.Contains("+ldc.r4 0.95", diff);
    }

    [Fact]
    public void NewHostCallsAreListed() =>
        Assert.Equal(new[] { "RulesHost.Aeon::NewThing" }, Changes(RuleSetTests.A.Value, RuleSetTests.B.Value).HostAdded);
}

public class RuleReportTests
{
    private static string Report(RuleSet a, RuleSet b) =>
        RuleReport.Write(RuleChanges.Compare(a, b, new[] { RuleSetTests.Globals }),
            new[] { ("Changing.Literal", "LocalMatch.Leak"), ("Outer", "LocalMatch.Outer") }, new[] { "Hosting" }, "a", "b");

    [Fact]
    public void TheReportPutsPortedChangesFirst()
    {
        var text = Report(RuleSetTests.A.Value, RuleSetTests.B.Value);
        var ported = text.IndexOf("## Changed rules ProLeak ports", StringComparison.Ordinal);
        var unported = text.IndexOf("## Changed rules with no port", StringComparison.Ordinal);
        Assert.True(ported >= 0 && ported < unported);
        Assert.Contains("### Changing.Literal\n\nPorted by: LocalMatch.Leak", text);
        Assert.Contains("### Changing.Lambda\n", text.Substring(unported));
    }

    [Fact]
    public void ADormantKnobIsMarked() =>
        Assert.Contains("| PillageBossesEnabled | false | true | dormant knob woke up |", Report(RuleSetTests.A.Value, RuleSetTests.B.Value));

    [Fact]
    public void NewHostMembersAreListed() =>
        Assert.Contains("## Host members now called\n\n- RulesHost.Aeon::NewThing\n", Report(RuleSetTests.A.Value, RuleSetTests.B.Value));

    [Fact]
    public void NoChangeSaysSo() => Assert.EndsWith("No rule changed.\n", Report(RuleSetTests.A.Value, RuleSetTests.A.Value));
}
