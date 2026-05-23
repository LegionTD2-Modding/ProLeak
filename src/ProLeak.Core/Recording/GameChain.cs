using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;

namespace ProLeak.Core.Recording;

/// <summary>What checking a recording's chain found.</summary>
public enum ChainStatus
{
    /// <summary>The recording has no chain (an official game, or one recorded before chains).</summary>
    NotVerified,
    /// <summary>Every wave's state and the client's messages up to it match the chain.</summary>
    Intact,
    /// <summary>From <see cref="ChainCheck.Wave"/> on, the recording no longer matches its chain.</summary>
    Altered,
}

/// <summary>A recording's chain, checked: its status, the waves it covers, or the first that fails.</summary>
public sealed class ChainCheck
{
    public ChainCheck(ChainStatus status, int wave)
    {
        Status = status;
        Wave = wave;
    }

    public ChainStatus Status { get; }

    /// <summary>Intact: the waves the chain covers. Altered: the first wave that fails. Otherwise 0.</summary>
    public int Wave { get; }

    public override string ToString() => Status switch
    {
        ChainStatus.Intact => $"chain intact over {Wave} wave{(Wave == 1 ? "" : "s")}",
        ChainStatus.Altered => $"altered: wave {Wave} no longer matches",
        _ => "not verified",
    };
}

/// <summary>
/// A local game's chain: a salt, then for each wave a link, the SHA-256 of the previous link (the
/// salt for wave 1), the game's state as the wave ended and every client message recorded since
/// the previous state. The recording holds the states (<see cref="DemoKind.WaveState"/> records)
/// and its footer the salt and the links, so editing a state or a message breaks every link after
/// it. Anyone can compute a chain: without signatures it shows damage and naive edits only.
/// </summary>
public sealed class GameChain
{
    public const int SaltBytes = 32;

    private readonly List<byte[]> _commands = new();
    private readonly List<byte[]> _links = new();
    private byte[] _last;

    public GameChain(byte[] salt)
    {
        if (salt.Length != SaltBytes) { throw new ArgumentException($"a salt is {SaltBytes} bytes", nameof(salt)); }
        Salt = salt.ToArray();
        _last = Salt;
    }

    /// <summary>A chain on a salt of fresh random bytes.</summary>
    public static GameChain Start()
    {
        var salt = new byte[SaltBytes];
        using (var random = RandomNumberGenerator.Create()) { random.GetBytes(salt); }
        return new GameChain(salt);
    }

    public byte[] Salt { get; }

    public IReadOnlyList<byte[]> Links => _links;

    /// <summary>A client message recorded: it goes into the next link.</summary>
    public void Client(DemoRecord r) => _commands.Add(Command(r));

    /// <summary>A wave's state: the next link, which it returns.</summary>
    public byte[] State(byte[] state)
    {
        _last = Link(_last, state, _commands);
        _commands.Clear();
        _links.Add(_last);
        return _last;
    }

    // A client record as the chain reads it: its tick, tag and subject little endian, then its bytes.
    private static byte[] Command(DemoRecord r)
    {
        using var bytes = new MemoryStream();
        using (var w = new BinaryWriter(bytes))
        {
            w.Write(r.Tick);
            w.Write(r.Tag);
            w.Write(r.Subject);
            w.Write(r.Payload ?? Array.Empty<byte>());
        }
        return bytes.ToArray();
    }

    /// <summary>The link after <paramref name="previous"/>: each part with its length, so no two inputs read the same.</summary>
    public static byte[] Link(byte[] previous, byte[] state, IReadOnlyList<byte[]> commands)
    {
        using var bytes = new MemoryStream();
        using (var w = new BinaryWriter(bytes))
        {
            w.Write(previous);
            w.Write(state.Length);
            w.Write(state);
            w.Write(commands.Count);
            foreach (var c in commands)
            {
                w.Write(c.Length);
                w.Write(c);
            }
        }
        using var sha = SHA256.Create();
        return sha.ComputeHash(bytes.ToArray());
    }

    /// <summary>
    /// Checks a recording's records, in file order, against the salt and links its footer holds:
    /// each state record must give the next link from the client records before it.
    /// </summary>
    public static ChainCheck Check(byte[]? salt, IReadOnlyList<byte[]> links, IEnumerable<DemoRecord> records)
    {
        if (salt == null || salt.Length != SaltBytes) { return new ChainCheck(ChainStatus.NotVerified, 0); }
        var chain = new GameChain(salt);
        foreach (var r in records)
        {
            if (r.Kind == DemoKind.Client) { chain.Client(r); }
            else if (r.Kind == DemoKind.WaveState)
            {
                var wave = chain.Links.Count + 1;
                if (wave > links.Count || !chain.State(r.Payload ?? Array.Empty<byte>()).SequenceEqual(links[wave - 1]))
                {
                    return new ChainCheck(ChainStatus.Altered, wave);
                }
            }
        }
        return chain.Links.Count == links.Count
            ? new ChainCheck(ChainStatus.Intact, links.Count)
            : new ChainCheck(ChainStatus.Altered, chain.Links.Count + 1);
    }
}
