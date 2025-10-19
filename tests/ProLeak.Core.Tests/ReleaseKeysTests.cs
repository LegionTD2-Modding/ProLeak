using System;
using System.Diagnostics;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using ProLeak.Core.Distribution;
using Xunit;

namespace ProLeak.Core.Tests;

public class ReleaseKeysTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "proleak-keys-" + Guid.NewGuid().ToString("N"));

    public ReleaseKeysTests() => Directory.CreateDirectory(_dir);
    public void Dispose() => Directory.Delete(_dir, true);

    private static string Pem(RSA rsa) =>
        "-----BEGIN PUBLIC KEY-----\n" + Convert.ToBase64String(rsa.ExportSubjectPublicKeyInfo(), Base64FormattingOptions.InsertLineBreaks) +
        "\n-----END PUBLIC KEY-----\n";

    private static readonly byte[] Sums = Encoding.UTF8.GetBytes("abc  ProLeak_1.0.0.zip\n");

    [Fact]
    public void ASignatureFromTheKeyVerifies()
    {
        using var rsa = RSA.Create(3072);
        var key = ReleaseKeys.Parse(Pem(rsa));
        var sig = rsa.SignData(Sums, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        Assert.True(ReleaseKeys.Verify(Sums, sig, new[] { key }));
    }

    [Fact]
    public void TamperedDataOrAnotherKeyIsRefused()
    {
        using var rsa = RSA.Create(3072);
        using var other = RSA.Create(3072);
        var sig = rsa.SignData(Sums, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        var tampered = Encoding.UTF8.GetBytes("abd  ProLeak_1.0.0.zip\n");
        Assert.False(ReleaseKeys.Verify(tampered, sig, new[] { ReleaseKeys.Parse(Pem(rsa)) }));
        Assert.False(ReleaseKeys.Verify(Sums, sig, new[] { ReleaseKeys.Parse(Pem(other)) }));
        Assert.False(ReleaseKeys.Verify(Sums, sig, Array.Empty<ReleaseKey>()));
        Assert.False(ReleaseKeys.Verify(Sums, new byte[] { 1, 2, 3 }, new[] { ReleaseKeys.Parse(Pem(rsa)) }));
    }

    [Fact]
    public void AnyTrustedKeyMaySign()
    {
        using var old = RSA.Create(3072);
        using var current = RSA.Create(3072);
        var sig = current.SignData(Sums, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        Assert.True(ReleaseKeys.Verify(Sums, sig, new[] { ReleaseKeys.Parse(Pem(old)), ReleaseKeys.Parse(Pem(current)) }));
    }

    [Fact]
    public void ShortKeysAndOtherTextAreRefused()
    {
        using var small = RSA.Create(2048);
        Assert.Throws<ArgumentException>(() => ReleaseKeys.Parse(Pem(small)));
        Assert.Throws<ArgumentException>(() => ReleaseKeys.Parse("-----BEGIN PUBLIC KEY-----\nAAAA\n-----END PUBLIC KEY-----\n"));
        Assert.Throws<ArgumentException>(() => ReleaseKeys.Parse("not a key"));
        using var ec = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var ecPem = "-----BEGIN PUBLIC KEY-----\n" + Convert.ToBase64String(ec.ExportSubjectPublicKeyInfo()) + "\n-----END PUBLIC KEY-----\n";
        Assert.Throws<ArgumentException>(() => ReleaseKeys.Parse(ecPem));
    }

    private static byte[] Tlv(byte tag, byte[] value)
    {
        var len = value.Length < 0x80 ? new[] { Convert.ToByte(value.Length) }
            : new byte[] { 0x82, Convert.ToByte(value.Length >> 8), Convert.ToByte(value.Length & 0xFF) };
        var r = new byte[1 + len.Length + value.Length];
        r[0] = tag;
        len.CopyTo(r, 1);
        value.CopyTo(r, 1 + len.Length);
        return r;
    }

    private static byte[] Cat(params byte[][] parts)
    {
        var r = new System.Collections.Generic.List<byte>();
        foreach (var p in parts) { r.AddRange(p); }
        return r.ToArray();
    }

    private static string RawPem(byte[] modulus, byte[] exponent, byte[]? trailing = null)
    {
        var oid = new byte[] { 0x06, 0x09, 0x2A, 0x86, 0x48, 0x86, 0xF7, 0x0D, 0x01, 0x01, 0x01, 0x05, 0x00 };
        var rsa = Tlv(0x30, Cat(Tlv(0x02, Cat(new byte[] { 0 }, modulus)), Tlv(0x02, exponent)));
        var spki = Tlv(0x30, Cat(Tlv(0x30, oid), Tlv(0x03, Cat(new byte[] { 0 }, rsa))));
        return "-----BEGIN PUBLIC KEY-----\n" + Convert.ToBase64String(Cat(spki, trailing ?? Array.Empty<byte>())) + "\n-----END PUBLIC KEY-----\n";
    }

    private static byte[] Modulus(int bits)
    {
        var m = new byte[(bits + 7) / 8];
        new Random(1).NextBytes(m);
        m[0] = Convert.ToByte(1 << ((bits - 1) % 8));
        m[m.Length - 1] |= 1;
        return m;
    }

    [Fact]
    public void AWellFormedRawKeyParses() => Assert.Equal(3072, ReleaseKeys.Parse(RawPem(Modulus(3072), new byte[] { 1, 0, 1 })).Bits);

    [Fact]
    public void AWeakExponentIsRefused()
    {
        Assert.Throws<ArgumentException>(() => ReleaseKeys.Parse(RawPem(Modulus(3072), new byte[] { 1 })));
        Assert.Throws<ArgumentException>(() => ReleaseKeys.Parse(RawPem(Modulus(3072), new byte[] { 3 })));
        Assert.Throws<ArgumentException>(() => ReleaseKeys.Parse(RawPem(Modulus(3072), Array.Empty<byte>())));
    }

    [Fact]
    public void AModulusShortOfTheFloorByAFewBitsIsRefused() =>
        Assert.Throws<ArgumentException>(() => ReleaseKeys.Parse(RawPem(Modulus(3065), new byte[] { 1, 0, 1 })));

    [Fact]
    public void BytesAfterTheKeyAreRefused() =>
        Assert.Throws<ArgumentException>(() => ReleaseKeys.Parse(RawPem(Modulus(3072), new byte[] { 1, 0, 1 }, new byte[] { 0, 0 })));

    private string Run(string args)
    {
        var start = new ProcessStartInfo("openssl", args) { WorkingDirectory = _dir, RedirectStandardError = true, UseShellExecute = false };
        using var p = Process.Start(start)!;
        var err = p.StandardError.ReadToEnd();
        p.WaitForExit();
        Assert.True(p.ExitCode == 0, err);
        return err;
    }

    [Fact]
    public void AnOpensslSignatureVerifies()
    {
        Run("genpkey -algorithm RSA -pkeyopt rsa_keygen_bits:3072 -out key.pem");
        Run("pkey -in key.pem -pubout -out pub.pem");
        File.WriteAllBytes(Path.Combine(_dir, "SHA256SUMS"), Sums);
        Run("dgst -sha256 -sign key.pem -out SHA256SUMS.sig SHA256SUMS");
        var key = ReleaseKeys.Parse(File.ReadAllText(Path.Combine(_dir, "pub.pem")));
        Assert.True(ReleaseKeys.Verify(Sums, File.ReadAllBytes(Path.Combine(_dir, "SHA256SUMS.sig")), new[] { key }));
    }

    [Fact]
    public void TheDevKeyIsTrustedBesidesTheBuiltInOnes()
    {
        using var rsa = RSA.Create(3072);
        var path = Path.Combine(_dir, "dev.pem");
        File.WriteAllText(path, Pem(rsa));
        var warnings = new System.Collections.Generic.List<string>();
        var keys = ReleaseKeys.Trusted(path, warnings.Add);
        Assert.Equal(ReleaseKeys.Embedded().Count + 1, keys.Count);
        Assert.Empty(warnings);
        var sig = rsa.SignData(Sums, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        Assert.True(ReleaseKeys.Verify(Sums, sig, keys));
    }

    [Fact]
    public void AnUnreadableDevKeyIsSkippedWithAWarning()
    {
        var warnings = new System.Collections.Generic.List<string>();
        File.WriteAllText(Path.Combine(_dir, "bad.pem"), "nope");
        Assert.Equal(ReleaseKeys.Embedded().Count, ReleaseKeys.Trusted(Path.Combine(_dir, "bad.pem"), warnings.Add).Count);
        Assert.Equal(ReleaseKeys.Embedded().Count, ReleaseKeys.Trusted(Path.Combine(_dir, "missing.pem"), warnings.Add).Count);
        Assert.Equal(2, warnings.Count);
        Assert.Equal(ReleaseKeys.Embedded().Count, ReleaseKeys.Trusted(null, warnings.Add).Count);
    }

    [Fact]
    public void EveryCommittedKeyParses()
    {
        var dir = AppContext.BaseDirectory;
        while (!File.Exists(Path.Combine(dir, "versions.yml"))) { dir = Path.GetDirectoryName(dir)!; }
        var keys = Path.Combine(dir, "keys");
        foreach (var pem in Directory.Exists(keys) ? Directory.GetFiles(keys, "*.pem") : Array.Empty<string>())
        {
            ReleaseKeys.Parse(File.ReadAllText(pem));
        }
        Assert.Equal(Directory.Exists(keys) ? Directory.GetFiles(keys, "*.pem").Length : 0, ReleaseKeys.Embedded().Count);
    }
}
