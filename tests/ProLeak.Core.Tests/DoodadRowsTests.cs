using System.Text;
using System.Text.Json;
using ProLeak.Core.GameAssets;
using ProLeak.Core.Text;
using Xunit;

namespace ProLeak.Core.Tests;

public class DoodadRowsTests
{
    [Fact]
    public void ARowCarriesEveryFieldToThreeDecimals()
    {
        var sb = new StringBuilder();
        DoodadRows.Append(sb, "Trees/\"Pine\"#2", 125.270004f, -0.0004, 26.34f, 359.99951, 1, false, "Particles/Fog.pkfx", 3, "Rocks/A");
        var row = JsonDocument.Parse(sb.ToString()).RootElement;
        Assert.Equal("Trees/\"Pine\"#2", row.GetProperty("path").GetString());
        Assert.Equal(125.27, row.GetProperty("x").GetDouble());
        Assert.Equal(0, row.GetProperty("y").GetDouble());
        Assert.Equal(26.34, row.GetProperty("z").GetDouble());
        Assert.Equal(360, row.GetProperty("turn").GetDouble());
        Assert.Equal(1, row.GetProperty("scale").GetDouble());
        Assert.False(row.GetProperty("visible").GetBoolean());
        Assert.Equal("Particles/Fog.pkfx", row.GetProperty("effect").GetString());
        Assert.Equal(3, row.GetProperty("children").GetInt32());
        Assert.Equal("Rocks/A", row.GetProperty("like").GetString());
        sb.Clear();
        DoodadRows.Append(sb, "Trees", 0, 0, 0, 0, 1, true, "", 0, null);
        Assert.Equal("{\"path\":\"Trees\",\"x\":0,\"y\":0,\"z\":0,\"turn\":0,\"scale\":1,\"visible\":true,\"effect\":\"\",\"children\":0}", sb.ToString());
    }

    [Theory]
    [InlineData(0.0, "0")]
    [InlineData(-1.5, "-1.5")]
    [InlineData(-0.25, "-0.25")]
    [InlineData(12.3456, "12.346")]
    [InlineData(0.0005, "0.001")]
    [InlineData(7.05, "7.05")]
    [InlineData(1e16, "10000000000000000")]
    [InlineData(double.NaN, "null")]
    public void MillisAreRoundedWithoutTrailingZeros(double value, string written)
    {
        var sb = new StringBuilder();
        Json.AppendMillis(sb, value);
        Assert.Equal(written, sb.ToString());
    }
}
