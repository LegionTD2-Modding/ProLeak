using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using ProLeak.Core.Net;
using Steamworks;

namespace ProLeak.Game.Net;

/// <summary>Steam's networking messages as the lobby's relay uses them.</summary>
internal sealed class SteamRelay : IRelayTransport
{
    private const int Channel = 0;
    private const int MessagesPerRead = 64;
    // Steam's k_nSteamNetworkingSend_ReliableNoNagle: sent at once, never held back to be grouped.
    private const int ReliableNow = 9;

    private readonly List<IDisposable> _callbacks = new();
    private readonly byte[] _packet = new byte[LobbyRelay.MostPacketBytes];
    private readonly IntPtr[] _received = new IntPtr[MessagesPerRead];

    public SteamRelay()
    {
        _callbacks.Add(Callback<SteamNetworkingMessagesSessionRequest_t>.Create(r =>
        {
            var identity = r.m_identityRemote;
            if (Accepts(identity.GetSteamID64())) { SteamNetworkingMessages.AcceptSessionWithUser(ref identity); }
        }));
        _callbacks.Add(Callback<SteamNetworkingMessagesSessionFailed_t>.Create(f => Failed?.Invoke(f.m_info.m_identityRemote.GetSteamID64())));
        SteamNetworkingUtils.InitRelayNetworkAccess();
    }

    public Func<ulong, bool> Accepts { get; set; } = _ => false;

    public event Action<ulong>? Failed;

    public RelaySend Send(ulong peer, byte[] bytes)
    {
        var identity = Identity(peer);
        var pinned = GCHandle.Alloc(bytes, GCHandleType.Pinned);
        try
        {
            return SteamNetworkingMessages.SendMessageToUser(ref identity, pinned.AddrOfPinnedObject(), Convert.ToUInt32(bytes.Length), ReliableNow, Channel) switch
            {
                EResult.k_EResultOK => RelaySend.Sent,
                EResult.k_EResultLimitExceeded => RelaySend.Full,
                _ => RelaySend.Broken,
            };
        }
        finally { pinned.Free(); }
    }

    public void Close(ulong peer)
    {
        var identity = Identity(peer);
        SteamNetworkingMessages.CloseSessionWithUser(ref identity);
    }

    public void Receive(Action<ulong, byte[], int> each)
    {
        int count;
        do
        {
            count = SteamNetworkingMessages.ReceiveMessagesOnChannel(Channel, _received, _received.Length);
            for (var i = 0; i < count; i++)
            {
                var message = SteamNetworkingMessage_t.FromIntPtr(_received[i]);
                try
                {
                    if (message.m_cbSize < 0 || message.m_cbSize > _packet.Length) { continue; }
                    Marshal.Copy(message.m_pData, _packet, 0, message.m_cbSize);
                    each(message.m_identityPeer.GetSteamID64(), _packet, message.m_cbSize);
                }
                finally { SteamNetworkingMessage_t.Release(_received[i]); }
            }
        }
        while (count == _received.Length);
    }

    private static SteamNetworkingIdentity Identity(ulong peer)
    {
        var identity = new SteamNetworkingIdentity();
        identity.SetSteamID64(peer);
        return identity;
    }

    public void Dispose()
    {
        foreach (var c in _callbacks) { c.Dispose(); }
        _callbacks.Clear();
    }
}
