using System;
using System.Collections.Generic;
using System.Linq;
using ProLeak.Core.Drift;
using Xunit;

namespace ProLeak.Core.Tests;

public class SurfaceFileTests
{
    private static SurfaceFile Sample() => new("26.10a",
        new Dictionary<string, string> { ["Natives.dll"] = "ab12" },
        new Dictionary<string, SurfaceMember>
        {
            ["method A::B():System.Void"] = new("method", "Natives", "A", "B", "A::B():System.Void", "0011223344556677", new[] { "world", "core" }),
        },
        new Dictionary<string, MessageFormat>
        {
            ["aag.M"] = new("M", 2, 7, "ffee", new[] { new ReadStep("R::ReadInt32():System.Int32", "n", "System.Int32", new long[] { 22 }, new[] { "L::ToList(X):Y" }, "5566") },
                new Dictionary<string, string> { ["E::Read(R):E"] = "9988" }),
            ["aag.Complex"] = new("Complex", 2, 8, "eedd", null, new Dictionary<string, string>()),
        },
        new Dictionary<string, string> { ["aag.T"] = "1234" });

    [Fact]
    public void EveryPartReadsBackAsWritten()
    {
        var back = SurfaceFile.Parse(SurfaceFile.Write(Sample()));
        Assert.Equal("26.10a", back.Game);
        Assert.Equal("ab12", back.Assemblies["Natives.dll"]);
        var m = back.Members["method A::B():System.Void"];
        Assert.Equal(("method", "Natives", "A", "B", "A::B():System.Void", "0011223344556677"), (m.Kind, m.Assembly, m.Type, m.Name, m.Canonical, m.Print));
        Assert.Equal(new[] { "world", "core" }, m.Features);
        var f = back.Messages["aag.M"];
        Assert.Equal(("M", Convert.ToByte(2), Convert.ToUInt16(7), "ffee"), (f.Name, f.Tag, f.Subject, f.Print));
        var step = Assert.Single(f.Read!);
        Assert.Equal(("R::ReadInt32():System.Int32", "n", "System.Int32"), (step.Reader, step.Field, step.FieldType));
        Assert.Equal(new long[] { 22 }, step.Args);
        Assert.Equal(new[] { "L::ToList(X):Y" }, step.Then);
        Assert.Equal("5566", step.ReaderPrint);
        // The callees stay with the loaded build: each step's reader print stands for them in the file.
        Assert.Empty(f.Callees);
        Assert.Null(back.Messages["aag.Complex"].Read);
        Assert.Equal("1234", back.Types["aag.T"]);
    }

    [Fact]
    public void WritingIsDeterministicAndPartsAreOptional()
    {
        Assert.Equal(SurfaceFile.Write(Sample()), SurfaceFile.Write(SurfaceFile.Parse(SurfaceFile.Write(Sample()))));
        var only = SurfaceFile.Parse(SurfaceFile.Write(Sample(), members: false, messages: false, types: false));
        Assert.Single(only.Assemblies);
        Assert.Empty(only.Members);
        Assert.Empty(only.Messages);
    }

    [Fact]
    public void AFileWithoutAGameIsRefused()
    {
        Assert.Throws<FormatException>(() => SurfaceFile.Parse("{\"members\": {}}"));
        Assert.Throws<FormatException>(() => SurfaceFile.Parse("not json"));
    }
}
