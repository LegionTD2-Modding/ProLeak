namespace Fixtures.Net;

public class Elem
{
    public int x;

    public static Elem Read(INetworkReader reader) => new Elem { x = reader.ReadInt32() + 1 };

    public void Write(INetworkWriter writer) => writer.Write(x - 1);
}

// The session ticket message moved off the handshake tag.
public class AuthenticateSessionTicketMessage
{
    public byte Tag => 1;

    public ushort Subject => 4;
}
