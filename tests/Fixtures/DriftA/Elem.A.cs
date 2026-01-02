namespace Fixtures.Net;

public class Elem
{
    public int x;

    public static Elem Read(INetworkReader reader) => new Elem { x = reader.ReadInt32() };

    public void Write(INetworkWriter writer) => writer.Write(x);
}

// The session ticket message, on the handshake tag as the game has it.
public class AuthenticateSessionTicketMessage
{
    public byte Tag => 0;

    public ushort Subject => 4;
}
