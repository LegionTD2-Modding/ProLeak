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
}
