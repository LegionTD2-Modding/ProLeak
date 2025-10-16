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
