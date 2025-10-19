using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace ProLeak.Core.Distribution;

/// <summary>An RSA public key that may sign ProLeak releases.</summary>
public sealed class ReleaseKey
{
    internal ReleaseKey(byte[] modulus, byte[] exponent)
    {
        Modulus = modulus;
        Exponent = exponent;
    }

    internal byte[] Modulus { get; }
    internal byte[] Exponent { get; }

    /// <summary>The exact size of the modulus, in bits.</summary>
    public int Bits
    {
        get
        {
            if (Modulus.Length == 0) { return 0; }
            var top = 0;
            for (int b = Modulus[0]; b != 0; b >>= 1) { top++; }
            return (Modulus.Length - 1) * 8 + top;
        }
    }
}

/// <summary>
/// Release signatures: an RSA PKCS#1 v1.5 SHA-256 signature over <c>SHA256SUMS</c>, as
/// <c>openssl dgst -sha256 -sign</c> writes it. The public keys ship inside ProLeak.Core,
/// built in from <c>keys/*.pem</c>.
/// </summary>
public static class ReleaseKeys
{
    public const int MinBits = 3072;
    private const string ResourcePrefix = "ProLeak.Core.keys.";
    private static readonly byte[] RsaOid = { 0x2A, 0x86, 0x48, 0x86, 0xF7, 0x0D, 0x01, 0x01, 0x01 };

    /// <summary>The keys built into this ProLeak; empty when it was built without any.</summary>
    public static IReadOnlyList<ReleaseKey> Embedded()
    {
        var assembly = typeof(ReleaseKeys).Assembly;
        var keys = new List<ReleaseKey>();
        foreach (var name in assembly.GetManifestResourceNames().Where(n => n.StartsWith(ResourcePrefix, StringComparison.Ordinal)).OrderBy(n => n, StringComparer.Ordinal))
        {
            using var reader = new StreamReader(assembly.GetManifestResourceStream(name)!, Encoding.ASCII);
            keys.Add(Parse(reader.ReadToEnd()));
        }
        return keys;
    }

    /// <summary>
    /// The built-in keys, plus the key at <paramref name="devKeyPath"/> when one is given (the dev
    /// override). A dev key that cannot be read is left out, with a warning.
    /// </summary>
    public static IReadOnlyList<ReleaseKey> Trusted(string? devKeyPath, Action<string> warn)
    {
        var keys = Embedded().ToList();
        if (devKeyPath == null) { return keys; }
        try
        {
            keys.Add(Parse(File.ReadAllText(devKeyPath)));
        }
        catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is ArgumentException)
        {
            warn($"release_key {devKeyPath}: {e.Message}");
        }
        return keys;
    }

    /// <summary>
    /// Reads a PEM <c>PUBLIC KEY</c> (SubjectPublicKeyInfo) holding an RSA key of at least
    /// <see cref="MinBits"/> bits. Throws <see cref="ArgumentException"/> for anything else.
    /// </summary>
    public static ReleaseKey Parse(string pem)
    {
        const string begin = "-----BEGIN PUBLIC KEY-----";
        const string end = "-----END PUBLIC KEY-----";
        var b = pem.IndexOf(begin, StringComparison.Ordinal);
        var e = pem.IndexOf(end, StringComparison.Ordinal);
        if (b < 0 || e < b) { throw new ArgumentException("not a PEM public key"); }
        byte[] der;
        try
        {
            der = Convert.FromBase64String(pem.Substring(b + begin.Length, e - b - begin.Length));
        }
        catch (FormatException)
        {
            throw new ArgumentException("not a PEM public key");
        }
        var r = new Der(der);
        var spki = r.Sequence();
        r.End();
        var algorithm = spki.Sequence();
        if (!algorithm.Take(0x06).SequenceEqual(RsaOid)) { throw new ArgumentException("not an RSA key"); }
        var bits = spki.Take(0x03);
        spki.End();
        if (bits.Length < 1 || bits[0] != 0) { throw new ArgumentException("malformed key"); }
        var outer = new Der(bits.Skip(1).ToArray());
        var rsa = outer.Sequence();
        outer.End();
        var modulus = Unsigned(rsa.Take(0x02));
        var exponent = Unsigned(rsa.Take(0x02));
        rsa.End();
        if (!exponent.SequenceEqual(new byte[] { 0x01, 0x00, 0x01 })) { throw new ArgumentException("RSA exponent must be 65537"); }
        var key = new ReleaseKey(modulus, exponent);
        if (key.Bits < MinBits) { throw new ArgumentException($"RSA key of {key.Bits} bits; at least {MinBits} needed"); }
        return key;
    }

    /// <summary>True when one of <paramref name="keys"/> signed <paramref name="data"/>.</summary>
    public static bool Verify(byte[] data, byte[] signature, IEnumerable<ReleaseKey> keys)
    {
        foreach (var key in keys)
        {
            using var rsa = RSA.Create();
            try
            {
                rsa.ImportParameters(new RSAParameters { Modulus = key.Modulus, Exponent = key.Exponent });
                if (rsa.VerifyData(data, signature, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1)) { return true; }
            }
            catch (CryptographicException)
            {
                // A signature of the wrong length for this key: not this key's.
            }
        }
        return false;
    }

    private static byte[] Unsigned(byte[] integer)
    {
        var skip = 0;
        while (skip < integer.Length - 1 && integer[skip] == 0) { skip++; }
        return integer.Skip(skip).ToArray();
    }

    // Just enough DER to read a SubjectPublicKeyInfo; every read is bounds-checked.
    private sealed class Der
    {
        private readonly byte[] _data;
        private int _pos;

        public Der(byte[] data) => _data = data;

        public Der Sequence() => new(Take(0x30));

        public void End()
        {
            if (_pos != _data.Length) { throw new ArgumentException("malformed key"); }
        }

        public byte[] Take(byte tag)
        {
            if (_pos >= _data.Length || _data[_pos] != tag) { throw new ArgumentException("malformed key"); }
            _pos++;
            var length = Length();
            if (length > _data.Length - _pos) { throw new ArgumentException("malformed key"); }
            var value = new byte[length];
            Array.Copy(_data, _pos, value, 0, length);
            _pos += length;
            return value;
        }

        private int Length()
        {
            if (_pos >= _data.Length) { throw new ArgumentException("malformed key"); }
            int first = _data[_pos++];
            if (first < 0x80) { return first; }
            var count = first & 0x7F;
            if (count == 0 || count > 3) { throw new ArgumentException("malformed key"); }
            var length = 0;
            for (var i = 0; i < count; i++)
            {
                if (_pos >= _data.Length) { throw new ArgumentException("malformed key"); }
                length = (length << 8) | _data[_pos++];
            }
            return length;
        }
    }
}
