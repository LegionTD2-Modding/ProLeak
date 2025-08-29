using System.Collections.Generic;
using ProLeak.Core.Text;
using Xunit;

namespace ProLeak.Core.Tests;

public class JsonTests
{
    [Fact]
    public void WritesPlainValues()
    {
        var value = new Dictionary<string, object?>
        {
            ["s"] = "a\"b\\c\n\u0001", ["n"] = 3, ["f"] = 0.5, ["b"] = true, ["z"] = null,
            ["l"] = new List<object?> { 1L, "x" }, ["nan"] = double.NaN,
        };
        Assert.Equal("{\"s\":\"a\\\"b\\\\c\\n\\u0001\",\"n\":3,\"f\":0.5,\"b\":true,\"z\":null,\"l\":[1,\"x\"],\"nan\":null}",
            Json.Write(value));
    }

    [Fact]
    public void JsonObjectRefusesDeepOrNonJsonInput()
    {
        Assert.Throws<System.ArgumentException>(() => ProLeak.Core.Text.JsonObject.Strings("{\"a\":" + new string('[', 3000) + new string(']', 3000) + "}"));
        Assert.Throws<System.ArgumentException>(() => ProLeak.Core.Text.JsonObject.Strings("{a: 1}"));
        Assert.Equal("1", ProLeak.Core.Text.JsonObject.Strings("{\"a\": 1, \"b\": \"x\"}")["a"]);
    }

    [Theory]
    [InlineData("{}", true)]
    [InlineData(" {\"a\": [1, -2.5e3, true, false, null, \"s\\u00e9\\n\"]} ", true)]
    [InlineData("[]", true)]
    [InlineData("{\"a\":1,}", false)]
    [InlineData("[1,]", false)]
    [InlineData("{\"a\" 1}", false)]
    [InlineData("{} {}", false)]
    [InlineData("{\"a\":01}", false)]
    [InlineData("\"\u0001\"", false)]
    [InlineData("{\"a\":", false)]
    [InlineData("", false)]
    public void JsonShapeAcceptsOnlyStrictJson(string json, bool ok) =>
        Assert.Equal(ok, ProLeak.Core.Text.JsonShape.Check(json) == null);
}
