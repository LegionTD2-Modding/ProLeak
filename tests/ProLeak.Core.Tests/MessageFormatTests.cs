using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.Loader;
using ProLeak.Core.Drift;
using Xunit;

namespace ProLeak.Core.Tests;

// The fixture messages in DriftA and DriftB: the same messages, with Elem's reader changed in B.
public class MessageFormatTests
{
    private static readonly Assembly A = Load("DriftA");
    private static readonly Assembly B = Load("DriftB");

    private static Assembly Load(string name)
    {
        var path = Path.Combine(AppContext.BaseDirectory, name + ".dll");
        return new AssemblyLoadContext(name + "-formats", isCollectible: true).LoadFromAssemblyPath(path);
    }

    private static MessageFormat Of(Assembly a, string name, ushort subject = 1) =>
        MessageFormat.Of(a.GetType("Fixtures.Net." + name, throwOnError: true)!, 2, subject);

    [Fact]
    public void AStraightReadIsItsLayout()
    {
        var f = Of(A, "WaveMessage");
        var step = Assert.Single(f.Read!);
        Assert.Equal(("Fixtures.Net.INetworkReader::ReadInt32():System.Int32", "waveNumber", "System.Int32"), (step.Reader, step.Field, step.FieldType));
        Assert.Empty(step.Args);
        Assert.Equal(("WaveMessage", Convert.ToByte(2), Convert.ToUInt16(1)), (f.Name, f.Tag, f.Subject));
    }

    [Fact]
    public void AnExtensionReadKeepsItsConstants()
    {
        var f = Of(A, "CappedMessage");
        Assert.Equal(new[] { "items", "batch" }, f.Read!.Select(s => s.Field));
        Assert.Equal("Fixtures.Net.Ext::ReadCapped(Fixtures.Net.INetworkReader,System.Int32):System.Collections.Generic.List<Fixtures.Net.Elem>", f.Read![0].Reader);
        Assert.Equal(new long[] { 22 }, f.Read![0].Args);
    }

    [Fact]
    public void ABranchMakesTheLayoutComplex()
    {
        Assert.Null(Of(A, "BranchMessage").Read);
    }

    [Fact]
    public void AChangedElementChangesThePrintButNotTheLayout()
    {
        var a = Of(A, "CappedMessage");
        var b = Of(B, "CappedMessage");
        Assert.NotEqual(a.Print, b.Print);
        Assert.Equal(a.Read!.Select(s => s.Reader + s.Field), b.Read!.Select(s => s.Reader + s.Field));
        // The capped read reaches Elem.Read, which changed; the plain int read did not change.
        Assert.NotEqual(a.Read![0].ReaderPrint, b.Read![0].ReaderPrint);
        Assert.Equal(a.Read![1].ReaderPrint, b.Read![1].ReaderPrint);
        Assert.Contains("Fixtures.Net.Elem::Read(Fixtures.Net.INetworkReader):Fixtures.Net.Elem", a.Callees.Keys);
        Assert.NotEqual(a.Callees["Fixtures.Net.Elem::Read(Fixtures.Net.INetworkReader):Fixtures.Net.Elem"],
            b.Callees["Fixtures.Net.Elem::Read(Fixtures.Net.INetworkReader):Fixtures.Net.Elem"]);
        Assert.Equal(Of(A, "WaveMessage").Print, Of(B, "WaveMessage").Print);
    }

    [Fact]
    public void TheTagSubjectAndWireCountInThePrint()
    {
        var a = Of(A, "WaveMessage");
        Assert.NotEqual(a.Print, Of(A, "WaveMessage", subject: 2).Print);
        Assert.NotEqual(a.Print, MessageFormat.Of(A.GetType("Fixtures.Net.WaveMessage")!, 2, 1, wire: "other").Print);
    }

    [Fact]
    public void AConversionAfterTheReadAndAConstantAreSteps()
    {
        var f = Of(A, "ListMessage");
        Assert.Equal(new[] { "values", "note" }, f.Read!.Select(s => s.Field));
        Assert.Equal(new[] { "System.Linq.Enumerable::ToList<System.Int32>(System.Collections.Generic.IEnumerable<System.Int32>):System.Collections.Generic.List<System.Int32>" },
            f.Read![0].Then);
        Assert.False(f.Read![0].Constant);
        Assert.Equal("= \"fixed\"", f.Read![1].Reader);
        Assert.True(f.Read![1].Constant);
    }
}
