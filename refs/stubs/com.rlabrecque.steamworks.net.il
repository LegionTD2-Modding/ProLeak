.module extern steam_api64
.module extern sdkencryptedappticket64
.assembly extern mscorlib
{
  .publickeytoken = (B7 7A 5C 56 19 34 E0 89 )                         // .z\V.4..
  .ver 4:0:0:0
}
.assembly extern System
{
  .publickeytoken = (B7 7A 5C 56 19 34 E0 89 )                         // .z\V.4..
  .ver 4:0:0:0
}
.assembly com.rlabrecque.steamworks.net
{
  .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilationRelaxationsAttribute::.ctor(int32)
           = {int32(8)}
  .custom instance void [mscorlib]System.Runtime.CompilerServices.RuntimeCompatibilityAttribute::.ctor()
           = {property bool 'WrapNonExceptionThrows' = bool(true)}
  .custom instance void [mscorlib]System.Runtime.CompilerServices.ReferenceAssemblyAttribute::.ctor()
           = {}
  .hash algorithm 0x00008004
  .ver 0:0:0:0
}
.module com.rlabrecque.steamworks.net.dll
.imagebase 0x00400000
.file alignment 0x00000200
.stackreserve 0x00100000
.subsystem 0x0003       // WINDOWS_CUI
.corflags 0x00000001    //  ILONLY
.class public abstract auto ansi sealed beforefieldinit Steamworks.SteamFriends
       extends [mscorlib]System.Object
{
  .method public hidebysig static int32  GetFriendCount(valuetype Steamworks.EFriendFlags iFriendFlags) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method SteamFriends::GetFriendCount
  .method public hidebysig static valuetype Steamworks.CSteamID
          GetFriendByIndex(int32 iFriend,
                           valuetype Steamworks.EFriendFlags iFriendFlags) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method SteamFriends::GetFriendByIndex
  .method public hidebysig static valuetype Steamworks.EPersonaState
          GetFriendPersonaState(valuetype Steamworks.CSteamID steamIDFriend) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method SteamFriends::GetFriendPersonaState
  .method public hidebysig static string
          GetFriendPersonaName(valuetype Steamworks.CSteamID steamIDFriend) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method SteamFriends::GetFriendPersonaName
  .method public hidebysig static bool  SetRichPresence(string pchKey,
                                                        string pchValue) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method SteamFriends::SetRichPresence
  .method public hidebysig static string
          GetFriendRichPresence(valuetype Steamworks.CSteamID steamIDFriend,
                                string pchKey) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method SteamFriends::GetFriendRichPresence
} // end of class Steamworks.SteamFriends
.class public abstract auto ansi sealed beforefieldinit Steamworks.SteamMatchmaking
       extends [mscorlib]System.Object
{
  .method public hidebysig static valuetype Steamworks.SteamAPICall_t
          CreateLobby(valuetype Steamworks.ELobbyType eLobbyType,
                      int32 cMaxMembers) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method SteamMatchmaking::CreateLobby
  .method public hidebysig static valuetype Steamworks.SteamAPICall_t
          JoinLobby(valuetype Steamworks.CSteamID steamIDLobby) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method SteamMatchmaking::JoinLobby
  .method public hidebysig static void  LeaveLobby(valuetype Steamworks.CSteamID steamIDLobby) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method SteamMatchmaking::LeaveLobby
  .method public hidebysig static bool  InviteUserToLobby(valuetype Steamworks.CSteamID steamIDLobby,
                                                          valuetype Steamworks.CSteamID steamIDInvitee) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method SteamMatchmaking::InviteUserToLobby
  .method public hidebysig static int32  GetNumLobbyMembers(valuetype Steamworks.CSteamID steamIDLobby) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method SteamMatchmaking::GetNumLobbyMembers
  .method public hidebysig static valuetype Steamworks.CSteamID
          GetLobbyMemberByIndex(valuetype Steamworks.CSteamID steamIDLobby,
                                int32 iMember) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method SteamMatchmaking::GetLobbyMemberByIndex
  .method public hidebysig static string
          GetLobbyData(valuetype Steamworks.CSteamID steamIDLobby,
                       string pchKey) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method SteamMatchmaking::GetLobbyData
  .method public hidebysig static bool  SetLobbyData(valuetype Steamworks.CSteamID steamIDLobby,
                                                     string pchKey,
                                                     string pchValue) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method SteamMatchmaking::SetLobbyData
  .method public hidebysig static string
          GetLobbyMemberData(valuetype Steamworks.CSteamID steamIDLobby,
                             valuetype Steamworks.CSteamID steamIDUser,
                             string pchKey) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method SteamMatchmaking::GetLobbyMemberData
  .method public hidebysig static void  SetLobbyMemberData(valuetype Steamworks.CSteamID steamIDLobby,
                                                           string pchKey,
                                                           string pchValue) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method SteamMatchmaking::SetLobbyMemberData
  .method public hidebysig static bool  SendLobbyChatMsg(valuetype Steamworks.CSteamID steamIDLobby,
                                                         uint8[] pvMsgBody,
                                                         int32 cubMsgBody) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method SteamMatchmaking::SendLobbyChatMsg
  .method public hidebysig static int32  GetLobbyChatEntry(valuetype Steamworks.CSteamID steamIDLobby,
                                                           int32 iChatID,
                                                           [out] valuetype Steamworks.CSteamID& pSteamIDUser,
                                                           uint8[] pvData,
                                                           int32 cubData,
                                                           [out] valuetype Steamworks.EChatEntryType& peChatEntryType) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method SteamMatchmaking::GetLobbyChatEntry
  .method public hidebysig static valuetype Steamworks.CSteamID
          GetLobbyOwner(valuetype Steamworks.CSteamID steamIDLobby) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method SteamMatchmaking::GetLobbyOwner
  .method public hidebysig static bool  SetLobbyOwner(valuetype Steamworks.CSteamID steamIDLobby,
                                                      valuetype Steamworks.CSteamID steamIDNewOwner) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method SteamMatchmaking::SetLobbyOwner
} // end of class Steamworks.SteamMatchmaking
.class public abstract auto ansi sealed beforefieldinit Steamworks.SteamNetworkingMessages
       extends [mscorlib]System.Object
{
  .method public hidebysig static valuetype Steamworks.EResult
          SendMessageToUser(valuetype Steamworks.SteamNetworkingIdentity& identityRemote,
                            native int pubData,
                            uint32 cubData,
                            int32 nSendFlags,
                            int32 nRemoteChannel) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method SteamNetworkingMessages::SendMessageToUser
  .method public hidebysig static int32  ReceiveMessagesOnChannel(int32 nLocalChannel,
                                                                  native int[] ppOutMessages,
                                                                  int32 nMaxMessages) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method SteamNetworkingMessages::ReceiveMessagesOnChannel
  .method public hidebysig static bool  AcceptSessionWithUser(valuetype Steamworks.SteamNetworkingIdentity& identityRemote) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method SteamNetworkingMessages::AcceptSessionWithUser
  .method public hidebysig static bool  CloseSessionWithUser(valuetype Steamworks.SteamNetworkingIdentity& identityRemote) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method SteamNetworkingMessages::CloseSessionWithUser
} // end of class Steamworks.SteamNetworkingMessages
.class public abstract auto ansi sealed beforefieldinit Steamworks.SteamNetworkingUtils
       extends [mscorlib]System.Object
{
  .method public hidebysig static void  InitRelayNetworkAccess() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method SteamNetworkingUtils::InitRelayNetworkAccess
} // end of class Steamworks.SteamNetworkingUtils
.class public abstract auto ansi sealed beforefieldinit Steamworks.SteamUser
       extends [mscorlib]System.Object
{
  .method public hidebysig static valuetype Steamworks.CSteamID
          GetSteamID() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method SteamUser::GetSteamID
} // end of class Steamworks.SteamUser
.class public sequential ansi sealed beforefieldinit Steamworks.PersonaStateChange_t
       extends [mscorlib]System.ValueType
{
  .pack 8
  .size 0
  .field public static literal int32 k_iCallback = int32(0x00000130)
  .field public uint64 m_ulSteamID
  .field public valuetype Steamworks.EPersonaChange m_nChangeFlags
} // end of class Steamworks.PersonaStateChange_t
.class public sequential ansi sealed beforefieldinit Steamworks.GameLobbyJoinRequested_t
       extends [mscorlib]System.ValueType
{
  .pack 8
  .size 0
  .field public static literal int32 k_iCallback = int32(0x0000014D)
  .field public valuetype Steamworks.CSteamID m_steamIDLobby
  .field public valuetype Steamworks.CSteamID m_steamIDFriend
} // end of class Steamworks.GameLobbyJoinRequested_t
.class public sequential ansi sealed beforefieldinit Steamworks.LobbyEnter_t
       extends [mscorlib]System.ValueType
{
  .pack 8
  .size 0
  .field public static literal int32 k_iCallback = int32(0x000001F8)
  .field public uint64 m_ulSteamIDLobby
  .field public uint32 m_rgfChatPermissions
  .field public  marshal( int8) bool m_bLocked
  .field public uint32 m_EChatRoomEnterResponse
} // end of class Steamworks.LobbyEnter_t
.class public sequential ansi sealed beforefieldinit Steamworks.LobbyDataUpdate_t
       extends [mscorlib]System.ValueType
{
  .pack 8
  .size 0
  .field public static literal int32 k_iCallback = int32(0x000001F9)
  .field public uint64 m_ulSteamIDLobby
  .field public uint64 m_ulSteamIDMember
  .field public uint8 m_bSuccess
} // end of class Steamworks.LobbyDataUpdate_t
.class public sequential ansi sealed beforefieldinit Steamworks.LobbyChatUpdate_t
       extends [mscorlib]System.ValueType
{
  .pack 8
  .size 0
  .field public static literal int32 k_iCallback = int32(0x000001FA)
  .field public uint64 m_ulSteamIDLobby
  .field public uint64 m_ulSteamIDUserChanged
  .field public uint64 m_ulSteamIDMakingChange
  .field public uint32 m_rgfChatMemberStateChange
} // end of class Steamworks.LobbyChatUpdate_t
.class public sequential ansi sealed beforefieldinit Steamworks.LobbyChatMsg_t
       extends [mscorlib]System.ValueType
{
  .pack 8
  .size 0
  .field public static literal int32 k_iCallback = int32(0x000001FB)
  .field public uint64 m_ulSteamIDLobby
  .field public uint64 m_ulSteamIDUser
  .field public uint8 m_eChatEntryType
  .field public uint32 m_iChatID
} // end of class Steamworks.LobbyChatMsg_t
.class public sequential ansi sealed beforefieldinit Steamworks.LobbyCreated_t
       extends [mscorlib]System.ValueType
{
  .pack 8
  .size 0
  .field public static literal int32 k_iCallback = int32(0x00000201)
  .field public valuetype Steamworks.EResult m_eResult
  .field public uint64 m_ulSteamIDLobby
} // end of class Steamworks.LobbyCreated_t
.class public sequential ansi sealed beforefieldinit Steamworks.SteamNetworkingMessagesSessionRequest_t
       extends [mscorlib]System.ValueType
{
  .pack 8
  .size 0
  .field public static literal int32 k_iCallback = int32(0x000004E3)
  .field public valuetype Steamworks.SteamNetworkingIdentity m_identityRemote
} // end of class Steamworks.SteamNetworkingMessagesSessionRequest_t
.class public sequential ansi sealed beforefieldinit Steamworks.SteamNetworkingMessagesSessionFailed_t
       extends [mscorlib]System.ValueType
{
  .pack 8
  .size 0
  .field public static literal int32 k_iCallback = int32(0x000004E4)
  .field public valuetype Steamworks.SteamNetConnectionInfo_t m_info
} // end of class Steamworks.SteamNetworkingMessagesSessionFailed_t
.class public auto ansi sealed Steamworks.EPersonaState
       extends [mscorlib]System.Enum
{
  .field public specialname rtspecialname int32 value__
  .field public static literal valuetype Steamworks.EPersonaState k_EPersonaStateOffline = int32(0x00000000)
  .field public static literal valuetype Steamworks.EPersonaState k_EPersonaStateOnline = int32(0x00000001)
  .field public static literal valuetype Steamworks.EPersonaState k_EPersonaStateBusy = int32(0x00000002)
  .field public static literal valuetype Steamworks.EPersonaState k_EPersonaStateAway = int32(0x00000003)
  .field public static literal valuetype Steamworks.EPersonaState k_EPersonaStateSnooze = int32(0x00000004)
  .field public static literal valuetype Steamworks.EPersonaState k_EPersonaStateLookingToTrade = int32(0x00000005)
  .field public static literal valuetype Steamworks.EPersonaState k_EPersonaStateLookingToPlay = int32(0x00000006)
  .field public static literal valuetype Steamworks.EPersonaState k_EPersonaStateInvisible = int32(0x00000007)
  .field public static literal valuetype Steamworks.EPersonaState k_EPersonaStateMax = int32(0x00000008)
} // end of class Steamworks.EPersonaState
.class public auto ansi sealed Steamworks.EFriendFlags
       extends [mscorlib]System.Enum
{
  .custom instance void [mscorlib]System.FlagsAttribute::.ctor() = {}
  .field public specialname rtspecialname int32 value__
  .field public static literal valuetype Steamworks.EFriendFlags k_EFriendFlagNone = int32(0x00000000)
  .field public static literal valuetype Steamworks.EFriendFlags k_EFriendFlagBlocked = int32(0x00000001)
  .field public static literal valuetype Steamworks.EFriendFlags k_EFriendFlagFriendshipRequested = int32(0x00000002)
  .field public static literal valuetype Steamworks.EFriendFlags k_EFriendFlagImmediate = int32(0x00000004)
  .field public static literal valuetype Steamworks.EFriendFlags k_EFriendFlagClanMember = int32(0x00000008)
  .field public static literal valuetype Steamworks.EFriendFlags k_EFriendFlagOnGameServer = int32(0x00000010)
  .field public static literal valuetype Steamworks.EFriendFlags k_EFriendFlagRequestingFriendship = int32(0x00000080)
  .field public static literal valuetype Steamworks.EFriendFlags k_EFriendFlagRequestingInfo = int32(0x00000100)
  .field public static literal valuetype Steamworks.EFriendFlags k_EFriendFlagIgnored = int32(0x00000200)
  .field public static literal valuetype Steamworks.EFriendFlags k_EFriendFlagIgnoredFriend = int32(0x00000400)
  .field public static literal valuetype Steamworks.EFriendFlags k_EFriendFlagChatMember = int32(0x00001000)
  .field public static literal valuetype Steamworks.EFriendFlags k_EFriendFlagAll = int32(0x0000FFFF)
} // end of class Steamworks.EFriendFlags
.class public auto ansi sealed Steamworks.EPersonaChange
       extends [mscorlib]System.Enum
{
  .custom instance void [mscorlib]System.FlagsAttribute::.ctor() = {}
  .field public specialname rtspecialname int32 value__
  .field public static literal valuetype Steamworks.EPersonaChange k_EPersonaChangeName = int32(0x00000001)
  .field public static literal valuetype Steamworks.EPersonaChange k_EPersonaChangeStatus = int32(0x00000002)
  .field public static literal valuetype Steamworks.EPersonaChange k_EPersonaChangeComeOnline = int32(0x00000004)
  .field public static literal valuetype Steamworks.EPersonaChange k_EPersonaChangeGoneOffline = int32(0x00000008)
  .field public static literal valuetype Steamworks.EPersonaChange k_EPersonaChangeGamePlayed = int32(0x00000010)
  .field public static literal valuetype Steamworks.EPersonaChange k_EPersonaChangeGameServer = int32(0x00000020)
  .field public static literal valuetype Steamworks.EPersonaChange k_EPersonaChangeAvatar = int32(0x00000040)
  .field public static literal valuetype Steamworks.EPersonaChange k_EPersonaChangeJoinedSource = int32(0x00000080)
  .field public static literal valuetype Steamworks.EPersonaChange k_EPersonaChangeLeftSource = int32(0x00000100)
  .field public static literal valuetype Steamworks.EPersonaChange k_EPersonaChangeRelationshipChanged = int32(0x00000200)
  .field public static literal valuetype Steamworks.EPersonaChange k_EPersonaChangeNameFirstSet = int32(0x00000400)
  .field public static literal valuetype Steamworks.EPersonaChange k_EPersonaChangeBroadcast = int32(0x00000800)
  .field public static literal valuetype Steamworks.EPersonaChange k_EPersonaChangeNickname = int32(0x00001000)
  .field public static literal valuetype Steamworks.EPersonaChange k_EPersonaChangeSteamLevel = int32(0x00002000)
  .field public static literal valuetype Steamworks.EPersonaChange k_EPersonaChangeRichPresence = int32(0x00004000)
} // end of class Steamworks.EPersonaChange
.class public auto ansi sealed Steamworks.ELobbyType
       extends [mscorlib]System.Enum
{
  .field public specialname rtspecialname int32 value__
  .field public static literal valuetype Steamworks.ELobbyType k_ELobbyTypePrivate = int32(0x00000000)
  .field public static literal valuetype Steamworks.ELobbyType k_ELobbyTypeFriendsOnly = int32(0x00000001)
  .field public static literal valuetype Steamworks.ELobbyType k_ELobbyTypePublic = int32(0x00000002)
  .field public static literal valuetype Steamworks.ELobbyType k_ELobbyTypeInvisible = int32(0x00000003)
  .field public static literal valuetype Steamworks.ELobbyType k_ELobbyTypePrivateUnique = int32(0x00000004)
} // end of class Steamworks.ELobbyType
.class public auto ansi sealed Steamworks.EResult
       extends [mscorlib]System.Enum
{
  .field public specialname rtspecialname int32 value__
  .field public static literal valuetype Steamworks.EResult k_EResultNone = int32(0x00000000)
  .field public static literal valuetype Steamworks.EResult k_EResultOK = int32(0x00000001)
  .field public static literal valuetype Steamworks.EResult k_EResultFail = int32(0x00000002)
  .field public static literal valuetype Steamworks.EResult k_EResultNoConnection = int32(0x00000003)
  .field public static literal valuetype Steamworks.EResult k_EResultInvalidPassword = int32(0x00000005)
  .field public static literal valuetype Steamworks.EResult k_EResultLoggedInElsewhere = int32(0x00000006)
  .field public static literal valuetype Steamworks.EResult k_EResultInvalidProtocolVer = int32(0x00000007)
  .field public static literal valuetype Steamworks.EResult k_EResultInvalidParam = int32(0x00000008)
  .field public static literal valuetype Steamworks.EResult k_EResultFileNotFound = int32(0x00000009)
  .field public static literal valuetype Steamworks.EResult k_EResultBusy = int32(0x0000000A)
  .field public static literal valuetype Steamworks.EResult k_EResultInvalidState = int32(0x0000000B)
  .field public static literal valuetype Steamworks.EResult k_EResultInvalidName = int32(0x0000000C)
  .field public static literal valuetype Steamworks.EResult k_EResultInvalidEmail = int32(0x0000000D)
  .field public static literal valuetype Steamworks.EResult k_EResultDuplicateName = int32(0x0000000E)
  .field public static literal valuetype Steamworks.EResult k_EResultAccessDenied = int32(0x0000000F)
  .field public static literal valuetype Steamworks.EResult k_EResultTimeout = int32(0x00000010)
  .field public static literal valuetype Steamworks.EResult k_EResultBanned = int32(0x00000011)
  .field public static literal valuetype Steamworks.EResult k_EResultAccountNotFound = int32(0x00000012)
  .field public static literal valuetype Steamworks.EResult k_EResultInvalidSteamID = int32(0x00000013)
  .field public static literal valuetype Steamworks.EResult k_EResultServiceUnavailable = int32(0x00000014)
  .field public static literal valuetype Steamworks.EResult k_EResultNotLoggedOn = int32(0x00000015)
  .field public static literal valuetype Steamworks.EResult k_EResultPending = int32(0x00000016)
  .field public static literal valuetype Steamworks.EResult k_EResultEncryptionFailure = int32(0x00000017)
  .field public static literal valuetype Steamworks.EResult k_EResultInsufficientPrivilege = int32(0x00000018)
  .field public static literal valuetype Steamworks.EResult k_EResultLimitExceeded = int32(0x00000019)
  .field public static literal valuetype Steamworks.EResult k_EResultRevoked = int32(0x0000001A)
  .field public static literal valuetype Steamworks.EResult k_EResultExpired = int32(0x0000001B)
  .field public static literal valuetype Steamworks.EResult k_EResultAlreadyRedeemed = int32(0x0000001C)
  .field public static literal valuetype Steamworks.EResult k_EResultDuplicateRequest = int32(0x0000001D)
  .field public static literal valuetype Steamworks.EResult k_EResultAlreadyOwned = int32(0x0000001E)
  .field public static literal valuetype Steamworks.EResult k_EResultIPNotFound = int32(0x0000001F)
  .field public static literal valuetype Steamworks.EResult k_EResultPersistFailed = int32(0x00000020)
  .field public static literal valuetype Steamworks.EResult k_EResultLockingFailed = int32(0x00000021)
  .field public static literal valuetype Steamworks.EResult k_EResultLogonSessionReplaced = int32(0x00000022)
  .field public static literal valuetype Steamworks.EResult k_EResultConnectFailed = int32(0x00000023)
  .field public static literal valuetype Steamworks.EResult k_EResultHandshakeFailed = int32(0x00000024)
  .field public static literal valuetype Steamworks.EResult k_EResultIOFailure = int32(0x00000025)
  .field public static literal valuetype Steamworks.EResult k_EResultRemoteDisconnect = int32(0x00000026)
  .field public static literal valuetype Steamworks.EResult k_EResultShoppingCartNotFound = int32(0x00000027)
  .field public static literal valuetype Steamworks.EResult k_EResultBlocked = int32(0x00000028)
  .field public static literal valuetype Steamworks.EResult k_EResultIgnored = int32(0x00000029)
  .field public static literal valuetype Steamworks.EResult k_EResultNoMatch = int32(0x0000002A)
  .field public static literal valuetype Steamworks.EResult k_EResultAccountDisabled = int32(0x0000002B)
  .field public static literal valuetype Steamworks.EResult k_EResultServiceReadOnly = int32(0x0000002C)
  .field public static literal valuetype Steamworks.EResult k_EResultAccountNotFeatured = int32(0x0000002D)
  .field public static literal valuetype Steamworks.EResult k_EResultAdministratorOK = int32(0x0000002E)
  .field public static literal valuetype Steamworks.EResult k_EResultContentVersion = int32(0x0000002F)
  .field public static literal valuetype Steamworks.EResult k_EResultTryAnotherCM = int32(0x00000030)
  .field public static literal valuetype Steamworks.EResult k_EResultPasswordRequiredToKickSession = int32(0x00000031)
  .field public static literal valuetype Steamworks.EResult k_EResultAlreadyLoggedInElsewhere = int32(0x00000032)
  .field public static literal valuetype Steamworks.EResult k_EResultSuspended = int32(0x00000033)
  .field public static literal valuetype Steamworks.EResult k_EResultCancelled = int32(0x00000034)
  .field public static literal valuetype Steamworks.EResult k_EResultDataCorruption = int32(0x00000035)
  .field public static literal valuetype Steamworks.EResult k_EResultDiskFull = int32(0x00000036)
  .field public static literal valuetype Steamworks.EResult k_EResultRemoteCallFailed = int32(0x00000037)
  .field public static literal valuetype Steamworks.EResult k_EResultPasswordUnset = int32(0x00000038)
  .field public static literal valuetype Steamworks.EResult k_EResultExternalAccountUnlinked = int32(0x00000039)
  .field public static literal valuetype Steamworks.EResult k_EResultPSNTicketInvalid = int32(0x0000003A)
  .field public static literal valuetype Steamworks.EResult k_EResultExternalAccountAlreadyLinked = int32(0x0000003B)
  .field public static literal valuetype Steamworks.EResult k_EResultRemoteFileConflict = int32(0x0000003C)
  .field public static literal valuetype Steamworks.EResult k_EResultIllegalPassword = int32(0x0000003D)
  .field public static literal valuetype Steamworks.EResult k_EResultSameAsPreviousValue = int32(0x0000003E)
  .field public static literal valuetype Steamworks.EResult k_EResultAccountLogonDenied = int32(0x0000003F)
  .field public static literal valuetype Steamworks.EResult k_EResultCannotUseOldPassword = int32(0x00000040)
  .field public static literal valuetype Steamworks.EResult k_EResultInvalidLoginAuthCode = int32(0x00000041)
  .field public static literal valuetype Steamworks.EResult k_EResultAccountLogonDeniedNoMail = int32(0x00000042)
  .field public static literal valuetype Steamworks.EResult k_EResultHardwareNotCapableOfIPT = int32(0x00000043)
  .field public static literal valuetype Steamworks.EResult k_EResultIPTInitError = int32(0x00000044)
  .field public static literal valuetype Steamworks.EResult k_EResultParentalControlRestricted = int32(0x00000045)
  .field public static literal valuetype Steamworks.EResult k_EResultFacebookQueryError = int32(0x00000046)
  .field public static literal valuetype Steamworks.EResult k_EResultExpiredLoginAuthCode = int32(0x00000047)
  .field public static literal valuetype Steamworks.EResult k_EResultIPLoginRestrictionFailed = int32(0x00000048)
  .field public static literal valuetype Steamworks.EResult k_EResultAccountLockedDown = int32(0x00000049)
  .field public static literal valuetype Steamworks.EResult k_EResultAccountLogonDeniedVerifiedEmailRequired = int32(0x0000004A)
  .field public static literal valuetype Steamworks.EResult k_EResultNoMatchingURL = int32(0x0000004B)
  .field public static literal valuetype Steamworks.EResult k_EResultBadResponse = int32(0x0000004C)
  .field public static literal valuetype Steamworks.EResult k_EResultRequirePasswordReEntry = int32(0x0000004D)
  .field public static literal valuetype Steamworks.EResult k_EResultValueOutOfRange = int32(0x0000004E)
  .field public static literal valuetype Steamworks.EResult k_EResultUnexpectedError = int32(0x0000004F)
  .field public static literal valuetype Steamworks.EResult k_EResultDisabled = int32(0x00000050)
  .field public static literal valuetype Steamworks.EResult k_EResultInvalidCEGSubmission = int32(0x00000051)
  .field public static literal valuetype Steamworks.EResult k_EResultRestrictedDevice = int32(0x00000052)
  .field public static literal valuetype Steamworks.EResult k_EResultRegionLocked = int32(0x00000053)
  .field public static literal valuetype Steamworks.EResult k_EResultRateLimitExceeded = int32(0x00000054)
  .field public static literal valuetype Steamworks.EResult k_EResultAccountLoginDeniedNeedTwoFactor = int32(0x00000055)
  .field public static literal valuetype Steamworks.EResult k_EResultItemDeleted = int32(0x00000056)
  .field public static literal valuetype Steamworks.EResult k_EResultAccountLoginDeniedThrottle = int32(0x00000057)
  .field public static literal valuetype Steamworks.EResult k_EResultTwoFactorCodeMismatch = int32(0x00000058)
  .field public static literal valuetype Steamworks.EResult k_EResultTwoFactorActivationCodeMismatch = int32(0x00000059)
  .field public static literal valuetype Steamworks.EResult k_EResultAccountAssociatedToMultiplePartners = int32(0x0000005A)
  .field public static literal valuetype Steamworks.EResult k_EResultNotModified = int32(0x0000005B)
  .field public static literal valuetype Steamworks.EResult k_EResultNoMobileDevice = int32(0x0000005C)
  .field public static literal valuetype Steamworks.EResult k_EResultTimeNotSynced = int32(0x0000005D)
  .field public static literal valuetype Steamworks.EResult k_EResultSmsCodeFailed = int32(0x0000005E)
  .field public static literal valuetype Steamworks.EResult k_EResultAccountLimitExceeded = int32(0x0000005F)
  .field public static literal valuetype Steamworks.EResult k_EResultAccountActivityLimitExceeded = int32(0x00000060)
  .field public static literal valuetype Steamworks.EResult k_EResultPhoneActivityLimitExceeded = int32(0x00000061)
  .field public static literal valuetype Steamworks.EResult k_EResultRefundToWallet = int32(0x00000062)
  .field public static literal valuetype Steamworks.EResult k_EResultEmailSendFailure = int32(0x00000063)
  .field public static literal valuetype Steamworks.EResult k_EResultNotSettled = int32(0x00000064)
  .field public static literal valuetype Steamworks.EResult k_EResultNeedCaptcha = int32(0x00000065)
  .field public static literal valuetype Steamworks.EResult k_EResultGSLTDenied = int32(0x00000066)
  .field public static literal valuetype Steamworks.EResult k_EResultGSOwnerDenied = int32(0x00000067)
  .field public static literal valuetype Steamworks.EResult k_EResultInvalidItemType = int32(0x00000068)
  .field public static literal valuetype Steamworks.EResult k_EResultIPBanned = int32(0x00000069)
  .field public static literal valuetype Steamworks.EResult k_EResultGSLTExpired = int32(0x0000006A)
  .field public static literal valuetype Steamworks.EResult k_EResultInsufficientFunds = int32(0x0000006B)
  .field public static literal valuetype Steamworks.EResult k_EResultTooManyPending = int32(0x0000006C)
  .field public static literal valuetype Steamworks.EResult k_EResultNoSiteLicensesFound = int32(0x0000006D)
  .field public static literal valuetype Steamworks.EResult k_EResultWGNetworkSendExceeded = int32(0x0000006E)
  .field public static literal valuetype Steamworks.EResult k_EResultAccountNotFriends = int32(0x0000006F)
  .field public static literal valuetype Steamworks.EResult k_EResultLimitedUserAccount = int32(0x00000070)
  .field public static literal valuetype Steamworks.EResult k_EResultCantRemoveItem = int32(0x00000071)
  .field public static literal valuetype Steamworks.EResult k_EResultAccountDeleted = int32(0x00000072)
  .field public static literal valuetype Steamworks.EResult k_EResultExistingUserCancelledLicense = int32(0x00000073)
  .field public static literal valuetype Steamworks.EResult k_EResultCommunityCooldown = int32(0x00000074)
  .field public static literal valuetype Steamworks.EResult k_EResultNoLauncherSpecified = int32(0x00000075)
  .field public static literal valuetype Steamworks.EResult k_EResultMustAgreeToSSA = int32(0x00000076)
  .field public static literal valuetype Steamworks.EResult k_EResultLauncherMigrated = int32(0x00000077)
  .field public static literal valuetype Steamworks.EResult k_EResultSteamRealmMismatch = int32(0x00000078)
  .field public static literal valuetype Steamworks.EResult k_EResultInvalidSignature = int32(0x00000079)
  .field public static literal valuetype Steamworks.EResult k_EResultParseFailure = int32(0x0000007A)
  .field public static literal valuetype Steamworks.EResult k_EResultNoVerifiedPhone = int32(0x0000007B)
  .field public static literal valuetype Steamworks.EResult k_EResultInsufficientBattery = int32(0x0000007C)
  .field public static literal valuetype Steamworks.EResult k_EResultChargerRequired = int32(0x0000007D)
  .field public static literal valuetype Steamworks.EResult k_EResultCachedCredentialInvalid = int32(0x0000007E)
  .field public static literal valuetype Steamworks.EResult K_EResultPhoneNumberIsVOIP = int32(0x0000007F)
} // end of class Steamworks.EResult
.class public auto ansi sealed Steamworks.EChatEntryType
       extends [mscorlib]System.Enum
{
  .field public specialname rtspecialname int32 value__
  .field public static literal valuetype Steamworks.EChatEntryType k_EChatEntryTypeInvalid = int32(0x00000000)
  .field public static literal valuetype Steamworks.EChatEntryType k_EChatEntryTypeChatMsg = int32(0x00000001)
  .field public static literal valuetype Steamworks.EChatEntryType k_EChatEntryTypeTyping = int32(0x00000002)
  .field public static literal valuetype Steamworks.EChatEntryType k_EChatEntryTypeInviteGame = int32(0x00000003)
  .field public static literal valuetype Steamworks.EChatEntryType k_EChatEntryTypeEmote = int32(0x00000004)
  .field public static literal valuetype Steamworks.EChatEntryType k_EChatEntryTypeLeftConversation = int32(0x00000006)
  .field public static literal valuetype Steamworks.EChatEntryType k_EChatEntryTypeEntered = int32(0x00000007)
  .field public static literal valuetype Steamworks.EChatEntryType k_EChatEntryTypeWasKicked = int32(0x00000008)
  .field public static literal valuetype Steamworks.EChatEntryType k_EChatEntryTypeWasBanned = int32(0x00000009)
  .field public static literal valuetype Steamworks.EChatEntryType k_EChatEntryTypeDisconnected = int32(0x0000000A)
  .field public static literal valuetype Steamworks.EChatEntryType k_EChatEntryTypeHistoricalChat = int32(0x0000000B)
  .field public static literal valuetype Steamworks.EChatEntryType k_EChatEntryTypeLinkBlocked = int32(0x0000000E)
} // end of class Steamworks.EChatEntryType
.class public auto ansi sealed Steamworks.EChatRoomEnterResponse
       extends [mscorlib]System.Enum
{
  .field public specialname rtspecialname int32 value__
  .field public static literal valuetype Steamworks.EChatRoomEnterResponse k_EChatRoomEnterResponseSuccess = int32(0x00000001)
  .field public static literal valuetype Steamworks.EChatRoomEnterResponse k_EChatRoomEnterResponseDoesntExist = int32(0x00000002)
  .field public static literal valuetype Steamworks.EChatRoomEnterResponse k_EChatRoomEnterResponseNotAllowed = int32(0x00000003)
  .field public static literal valuetype Steamworks.EChatRoomEnterResponse k_EChatRoomEnterResponseFull = int32(0x00000004)
  .field public static literal valuetype Steamworks.EChatRoomEnterResponse k_EChatRoomEnterResponseError = int32(0x00000005)
  .field public static literal valuetype Steamworks.EChatRoomEnterResponse k_EChatRoomEnterResponseBanned = int32(0x00000006)
  .field public static literal valuetype Steamworks.EChatRoomEnterResponse k_EChatRoomEnterResponseLimited = int32(0x00000007)
  .field public static literal valuetype Steamworks.EChatRoomEnterResponse k_EChatRoomEnterResponseClanDisabled = int32(0x00000008)
  .field public static literal valuetype Steamworks.EChatRoomEnterResponse k_EChatRoomEnterResponseCommunityBan = int32(0x00000009)
  .field public static literal valuetype Steamworks.EChatRoomEnterResponse k_EChatRoomEnterResponseMemberBlockedYou = int32(0x0000000A)
  .field public static literal valuetype Steamworks.EChatRoomEnterResponse k_EChatRoomEnterResponseYouBlockedMember = int32(0x0000000B)
  .field public static literal valuetype Steamworks.EChatRoomEnterResponse k_EChatRoomEnterResponseRatelimitExceeded = int32(0x0000000F)
} // end of class Steamworks.EChatRoomEnterResponse
.class public auto ansi sealed Steamworks.ESteamNetworkingIdentityType
       extends [mscorlib]System.Enum
{
  .field public specialname rtspecialname int32 value__
  .field public static literal valuetype Steamworks.ESteamNetworkingIdentityType k_ESteamNetworkingIdentityType_Invalid = int32(0x00000000)
  .field public static literal valuetype Steamworks.ESteamNetworkingIdentityType k_ESteamNetworkingIdentityType_SteamID = int32(0x00000010)
  .field public static literal valuetype Steamworks.ESteamNetworkingIdentityType k_ESteamNetworkingIdentityType_XboxPairwiseID = int32(0x00000011)
  .field public static literal valuetype Steamworks.ESteamNetworkingIdentityType k_ESteamNetworkingIdentityType_SonyPSN = int32(0x00000012)
  .field public static literal valuetype Steamworks.ESteamNetworkingIdentityType k_ESteamNetworkingIdentityType_GoogleStadia = int32(0x00000013)
  .field public static literal valuetype Steamworks.ESteamNetworkingIdentityType k_ESteamNetworkingIdentityType_IPAddress = int32(0x00000001)
  .field public static literal valuetype Steamworks.ESteamNetworkingIdentityType k_ESteamNetworkingIdentityType_GenericString = int32(0x00000002)
  .field public static literal valuetype Steamworks.ESteamNetworkingIdentityType k_ESteamNetworkingIdentityType_GenericBytes = int32(0x00000003)
  .field public static literal valuetype Steamworks.ESteamNetworkingIdentityType k_ESteamNetworkingIdentityType_UnknownType = int32(0x00000004)
  .field public static literal valuetype Steamworks.ESteamNetworkingIdentityType k_ESteamNetworkingIdentityType__Force32bit = int32(0x7FFFFFFF)
} // end of class Steamworks.ESteamNetworkingIdentityType
.class public auto ansi sealed Steamworks.ESteamNetworkingConnectionState
       extends [mscorlib]System.Enum
{
  .field public specialname rtspecialname int32 value__
  .field public static literal valuetype Steamworks.ESteamNetworkingConnectionState k_ESteamNetworkingConnectionState_None = int32(0x00000000)
  .field public static literal valuetype Steamworks.ESteamNetworkingConnectionState k_ESteamNetworkingConnectionState_Connecting = int32(0x00000001)
  .field public static literal valuetype Steamworks.ESteamNetworkingConnectionState k_ESteamNetworkingConnectionState_FindingRoute = int32(0x00000002)
  .field public static literal valuetype Steamworks.ESteamNetworkingConnectionState k_ESteamNetworkingConnectionState_Connected = int32(0x00000003)
  .field public static literal valuetype Steamworks.ESteamNetworkingConnectionState k_ESteamNetworkingConnectionState_ClosedByPeer = int32(0x00000004)
  .field public static literal valuetype Steamworks.ESteamNetworkingConnectionState k_ESteamNetworkingConnectionState_ProblemDetectedLocally = int32(0x00000005)
  .field public static literal valuetype Steamworks.ESteamNetworkingConnectionState k_ESteamNetworkingConnectionState_FinWait = int32(0xFFFFFFFF)
  .field public static literal valuetype Steamworks.ESteamNetworkingConnectionState k_ESteamNetworkingConnectionState_Linger = int32(0xFFFFFFFE)
  .field public static literal valuetype Steamworks.ESteamNetworkingConnectionState k_ESteamNetworkingConnectionState_Dead = int32(0xFFFFFFFD)
  .field public static literal valuetype Steamworks.ESteamNetworkingConnectionState k_ESteamNetworkingConnectionState__Force32Bit = int32(0x7FFFFFFF)
} // end of class Steamworks.ESteamNetworkingConnectionState
.class public sequential ansi sealed beforefieldinit Steamworks.SteamNetConnectionInfo_t
       extends [mscorlib]System.ValueType
{
  .pack 8
  .size 0
  .field public valuetype Steamworks.SteamNetworkingIdentity m_identityRemote
  .field public int64 m_nUserData
  .field public valuetype Steamworks.HSteamListenSocket m_hListenSocket
  .field public valuetype Steamworks.SteamNetworkingIPAddr m_addrRemote
  .field public uint16 m__pad1
  .field public valuetype Steamworks.SteamNetworkingPOPID m_idPOPRemote
  .field public valuetype Steamworks.SteamNetworkingPOPID m_idPOPRelay
  .field public valuetype Steamworks.ESteamNetworkingConnectionState m_eState
  .field public int32 m_eEndReason
  .field public int32 m_nFlags
  .field public  marshal( fixed array [63]) uint32[] reserved
} // end of class Steamworks.SteamNetConnectionInfo_t
.class public abstract auto ansi beforefieldinit Steamworks.Callback
       extends [mscorlib]System.Object
{
} // end of class Steamworks.Callback
.class public auto ansi sealed beforefieldinit Steamworks.Callback`1<T>
       extends Steamworks.Callback
       implements [mscorlib]System.IDisposable
{
  .class auto ansi sealed nested public DispatchDelegate<T>
         extends [mscorlib]System.MulticastDelegate
  {
    .method public hidebysig specialname rtspecialname
            instance void  .ctor(object 'object',
                                 native int 'method') runtime managed
    {
    } // end of method DispatchDelegate::.ctor
    .method public hidebysig newslot virtual
            instance void  Invoke(!T param) runtime managed
    {
    } // end of method DispatchDelegate::Invoke
    .method public hidebysig newslot virtual
            instance class [mscorlib]System.IAsyncResult
            BeginInvoke(!T param,
                        class [mscorlib]System.AsyncCallback callback,
                        object 'object') runtime managed
    {
    } // end of method DispatchDelegate::BeginInvoke
    .method public hidebysig newslot virtual
            instance void  EndInvoke(class [mscorlib]System.IAsyncResult result) runtime managed
    {
    } // end of method DispatchDelegate::EndInvoke
  } // end of class DispatchDelegate
  .method public hidebysig static class Steamworks.Callback`1<!T>
          Create(class Steamworks.Callback`1/DispatchDelegate<!T> func) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Callback`1::Create
} // end of class Steamworks.Callback`1
.class public sequential ansi serializable sealed beforefieldinit Steamworks.CSteamID
       extends [mscorlib]System.ValueType
       implements class [mscorlib]System.IEquatable`1<valuetype Steamworks.CSteamID>,
                  class [mscorlib]System.IComparable`1<valuetype Steamworks.CSteamID>
{
  .pack 4
  .size 0
  .field public uint64 m_SteamID
  .method public hidebysig specialname rtspecialname
          instance void  .ctor(uint64 ulSteamID) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method CSteamID::.ctor
} // end of class Steamworks.CSteamID
.class public sequential ansi serializable sealed beforefieldinit Steamworks.HSteamListenSocket
       extends [mscorlib]System.ValueType
       implements class [mscorlib]System.IEquatable`1<valuetype Steamworks.HSteamListenSocket>,
                  class [mscorlib]System.IComparable`1<valuetype Steamworks.HSteamListenSocket>
{
  .field public uint32 m_HSteamListenSocket
} // end of class Steamworks.HSteamListenSocket
.class public sequential ansi serializable sealed beforefieldinit Steamworks.HSteamNetConnection
       extends [mscorlib]System.ValueType
       implements class [mscorlib]System.IEquatable`1<valuetype Steamworks.HSteamNetConnection>,
                  class [mscorlib]System.IComparable`1<valuetype Steamworks.HSteamNetConnection>
{
  .field public uint32 m_HSteamNetConnection
} // end of class Steamworks.HSteamNetConnection
.class public sequential ansi serializable sealed beforefieldinit Steamworks.SteamNetworkingIdentity
       extends [mscorlib]System.ValueType
       implements class [mscorlib]System.IEquatable`1<valuetype Steamworks.SteamNetworkingIdentity>
{
  .pack 1
  .size 0
  .field public valuetype Steamworks.ESteamNetworkingIdentityType m_eType
  .field public static literal int32 k_cchMaxString = int32(0x00000080)
  .field public static literal int32 k_cchMaxGenericString = int32(0x00000020)
  .field public static literal int32 k_cchMaxXboxPairwiseID = int32(0x00000021)
  .field public static literal int32 k_cbMaxGenericBytes = int32(0x00000020)
  .method public hidebysig instance void
          SetSteamID64(uint64 steamID) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method SteamNetworkingIdentity::SetSteamID64
  .method public hidebysig instance uint64
          GetSteamID64() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method SteamNetworkingIdentity::GetSteamID64
} // end of class Steamworks.SteamNetworkingIdentity
.class public sequential ansi serializable sealed beforefieldinit Steamworks.SteamNetworkingIPAddr
       extends [mscorlib]System.ValueType
       implements class [mscorlib]System.IEquatable`1<valuetype Steamworks.SteamNetworkingIPAddr>
{
  .pack 1
  .size 0
  .field public  marshal( fixed array [16]) uint8[] m_ipv6
  .field public uint16 m_port
  .field public static literal int32 k_cchMaxString = int32(0x00000030)
} // end of class Steamworks.SteamNetworkingIPAddr
.class public sequential ansi serializable sealed beforefieldinit Steamworks.SteamNetworkingMessage_t
       extends [mscorlib]System.ValueType
{
  .field public native int m_pData
  .field public int32 m_cbSize
  .field public valuetype Steamworks.HSteamNetConnection m_conn
  .field public valuetype Steamworks.SteamNetworkingIdentity m_identityPeer
  .field public int64 m_nConnUserData
  .field public valuetype Steamworks.SteamNetworkingMicroseconds m_usecTimeReceived
  .field public int64 m_nMessageNumber
  .field public native int m_pfnFreeData
  .field public int32 m_nChannel
  .field public int32 m_nFlags
  .field public int64 m_nUserData
  .field public uint16 m_idxLane
  .field public uint16 _pad1__
  .method public hidebysig static void  Release(native int pointer) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method SteamNetworkingMessage_t::Release
  .method public hidebysig static valuetype Steamworks.SteamNetworkingMessage_t
          FromIntPtr(native int pointer) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method SteamNetworkingMessage_t::FromIntPtr
} // end of class Steamworks.SteamNetworkingMessage_t
.class public sequential ansi serializable sealed beforefieldinit Steamworks.SteamNetworkingMicroseconds
       extends [mscorlib]System.ValueType
       implements class [mscorlib]System.IEquatable`1<valuetype Steamworks.SteamNetworkingMicroseconds>,
                  class [mscorlib]System.IComparable`1<valuetype Steamworks.SteamNetworkingMicroseconds>
{
  .field public int64 m_SteamNetworkingMicroseconds
} // end of class Steamworks.SteamNetworkingMicroseconds
.class public sequential ansi serializable sealed beforefieldinit Steamworks.SteamNetworkingPOPID
       extends [mscorlib]System.ValueType
       implements class [mscorlib]System.IEquatable`1<valuetype Steamworks.SteamNetworkingPOPID>,
                  class [mscorlib]System.IComparable`1<valuetype Steamworks.SteamNetworkingPOPID>
{
  .field public uint32 m_SteamNetworkingPOPID
} // end of class Steamworks.SteamNetworkingPOPID
.class public sequential ansi serializable sealed beforefieldinit Steamworks.SteamAPICall_t
       extends [mscorlib]System.ValueType
       implements class [mscorlib]System.IEquatable`1<valuetype Steamworks.SteamAPICall_t>,
                  class [mscorlib]System.IComparable`1<valuetype Steamworks.SteamAPICall_t>
{
  .field public uint64 m_SteamAPICall
} // end of class Steamworks.SteamAPICall_t
