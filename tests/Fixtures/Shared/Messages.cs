using System.Collections.Generic;
using System.Linq;

namespace Fixtures.Net;

// The shapes of the game's messages: a reader and a writer passed by ref, straight field reads,
// an extension reading a capped list of elements, and one message with a branch.
public interface INetworkWriter
{
    void Write(int value);
}

public interface INetworkReader
{
    int ReadInt32();
}

public static class Ext
{
    public static List<Elem> ReadCapped(this INetworkReader reader, int cap)
    {
        var n = reader.ReadInt32();
        var list = new List<Elem>();
        for (var i = 0; i < n && i < cap; i++)
        {
            list.Add(Elem.Read(reader));
        }
        return list;
    }

    public static void WriteCapped(this INetworkWriter writer, List<Elem> items, int cap)
    {
        writer.Write(items.Count);
        foreach (var e in items)
        {
            e.Write(writer);
        }
    }
}

public static class Lists
{
    public static int[] ReadInts(this INetworkReader reader)
    {
        var values = new int[reader.ReadInt32()];
        for (var i = 0; i < values.Length; i++)
        {
            values[i] = reader.ReadInt32();
        }
        return values;
    }
}

public abstract class GenericMessage
{
    public abstract void SerializePayload(ref INetworkWriter writer);

    public abstract void DeserializePayload(ref INetworkReader reader);
}

public class WaveMessage : GenericMessage
{
    public int waveNumber;

    public override void SerializePayload(ref INetworkWriter writer)
    {
        writer.Write(waveNumber);
    }

    public override void DeserializePayload(ref INetworkReader reader)
    {
        waveNumber = reader.ReadInt32();
    }
}

public class CappedMessage : GenericMessage
{
    public List<Elem> items = new();
    public int batch;

    public override void SerializePayload(ref INetworkWriter writer)
    {
        writer.WriteCapped(items, 22);
        writer.Write(batch);
    }

    public override void DeserializePayload(ref INetworkReader reader)
    {
        items = reader.ReadCapped(22);
        batch = reader.ReadInt32();
    }
}

public class BranchMessage : GenericMessage
{
    public int v;

    public override void SerializePayload(ref INetworkWriter writer)
    {
        writer.Write(v);
    }

    public override void DeserializePayload(ref INetworkReader reader)
    {
        v = reader.ReadInt32();
        if (v > 3)
        {
            v = 3;
        }
    }
}

public class ListMessage : GenericMessage
{
    public List<int> values = new();
    public string note = "";

    public override void SerializePayload(ref INetworkWriter writer)
    {
        writer.Write(values.Count);
    }

    public override void DeserializePayload(ref INetworkReader reader)
    {
        values = reader.ReadInts().ToList();
        note = "fixed";
    }
}
