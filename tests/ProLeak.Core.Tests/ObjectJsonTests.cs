using System.Collections.Generic;
using ProLeak.Core.Text;
using Xunit;

namespace ProLeak.Core.Tests;

public class ObjectJsonTests
{
    private enum Kind { Ground, Air }

    private readonly struct Spot
    {
        public Spot(float x, float z)
        {
            this.x = x;
            this.z = z;
        }

        public readonly float x;
        public readonly float z;
    }

    private struct Speed
    {
        public Speed(float value) => Value = value;
        public float Value { get; }
    }

    private sealed class Unit
    {
        public short unit = 7;
        public string? unitType = "peewee_unit_id";
        public Spot position = new(1.5f, 2f);
        public Kind kind = Kind.Air;
        public Speed speed = new(3f);
        public List<ushort> buffs = new() { 4, 5 };
        public Unit? next;
        private int hidden = 9;
        public int Hidden => hidden;
    }

    private sealed class Batch
    {
        public long currentTick = 1000;
        public IList<Unit> keyframesList = new List<Unit> { new() };
    }

    [Fact]
    public void PublicFieldsNestedObjectsListsAndEnumsBecomeJson()
    {
        Assert.Equal(
            "{\"currentTick\":1000,\"keyframesList\":[{\"unit\":7,\"unitType\":\"peewee_unit_id\",\"position\":{\"x\":1.5,\"z\":2},"
            + "\"kind\":\"Air\",\"speed\":{\"Value\":3},\"buffs\":[4,5],\"next\":null}]}",
            ObjectJson.Write(new Batch()));
    }

    [Fact]
    public void DeepGraphsStopAtTheDepthLimit()
    {
        var a = new Unit();
        a.next = a;                                              // a cycle
        var json = ObjectJson.Write(a, maxDepth: 3);
        Assert.Contains("\"next\":{\"unit\":7", json);
        Assert.Contains("\"...\"", json);
    }
}
