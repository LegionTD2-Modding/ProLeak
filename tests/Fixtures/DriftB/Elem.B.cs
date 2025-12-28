namespace Fixtures.Net;

public class Elem
{
    public int x;

    public static Elem Read(INetworkReader reader) => new Elem { x = reader.ReadInt32() + 1 };

    public void Write(INetworkWriter writer) => writer.Write(x - 1);
}
