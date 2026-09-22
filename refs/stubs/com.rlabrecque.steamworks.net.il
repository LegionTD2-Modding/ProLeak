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
  .method public hidebysig static string
          GetPersonaName() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method SteamFriends::GetPersonaName
  .method public hidebysig static string
          GetFriendPersonaName(valuetype Steamworks.CSteamID steamIDFriend) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method SteamFriends::GetFriendPersonaName
  .method public hidebysig static void  ActivateGameOverlayInviteDialog(valuetype Steamworks.CSteamID steamIDLobby) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method SteamFriends::ActivateGameOverlayInviteDialog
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
  .method public hidebysig static valuetype Steamworks.CSteamID
          GetLobbyOwner(valuetype Steamworks.CSteamID steamIDLobby) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method SteamMatchmaking::GetLobbyOwner
} // end of class Steamworks.SteamMatchmaking
.class public abstract auto ansi sealed beforefieldinit Steamworks.SteamNetworking
       extends [mscorlib]System.Object
{
  .method public hidebysig static bool  SendP2PPacket(valuetype Steamworks.CSteamID steamIDRemote,
                                                      uint8[] pubData,
                                                      uint32 cubData,
                                                      valuetype Steamworks.EP2PSend eP2PSendType,
                                                      [opt] int32 nChannel) cil managed
  {
    .param [5] = int32(0x00000000)
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method SteamNetworking::SendP2PPacket
  .method public hidebysig static bool  IsP2PPacketAvailable([out] uint32& pcubMsgSize,
                                                             [opt] int32 nChannel) cil managed
  {
    .param [2] = int32(0x00000000)
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method SteamNetworking::IsP2PPacketAvailable
  .method public hidebysig static bool  ReadP2PPacket(uint8[] pubDest,
                                                      uint32 cubDest,
                                                      [out] uint32& pcubMsgSize,
                                                      [out] valuetype Steamworks.CSteamID& psteamIDRemote,
                                                      [opt] int32 nChannel) cil managed
  {
    .param [5] = int32(0x00000000)
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method SteamNetworking::ReadP2PPacket
  .method public hidebysig static bool  AcceptP2PSessionWithUser(valuetype Steamworks.CSteamID steamIDRemote) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method SteamNetworking::AcceptP2PSessionWithUser
  .method public hidebysig static bool  CloseP2PSessionWithUser(valuetype Steamworks.CSteamID steamIDRemote) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method SteamNetworking::CloseP2PSessionWithUser
} // end of class Steamworks.SteamNetworking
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
.class public sequential ansi sealed beforefieldinit Steamworks.LobbyCreated_t
       extends [mscorlib]System.ValueType
{
  .pack 8
  .size 0
  .field public static literal int32 k_iCallback = int32(0x00000201)
  .field public valuetype Steamworks.EResult m_eResult
  .field public uint64 m_ulSteamIDLobby
} // end of class Steamworks.LobbyCreated_t
.class public sequential ansi sealed beforefieldinit Steamworks.P2PSessionRequest_t
       extends [mscorlib]System.ValueType
{
  .pack 8
  .size 0
  .field public static literal int32 k_iCallback = int32(0x000004B2)
  .field public valuetype Steamworks.CSteamID m_steamIDRemote
} // end of class Steamworks.P2PSessionRequest_t
.class public sequential ansi sealed beforefieldinit Steamworks.P2PSessionConnectFail_t
       extends [mscorlib]System.ValueType
{
  .pack 1
  .size 0
  .field public static literal int32 k_iCallback = int32(0x000004B3)
  .field public valuetype Steamworks.CSteamID m_steamIDRemote
  .field public uint8 m_eP2PSessionError
} // end of class Steamworks.P2PSessionConnectFail_t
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
.class public auto ansi sealed Steamworks.EP2PSend
       extends [mscorlib]System.Enum
{
  .field public specialname rtspecialname int32 value__
  .field public static literal valuetype Steamworks.EP2PSend k_EP2PSendUnreliable = int32(0x00000000)
  .field public static literal valuetype Steamworks.EP2PSend k_EP2PSendUnreliableNoDelay = int32(0x00000001)
  .field public static literal valuetype Steamworks.EP2PSend k_EP2PSendReliable = int32(0x00000002)
  .field public static literal valuetype Steamworks.EP2PSend k_EP2PSendReliableWithBuffering = int32(0x00000003)
} // end of class Steamworks.EP2PSend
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
  .field public static initonly valuetype Steamworks.CSteamID Nil
  .field public uint64 m_SteamID
  .method public hidebysig specialname rtspecialname
          instance void  .ctor(uint64 ulSteamID) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method CSteamID::.ctor
  .method public hidebysig specialname static
          bool  op_Equality(valuetype Steamworks.CSteamID x,
                            valuetype Steamworks.CSteamID y) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method CSteamID::op_Equality
  .method public hidebysig specialname static
          bool  op_Inequality(valuetype Steamworks.CSteamID x,
                              valuetype Steamworks.CSteamID y) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method CSteamID::op_Inequality
} // end of class Steamworks.CSteamID
.class public sequential ansi serializable sealed beforefieldinit Steamworks.SteamAPICall_t
       extends [mscorlib]System.ValueType
       implements class [mscorlib]System.IEquatable`1<valuetype Steamworks.SteamAPICall_t>,
                  class [mscorlib]System.IComparable`1<valuetype Steamworks.SteamAPICall_t>
{
  .field public uint64 m_SteamAPICall
} // end of class Steamworks.SteamAPICall_t
