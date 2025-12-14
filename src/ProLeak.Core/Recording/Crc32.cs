namespace ProLeak.Core.Recording;

/// <summary>CRC-32 (IEEE 802.3, reflected, polynomial 0xEDB88320), fed in parts.</summary>
public sealed class Crc32
{
    private static readonly uint[] Table = MakeTable();
    private uint _state = 0xFFFFFFFFu;

    public void Update(byte[] bytes, int offset, int count)
    {
        var c = _state;
        for (var i = offset; i < offset + count; i++)
        {
            c = Table[(c ^ bytes[i]) & 0xFF] ^ (c >> 8);
        }
        _state = c;
    }

    /// <summary>The checksum of every byte so far.</summary>
    public uint Value => _state ^ 0xFFFFFFFFu;

    public static uint Of(byte[] bytes)
    {
        var crc = new Crc32();
        crc.Update(bytes, 0, bytes.Length);
        return crc.Value;
    }

    private static uint[] MakeTable()
    {
        var table = new uint[256];
        for (uint n = 0; n < 256; n++)
        {
            var c = n;
            for (var k = 0; k < 8; k++)
            {
                c = (c & 1) != 0 ? 0xEDB88320u ^ (c >> 1) : c >> 1;
            }
            table[n] = c;
        }
        return table;
    }
}
