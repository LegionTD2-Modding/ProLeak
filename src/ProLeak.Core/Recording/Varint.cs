using System;
using System.IO;

namespace ProLeak.Core.Recording;

/// <summary>LEB128 varints: unsigned, and zigzag for signed values.</summary>
public static class Varint
{
    private const int MostBytes = 10;

    public static void Write(Stream s, ulong v)
    {
        while (v >= 0x80)
        {
            s.WriteByte(Convert.ToByte((v & 0x7F) | 0x80));
            v >>= 7;
        }
        s.WriteByte(Convert.ToByte(v));
    }

    public static void WriteSigned(Stream s, long v) =>
        Write(s, BitConverter.ToUInt64(BitConverter.GetBytes((v << 1) ^ (v >> 63)), 0));

    /// <summary>Throws <see cref="EndOfStreamException"/> on a cut number, <see cref="InvalidDataException"/> past ten bytes.</summary>
    public static ulong Read(Stream s)
    {
        ulong v = 0;
        for (var i = 0; i < MostBytes; i++)
        {
            var b = s.ReadByte();
            if (b < 0) { throw new EndOfStreamException("the file ends inside a number"); }
            v |= Convert.ToUInt64(b & 0x7F) << (7 * i);
            if ((b & 0x80) == 0) { return v; }
        }
        throw new InvalidDataException("a number runs past ten bytes");
    }

    public static long ReadSigned(Stream s)
    {
        var u = Read(s);
        var half = BitConverter.ToInt64(BitConverter.GetBytes(u >> 1), 0);
        return (u & 1) == 0 ? half : ~half;
    }
}
