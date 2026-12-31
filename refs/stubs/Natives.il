.assembly extern mscorlib
{
  .publickeytoken = (B7 7A 5C 56 19 34 E0 89 )                         // .z\V.4..
  .ver 4:0:0:0
}
.assembly extern System.Core
{
  .publickeytoken = (B7 7A 5C 56 19 34 E0 89 )                         // .z\V.4..
  .ver 4:0:0:0
}
.assembly extern GameData
{
  .ver 1:0:0:0
}
.assembly extern UnityEngine
{
  .ver 0:0:0:0
}
.assembly extern System
{
  .publickeytoken = (B7 7A 5C 56 19 34 E0 89 )                         // .z\V.4..
  .ver 4:0:0:0
}
.assembly extern DarkRift1API
{
  .ver 1:0:0:0
}
.assembly extern DarkRift1
{
  .ver 1:0:1:0
}
.assembly extern DarkRift1Transmission
{
  .ver 0:0:0:0
}
.assembly extern DarkRift.Client
{
  .ver 2:10:1:0
}
.assembly extern DarkRift
{
  .ver 2:10:1:0
}
.assembly extern DarkRift.Server
{
  .ver 2:10:1:0
}
.assembly extern RiptideNetworking
{
  .ver 2:0:0:0
}
.assembly extern Newtonsoft.Json
{
  .publickeytoken = (30 AD 4F E6 B2 A6 AE ED )                         // 0.O.....
  .ver 12:0:0:0
}
.assembly extern 'protobuf-net'
{
  .publickeytoken = (25 7B 51 D8 7D 2E 4D 67 )                         // %{Q.}.Mg
  .ver 2:4:0:0
}
.assembly Natives
{
  .custom instance void [mscorlib]System.Runtime.CompilerServices.ExtensionAttribute::.ctor()
           = {}
  .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilationRelaxationsAttribute::.ctor(int32)
           = {int32(8)}
  .custom instance void [mscorlib]System.Runtime.CompilerServices.RuntimeCompatibilityAttribute::.ctor()
           = {property bool 'WrapNonExceptionThrows' = bool(true)}
  .custom instance void [mscorlib]System.Runtime.CompilerServices.ReferenceAssemblyAttribute::.ctor()
           = {}
  .hash algorithm 0x00008004
  .ver 1:0:0:0
}
.module Natives.dll
.imagebase 0x00400000
.file alignment 0x00000200
.stackreserve 0x00100000
.subsystem 0x0003       // WINDOWS_CUI
.corflags 0x00000001    //  ILONLY
.class public abstract auto ansi sealed aag.Natives.Constants
       extends [mscorlib]System.Object
{
  .field public static literal string Catalog_Version = "1"
  .field public static literal int32 Strike_Suspension_Limit = int32(0x00000021)
  .field public static literal int32 Penalty_Suspension_Limit = int32(0x0000000A)
  .field public static literal int32 Abuse_Mute_Limit = int32(0x0000000A)
  .field public static literal int32 First_Offense_Penalty_Seconds = int32(0x00015180)
  .field public static literal int32 Ready_Check_Length_Seconds = int32(0x00000028)
  .field public static literal float32 Game_Server_Connect_Delay_Seconds = float32(2.0000000)
  .field public static literal int32 Redis_Retry_Attempts = int32(0x00000004)
  .field public static literal string Darkrift_Port_Key = "darkrift_port"
  .field public static literal string Darkrift_Udp_Port_Key = "darkrift_udp_port"
  .field public static literal string OpenId_Epic_Connection_Key = "EGS"
  .field public static literal string OpenId_Epic_Issuer_Url = "https://api.epicgames.dev/epic/oauth/v1"
  .field public static literal int32 WaveInProgressEvent = int32(0x00000000)
  .field public static literal int32 IntermissionEvent = int32(0x00000001)
  .field public static literal int32 WarpMercenariesEvent = int32(0x00000002)
  .field public static literal int32 SpawningEvent = int32(0x00000003)
  .field public static literal int32 DebugBuildAllEvent = int32(0x00000004)
  .field public static literal float32 HeartbeatInterval = float32(1.0000000)
  .field public static literal int32 Entity_Count = int32(0x000007D0)
  .field public static literal int32 Missile_Count = int32(0x00000BB8)
  .field public static literal int32 Effects_Count = int32(0x00000BB8)
  .field public static literal int32 Max_Buffs_Count = int32(0x00002710)
  .field public static literal int32 Sounds_Count = int32(0x000003E8)
  .field public static literal int32 FloatingText_Count = int32(0x000003E8)
  .field public static literal int32 Max_Connected_Players = int32(0x00000011)
  .field public static literal float32 Float_Equality_Epsilon = float32(0.0099999998)
  .field public static literal float32 Recycle_Delay = float32(4.0000000)
  .field public static literal int32 Slow_Tick_Rate = int32(0x00000002)
  .field public static literal int32 MaxForceSyncUnit_Per_Tick = int32(0x0000000A)
  .field public static literal int32 ForceSyncUnitBatchMaxCountPerMessage = int32(0x00000001)
  .field public static literal int32 UnitKeyframeBatchMaxCountPerMessage = int32(0x00000016)
  .field public static literal int32 SpecialEffectBatchMaxCountPerMessage = int32(0x00000032)
  .field public static literal int32 UnitSpecialEffectBatchMaxCountPerMessage = int32(0x00000032)
  .field public static literal int32 AutoAttackBatchMaxCountPerMessage = int32(0x00000032)
  .field public static literal int32 AbilityMissileBatchMaxCountPerMessage = int32(0x0000001E)
  .field public static literal float32 Extra_Stationary_Radius = float32(0.0000000)
  .field public static literal int32 Show_Damage_Text_Threshold = int32(0x00000032)
  .field public static literal float32 Flying_Unit_Height = float32(1.2500000)
  .field public static literal int32 Discord_Account_Link_Premium_Essence = int32(0x000001F4)
  .field public static literal int32 Discord_Boost_Reward_Premium_Essence = int32(0x000001F4)
  .field public static literal float32 Min_Timer_Interval = float32(15.625000)
  .field public static literal int32 Server_Tick_Rate = int32(0x0000000A)
  .field public static literal int64 Server_Tick_Millis = int64(0x64)
  .field public static literal int64 Render_Delay = int64(0xC8)
  .field public static literal int64 Global_Cooldown = int64(0x1F4)
  .field public static literal float32 Server_Tick_Seconds = float32(0.10000000)
  .field public static literal float64 Server_Tick_Seconds_As_Double = float64(0.10000000149011612)
  .field public static literal int32 Map_Width = int32(0x000000B4)
  .field public static literal int32 Map_Height = int32(0x000000A0)
  .field public static literal float32 Grid_Scale = float32(0.50000000)
  .field public static literal float32 Bucket_Scale = float32(3.0000000)
  .field public static literal float32 Bliz_Per_Unity_Unit = float32(100.00000)
  .field public static literal float32 Unity_Unit_Per_Bliz = float32(0.0099999998)
  .field public static literal int32 Max_Gold = int32(0x000186A0)
  .field public static literal int32 Max_Mythium = int32(0x000186A0)
  .field public static literal int32 Max_Supply_Cap = int32(0x00000320)
  .field public static literal int32 Max_Unit_Types_Sold = int32(0x0000000C)
  .field public static literal int32 Max_Training_Queue_Count = int32(0x00000063)
  .field public static literal float32 Call_For_Help_Range = float32(8.0000000)
  .field public static literal float32 Prevent_Chase_Too_Far_Range = float32(4.0000000)
  .field public static literal float32 Model_Scale_Constant_Multiplier = float32(0.80000001)
  .field public static literal int32 Max_Gold_Custom_Game_Slot = int32(0x000003E8)
  .field public static literal int32 Max_Mythium_Custom_Game_Slot = int32(0x000003E8)
  .field public static literal float32 Shutdown_Power_Score_Difference_Per_Stack = float32(250.00000)
  .field public static literal int32 Shutdown_Gold_Per_Player_Per_Stack = int32(0x00000032)
  .field public static literal float32 Shutdown_Bounty_Constant_Factor = float32(5.7500000)
  .field public static literal int32 Max_Monuments = int32(0x0000000A)
  .field public static literal int32 StartingWorkers = int32(0x00000002)
  .field public static literal int32 StartingWorkers4v4 = int32(0x00000002)
  .field public static literal int32 Sakura_Superbloom_Extra_Value = int32(0x00000005)
  .field public static literal int32 LP_Games_Per_Week_Limit = int32(0x0000000A)
  .field public static literal int32 Mastery_Base_MP_Gain = int32(0x00000032)
  .field public static literal int32 Double_Down_Games_Duration = int32(0x00000003)
  .field public static literal int32 Double_Down_X5_Pack_Size = int32(0x00000005)
  .field public static literal int32 Megamind_Max_Exclusions = int32(0x00000002)
  .field public static literal string Double_Down_Tracking_SS_Spent = "ES"
  .field public static literal string Double_Down_Tracking_PE_Spent = "EP"
  .field public static literal float32 Toxicity_Show_R = float32(0.69999999)
  .field public static literal float32 Leaver_Show_R = float32(0.25000000)
  .field public static literal float32 Griefer_Show_R = float32(0.30000001)
  .field public static literal float32 Toxicity_Alert_Medium = float32(0.0049999999)
  .field public static literal float32 Toxicity_Alert_High = float32(0.0099999998)
  .field public static literal float32 Toxicity_Ban = float32(0.015000000)
  .field public static literal float32 Leaver_Alert_Medium = float32(0.050000001)
  .field public static literal float32 Leaver_Alert_High = float32(0.064999998)
  .field public static literal float32 Leaver_Ban = float32(0.079999998)
  .field public static literal float32 Griefer_Alert_Medium = float32(0.0024999999)
  .field public static literal float32 Griefer_Alert_High = float32(0.0049999999)
  .field public static literal float32 Griefer_Ban = float32(0.0074999998)
  .field public static literal int32 Protected_From_Warning_Games = int32(0x00000000)
  .field public static literal int32 Protected_From_Ban_Games = int32(0x00000007)
  .field public static literal int32 Toxicity_Grace_Period_Games = int32(0x00000003)
  .field public static literal int32 Leaver_Grace_Period_Games = int32(0x00000003)
  .field public static literal int32 Griefer_Grace_Period_Games = int32(0x00000003)
  .field public static literal int32 Not_Many_Matchmade_Games_Played = int32(0x00000028)
  .field public static literal float32 Not_Many_Matchmade_Games_Played_Points_Toxicity_Multiplier = float32(0.50000000)
  .field public static literal float32 Not_Many_Matchmade_Games_Played_Points_Leaver_Multiplier = float32(0.50000000)
  .field public static literal float32 Not_Many_Matchmade_Games_Played_Points_Griefer_Multiplier = float32(0.25000000)
  .field public static literal float32 Won_Game_Griefer_Multiplier = float32(0.50000000)
  .field public static literal float32 Team_MVP_Griefer_Multiplier = float32(0.50000000)
  .field public static literal float32 Postgame_Toxicity_Points = float32(0.25000000)
  .field public static literal float32 Postgame_Toxicity_Points_4v4 = float32(0.15000001)
  .field public static literal float32 Max_Reports_Ammo = float32(2.0000000)
  .field public static literal string Guild_Directory_Dummy_TitlePlayFabId = "1C16B5349C102DAB"
  .field public static literal string Guild_Directory_Dummy_PlayFabId = "4034316191034858"
  .field public static literal int32 Guild_Xp_Per_Win = int32(0x0000000A)
  .field public static literal int32 Guild_Join_Essence_Cost = int32(0x000001F4)
  .field public static literal int32 Guild_Initial_Max_Members = int32(0x0000000A)
  .field public static literal int32 Guild_Level_Up_Members_Increase = int32(0x00000005)
  .field public static literal int32 Guild_Bonus_Level_Premium_Essence = int32(0x00000064)
  .field public static literal int32 Guild_Level_6_Essence = int32(0x00000BB8)
  .field public static literal float32 Guild_Donate_Card_First_Card_Type_Multiplier = float32(3.0000000)
  .field public static literal int32 Guild_Donate_Card_Max_Card_Types = int32(0x0000000A)
  .field public static literal int32 Guild_Donate_Card_Max_Total_Stacks = int32(0x000003E8)
  .field public static literal int32 Extra_Gold_Variant_Gold = int32(0x00000032)
  .field public static literal int32 Extra_Gold_Variant_Mythium = int32(0x0000000A)
  .field public static literal int32 Extra_Gold_Variant_Income = int32(0x00000014)
  .field public static literal float32 Gold_Rush_Gather_Rate = float32(0.94000000)
  .field public static literal float32 Card_Gigaboost_Drop_Rate_Multiplier = float32(150.00000)
  .field public static literal int32 Mini_And_Wumbo_Starting_Wave = int32(0x00000003)
  .field public static literal int32 Guild_New_Member_Guild_Xp_Gained = int32(0x00000000)
  .field public static literal int32 Guild_Contribution_Bonus_Essence_Threshold = int32(0x00000064)
  .field public static literal float32 Guild_Contribution_Bonus_Essence_Multiplier = float32(0.0099999998)
  .field public static literal int32 Guild_War_Victory_Points_Party_Bonus = int32(0x00000005)
  .field public static literal int32 Guild_War_Bonus_Guild_Xp_Per_First_Four_Wins = int32(0x00000014)
  .field public static literal float32 Guild_War_Percent_Bonus_Essence_Solo = float32(10.000000)
  .field public static literal float32 Guild_War_Percent_Bonus_Essence_Party = float32(30.000000)
  .field public static literal valuetype [mscorlib]System.DayOfWeek Guild_War_Day = int32(0x00000006)
  .field public static literal int32 Guild_Invites_Per_Day = int32(0x00000005)
  .field public static literal int32 Guild_Tagline_Character_Limit = int32(0x00000046)
  .field public static literal int32 Guild_Discord_Limit = int32(0x00000046)
  .field public static literal int32 Guild_Notice_Character_Limit = int32(0x0000012C)
  .field public static literal int32 Beat_Weekly_Challenge_SS = int32(0x000003E8)
  .field public static literal int32 First_Place_Weekly_Challenge_SS = int32(0x000009C4)
  .field public static literal int32 Player_Level_Up_Essence_Bonus = int32(0x000000FA)
  .field public static literal float32 First_Card_Pity_Point_Exponent = float32(1.4000000)
  .field public static literal float32 Pity_Point_Exponential_Factor = float32(1.0400000)
  .field public static literal float32 Base_Card_Rate_Multiplier = float32(0.097199999)
  .field public static literal int32 Gift_A_Friend_Premium_Essence = int32(0x000003E8)
  .field public static literal int32 Top_Games_Entry_Essence = int32(0x000003E8)
  .field public static literal int32 Mission_Map_Count = int32(0x00000003)
  .field public static literal int32 Max_Stars_Per_Mission = int32(0x00000003)
  .field public static literal int32 In_Game_Coach_Below_Wins = int32(0x0000000A)
  .field public static literal int32 Max_Party_Size = int32(0x00000008)
  .field public static literal int32 New_Player_Skip_Tutorial_Xp = int32(0x000000C8)
  .field public static literal float32 QuickMatch_Rating_Max = float32(1850.0000)
  .field public static literal float32 QuickMatch_Rating_Hard_At_Least = float32(1775.0000)
  .field public static literal float32 QuickMatch_Rating_Medium_At_Least = float32(1625.0000)
  .field public static literal float32 QuickMatch_Rating_Easy_At_Least = float32(1150.0000)
  .field public static literal float32 QuickMatch_Rating_SuperEasy_EvenDumber_Below = float32(875.00000)
  .field public static initonly class [mscorlib]System.Collections.Generic.List`1<string> Builder_Types
  .field public static class [mscorlib]System.Collections.Generic.Dictionary`2<string,string> Legion_Type_Icons
  .field public static literal float32 Pivot_Granularity = float32(15.000000)
  .field public static literal float32 Max_Spread_Factor = float32(4.0000000)
  .field public static literal float32 Min_Pivot_Degrees = float32(30.000000)
  .field public static literal float32 Max_Pivot_Degrees = float32(60.000000)
  .field public static literal float32 Detour_Search_Depth = float32(3.0000000)
  .field public static literal float32 Bad_Score_Floor = float32(0.89999998)
  .field public static literal float32 Look_Ahead_Size = float32(5.0000000)
  .field public static literal int32 LOS_Range = int32(0x00000014)
  .field public static literal uint16 Backtracking_Tolerance = uint16(0x0000)
  .field public static literal float32 Steering_Separation_Padding = float32(0.20000000)
  .field public static literal int32 Wall_Spillover_Amount = int32(0x00000003)
  .field public static literal int32 Bot_Front_Row = int32(0x0000000D)
  .field public static literal int32 Bot_Back_Row = int32(0x00000000)
  .field public static literal int32 Hydra_Value_0_Stacks = int32(0x000001A4)
  .field public static literal int32 Hydra_Value_1_Stack = int32(0x00000168)
  .field public static literal int32 Hydra_Value_2_Stacks = int32(0x0000012C)
  .field public static literal int32 Veteran_Account_Months = int32(0x0000000C)
  .field public static literal float32 Default_Facing_Angle = float32(270.00000)
  .field public static literal float32 Animation_Speed_Coefficient = float32(0.0055000000)
  .field public static literal float32 Camera_Zoom_Sensitivity = float32(3.0000000)
  .field public static literal float32 Debug_Text_Duration = float32(2.0000000)
  .field public static literal float32 Default_Turn_Rate = float32(1.0000000)
  .field public static literal float32 Default_Forward_Epsilon = float32(45.000000)
  .field public static literal float32 Turn_Rate_Coefficient = float32(240.00000)
  .field public static literal float32 Turn_Distance_Requirement = float32(0.00050000002)
  .field public static literal float32 Size_Scale = float32(2.0000000)
  .field public static literal string Open_Slot = "_open"
  .field public static literal string Closed_Slot = "_closed"
  .field public static literal string Bot_Slot = "_bot"
  .field public static literal string Custom_4v4_Bot = "_custom4v4"
  .field public static literal int32 Chat_Character_Limit = int32(0x0000012C)
  .field public static literal int32 Tagline_Character_Limit = int32(0x00000046)
  .field public static literal int32 Matchmaking_This_Season_Placement_Game_Count = int32(0x0000000A)
  .field public static literal int32 Matchmaking_New_Player_Game_Count = int32(0x00000014)
  .field public static literal int32 Matchmaking_Experienced_Player_Game_Count = int32(0x00000028)
  .field public static literal int32 Starting_Elo = int32(0x00000320)
  .field public static literal int32 Starting_Elo_Arcade = int32(0x00000000)
  .field public static literal int32 Starting_Elo_Classic = int32(0xFFFFF830)
  .field public static literal int32 Default_Elo = int32(0x000004B0)
  .field public static literal int32 Default_Legion_Elo = int32(0x000004B0)
  .field public static literal int32 Starting_Classic_Elo_Press = int32(0xFFFFF830)
  .field public static literal int32 Starting_Classic_Elo_Vip = int32(0xFFFFF830)
  .field public static literal string Chat_Timestamp_String = "h:mm tt"
  .field public static literal int32 Matchmaking_Queue_Timeout = int32(0x00000708)
  .field public static literal string Discord_Webhook_Name_Suffix = " [Game Chat]"
  .field public static literal int32 Discord_Chat_History_Limit = int32(0x00000032)
  .field public static literal int32 Chat_Subscriber_limit = int32(0x000003E8)
  .field public static literal int32 New_Player_Freelo_Per_Ranked_Win = int32(0x00000014)
  .field public static literal int32 New_Player_Freelo_Per_Win_Classic_Before_S2023 = int32(0x00000078)
  .field public static literal int32 New_Player_Freelo_Per_Win_Classic = int32(0x00000140)
  .field public static literal int32 Quest_Essence_Gain = int32(0x000003E8)
  .field public static literal int32 Quest_Xp_Gain = int32(0x00000064)
  .field public static literal int32 Quest_Default_Rerolls = int32(0x00000003)
  .field public static literal string Twitch_Client_Id = "ofpazc3nkbrsj2m6l9053xr8381xbx"
  .field public static literal string Twitch_Redirect_URL = "http://localhost:8080/redirect/"
  .field public static initonly string[] Handshakes_Names
  .field public static initonly string[] ServerToClientMessages_Names
  .field public static initonly string[] ClientToServerMessages_Names
} // end of class aag.Natives.Constants
.class public abstract auto ansi sealed beforefieldinit aag.Natives.Extensions
       extends [mscorlib]System.Object
{
  .custom instance void [mscorlib]System.Runtime.CompilerServices.ExtensionAttribute::.ctor()
           = {}
  .method public hidebysig static float32
          RoundToNearestHalf(float32 number) cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.ExtensionAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Extensions::RoundToNearestHalf
  .method public hidebysig static uint16
          GetFallbackDefenderPlayer(uint16 player) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Extensions::GetFallbackDefenderPlayer
  .method public hidebysig static string
          GetRatingImage(int32 rating) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Extensions::GetRatingImage
  .method public hidebysig static string
          GetRatingDivisionNumeral(int32 rating) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Extensions::GetRatingDivisionNumeral
  .method public hidebysig static string
          GetRatingColor(int32 rating) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Extensions::GetRatingColor
  .method public hidebysig static valuetype aag.Natives.Lib.Primitives.Point
          GetCenterOfMass(class [mscorlib]System.Collections.Generic.IList`1<int16> units) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Extensions::GetCenterOfMass
  .method public hidebysig static bool  IsPowerfulMercenary(string unitType) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Extensions::IsPowerfulMercenary
  .method public hidebysig static int32  GetGoldRushAdjustedIncome(string unitType,
                                                                   [opt] bool gigaMercs) cil managed
  {
    .param [2] = bool(false)
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Extensions::GetGoldRushAdjustedIncome
  .method public hidebysig static bool  IsMastermindDisabledForMode(valuetype aag.Natives.MastermindVariant 'variant',
                                                                    int32 classicSpecialModeIndex,
                                                                    bool hybridDisabled) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Extensions::IsMastermindDisabledForMode
  .method public hidebysig static void  SetParent(class [UnityEngine]UnityEngine.GameObject gameObject,
                                                  class [UnityEngine]UnityEngine.GameObject parent) cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.ExtensionAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Extensions::SetParent
  .method public hidebysig static class [UnityEngine]UnityEngine.GameObject
          LoadObject(string path) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Extensions::LoadObject
  .method public hidebysig static void  Write(class aag.Natives.Lib.Networking.Common.INetworkWriter writer,
                                              valuetype aag.Natives.Lib.Primitives.AngleValue 'value') cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.ExtensionAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Extensions::Write
  .method public hidebysig static void  Write(class aag.Natives.Lib.Networking.Common.INetworkWriter writer,
                                              valuetype aag.Natives.TargetFilter 'value') cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.ExtensionAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Extensions::Write
  .method public hidebysig static void  Write(class aag.Natives.Lib.Networking.Common.INetworkWriter writer,
                                              valuetype aag.Natives.Lib.Primitives.AutoAttackMissileMessage 'value') cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.ExtensionAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Extensions::Write
  .method public hidebysig static void  Write(class aag.Natives.Lib.Networking.Common.INetworkWriter writer,
                                              valuetype aag.Natives.Lib.Primitives.AbilityMissileMessage 'value') cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.ExtensionAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Extensions::Write
  .method public hidebysig static void  Write(class aag.Natives.Lib.Networking.Common.INetworkWriter writer,
                                              valuetype aag.Natives.Lib.Primitives.MoveSpeed 'value') cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.ExtensionAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Extensions::Write
  .method public hidebysig static void  Write(class aag.Natives.Lib.Networking.Common.INetworkWriter writer,
                                              valuetype aag.Natives.Lib.Primitives.Point 'value') cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.ExtensionAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Extensions::Write
  .method public hidebysig static void  Write(class aag.Natives.Lib.Networking.Common.INetworkWriter writer,
                                              valuetype aag.Natives.Lib.Primitives.AttackRange 'value') cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.ExtensionAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Extensions::Write
  .method public hidebysig static void  Write(class aag.Natives.Lib.Networking.Common.INetworkWriter writer,
                                              valuetype aag.Natives.Lib.Primitives.SpecialEffectMessage 'value') cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.ExtensionAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Extensions::Write
  .method public hidebysig static void  Write(class aag.Natives.Lib.Networking.Common.INetworkWriter writer,
                                              valuetype aag.Natives.Lib.Primitives.UnitSpecialEffectMessage 'value') cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.ExtensionAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Extensions::Write
  .method public hidebysig static void  Write(class aag.Natives.Lib.Networking.Common.INetworkWriter writer,
                                              valuetype aag.Natives.Lib.Primitives.UnitKeyframeMessage 'value') cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.ExtensionAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Extensions::Write
  .method public hidebysig static void  Write(class aag.Natives.Lib.Networking.Common.INetworkWriter writer,
                                              valuetype aag.Natives.Lib.Primitives.Velocity 'value') cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.ExtensionAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Extensions::Write
} // end of class aag.Natives.Extensions
.class public auto ansi sealed aag.Natives.SimpleEvent
       extends [mscorlib]System.MulticastDelegate
{
  .method public hidebysig specialname rtspecialname
          instance void  .ctor(object 'object',
                               native int 'method') runtime managed
  {
  } // end of method SimpleEvent::.ctor
  .method public hidebysig newslot virtual
          instance void  Invoke() runtime managed
  {
  } // end of method SimpleEvent::Invoke
  .method public hidebysig newslot virtual
          instance class [mscorlib]System.IAsyncResult
          BeginInvoke(class [mscorlib]System.AsyncCallback callback,
                      object 'object') runtime managed
  {
  } // end of method SimpleEvent::BeginInvoke
  .method public hidebysig newslot virtual
          instance void  EndInvoke(class [mscorlib]System.IAsyncResult result) runtime managed
  {
  } // end of method SimpleEvent::EndInvoke
} // end of class aag.Natives.SimpleEvent
.class public auto ansi sealed aag.Natives.BoolEvent
       extends [mscorlib]System.MulticastDelegate
{
  .method public hidebysig specialname rtspecialname
          instance void  .ctor(object 'object',
                               native int 'method') runtime managed
  {
  } // end of method BoolEvent::.ctor
  .method public hidebysig newslot virtual
          instance void  Invoke(bool 'on') runtime managed
  {
  } // end of method BoolEvent::Invoke
  .method public hidebysig newslot virtual
          instance class [mscorlib]System.IAsyncResult
          BeginInvoke(bool 'on',
                      class [mscorlib]System.AsyncCallback callback,
                      object 'object') runtime managed
  {
  } // end of method BoolEvent::BeginInvoke
  .method public hidebysig newslot virtual
          instance void  EndInvoke(class [mscorlib]System.IAsyncResult result) runtime managed
  {
  } // end of method BoolEvent::EndInvoke
} // end of class aag.Natives.BoolEvent
.class public auto ansi sealed aag.Natives.TextEvent
       extends [mscorlib]System.MulticastDelegate
{
  .method public hidebysig specialname rtspecialname
          instance void  .ctor(object 'object',
                               native int 'method') runtime managed
  {
  } // end of method TextEvent::.ctor
  .method public hidebysig newslot virtual
          instance void  Invoke(string text) runtime managed
  {
  } // end of method TextEvent::Invoke
  .method public hidebysig newslot virtual
          instance class [mscorlib]System.IAsyncResult
          BeginInvoke(string text,
                      class [mscorlib]System.AsyncCallback callback,
                      object 'object') runtime managed
  {
  } // end of method TextEvent::BeginInvoke
  .method public hidebysig newslot virtual
          instance void  EndInvoke(class [mscorlib]System.IAsyncResult result) runtime managed
  {
  } // end of method TextEvent::EndInvoke
} // end of class aag.Natives.TextEvent
.class public auto ansi sealed aag.Natives.IntEvent
       extends [mscorlib]System.MulticastDelegate
{
  .method public hidebysig specialname rtspecialname
          instance void  .ctor(object 'object',
                               native int 'method') runtime managed
  {
  } // end of method IntEvent::.ctor
  .method public hidebysig newslot virtual
          instance void  Invoke(int32 'value') runtime managed
  {
  } // end of method IntEvent::Invoke
  .method public hidebysig newslot virtual
          instance class [mscorlib]System.IAsyncResult
          BeginInvoke(int32 'value',
                      class [mscorlib]System.AsyncCallback callback,
                      object 'object') runtime managed
  {
  } // end of method IntEvent::BeginInvoke
  .method public hidebysig newslot virtual
          instance void  EndInvoke(class [mscorlib]System.IAsyncResult result) runtime managed
  {
  } // end of method IntEvent::EndInvoke
} // end of class aag.Natives.IntEvent
.class public auto ansi sealed aag.Natives.PlayerChatMessageEvent
       extends [mscorlib]System.MulticastDelegate
{
  .method public hidebysig specialname rtspecialname
          instance void  .ctor(object 'object',
                               native int 'method') runtime managed
  {
  } // end of method PlayerChatMessageEvent::.ctor
  .method public hidebysig newslot virtual
          instance void  Invoke(uint16 player,
                                class aag.Natives.Lib.Primitives.ChatMessage message) runtime managed
  {
  } // end of method PlayerChatMessageEvent::Invoke
  .method public hidebysig newslot virtual
          instance class [mscorlib]System.IAsyncResult
          BeginInvoke(uint16 player,
                      class aag.Natives.Lib.Primitives.ChatMessage message,
                      class [mscorlib]System.AsyncCallback callback,
                      object 'object') runtime managed
  {
  } // end of method PlayerChatMessageEvent::BeginInvoke
  .method public hidebysig newslot virtual
          instance void  EndInvoke(class [mscorlib]System.IAsyncResult result) runtime managed
  {
  } // end of method PlayerChatMessageEvent::EndInvoke
} // end of class aag.Natives.PlayerChatMessageEvent
.class public auto ansi sealed aag.Natives.UnitTypeRequirementFailedEvent
       extends [mscorlib]System.MulticastDelegate
{
  .method public hidebysig specialname rtspecialname
          instance void  .ctor(object 'object',
                               native int 'method') runtime managed
  {
  } // end of method UnitTypeRequirementFailedEvent::.ctor
  .method public hidebysig newslot virtual
          instance void  Invoke(string unitType,
                                valuetype aag.Natives.ActionRequirement requirement,
                                string parameter) runtime managed
  {
  } // end of method UnitTypeRequirementFailedEvent::Invoke
  .method public hidebysig newslot virtual
          instance class [mscorlib]System.IAsyncResult
          BeginInvoke(string unitType,
                      valuetype aag.Natives.ActionRequirement requirement,
                      string parameter,
                      class [mscorlib]System.AsyncCallback callback,
                      object 'object') runtime managed
  {
  } // end of method UnitTypeRequirementFailedEvent::BeginInvoke
  .method public hidebysig newslot virtual
          instance void  EndInvoke(class [mscorlib]System.IAsyncResult result) runtime managed
  {
  } // end of method UnitTypeRequirementFailedEvent::EndInvoke
} // end of class aag.Natives.UnitTypeRequirementFailedEvent
.class public auto ansi sealed aag.Natives.ResearchTypeRequirementFailedEvent
       extends [mscorlib]System.MulticastDelegate
{
  .method public hidebysig specialname rtspecialname
          instance void  .ctor(object 'object',
                               native int 'method') runtime managed
  {
  } // end of method ResearchTypeRequirementFailedEvent::.ctor
  .method public hidebysig newslot virtual
          instance void  Invoke(string researchType,
                                valuetype aag.Natives.ActionRequirement requirement,
                                string parameter) runtime managed
  {
  } // end of method ResearchTypeRequirementFailedEvent::Invoke
  .method public hidebysig newslot virtual
          instance class [mscorlib]System.IAsyncResult
          BeginInvoke(string researchType,
                      valuetype aag.Natives.ActionRequirement requirement,
                      string parameter,
                      class [mscorlib]System.AsyncCallback callback,
                      object 'object') runtime managed
  {
  } // end of method ResearchTypeRequirementFailedEvent::BeginInvoke
  .method public hidebysig newslot virtual
          instance void  EndInvoke(class [mscorlib]System.IAsyncResult result) runtime managed
  {
  } // end of method ResearchTypeRequirementFailedEvent::EndInvoke
} // end of class aag.Natives.ResearchTypeRequirementFailedEvent
.class public auto ansi sealed aag.Natives.PostGameEndedEvent
       extends [mscorlib]System.MulticastDelegate
{
  .method public hidebysig specialname rtspecialname
          instance void  .ctor(object 'object',
                               native int 'method') runtime managed
  {
  } // end of method PostGameEndedEvent::.ctor
  .method public hidebysig newslot virtual
          instance void  Invoke(class aag.Natives.Lib.Networking.Messages.PostGameStatsMessage m) runtime managed
  {
  } // end of method PostGameEndedEvent::Invoke
  .method public hidebysig newslot virtual
          instance class [mscorlib]System.IAsyncResult
          BeginInvoke(class aag.Natives.Lib.Networking.Messages.PostGameStatsMessage m,
                      class [mscorlib]System.AsyncCallback callback,
                      object 'object') runtime managed
  {
  } // end of method PostGameEndedEvent::BeginInvoke
  .method public hidebysig newslot virtual
          instance void  EndInvoke(class [mscorlib]System.IAsyncResult result) runtime managed
  {
  } // end of method PostGameEndedEvent::EndInvoke
} // end of class aag.Natives.PostGameEndedEvent
.class public auto ansi sealed aag.Natives.SimpleNetworkConnectionEvent
       extends [mscorlib]System.MulticastDelegate
{
  .method public hidebysig specialname rtspecialname
          instance void  .ctor(object 'object',
                               native int 'method') runtime managed
  {
  } // end of method SimpleNetworkConnectionEvent::.ctor
  .method public hidebysig newslot virtual
          instance void  Invoke(uint16 connectionId,
                                string ip) runtime managed
  {
  } // end of method SimpleNetworkConnectionEvent::Invoke
  .method public hidebysig newslot virtual
          instance class [mscorlib]System.IAsyncResult
          BeginInvoke(uint16 connectionId,
                      string ip,
                      class [mscorlib]System.AsyncCallback callback,
                      object 'object') runtime managed
  {
  } // end of method SimpleNetworkConnectionEvent::BeginInvoke
  .method public hidebysig newslot virtual
          instance void  EndInvoke(class [mscorlib]System.IAsyncResult result) runtime managed
  {
  } // end of method SimpleNetworkConnectionEvent::EndInvoke
} // end of class aag.Natives.SimpleNetworkConnectionEvent
.class public auto ansi sealed aag.Natives.NetworkClientMessageReceivedEvent
       extends [mscorlib]System.MulticastDelegate
{
  .method public hidebysig specialname rtspecialname
          instance void  .ctor(object 'object',
                               native int 'method') runtime managed
  {
  } // end of method NetworkClientMessageReceivedEvent::.ctor
  .method public hidebysig newslot virtual
          instance void  Invoke(uint16 senderID,
                                uint8 tag,
                                uint16 subject,
                                class aag.Natives.Lib.Networking.Common.INetworkReader reader) runtime managed
  {
  } // end of method NetworkClientMessageReceivedEvent::Invoke
  .method public hidebysig newslot virtual
          instance class [mscorlib]System.IAsyncResult
          BeginInvoke(uint16 senderID,
                      uint8 tag,
                      uint16 subject,
                      class aag.Natives.Lib.Networking.Common.INetworkReader reader,
                      class [mscorlib]System.AsyncCallback callback,
                      object 'object') runtime managed
  {
  } // end of method NetworkClientMessageReceivedEvent::BeginInvoke
  .method public hidebysig newslot virtual
          instance void  EndInvoke(class [mscorlib]System.IAsyncResult result) runtime managed
  {
  } // end of method NetworkClientMessageReceivedEvent::EndInvoke
} // end of class aag.Natives.NetworkClientMessageReceivedEvent
.class public auto ansi sealed aag.Natives.SetWaveTimerTickEvent
       extends [mscorlib]System.MulticastDelegate
{
  .method public hidebysig specialname rtspecialname
          instance void  .ctor(object 'object',
                               native int 'method') runtime managed
  {
  } // end of method SetWaveTimerTickEvent::.ctor
  .method public hidebysig newslot virtual
          instance void  Invoke(int64 endTick,
                                bool isPaused) runtime managed
  {
  } // end of method SetWaveTimerTickEvent::Invoke
  .method public hidebysig newslot virtual
          instance class [mscorlib]System.IAsyncResult
          BeginInvoke(int64 endTick,
                      bool isPaused,
                      class [mscorlib]System.AsyncCallback callback,
                      object 'object') runtime managed
  {
  } // end of method SetWaveTimerTickEvent::BeginInvoke
  .method public hidebysig newslot virtual
          instance void  EndInvoke(class [mscorlib]System.IAsyncResult result) runtime managed
  {
  } // end of method SetWaveTimerTickEvent::EndInvoke
} // end of class aag.Natives.SetWaveTimerTickEvent
.class public abstract auto ansi sealed aag.Natives.Snapshot
       extends [mscorlib]System.Object
{
  .field public static int64 ExpirationTime
  .field public static float32 RefreshRate
  .field public static initonly class aag.Natives.Lib.Properties.UnitProperties[] UnitProperties
  .field public static initonly class aag.Natives.Lib.Properties.PlayerProperties[] PlayerProperties
  .field public static initonly class aag.Natives.Lib.Collections.PulseTimeline`1<class aag.Natives.Lib.Primitives.ChatMessage> ChatHistory
  .field public static initonly class aag.Natives.Lib.Collections.ActionTimeline Actions
  .field public static initonly class aag.Natives.Lib.Collections.PulseTimeline`1<valuetype aag.Natives.Lib.Primitives.ConstructionInfo> Constructions
  .field public static initonly class aag.Natives.Lib.Collections.PulseTimeline`1<class aag.Natives.Lib.Misc.VisibilityShape> SetVisibles
  .field public static initonly class aag.Natives.Lib.Collections.PulseTimeline`1<class aag.Natives.Lib.Misc.VisibilityShape> SetHiddens
  .field public static initonly class aag.Natives.Lib.Collections.IPositionTracker Grid
  .field public static initonly valuetype aag.Natives.Lib.Primitives.Point[] CachedPosition
  .field public static initonly bool[] CachedActive
  .method public hidebysig specialname static
          void  add_OnReset(class aag.Natives.SimpleEvent 'value') cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Snapshot::add_OnReset
  .method public hidebysig specialname static
          void  remove_OnReset(class aag.Natives.SimpleEvent 'value') cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Snapshot::remove_OnReset
  .method public hidebysig specialname static
          int64  get_RenderTime() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Snapshot::get_RenderTime
  .method public hidebysig specialname static
          int64  get_CurrentTime() cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Snapshot::get_CurrentTime
  .method public hidebysig specialname static
          string  get_CurrentMap() cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Snapshot::get_CurrentMap
  .method public hidebysig specialname static
          void  set_CurrentMap(string 'value') cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Snapshot::set_CurrentMap
  .method public hidebysig specialname static
          int32  get_SuddenDeathCount() cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Snapshot::get_SuddenDeathCount
  .method public hidebysig specialname static
          void  set_SuddenDeathCount(int32 'value') cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Snapshot::set_SuddenDeathCount
  .method public hidebysig static void  SetAllTime(int64 ticks) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Snapshot::SetAllTime
  .event aag.Natives.SimpleEvent OnReset
  {
    .addon void aag.Natives.Snapshot::add_OnReset(class aag.Natives.SimpleEvent)
    .removeon void aag.Natives.Snapshot::remove_OnReset(class aag.Natives.SimpleEvent)
  } // end of event Snapshot::OnReset
  .property callconv(8) int64 RenderTime()
  {
    .get int64 aag.Natives.Snapshot::get_RenderTime()
  } // end of property Snapshot::RenderTime
  .property callconv(8) int64 CurrentTime()
  {
    .get int64 aag.Natives.Snapshot::get_CurrentTime()
  } // end of property Snapshot::CurrentTime
  .property callconv(8) string CurrentMap()
  {
    .get string aag.Natives.Snapshot::get_CurrentMap()
    .set void aag.Natives.Snapshot::set_CurrentMap(string)
  } // end of property Snapshot::CurrentMap
  .property callconv(8) int32 SuddenDeathCount()
  {
    .get int32 aag.Natives.Snapshot::get_SuddenDeathCount()
    .set void aag.Natives.Snapshot::set_SuddenDeathCount(int32)
  } // end of property Snapshot::SuddenDeathCount
} // end of class aag.Natives.Snapshot
.class public auto ansi sealed aag.Natives.LegionTD2ServerType
       extends [mscorlib]System.Enum
{
  .field public specialname rtspecialname int32 value__
  .field public static literal valuetype aag.Natives.LegionTD2ServerType LobbyServer = int32(0x00000000)
  .field public static literal valuetype aag.Natives.LegionTD2ServerType GameServer = int32(0x00000001)
  .field public static literal valuetype aag.Natives.LegionTD2ServerType LoginServer = int32(0x00000002)
} // end of class aag.Natives.LegionTD2ServerType
.class public auto ansi sealed aag.Natives.Handshakes
       extends [mscorlib]System.Enum
{
  .field public specialname rtspecialname int32 value__
  .field public static literal valuetype aag.Natives.Handshakes Init = int32(0x00000000)
  .field public static literal valuetype aag.Natives.Handshakes GameServerWelcome = int32(0x00000001)
  .field public static literal valuetype aag.Natives.Handshakes RedeemMatchmakerTicket = int32(0x00000002)
  .field public static literal valuetype aag.Natives.Handshakes AuthenticateSessionTicket = int32(0x00000003)
  .field public static literal valuetype aag.Natives.Handshakes AuthenticateAsGameServer = int32(0x00000004)
  .field public static literal valuetype aag.Natives.Handshakes LobbyReady = int32(0x00000005)
  .field public static literal valuetype aag.Natives.Handshakes UpdateLoginQueuePosition = int32(0x00000006)
  .field public static literal valuetype aag.Natives.Handshakes RequestGameServerWelcome = int32(0x00000007)
  .field public static literal valuetype aag.Natives.Handshakes ClientConnectedToLogin = int32(0x00000008)
  .field public static literal valuetype aag.Natives.Handshakes ClientLoginHandshake = int32(0x00000009)
} // end of class aag.Natives.Handshakes
.class public auto ansi sealed aag.Natives.TargetFilter
       extends [mscorlib]System.Enum
{
  .custom instance void [mscorlib]System.FlagsAttribute::.ctor() = {}
  .field public specialname rtspecialname int32 value__
  .field public static literal valuetype aag.Natives.TargetFilter None = int32(0x00000000)
  .field public static literal valuetype aag.Natives.TargetFilter Allied = int32(0x00000002)
  .field public static literal valuetype aag.Natives.TargetFilter Enemy = int32(0x00000004)
  .field public static literal valuetype aag.Natives.TargetFilter SamePlayer = int32(0x00000008)
  .field public static literal valuetype aag.Natives.TargetFilter Self = int32(0x00000010)
  .field public static literal valuetype aag.Natives.TargetFilter NotSelf = int32(0x00000020)
  .field public static literal valuetype aag.Natives.TargetFilter Boss = int32(0x00000040)
  .field public static literal valuetype aag.Natives.TargetFilter NonBoss = int32(0x00000080)
  .field public static literal valuetype aag.Natives.TargetFilter Building = int32(0x00000100)
  .field public static literal valuetype aag.Natives.TargetFilter NonBuilding = int32(0x00000200)
  .field public static literal valuetype aag.Natives.TargetFilter Dead = int32(0x00000400)
  .field public static literal valuetype aag.Natives.TargetFilter Air = int32(0x00000800)
  .field public static literal valuetype aag.Natives.TargetFilter Ground = int32(0x00001000)
  .field public static literal valuetype aag.Natives.TargetFilter Immune = int32(0x00002000)
  .field public static literal valuetype aag.Natives.TargetFilter Mechanical = int32(0x00004000)
  .field public static literal valuetype aag.Natives.TargetFilter Organic = int32(0x00008000)
  .field public static literal valuetype aag.Natives.TargetFilter Summoned = int32(0x00010000)
  .field public static literal valuetype aag.Natives.TargetFilter Undead = int32(0x00020000)
  .field public static literal valuetype aag.Natives.TargetFilter Unselectable = int32(0x00040000)
  .field public static literal valuetype aag.Natives.TargetFilter Invulnerable = int32(0x00080000)
  .field public static literal valuetype aag.Natives.TargetFilter King = int32(0x00100000)
  .field public static literal valuetype aag.Natives.TargetFilter NonKing = int32(0x00200000)
  .field public static literal valuetype aag.Natives.TargetFilter Ghost = int32(0x00400000)
  .field public static literal valuetype aag.Natives.TargetFilter Harvestable = int32(0x00800000)
  .field public static literal valuetype aag.Natives.TargetFilter Hidden = int32(0x01000000)
  .field public static literal valuetype aag.Natives.TargetFilter Uncontrollable = int32(0x02000000)
  .field public static literal valuetype aag.Natives.TargetFilter Melee = int32(0x04000000)
  .field public static literal valuetype aag.Natives.TargetFilter Ranged = int32(0x08000000)
  .field public static literal valuetype aag.Natives.TargetFilter CannotBeHealed = int32(0x10000000)
} // end of class aag.Natives.TargetFilter
.class public auto ansi sealed aag.Natives.SquareFlag
       extends [mscorlib]System.Enum
{
  .custom instance void [mscorlib]System.FlagsAttribute::.ctor() = {}
  .field public specialname rtspecialname int32 value__
  .field public static literal valuetype aag.Natives.SquareFlag None = int32(0x00000000)
  .field public static literal valuetype aag.Natives.SquareFlag IsGround = int32(0x00000002)
  .field public static literal valuetype aag.Natives.SquareFlag BlocksGround = int32(0x00000004)
  .field public static literal valuetype aag.Natives.SquareFlag BlocksAir = int32(0x00000008)
  .field public static literal valuetype aag.Natives.SquareFlag BlocksVision = int32(0x00000010)
  .field public static literal valuetype aag.Natives.SquareFlag Buildable0 = int32(0x00000020)
  .field public static literal valuetype aag.Natives.SquareFlag Buildable1 = int32(0x00000040)
  .field public static literal valuetype aag.Natives.SquareFlag Buildable2 = int32(0x00000080)
  .field public static literal valuetype aag.Natives.SquareFlag Buildable3 = int32(0x00000100)
  .field public static literal valuetype aag.Natives.SquareFlag Buildable4 = int32(0x00000200)
  .field public static literal valuetype aag.Natives.SquareFlag Buildable5 = int32(0x00000400)
  .field public static literal valuetype aag.Natives.SquareFlag Buildable6 = int32(0x00000800)
  .field public static literal valuetype aag.Natives.SquareFlag Buildable7 = int32(0x00001000)
  .field public static literal valuetype aag.Natives.SquareFlag Buildable8 = int32(0x00002000)
  .field public static literal valuetype aag.Natives.SquareFlag Buildable9 = int32(0x00004000)
  .field public static literal valuetype aag.Natives.SquareFlag Buildable10 = int32(0x00008000)
  .field public static literal valuetype aag.Natives.SquareFlag Buildable11 = int32(0x00010000)
  .field public static literal valuetype aag.Natives.SquareFlag Buildable12 = int32(0x00020000)
  .field public static literal valuetype aag.Natives.SquareFlag Visible0 = int32(0x00040000)
  .field public static literal valuetype aag.Natives.SquareFlag Visible1 = int32(0x00080000)
  .field public static literal valuetype aag.Natives.SquareFlag Visible2 = int32(0x00100000)
  .field public static literal valuetype aag.Natives.SquareFlag Visible3 = int32(0x00200000)
  .field public static literal valuetype aag.Natives.SquareFlag Visible4 = int32(0x00400000)
  .field public static literal valuetype aag.Natives.SquareFlag Visible5 = int32(0x00800000)
  .field public static literal valuetype aag.Natives.SquareFlag Visible6 = int32(0x01000000)
  .field public static literal valuetype aag.Natives.SquareFlag Visible7 = int32(0x02000000)
  .field public static literal valuetype aag.Natives.SquareFlag Visible8 = int32(0x04000000)
  .field public static literal valuetype aag.Natives.SquareFlag Visible9 = int32(0x08000000)
  .field public static literal valuetype aag.Natives.SquareFlag Visible10 = int32(0x10000000)
  .field public static literal valuetype aag.Natives.SquareFlag Visible11 = int32(0x20000000)
  .field public static literal valuetype aag.Natives.SquareFlag Visible12 = int32(0x40000000)
  .field public static literal valuetype aag.Natives.SquareFlag BlocksConstruction = int32(0x80000000)
} // end of class aag.Natives.SquareFlag
.class public auto ansi sealed aag.Natives.HudSection
       extends [mscorlib]System.Enum
{
  .field public specialname rtspecialname int32 value__
  .field public static literal valuetype aag.Natives.HudSection None = int32(0x00000000)
  .field public static literal valuetype aag.Natives.HudSection Dashboard = int32(0x00000001)
  .field public static literal valuetype aag.Natives.HudSection Windshield = int32(0x00000002)
  .field public static literal valuetype aag.Natives.HudSection Glovebox = int32(0x00000003)
  .field public static literal valuetype aag.Natives.HudSection LeftKing = int32(0x00000004)
  .field public static literal valuetype aag.Natives.HudSection RightKing = int32(0x00000005)
  .field public static literal valuetype aag.Natives.HudSection Target = int32(0x00000006)
  .field public static literal valuetype aag.Natives.HudSection Scoreboard = int32(0x00000007)
  .field public static literal valuetype aag.Natives.HudSection Console = int32(0x00000008)
  .field public static literal valuetype aag.Natives.HudSection Leftbox = int32(0x00000009)
} // end of class aag.Natives.HudSection
.class public auto ansi sealed aag.Natives.HudShortcut
       extends [mscorlib]System.Enum
{
  .field public specialname rtspecialname int32 value__
  .field public static literal valuetype aag.Natives.HudShortcut Home = int32(0x00000000)
  .field public static literal valuetype aag.Natives.HudShortcut SelectKing = int32(0x00000001)
  .field public static literal valuetype aag.Natives.HudShortcut SelectEnemyKing = int32(0x00000002)
} // end of class aag.Natives.HudShortcut
.class public auto ansi sealed aag.Natives.AnimationType
       extends [mscorlib]System.Enum
{
  .field public specialname rtspecialname int32 value__
  .field public static literal valuetype aag.Natives.AnimationType Breathe = int32(0x00000000)
  .field public static literal valuetype aag.Natives.AnimationType Forward = int32(0x00000001)
  .field public static literal valuetype aag.Natives.AnimationType Attack = int32(0x00000002)
  .field public static literal valuetype aag.Natives.AnimationType Death = int32(0x00000003)
  .field public static literal valuetype aag.Natives.AnimationType Idle = int32(0x00000004)
  .field public static literal valuetype aag.Natives.AnimationType Spell = int32(0x00000005)
  .field public static literal valuetype aag.Natives.AnimationType Burrow = int32(0x00000006)
  .field public static literal valuetype aag.Natives.AnimationType Unburrow = int32(0x00000007)
} // end of class aag.Natives.AnimationType
.class public auto ansi sealed aag.Natives.AttackType
       extends [mscorlib]System.Enum
{
  .field public specialname rtspecialname int32 value__
  .field public static literal valuetype aag.Natives.AttackType Pierce = int32(0x00000000)
  .field public static literal valuetype aag.Natives.AttackType Impact = int32(0x00000001)
  .field public static literal valuetype aag.Natives.AttackType Magic = int32(0x00000002)
  .field public static literal valuetype aag.Natives.AttackType Pure = int32(0x00000003)
} // end of class aag.Natives.AttackType
.class public auto ansi sealed aag.Natives.ArmorType
       extends [mscorlib]System.Enum
{
  .field public specialname rtspecialname int32 value__
  .field public static literal valuetype aag.Natives.ArmorType Immaterial = int32(0x00000000)
  .field public static literal valuetype aag.Natives.ArmorType Swift = int32(0x00000001)
  .field public static literal valuetype aag.Natives.ArmorType Natural = int32(0x00000002)
  .field public static literal valuetype aag.Natives.ArmorType Arcane = int32(0x00000003)
  .field public static literal valuetype aag.Natives.ArmorType Fortified = int32(0x00000004)
} // end of class aag.Natives.ArmorType
.class public auto ansi sealed aag.Natives.MoveType
       extends [mscorlib]System.Enum
{
  .field public specialname rtspecialname int32 value__
  .field public static literal valuetype aag.Natives.MoveType None = int32(0x00000000)
  .field public static literal valuetype aag.Natives.MoveType Ground = int32(0x00000001)
  .field public static literal valuetype aag.Natives.MoveType Hover = int32(0x00000002)
  .field public static literal valuetype aag.Natives.MoveType Air = int32(0x00000003)
  .field public static literal valuetype aag.Natives.MoveType Ghost = int32(0x00000004)
} // end of class aag.Natives.MoveType
.class public auto ansi sealed aag.Natives.AttachmentPoint
       extends [mscorlib]System.Enum
{
  .field public specialname rtspecialname int32 value__
  .field public static literal valuetype aag.Natives.AttachmentPoint Head = int32(0x00000000)
  .field public static literal valuetype aag.Natives.AttachmentPoint Chest = int32(0x00000001)
  .field public static literal valuetype aag.Natives.AttachmentPoint Shoulders = int32(0x00000002)
  .field public static literal valuetype aag.Natives.AttachmentPoint Arms = int32(0x00000003)
  .field public static literal valuetype aag.Natives.AttachmentPoint Hands = int32(0x00000004)
  .field public static literal valuetype aag.Natives.AttachmentPoint Back = int32(0x00000005)
  .field public static literal valuetype aag.Natives.AttachmentPoint Legs = int32(0x00000006)
  .field public static literal valuetype aag.Natives.AttachmentPoint Weapon = int32(0x00000007)
  .field public static literal valuetype aag.Natives.AttachmentPoint Shield = int32(0x00000008)
  .field public static literal valuetype aag.Natives.AttachmentPoint Tail = int32(0x00000009)
  .field public static literal valuetype aag.Natives.AttachmentPoint Belt = int32(0x0000000A)
  .field public static literal valuetype aag.Natives.AttachmentPoint Pet = int32(0x0000000B)
  .field public static literal valuetype aag.Natives.AttachmentPoint Misc1 = int32(0x0000000C)
  .field public static literal valuetype aag.Natives.AttachmentPoint Misc2 = int32(0x0000000D)
  .field public static literal valuetype aag.Natives.AttachmentPoint Misc3 = int32(0x0000000E)
  .field public static literal valuetype aag.Natives.AttachmentPoint Misc4 = int32(0x0000000F)
  .field public static literal valuetype aag.Natives.AttachmentPoint Origin = int32(0x00000010)
  .field public static literal valuetype aag.Natives.AttachmentPoint Overhead = int32(0x00000011)
  .field public static literal valuetype aag.Natives.AttachmentPoint Weapon2 = int32(0x00000012)
  .field public static literal valuetype aag.Natives.AttachmentPoint Weapon3 = int32(0x00000013)
} // end of class aag.Natives.AttachmentPoint
.class public auto ansi sealed aag.Natives.ActionRequirement
       extends [mscorlib]System.Enum
{
  .field public specialname rtspecialname int32 value__
  .field public static literal valuetype aag.Natives.ActionRequirement Ready = int32(0x00000000)
  .field public static literal valuetype aag.Natives.ActionRequirement NeedGold = int32(0x00000001)
  .field public static literal valuetype aag.Natives.ActionRequirement NeedMythium = int32(0x00000002)
  .field public static literal valuetype aag.Natives.ActionRequirement NeedFood = int32(0x00000003)
  .field public static literal valuetype aag.Natives.ActionRequirement NeedUnitType = int32(0x00000004)
  .field public static literal valuetype aag.Natives.ActionRequirement NeedHp = int32(0x00000005)
  .field public static literal valuetype aag.Natives.ActionRequirement NeedMana = int32(0x00000006)
  .field public static literal valuetype aag.Natives.ActionRequirement IsOnCooldown = int32(0x00000007)
  .field public static literal valuetype aag.Natives.ActionRequirement IsOutOfStock = int32(0x00000008)
  .field public static literal valuetype aag.Natives.ActionRequirement QueueIsFull = int32(0x00000009)
  .field public static literal valuetype aag.Natives.ActionRequirement AlreadyMaxLevel = int32(0x0000000A)
  .field public static literal valuetype aag.Natives.ActionRequirement AlreadyResearched = int32(0x0000000B)
  .field public static literal valuetype aag.Natives.ActionRequirement Invalid = int32(0x0000000C)
  .field public static literal valuetype aag.Natives.ActionRequirement AlreadyBuilt = int32(0x0000000D)
} // end of class aag.Natives.ActionRequirement
.class public auto ansi sealed aag.Natives.PingType
       extends [mscorlib]System.Enum
{
  .field public specialname rtspecialname int32 value__
  .field public static literal valuetype aag.Natives.PingType None = int32(0x00000000)
  .field public static literal valuetype aag.Natives.PingType Regular = int32(0x00000001)
  .field public static literal valuetype aag.Natives.PingType OnMyWay = int32(0x00000002)
  .field public static literal valuetype aag.Natives.PingType Target = int32(0x00000003)
  .field public static literal valuetype aag.Natives.PingType Warning = int32(0x00000004)
  .field public static literal valuetype aag.Natives.PingType Question = int32(0x00000005)
  .field public static literal valuetype aag.Natives.PingType Help = int32(0x00000006)
  .field public static literal valuetype aag.Natives.PingType RegularGround = int32(0x00000007)
  .field public static literal valuetype aag.Natives.PingType Checkmark = int32(0x00000008)
  .field public static literal valuetype aag.Natives.PingType ReachedKing = int32(0x00000009)
  .field public static literal valuetype aag.Natives.PingType LeakedThem = int32(0x0000000A)
} // end of class aag.Natives.PingType
.class public auto ansi sealed aag.Natives.PostGameResult
       extends [mscorlib]System.Enum
{
  .field public specialname rtspecialname int32 value__
  .field public static literal valuetype aag.Natives.PostGameResult LeftTeamWon = int32(0x00000000)
  .field public static literal valuetype aag.Natives.PostGameResult RightTeamWon = int32(0x00000001)
  .field public static literal valuetype aag.Natives.PostGameResult Tie = int32(0x00000002)
  .field public static literal valuetype aag.Natives.PostGameResult MissionComplete = int32(0x00000003)
  .field public static literal valuetype aag.Natives.PostGameResult MissionIncomplete = int32(0x00000004)
} // end of class aag.Natives.PostGameResult
.class public auto ansi sealed aag.Natives.GameResult
       extends [mscorlib]System.Enum
{
  .field public specialname rtspecialname int32 value__
  .field public static literal valuetype aag.Natives.GameResult Won = int32(0x00000000)
  .field public static literal valuetype aag.Natives.GameResult Lost = int32(0x00000001)
  .field public static literal valuetype aag.Natives.GameResult Tied = int32(0x00000002)
} // end of class aag.Natives.GameResult
.class public auto ansi sealed aag.Natives.ChatMessageType
       extends [mscorlib]System.Enum
{
  .field public specialname rtspecialname int32 value__
  .field public static literal valuetype aag.Natives.ChatMessageType Standard = int32(0x00000000)
  .field public static literal valuetype aag.Natives.ChatMessageType Affirmative = int32(0x00000001)
  .field public static literal valuetype aag.Natives.ChatMessageType Unsure = int32(0x00000002)
  .field public static literal valuetype aag.Natives.ChatMessageType Alert = int32(0x00000003)
  .field public static literal valuetype aag.Natives.ChatMessageType StandardLong = int32(0x00000004)
  .field public static literal valuetype aag.Natives.ChatMessageType Party = int32(0x00000005)
  .field public static literal valuetype aag.Natives.ChatMessageType Whisper = int32(0x00000006)
  .field public static literal valuetype aag.Natives.ChatMessageType System = int32(0x00000007)
  .field public static literal valuetype aag.Natives.ChatMessageType Discord = int32(0x00000008)
  .field public static literal valuetype aag.Natives.ChatMessageType Guild = int32(0x00000009)
  .field public static literal valuetype aag.Natives.ChatMessageType GuildNotice = int32(0x0000000A)
  .field public static literal valuetype aag.Natives.ChatMessageType ExpectingSend = int32(0x0000000B)
  .field public static literal valuetype aag.Natives.ChatMessageType ThinkingAboutSending = int32(0x0000000C)
} // end of class aag.Natives.ChatMessageType
.class public auto ansi sealed aag.Natives.UnitSoundTypes
       extends [mscorlib]System.Enum
{
  .field public specialname rtspecialname int32 value__
  .field public static literal valuetype aag.Natives.UnitSoundTypes What = int32(0x00000000)
  .field public static literal valuetype aag.Natives.UnitSoundTypes Death = int32(0x00000001)
} // end of class aag.Natives.UnitSoundTypes
.class public auto ansi sealed aag.Natives.TutorialEvents
       extends [mscorlib]System.Enum
{
  .field public specialname rtspecialname int32 value__
  .field public static literal valuetype aag.Natives.TutorialEvents None = int32(0x00000000)
  .field public static literal valuetype aag.Natives.TutorialEvents SucceedImmediately = int32(0x00000001)
  .field public static literal valuetype aag.Natives.TutorialEvents LegionSelected = int32(0x00000002)
  .field public static literal valuetype aag.Natives.TutorialEvents BuildAimerActivated = int32(0x00000003)
  .field public static literal valuetype aag.Natives.TutorialEvents BuildAimerCanceled = int32(0x00000004)
  .field public static literal valuetype aag.Natives.TutorialEvents ConstructionStarted = int32(0x00000005)
  .field public static literal valuetype aag.Natives.TutorialEvents ContinueButtonPressed = int32(0x00000006)
  .field public static literal valuetype aag.Natives.TutorialEvents AnyUnitSelected = int32(0x00000007)
  .field public static literal valuetype aag.Natives.TutorialEvents SpecificUnitSelected = int32(0x00000008)
  .field public static literal valuetype aag.Natives.TutorialEvents UnitDeselected = int32(0x00000009)
  .field public static literal valuetype aag.Natives.TutorialEvents UnitUpgraded = int32(0x0000000A)
  .field public static literal valuetype aag.Natives.TutorialEvents UnitHired = int32(0x0000000B)
  .field public static literal valuetype aag.Natives.TutorialEvents UnitTrained = int32(0x0000000C)
  .field public static literal valuetype aag.Natives.TutorialEvents WindshieldOpened = int32(0x0000000D)
  .field public static literal valuetype aag.Natives.TutorialEvents WindshieldClosed = int32(0x0000000E)
  .field public static literal valuetype aag.Natives.TutorialEvents LowGold = int32(0x0000000F)
  .field public static literal valuetype aag.Natives.TutorialEvents ZeroGold = int32(0x00000010)
  .field public static literal valuetype aag.Natives.TutorialEvents Over40Mythium = int32(0x00000011)
  .field public static literal valuetype aag.Natives.TutorialEvents WaveTimerClicked = int32(0x00000012)
} // end of class aag.Natives.TutorialEvents
.class public auto ansi sealed aag.Natives.ArrowTextFlags
       extends [mscorlib]System.Enum
{
  .custom instance void [mscorlib]System.FlagsAttribute::.ctor() = {}
  .field public specialname rtspecialname int32 value__
  .field public static literal valuetype aag.Natives.ArrowTextFlags None = int32(0x00000000)
  .field public static literal valuetype aag.Natives.ArrowTextFlags ShowImmediately = int32(0x00000001)
  .field public static literal valuetype aag.Natives.ArrowTextFlags ShowContinueButton = int32(0x00000002)
  .field public static literal valuetype aag.Natives.ArrowTextFlags PassThrough = int32(0x00000004)
  .field public static literal valuetype aag.Natives.ArrowTextFlags DontHidePrevious = int32(0x00000008)
  .field public static literal valuetype aag.Natives.ArrowTextFlags DontShowArrow = int32(0x00000010)
  .field public static literal valuetype aag.Natives.ArrowTextFlags Mirror = int32(0x00000020)
  .field public static literal valuetype aag.Natives.ArrowTextFlags PanCameraToTarget = int32(0x00000040)
  .field public static literal valuetype aag.Natives.ArrowTextFlags DontShowSquare = int32(0x00000080)
  .field public static literal valuetype aag.Natives.ArrowTextFlags LockCameraOnTarget = int32(0x00000100)
  .field public static literal valuetype aag.Natives.ArrowTextFlags ForceExitCinematicMode = int32(0x00000200)
  .field public static literal valuetype aag.Natives.ArrowTextFlags ForceAllowActionsWithContinue = int32(0x00000400)
} // end of class aag.Natives.ArrowTextFlags
.class public auto ansi sealed aag.Natives.SupportedLanguageType
       extends [mscorlib]System.Enum
{
  .field public specialname rtspecialname int32 value__
  .field public static literal valuetype aag.Natives.SupportedLanguageType none = int32(0x00000000)
  .field public static literal valuetype aag.Natives.SupportedLanguageType english = int32(0x00000001)
  .field public static literal valuetype aag.Natives.SupportedLanguageType afrikaans = int32(0x00000002)
  .field public static literal valuetype aag.Natives.SupportedLanguageType arabic = int32(0x00000003)
  .field public static literal valuetype aag.Natives.SupportedLanguageType bulgarian = int32(0x00000004)
  .field public static literal valuetype aag.Natives.SupportedLanguageType chinese_simplified = int32(0x00000005)
  .field public static literal valuetype aag.Natives.SupportedLanguageType chinese_traditional = int32(0x00000006)
  .field public static literal valuetype aag.Natives.SupportedLanguageType croatian = int32(0x00000007)
  .field public static literal valuetype aag.Natives.SupportedLanguageType czech = int32(0x00000008)
  .field public static literal valuetype aag.Natives.SupportedLanguageType danish = int32(0x00000009)
  .field public static literal valuetype aag.Natives.SupportedLanguageType dutch = int32(0x0000000A)
  .field public static literal valuetype aag.Natives.SupportedLanguageType finnish = int32(0x0000000B)
  .field public static literal valuetype aag.Natives.SupportedLanguageType french = int32(0x0000000C)
  .field public static literal valuetype aag.Natives.SupportedLanguageType german = int32(0x0000000D)
  .field public static literal valuetype aag.Natives.SupportedLanguageType hungarian = int32(0x0000000E)
  .field public static literal valuetype aag.Natives.SupportedLanguageType indonesian = int32(0x0000000F)
  .field public static literal valuetype aag.Natives.SupportedLanguageType italian = int32(0x00000010)
  .field public static literal valuetype aag.Natives.SupportedLanguageType japanese = int32(0x00000011)
  .field public static literal valuetype aag.Natives.SupportedLanguageType korean = int32(0x00000012)
  .field public static literal valuetype aag.Natives.SupportedLanguageType latvian = int32(0x00000013)
  .field public static literal valuetype aag.Natives.SupportedLanguageType lithuanian = int32(0x00000014)
  .field public static literal valuetype aag.Natives.SupportedLanguageType norwegian = int32(0x00000015)
  .field public static literal valuetype aag.Natives.SupportedLanguageType persian = int32(0x00000016)
  .field public static literal valuetype aag.Natives.SupportedLanguageType pirate = int32(0x00000017)
  .field public static literal valuetype aag.Natives.SupportedLanguageType polish = int32(0x00000018)
  .field public static literal valuetype aag.Natives.SupportedLanguageType portuguese = int32(0x00000019)
  .field public static literal valuetype aag.Natives.SupportedLanguageType portuguese_br = int32(0x0000001A)
  .field public static literal valuetype aag.Natives.SupportedLanguageType romanian = int32(0x0000001B)
  .field public static literal valuetype aag.Natives.SupportedLanguageType russian = int32(0x0000001C)
  .field public static literal valuetype aag.Natives.SupportedLanguageType slovak = int32(0x0000001D)
  .field public static literal valuetype aag.Natives.SupportedLanguageType spanish = int32(0x0000001E)
  .field public static literal valuetype aag.Natives.SupportedLanguageType spanish_c = int32(0x0000001F)
  .field public static literal valuetype aag.Natives.SupportedLanguageType swedish = int32(0x00000020)
  .field public static literal valuetype aag.Natives.SupportedLanguageType turkish = int32(0x00000021)
  .field public static literal valuetype aag.Natives.SupportedLanguageType ukrainian = int32(0x00000022)
  .field public static literal valuetype aag.Natives.SupportedLanguageType vietnamese = int32(0x00000023)
} // end of class aag.Natives.SupportedLanguageType
.class public auto ansi sealed aag.Natives.FloatingTextStyle
       extends [mscorlib]System.Enum
{
  .field public specialname rtspecialname int32 value__
  .field public static literal valuetype aag.Natives.FloatingTextStyle BountyText = int32(0x00000000)
  .field public static literal valuetype aag.Natives.FloatingTextStyle HealText = int32(0x00000001)
  .field public static literal valuetype aag.Natives.FloatingTextStyle MythiumText = int32(0x00000002)
  .field public static literal valuetype aag.Natives.FloatingTextStyle IncomeText = int32(0x00000003)
  .field public static literal valuetype aag.Natives.FloatingTextStyle UnitStatsText = int32(0x00000004)
  .field public static literal valuetype aag.Natives.FloatingTextStyle DamageText = int32(0x00000005)
  .field public static literal valuetype aag.Natives.FloatingTextStyle SpellText = int32(0x00000006)
  .field public static literal valuetype aag.Natives.FloatingTextStyle EnemyDamageText = int32(0x00000007)
  .field public static literal valuetype aag.Natives.FloatingTextStyle DodgedText = int32(0x00000008)
  .field public static literal valuetype aag.Natives.FloatingTextStyle ManaText = int32(0x00000009)
  .field public static literal valuetype aag.Natives.FloatingTextStyle BuffText = int32(0x0000000A)
  .field public static literal valuetype aag.Natives.FloatingTextStyle NonCombatText = int32(0x0000000B)
  .field public static literal valuetype aag.Natives.FloatingTextStyle SpecialMythiumText = int32(0x0000000C)
} // end of class aag.Natives.FloatingTextStyle
.class public auto ansi sealed aag.Natives.CustomGameModes
       extends [mscorlib]System.Enum
{
  .custom instance void [mscorlib]System.FlagsAttribute::.ctor() = {}
  .field public specialname rtspecialname int32 value__
  .field public static literal valuetype aag.Natives.CustomGameModes unset = int32(0x00000000)
  .field public static literal valuetype aag.Natives.CustomGameModes none = int32(0x00000001)
  .field public static literal valuetype aag.Natives.CustomGameModes chaos = int32(0x00000002)
  .field public static literal valuetype aag.Natives.CustomGameModes x2 = int32(0x00000004)
  .field public static literal valuetype aag.Natives.CustomGameModes hybrid = int32(0x00000008)
  .field public static literal valuetype aag.Natives.CustomGameModes noT1s = int32(0x00000010)
  .field public static literal valuetype aag.Natives.CustomGameModes allVisible = int32(0x00000020)
  .field public static literal valuetype aag.Natives.CustomGameModes noSaving = int32(0x00000040)
  .field public static literal valuetype aag.Natives.CustomGameModes prophet = int32(0x00000080)
  .field public static literal valuetype aag.Natives.CustomGameModes teammercs = int32(0x00000100)
  .field public static literal valuetype aag.Natives.CustomGameModes fog = int32(0x00000200)
  .field public static literal valuetype aag.Natives.CustomGameModes extraGold = int32(0x00000400)
  .field public static literal valuetype aag.Natives.CustomGameModes mastermind = int32(0x00000800)
  .field public static literal valuetype aag.Natives.CustomGameModes guildBattle = int32(0x00001000)
  .field public static literal valuetype aag.Natives.CustomGameModes autoHandicap = int32(0x00002000)
  .field public static literal valuetype aag.Natives.CustomGameModes duel = int32(0x00004000)
  .field public static literal valuetype aag.Natives.CustomGameModes disableIncomeAndChill = int32(0x00008000)
} // end of class aag.Natives.CustomGameModes
.class public auto ansi sealed aag.Natives.MastermindVariant
       extends [mscorlib]System.Enum
{
  .field public specialname rtspecialname int32 value__
  .field public static literal valuetype aag.Natives.MastermindVariant None = int32(0x00000000)
  .field public static literal valuetype aag.Natives.MastermindVariant LockIn = int32(0x00000001)
  .field public static literal valuetype aag.Natives.MastermindVariant Greed = int32(0x00000002)
  .field public static literal valuetype aag.Natives.MastermindVariant Redraw = int32(0x00000003)
  .field public static literal valuetype aag.Natives.MastermindVariant Yolo = int32(0x00000004)
  .field public static literal valuetype aag.Natives.MastermindVariant Chaos = int32(0x00000005)
  .field public static literal valuetype aag.Natives.MastermindVariant Hybrid = int32(0x00000006)
  .field public static literal valuetype aag.Natives.MastermindVariant Fiesta = int32(0x00000007)
  .field public static literal valuetype aag.Natives.MastermindVariant CashOut = int32(0x00000008)
  .field public static literal valuetype aag.Natives.MastermindVariant Castle = int32(0x00000009)
  .field public static literal valuetype aag.Natives.MastermindVariant Cartel = int32(0x0000000A)
  .field public static literal valuetype aag.Natives.MastermindVariant Champion = int32(0x0000000B)
  .field public static literal valuetype aag.Natives.MastermindVariant Kingsguard = int32(0x0000000C)
  .field public static literal valuetype aag.Natives.MastermindVariant Scrapper = int32(0x0000000D)
  .field public static literal valuetype aag.Natives.MastermindVariant Megamind = int32(0x0000000E)
  .field public static literal valuetype aag.Natives.MastermindVariant Saboteur = int32(0x0000000F)
  .field public static literal valuetype aag.Natives.MastermindVariant Stash = int32(0x00000010)
  .field public static literal valuetype aag.Natives.MastermindVariant Miner = int32(0x00000011)
  .field public static literal valuetype aag.Natives.MastermindVariant Aristocrat = int32(0x00000012)
  .field public static literal valuetype aag.Natives.MastermindVariant Moneylender = int32(0x00000013)
  .field public static literal valuetype aag.Natives.MastermindVariant Shepherd = int32(0x00000014)
  .field public static literal valuetype aag.Natives.MastermindVariant Evolution = int32(0x00000015)
  .field public static literal valuetype aag.Natives.MastermindVariant Swarm = int32(0x00000016)
  .field public static literal valuetype aag.Natives.MastermindVariant Ace = int32(0x00000017)
} // end of class aag.Natives.MastermindVariant
.class public auto ansi sealed aag.Natives.MastermindPlaystyleStatus
       extends [mscorlib]System.Enum
{
  .field public specialname rtspecialname int32 value__
  .field public static literal valuetype aag.Natives.MastermindPlaystyleStatus Selectable = int32(0x00000000)
  .field public static literal valuetype aag.Natives.MastermindPlaystyleStatus Locked = int32(0x00000001)
  .field public static literal valuetype aag.Natives.MastermindPlaystyleStatus Unavailable = int32(0x00000002)
  .field public static literal valuetype aag.Natives.MastermindPlaystyleStatus Unreleased = int32(0x00000008)
} // end of class aag.Natives.MastermindPlaystyleStatus
.class public auto ansi sealed aag.Natives.LoadingScreenProfileModifier
       extends [mscorlib]System.Enum
{
  .field public specialname rtspecialname int32 value__
  .field public static literal valuetype aag.Natives.LoadingScreenProfileModifier None = int32(0x00000000)
  .field public static literal valuetype aag.Natives.LoadingScreenProfileModifier NoobProfile = int32(0x00000001)
} // end of class aag.Natives.LoadingScreenProfileModifier
.class public auto ansi sealed aag.Natives.QueueActionType
       extends [mscorlib]System.Enum
{
  .field public specialname rtspecialname int32 value__
  .field public static literal valuetype aag.Natives.QueueActionType QueueMercenary = int32(0x00000000)
  .field public static literal valuetype aag.Natives.QueueActionType QueueWorker = int32(0x00000001)
  .field public static literal valuetype aag.Natives.QueueActionType QueueKingUpgrade = int32(0x00000002)
} // end of class aag.Natives.QueueActionType
.class public auto ansi sealed aag.Natives.SendDecision
       extends [mscorlib]System.Enum
{
  .field public specialname rtspecialname int32 value__
  .field public static literal valuetype aag.Natives.SendDecision None = int32(0x00000000)
  .field public static literal valuetype aag.Natives.SendDecision Save = int32(0x00000001)
  .field public static literal valuetype aag.Natives.SendDecision Income = int32(0x00000002)
  .field public static literal valuetype aag.Natives.SendDecision Power = int32(0x00000003)
} // end of class aag.Natives.SendDecision
.class public auto ansi beforefieldinit aag.Natives.Lib.ViewObjects.CampaignObjectiveProperties
       extends [mscorlib]System.Object
{
  .field public string name
  .field public string actionString
  .method public hidebysig specialname instance int32
          get_key() cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method CampaignObjectiveProperties::get_key
  .method public hidebysig specialname instance void
          set_key(int32 'value') cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method CampaignObjectiveProperties::set_key
  .method public hidebysig specialname instance int32
          get_current() cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method CampaignObjectiveProperties::get_current
  .method public hidebysig specialname instance void
          set_current(int32 'value') cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method CampaignObjectiveProperties::set_current
  .method public hidebysig specialname instance int32
          get_total() cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method CampaignObjectiveProperties::get_total
  .method public hidebysig specialname instance void
          set_total(int32 'value') cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method CampaignObjectiveProperties::set_total
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method CampaignObjectiveProperties::.ctor
  .property instance callconv(8) int32 key()
  {
    .get instance int32 aag.Natives.Lib.ViewObjects.CampaignObjectiveProperties::get_key()
    .set instance void aag.Natives.Lib.ViewObjects.CampaignObjectiveProperties::set_key(int32)
  } // end of property CampaignObjectiveProperties::key
  .property instance callconv(8) int32 current()
  {
    .get instance int32 aag.Natives.Lib.ViewObjects.CampaignObjectiveProperties::get_current()
    .set instance void aag.Natives.Lib.ViewObjects.CampaignObjectiveProperties::set_current(int32)
  } // end of property CampaignObjectiveProperties::current
  .property instance callconv(8) int32 total()
  {
    .get instance int32 aag.Natives.Lib.ViewObjects.CampaignObjectiveProperties::get_total()
    .set instance void aag.Natives.Lib.ViewObjects.CampaignObjectiveProperties::set_total(int32)
  } // end of property CampaignObjectiveProperties::total
} // end of class aag.Natives.Lib.ViewObjects.CampaignObjectiveProperties
.class public auto ansi aag.Natives.Lib.ViewObjects.CustomGameSettingsProperties
       extends [mscorlib]System.Object
{
  .method public hidebysig specialname instance bool
          get_sandboxMode() cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method CustomGameSettingsProperties::get_sandboxMode
  .method public hidebysig specialname instance void
          set_sandboxMode(bool 'value') cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method CustomGameSettingsProperties::set_sandboxMode
  .method public hidebysig specialname instance valuetype aag.Natives.CustomGameModes
          get_customGameModes() cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method CustomGameSettingsProperties::get_customGameModes
  .method public hidebysig specialname instance void
          set_customGameModes(valuetype aag.Natives.CustomGameModes 'value') cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method CustomGameSettingsProperties::set_customGameModes
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method CustomGameSettingsProperties::.ctor
  .property instance callconv(8) bool sandboxMode()
  {
    .get instance bool aag.Natives.Lib.ViewObjects.CustomGameSettingsProperties::get_sandboxMode()
    .set instance void aag.Natives.Lib.ViewObjects.CustomGameSettingsProperties::set_sandboxMode(bool)
  } // end of property CustomGameSettingsProperties::sandboxMode
  .property instance callconv(8) valuetype aag.Natives.CustomGameModes
          customGameModes()
  {
    .get instance valuetype aag.Natives.CustomGameModes aag.Natives.Lib.ViewObjects.CustomGameSettingsProperties::get_customGameModes()
    .set instance void aag.Natives.Lib.ViewObjects.CustomGameSettingsProperties::set_customGameModes(valuetype aag.Natives.CustomGameModes)
  } // end of property CustomGameSettingsProperties::customGameModes
} // end of class aag.Natives.Lib.ViewObjects.CustomGameSettingsProperties
.class public auto ansi beforefieldinit aag.Natives.Lib.ViewObjects.LoadingStickerProperties
       extends [mscorlib]System.Object
{
  .method public hidebysig specialname instance string
          get_name() cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method LoadingStickerProperties::get_name
  .method public hidebysig specialname instance void
          set_name(string 'value') cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method LoadingStickerProperties::set_name
  .method public hidebysig specialname instance string
          get_guild() cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method LoadingStickerProperties::get_guild
  .method public hidebysig specialname instance void
          set_guild(string 'value') cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method LoadingStickerProperties::set_guild
  .method public hidebysig specialname instance string
          get_tagline() cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method LoadingStickerProperties::get_tagline
  .method public hidebysig specialname instance void
          set_tagline(string 'value') cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method LoadingStickerProperties::set_tagline
  .method public hidebysig specialname instance int32
          get_rating() cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method LoadingStickerProperties::get_rating
  .method public hidebysig specialname instance void
          set_rating(int32 'value') cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method LoadingStickerProperties::set_rating
  .method public hidebysig specialname instance string
          get_image() cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method LoadingStickerProperties::get_image
  .method public hidebysig specialname instance void
          set_image(string 'value') cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method LoadingStickerProperties::set_image
  .method public hidebysig specialname instance int32
          get_avatarStacks() cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method LoadingStickerProperties::get_avatarStacks
  .method public hidebysig specialname instance void
          set_avatarStacks(int32 'value') cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method LoadingStickerProperties::set_avatarStacks
  .method public hidebysig specialname instance string
          get_countryCode() cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method LoadingStickerProperties::get_countryCode
  .method public hidebysig specialname instance void
          set_countryCode(string 'value') cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method LoadingStickerProperties::set_countryCode
  .method public hidebysig specialname instance int32
          get_lastSeasonRating() cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method LoadingStickerProperties::get_lastSeasonRating
  .method public hidebysig specialname instance void
          set_lastSeasonRating(int32 'value') cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method LoadingStickerProperties::set_lastSeasonRating
  .method public hidebysig specialname instance bool
          get_showRanks() cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method LoadingStickerProperties::get_showRanks
  .method public hidebysig specialname instance void
          set_showRanks(bool 'value') cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method LoadingStickerProperties::set_showRanks
  .property instance callconv(8) string name()
  {
    .get instance string aag.Natives.Lib.ViewObjects.LoadingStickerProperties::get_name()
    .set instance void aag.Natives.Lib.ViewObjects.LoadingStickerProperties::set_name(string)
  } // end of property LoadingStickerProperties::name
  .property instance callconv(8) string guild()
  {
    .get instance string aag.Natives.Lib.ViewObjects.LoadingStickerProperties::get_guild()
    .set instance void aag.Natives.Lib.ViewObjects.LoadingStickerProperties::set_guild(string)
  } // end of property LoadingStickerProperties::guild
  .property instance callconv(8) string tagline()
  {
    .get instance string aag.Natives.Lib.ViewObjects.LoadingStickerProperties::get_tagline()
    .set instance void aag.Natives.Lib.ViewObjects.LoadingStickerProperties::set_tagline(string)
  } // end of property LoadingStickerProperties::tagline
  .property instance callconv(8) int32 rating()
  {
    .get instance int32 aag.Natives.Lib.ViewObjects.LoadingStickerProperties::get_rating()
    .set instance void aag.Natives.Lib.ViewObjects.LoadingStickerProperties::set_rating(int32)
  } // end of property LoadingStickerProperties::rating
  .property instance callconv(8) string image()
  {
    .get instance string aag.Natives.Lib.ViewObjects.LoadingStickerProperties::get_image()
    .set instance void aag.Natives.Lib.ViewObjects.LoadingStickerProperties::set_image(string)
  } // end of property LoadingStickerProperties::image
  .property instance callconv(8) int32 avatarStacks()
  {
    .get instance int32 aag.Natives.Lib.ViewObjects.LoadingStickerProperties::get_avatarStacks()
    .set instance void aag.Natives.Lib.ViewObjects.LoadingStickerProperties::set_avatarStacks(int32)
  } // end of property LoadingStickerProperties::avatarStacks
  .property instance callconv(8) string countryCode()
  {
    .get instance string aag.Natives.Lib.ViewObjects.LoadingStickerProperties::get_countryCode()
    .set instance void aag.Natives.Lib.ViewObjects.LoadingStickerProperties::set_countryCode(string)
  } // end of property LoadingStickerProperties::countryCode
  .property instance callconv(8) int32 lastSeasonRating()
  {
    .get instance int32 aag.Natives.Lib.ViewObjects.LoadingStickerProperties::get_lastSeasonRating()
    .set instance void aag.Natives.Lib.ViewObjects.LoadingStickerProperties::set_lastSeasonRating(int32)
  } // end of property LoadingStickerProperties::lastSeasonRating
  .property instance callconv(8) bool showRanks()
  {
    .get instance bool aag.Natives.Lib.ViewObjects.LoadingStickerProperties::get_showRanks()
    .set instance void aag.Natives.Lib.ViewObjects.LoadingStickerProperties::set_showRanks(bool)
  } // end of property LoadingStickerProperties::showRanks
} // end of class aag.Natives.Lib.ViewObjects.LoadingStickerProperties
.class public auto ansi beforefieldinit aag.Natives.Lib.ViewObjects.LocalizedStringProperties
       extends [mscorlib]System.Object
{
  .method public hidebysig static string
          GetDescriptionTextField(valuetype aag.Natives.SupportedLanguageType language) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method LocalizedStringProperties::GetDescriptionTextField
  .method public hidebysig static string
          GetProperNameField(valuetype aag.Natives.SupportedLanguageType language) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method LocalizedStringProperties::GetProperNameField
} // end of class aag.Natives.Lib.ViewObjects.LocalizedStringProperties
.class public auto ansi beforefieldinit aag.Natives.Lib.ViewObjects.PlayerStackrankProperties
       extends [mscorlib]System.Object
{
  .method public hidebysig specialname instance int32
          get_key() cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method PlayerStackrankProperties::get_key
  .method public hidebysig specialname instance void
          set_key(int32 'value') cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method PlayerStackrankProperties::set_key
  .method public hidebysig specialname instance int32
          get_number() cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method PlayerStackrankProperties::get_number
  .method public hidebysig specialname instance void
          set_number(int32 'value') cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method PlayerStackrankProperties::set_number
  .method public hidebysig specialname instance string
          get_playerNameHtml() cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method PlayerStackrankProperties::get_playerNameHtml
  .method public hidebysig specialname instance void
          set_playerNameHtml(string 'value') cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method PlayerStackrankProperties::set_playerNameHtml
  .method public hidebysig specialname instance string
          get_guildAbbreviation() cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method PlayerStackrankProperties::get_guildAbbreviation
  .method public hidebysig specialname instance void
          set_guildAbbreviation(string 'value') cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method PlayerStackrankProperties::set_guildAbbreviation
  .method public hidebysig specialname instance string
          get_image() cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method PlayerStackrankProperties::get_image
  .method public hidebysig specialname instance void
          set_image(string 'value') cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method PlayerStackrankProperties::set_image
  .method public hidebysig specialname instance float32
          get_score() cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method PlayerStackrankProperties::get_score
  .method public hidebysig specialname instance void
          set_score(float32 'value') cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method PlayerStackrankProperties::set_score
  .method public hidebysig specialname instance float32
          get_percent() cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method PlayerStackrankProperties::get_percent
  .method public hidebysig specialname instance void
          set_percent(float32 'value') cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method PlayerStackrankProperties::set_percent
  .method public hidebysig specialname instance string
          get_color() cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method PlayerStackrankProperties::get_color
  .method public hidebysig specialname instance void
          set_color(string 'value') cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method PlayerStackrankProperties::set_color
  .method public hidebysig specialname instance int32
          get_leakRatioFirstNumber() cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method PlayerStackrankProperties::get_leakRatioFirstNumber
  .method public hidebysig specialname instance void
          set_leakRatioFirstNumber(int32 'value') cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method PlayerStackrankProperties::set_leakRatioFirstNumber
  .method public hidebysig specialname instance int32
          get_leakRatioSecondNumber() cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method PlayerStackrankProperties::get_leakRatioSecondNumber
  .method public hidebysig specialname instance void
          set_leakRatioSecondNumber(int32 'value') cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method PlayerStackrankProperties::set_leakRatioSecondNumber
  .method public hidebysig specialname instance int32
          get_shutdownBounty() cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method PlayerStackrankProperties::get_shutdownBounty
  .method public hidebysig specialname instance void
          set_shutdownBounty(int32 'value') cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method PlayerStackrankProperties::set_shutdownBounty
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method PlayerStackrankProperties::.ctor
  .property instance callconv(8) int32 key()
  {
    .get instance int32 aag.Natives.Lib.ViewObjects.PlayerStackrankProperties::get_key()
    .set instance void aag.Natives.Lib.ViewObjects.PlayerStackrankProperties::set_key(int32)
  } // end of property PlayerStackrankProperties::key
  .property instance callconv(8) int32 number()
  {
    .get instance int32 aag.Natives.Lib.ViewObjects.PlayerStackrankProperties::get_number()
    .set instance void aag.Natives.Lib.ViewObjects.PlayerStackrankProperties::set_number(int32)
  } // end of property PlayerStackrankProperties::number
  .property instance callconv(8) string playerNameHtml()
  {
    .get instance string aag.Natives.Lib.ViewObjects.PlayerStackrankProperties::get_playerNameHtml()
    .set instance void aag.Natives.Lib.ViewObjects.PlayerStackrankProperties::set_playerNameHtml(string)
  } // end of property PlayerStackrankProperties::playerNameHtml
  .property instance callconv(8) string guildAbbreviation()
  {
    .get instance string aag.Natives.Lib.ViewObjects.PlayerStackrankProperties::get_guildAbbreviation()
    .set instance void aag.Natives.Lib.ViewObjects.PlayerStackrankProperties::set_guildAbbreviation(string)
  } // end of property PlayerStackrankProperties::guildAbbreviation
  .property instance callconv(8) string image()
  {
    .get instance string aag.Natives.Lib.ViewObjects.PlayerStackrankProperties::get_image()
    .set instance void aag.Natives.Lib.ViewObjects.PlayerStackrankProperties::set_image(string)
  } // end of property PlayerStackrankProperties::image
  .property instance callconv(8) float32 score()
  {
    .get instance float32 aag.Natives.Lib.ViewObjects.PlayerStackrankProperties::get_score()
    .set instance void aag.Natives.Lib.ViewObjects.PlayerStackrankProperties::set_score(float32)
  } // end of property PlayerStackrankProperties::score
  .property instance callconv(8) float32 percent()
  {
    .get instance float32 aag.Natives.Lib.ViewObjects.PlayerStackrankProperties::get_percent()
    .set instance void aag.Natives.Lib.ViewObjects.PlayerStackrankProperties::set_percent(float32)
  } // end of property PlayerStackrankProperties::percent
  .property instance callconv(8) string color()
  {
    .get instance string aag.Natives.Lib.ViewObjects.PlayerStackrankProperties::get_color()
    .set instance void aag.Natives.Lib.ViewObjects.PlayerStackrankProperties::set_color(string)
  } // end of property PlayerStackrankProperties::color
  .property instance callconv(8) int32 leakRatioFirstNumber()
  {
    .get instance int32 aag.Natives.Lib.ViewObjects.PlayerStackrankProperties::get_leakRatioFirstNumber()
    .set instance void aag.Natives.Lib.ViewObjects.PlayerStackrankProperties::set_leakRatioFirstNumber(int32)
  } // end of property PlayerStackrankProperties::leakRatioFirstNumber
  .property instance callconv(8) int32 leakRatioSecondNumber()
  {
    .get instance int32 aag.Natives.Lib.ViewObjects.PlayerStackrankProperties::get_leakRatioSecondNumber()
    .set instance void aag.Natives.Lib.ViewObjects.PlayerStackrankProperties::set_leakRatioSecondNumber(int32)
  } // end of property PlayerStackrankProperties::leakRatioSecondNumber
  .property instance callconv(8) int32 shutdownBounty()
  {
    .get instance int32 aag.Natives.Lib.ViewObjects.PlayerStackrankProperties::get_shutdownBounty()
    .set instance void aag.Natives.Lib.ViewObjects.PlayerStackrankProperties::set_shutdownBounty(int32)
  } // end of property PlayerStackrankProperties::shutdownBounty
} // end of class aag.Natives.Lib.ViewObjects.PlayerStackrankProperties
.class public auto ansi beforefieldinit aag.Natives.Lib.ViewObjects.FighterPosition
       extends [mscorlib]System.Object
{
  .field public uint16 t
  .field public float32 x
  .field public float32 y
  .method public hidebysig specialname instance string
          get_fighterType() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method FighterPosition::get_fighterType
  .method public hidebysig specialname instance void
          set_fighterType(string 'value') cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method FighterPosition::set_fighterType
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method FighterPosition::.ctor
  .property instance callconv(8) string fighterType()
  {
    .get instance string aag.Natives.Lib.ViewObjects.FighterPosition::get_fighterType()
    .set instance void aag.Natives.Lib.ViewObjects.FighterPosition::set_fighterType(string)
  } // end of property FighterPosition::fighterType
} // end of class aag.Natives.Lib.ViewObjects.FighterPosition
.class public auto ansi beforefieldinit aag.Natives.Lib.ViewObjects.PostGameGraphsProperties
       extends [mscorlib]System.Object
{
  .field public int32 waveCount
  .field public class [mscorlib]System.Collections.Generic.List`1<class aag.Natives.Lib.ViewObjects.PostGameGraphsPlayerProperties> players
  .field public class [mscorlib]System.Collections.Generic.List`1<class aag.Natives.Lib.ViewObjects.PostGameGraphsTeamProperties> teams
  .field public class [mscorlib]System.Collections.Generic.List`1<int32> goldAdvantage
  .field public class [mscorlib]System.Collections.Generic.List`1<int32> powerScoreAdvantage
  .field public class [mscorlib]System.Collections.Generic.List`1<int32> winProbability
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method PostGameGraphsProperties::.ctor
} // end of class aag.Natives.Lib.ViewObjects.PostGameGraphsProperties
.class public auto ansi beforefieldinit aag.Natives.Lib.ViewObjects.PostGameGraphsPlayerProperties
       extends [mscorlib]System.Object
{
  .field public string key
  .field public string name
  .field public string color
  .field public class [mscorlib]System.Collections.Generic.List`1<int32> workers
  .field public class [mscorlib]System.Collections.Generic.List`1<int32> netWorth
  .field public class [mscorlib]System.Collections.Generic.List`1<int32> fighterValue
  .field public class [mscorlib]System.Collections.Generic.List`1<int32> powerScore
  .field public class [mscorlib]System.Collections.Generic.List`1<int32> incomes
  .field public class [mscorlib]System.Collections.Generic.List`1<int32> mythiumSent
  .field public class [mscorlib]System.Collections.Generic.List`1<int32> mythiumReceived
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method PostGameGraphsPlayerProperties::.ctor
} // end of class aag.Natives.Lib.ViewObjects.PostGameGraphsPlayerProperties
.class public auto ansi beforefieldinit aag.Natives.Lib.ViewObjects.PostGameGraphsTeamProperties
       extends [mscorlib]System.Object
{
  .field public string key
  .field public string name
  .field public string color
  .field public class [mscorlib]System.Collections.Generic.List`1<int32> netWorth
  .field public class [mscorlib]System.Collections.Generic.List`1<int32> kingUpgrades
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method PostGameGraphsTeamProperties::.ctor
} // end of class aag.Natives.Lib.ViewObjects.PostGameGraphsTeamProperties
.class public auto ansi beforefieldinit aag.Natives.Lib.ViewObjects.PostGameStatsRowProperties
       extends [mscorlib]System.Object
{
  .field public int32 key
  .field public int32 number
  .field public string playFabId
  .field public string name
  .field public string displayName
  .field public string image
  .field public int32 'value'
  .field public int32 leaks
  .field public float32 leakPercentValue
  .field public float32[] leaksPercentValueByWave
  .field public int32 leakRatioFirstNumber
  .field public int32 leakRatioSecondNumber
  .field public float32 leaksCaught
  .field public float32[] leaksCaughtByWave
  .field public float32 workers
  .field public int32 income
  .field public int32 totalMythium
  .field public int32 totalMythiumReceived
  .field public int32 netWorth
  .field public int32 mvpScore
  .field public int32 pressureApplied
  .field public class [mscorlib]System.Collections.Generic.List`1<string> mvpTooltips
  .field public int32 powerScore
  .field public string spell
  .field public string spellIcon
  .field public string playstyle
  .field public string playstyleIcon
  .field public string countryCode
  .field public string countryName
  .field public string guildAbbreviation
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method PostGameStatsRowProperties::.ctor
} // end of class aag.Natives.Lib.ViewObjects.PostGameStatsRowProperties
.class public auto ansi beforefieldinit aag.Natives.Lib.Properties.AbilityProperties
       extends [mscorlib]System.Object
{
  .field public initonly string AbilityType
  .field public initonly valuetype [GameData]aag.GameData.Actions.OrderStrings OrderString
} // end of class aag.Natives.Lib.Properties.AbilityProperties
.class public auto ansi aag.Natives.Lib.Properties.PlayerProperties
       extends [mscorlib]System.Object
{
  .field public initonly class aag.Natives.Lib.Collections.StepTimeline`1<int32> Gold
  .field public initonly class aag.Natives.Lib.Collections.StepTimeline`1<int32> Mythium
  .field public initonly class aag.Natives.Lib.Collections.StepTimeline`1<int32> FoodUsed
  .field public initonly class aag.Natives.Lib.Collections.StepTimeline`1<int32> FoodCap
  .field public initonly class aag.Natives.Lib.Collections.StepTimeline`1<int32> Income
  .field public initonly class aag.Natives.Lib.Collections.StepTimeline`1<float32> Workers
  .field public initonly class aag.Natives.Lib.Collections.StepTimeline`1<int32> Value
  .field public initonly class aag.Natives.Lib.Collections.StepTimeline`1<bool> IsConnected
  .field public initonly class aag.Natives.Lib.Collections.StepTimeline`1<string> Name
  .field public initonly class aag.Natives.Lib.Collections.StepTimeline`1<string> Image
  .field public initonly class aag.Natives.Lib.Collections.StepTimeline`1<string> LegionUnitType
  .field public initonly class aag.Natives.Lib.Collections.StepTimeline`1<string> Controller
  .field public initonly class aag.Natives.Lib.Collections.StepTimeline`1<uint16> DefenderPlayer
  .field public initonly class aag.Natives.Lib.Collections.StepTimeline`1<uint16> AttackerPlayer
  .field public initonly class aag.Natives.Lib.Collections.StepTimeline`1<bool> Afk
  .field public initonly class aag.Natives.Lib.Collections.StringListTimeline PowerupChoices
  .field public initonly class aag.Natives.Lib.Collections.StepTimeline`1<string> PowerupSelected
  .field public initonly class aag.Natives.Lib.Collections.StringListTimeline Rolls
  .field public initonly class aag.Natives.Lib.Collections.StepTimeline`1<bool> IsDualBuilding
  .field public valuetype aag.Natives.MastermindVariant ChosenVariant
  .field public initonly class [mscorlib]System.Collections.Generic.Dictionary`2<int32,int32> MythiumReceivedPerWave
  .field public initonly class [mscorlib]System.Collections.Generic.Dictionary`2<int32,class [mscorlib]System.Collections.Generic.List`1<string>> MercenariesReceivedPerWave
  .field public initonly class [mscorlib]System.Collections.Generic.Dictionary`2<int32,float32> LeakedPercentPerWave
  .field public initonly class [mscorlib]System.Collections.Generic.Dictionary`2<int32,class [mscorlib]System.Collections.Generic.List`1<string>> OpponentKingUpgradesPerWave
  .field public static initonly uint16[] CrossPartner
  .method public hidebysig specialname instance string
          get_Avatar() cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method PlayerProperties::get_Avatar
  .method public hidebysig specialname instance void
          set_Avatar(string 'value') cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method PlayerProperties::set_Avatar
  .method public hidebysig specialname instance valuetype aag.Natives.Lib.Primitives.Rgb
          get_Color() cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method PlayerProperties::get_Color
  .method public hidebysig specialname instance string
          get_CountryCode() cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method PlayerProperties::get_CountryCode
  .method public hidebysig specialname instance void
          set_CountryCode(string 'value') cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method PlayerProperties::set_CountryCode
  .method public hidebysig instance int32
          GetResearchLevel(string researchType) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method PlayerProperties::GetResearchLevel
  .method public hidebysig instance int32
          GetRecommendedValue(int32 waveNumber) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method PlayerProperties::GetRecommendedValue
  .property instance callconv(8) string Avatar()
  {
    .get instance string aag.Natives.Lib.Properties.PlayerProperties::get_Avatar()
    .set instance void aag.Natives.Lib.Properties.PlayerProperties::set_Avatar(string)
  } // end of property PlayerProperties::Avatar
  .property instance callconv(8) valuetype aag.Natives.Lib.Primitives.Rgb
          Color()
  {
    .get instance valuetype aag.Natives.Lib.Primitives.Rgb aag.Natives.Lib.Properties.PlayerProperties::get_Color()
  } // end of property PlayerProperties::Color
  .property instance callconv(8) string CountryCode()
  {
    .get instance string aag.Natives.Lib.Properties.PlayerProperties::get_CountryCode()
    .set instance void aag.Natives.Lib.Properties.PlayerProperties::set_CountryCode(string)
  } // end of property PlayerProperties::CountryCode
} // end of class aag.Natives.Lib.Properties.PlayerProperties
.class public auto ansi beforefieldinit aag.Natives.Lib.Properties.ResearchProperties
       extends [mscorlib]System.Object
{
  .field public int32 MythiumCostComputed
  .method public hidebysig specialname instance string
          get_IconPath() cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method ResearchProperties::get_IconPath
  .method public hidebysig specialname rtspecialname
          instance void  .ctor(uint16 player,
                               string entityName,
                               int32 level) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method ResearchProperties::.ctor
  .method public hidebysig static int32  GetRedrawRerollGoldCost(int32 waveNumber) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method ResearchProperties::GetRedrawRerollGoldCost
  .property instance callconv(8) string IconPath()
  {
    .get instance string aag.Natives.Lib.Properties.ResearchProperties::get_IconPath()
  } // end of property ResearchProperties::IconPath
} // end of class aag.Natives.Lib.Properties.ResearchProperties
.class public auto ansi aag.Natives.Lib.Properties.UnitProperties
       extends [mscorlib]System.Object
{
  .field public initonly class aag.Natives.Lib.Collections.StepTimeline`1<bool> Active
  .field public initonly class aag.Natives.Lib.Collections.MovementTimeline Position
  .field public initonly class aag.Natives.Lib.Collections.AngleTimeline Facing
  .field public initonly class aag.Natives.Lib.Collections.StepTimeline`1<string> UnitType
  .field public initonly class aag.Natives.Lib.Collections.StepTimeline`1<uint16> Owner
  .field public initonly class aag.Natives.Lib.Collections.StepTimeline`1<uint16> Color
  .field public initonly class aag.Natives.Lib.Collections.LifeTimeline Hp
  .field public initonly class aag.Natives.Lib.Collections.LifeTimeline Mana
  .field public initonly class aag.Natives.Lib.Collections.StepTimeline`1<float32> BonusDamage
  .field public initonly class aag.Natives.Lib.Collections.StepTimeline`1<valuetype aag.Natives.AnimationType> AnimationState
  .field public initonly class aag.Natives.Lib.Collections.StepTimeline`1<int16> AttackTarget
  .field public initonly class aag.Natives.Lib.Collections.StepTimeline`1<class [System.Core]System.Collections.Generic.HashSet`1<int16>> AttackTargetedBy
  .field public initonly class aag.Natives.Lib.Collections.StepTimeline`1<valuetype aag.Natives.TargetFilter> Flags
  .field public initonly class aag.Natives.Lib.Collections.StringListTimeline ExtraAbilities
  .field public initonly class aag.Natives.Lib.Collections.StringListTimeline ExtraBuffs
  .field public initonly class aag.Natives.Lib.Collections.StringListTimeline BuildingsBuilt
  .field public initonly class aag.Natives.Lib.Collections.StringListTimeline UnitsTrained
  .field public initonly class aag.Natives.Lib.Collections.StringListTimeline UnitsSold
  .field public initonly class aag.Natives.Lib.Collections.Kit Kit
  .field public initonly class aag.Natives.Lib.Collections.Buffs Buffs
  .field public initonly class aag.Natives.Lib.Collections.CosmeticBuffs CosmeticBuffs
  .field public initonly class aag.Natives.Lib.Collections.TrainingQueue TrainingQueue
  .field public class [mscorlib]System.Collections.Generic.List`1<string> Upgrades
  .field public initonly class [mscorlib]System.Collections.Generic.List`1<string> Researches
  .method public hidebysig specialname instance int16
          get_TowerUnit() cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method UnitProperties::get_TowerUnit
  .method public hidebysig specialname instance void
          set_TowerUnit(int16 'value') cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method UnitProperties::set_TowerUnit
  .method public hidebysig specialname instance int16
          get_FighterUnit() cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method UnitProperties::get_FighterUnit
  .method public hidebysig specialname instance void
          set_FighterUnit(int16 'value') cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method UnitProperties::set_FighterUnit
  .method public hidebysig specialname instance valuetype aag.Natives.MoveType
          get_MoveType() cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method UnitProperties::get_MoveType
  .method public hidebysig specialname instance class aag.Natives.Lib.Primitives.Size
          get_Size() cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method UnitProperties::get_Size
  .method public hidebysig specialname instance float32
          get_VfxScaleMultiplier() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method UnitProperties::get_VfxScaleMultiplier
  .method public hidebysig specialname instance string
          get_UnitClass() cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method UnitProperties::get_UnitClass
  .method public hidebysig instance void
          RestoreDefaults(uint16 player,
                          string unitType,
                          bool isBuilding,
                          bool forceRefresh) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method UnitProperties::RestoreDefaults
  .property instance callconv(8) int16 TowerUnit()
  {
    .get instance int16 aag.Natives.Lib.Properties.UnitProperties::get_TowerUnit()
    .set instance void aag.Natives.Lib.Properties.UnitProperties::set_TowerUnit(int16)
  } // end of property UnitProperties::TowerUnit
  .property instance callconv(8) int16 FighterUnit()
  {
    .get instance int16 aag.Natives.Lib.Properties.UnitProperties::get_FighterUnit()
    .set instance void aag.Natives.Lib.Properties.UnitProperties::set_FighterUnit(int16)
  } // end of property UnitProperties::FighterUnit
  .property instance callconv(8) valuetype aag.Natives.MoveType
          MoveType()
  {
    .get instance valuetype aag.Natives.MoveType aag.Natives.Lib.Properties.UnitProperties::get_MoveType()
  } // end of property UnitProperties::MoveType
  .property instance callconv(8) class aag.Natives.Lib.Primitives.Size
          Size()
  {
    .get instance class aag.Natives.Lib.Primitives.Size aag.Natives.Lib.Properties.UnitProperties::get_Size()
  } // end of property UnitProperties::Size
  .property instance callconv(8) float32 VfxScaleMultiplier()
  {
    .get instance float32 aag.Natives.Lib.Properties.UnitProperties::get_VfxScaleMultiplier()
  } // end of property UnitProperties::VfxScaleMultiplier
  .property instance callconv(8) string UnitClass()
  {
    .get instance string aag.Natives.Lib.Properties.UnitProperties::get_UnitClass()
  } // end of property UnitProperties::UnitClass
} // end of class aag.Natives.Lib.Properties.UnitProperties
.class public sequential ansi sealed beforefieldinit aag.Natives.Lib.Primitives.AngleValue
       extends [mscorlib]System.ValueType
{
  .field public initonly float32 Degrees
  .method public hidebysig specialname rtspecialname
          instance void  .ctor(float32 angleInDegrees) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method AngleValue::.ctor
  .method public hidebysig instance valuetype [UnityEngine]UnityEngine.Quaternion
          GetRotation() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method AngleValue::GetRotation
} // end of class aag.Natives.Lib.Primitives.AngleValue
.class public sequential ansi sealed beforefieldinit aag.Natives.Lib.Primitives.Arrow
       extends [mscorlib]System.ValueType
{
  .field public initonly valuetype aag.Natives.Lib.Primitives.Point Point
  .field public initonly valuetype aag.Natives.Lib.Primitives.AngleValue Facing
  .field public static valuetype aag.Natives.Lib.Primitives.Arrow Zero
  .method public hidebysig instance valuetype aag.Natives.Lib.Primitives.Point
          GetEndpoint(float32 length) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Arrow::GetEndpoint
  .method public hidebysig specialname static
          bool  op_Inequality(valuetype aag.Natives.Lib.Primitives.Arrow a,
                              valuetype aag.Natives.Lib.Primitives.Arrow b) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Arrow::op_Inequality
} // end of class aag.Natives.Lib.Primitives.Arrow
.class public sequential ansi sealed beforefieldinit aag.Natives.Lib.Primitives.AttackRange
       extends [mscorlib]System.ValueType
{
  .field public initonly int32 Value
  .field public initonly float32 Magnitude
} // end of class aag.Natives.Lib.Primitives.AttackRange
.class public auto ansi beforefieldinit aag.Natives.Lib.Primitives.ChatMessage
       extends [mscorlib]System.Object
{
  .field public initonly string Message
  .field public initonly bool AllChat
  .field public initonly valuetype aag.Natives.ChatMessageType MessageType
} // end of class aag.Natives.Lib.Primitives.ChatMessage
.class public sequential ansi sealed beforefieldinit aag.Natives.Lib.Primitives.ConstructionInfo
       extends [mscorlib]System.ValueType
{
  .field public initonly int16 unit
  .field public initonly string unitType
  .field public initonly valuetype aag.Natives.Lib.Primitives.Point point
  .field public initonly float32 buildTime
  .method public hidebysig specialname rtspecialname
          instance void  .ctor(int16 unit,
                               string unitType,
                               valuetype aag.Natives.Lib.Primitives.Point point,
                               float32 buildTime) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method ConstructionInfo::.ctor
} // end of class aag.Natives.Lib.Primitives.ConstructionInfo
.class public sequential ansi sealed beforefieldinit aag.Natives.Lib.Primitives.IntVector2
       extends [mscorlib]System.ValueType
{
  .field public int32 x
  .field public int32 y
} // end of class aag.Natives.Lib.Primitives.IntVector2
.class public sequential ansi sealed beforefieldinit aag.Natives.Lib.Primitives.Line
       extends [mscorlib]System.ValueType
{
  .field public initonly valuetype aag.Natives.Lib.Primitives.Point Start
  .field public initonly valuetype aag.Natives.Lib.Primitives.Point End
  .field public static valuetype aag.Natives.Lib.Primitives.Line Zero
  .method public hidebysig specialname static
          bool  op_Inequality(valuetype aag.Natives.Lib.Primitives.Line a,
                              valuetype aag.Natives.Lib.Primitives.Line b) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Line::op_Inequality
} // end of class aag.Natives.Lib.Primitives.Line
.class public auto ansi beforefieldinit aag.Natives.Lib.Primitives.MonumentInfo
       extends [mscorlib]System.Object
{
  .field public int16 unit
  .field public string unitType
  .field public string pedestalType
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method MonumentInfo::.ctor
} // end of class aag.Natives.Lib.Primitives.MonumentInfo
.class public sequential ansi sealed beforefieldinit aag.Natives.Lib.Primitives.MoveSpeed
       extends [mscorlib]System.ValueType
{
  .field public initonly int32 Speed
  .method public hidebysig specialname rtspecialname
          instance void  .ctor(int32 blizMagnitude) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method MoveSpeed::.ctor
} // end of class aag.Natives.Lib.Primitives.MoveSpeed
.class public sequential ansi sealed beforefieldinit aag.Natives.Lib.Primitives.AutoAttackMissileMessage
       extends [mscorlib]System.ValueType
{
  .field public initonly int64 currentTick
  .field public initonly int64 arrivalTick
  .field public initonly int16 caster
  .field public initonly int16 target
  .method public hidebysig specialname rtspecialname
          instance void  .ctor(int64 currentTick,
                               int64 arrivalTick,
                               int16 caster,
                               int16 target) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method AutoAttackMissileMessage::.ctor
} // end of class aag.Natives.Lib.Primitives.AutoAttackMissileMessage
.class public sequential ansi sealed beforefieldinit aag.Natives.Lib.Primitives.AbilityMissileMessage
       extends [mscorlib]System.ValueType
{
  .field public initonly int64 currentTick
  .field public initonly int64 arrivalTick
  .field public initonly int16 caster
  .field public initonly int16 target
  .field public initonly valuetype [UnityEngine]UnityEngine.Vector3 launchPoint
  .field public initonly string abilityType
  .field public initonly string projectileType
  .method public hidebysig specialname rtspecialname
          instance void  .ctor(int64 currentTick,
                               int64 arrivalTick,
                               int16 caster,
                               int16 target,
                               valuetype [UnityEngine]UnityEngine.Vector3 launchPoint,
                               string abilityType,
                               string projectileType) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method AbilityMissileMessage::.ctor
} // end of class aag.Natives.Lib.Primitives.AbilityMissileMessage
.class public sequential ansi sealed beforefieldinit aag.Natives.Lib.Primitives.UnitKeyframeMessage
       extends [mscorlib]System.ValueType
{
  .field public initonly int16 unit
  .field public initonly uint8 keyframeType
  .field public initonly object 'value'
  .field public initonly int64 tick
  .method public hidebysig specialname rtspecialname
          instance void  .ctor(int16 unit,
                               uint8 keyframeType,
                               int64 tick,
                               object 'value') cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method UnitKeyframeMessage::.ctor
} // end of class aag.Natives.Lib.Primitives.UnitKeyframeMessage
.class public sequential ansi sealed beforefieldinit aag.Natives.Lib.Primitives.SpecialEffectMessage
       extends [mscorlib]System.ValueType
{
  .field public initonly uint16 serializedEffectType
  .field public initonly valuetype aag.Natives.Lib.Primitives.Point point
  .method public hidebysig specialname rtspecialname
          instance void  .ctor(uint16 serializedEffectType,
                               valuetype aag.Natives.Lib.Primitives.Point point) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method SpecialEffectMessage::.ctor
} // end of class aag.Natives.Lib.Primitives.SpecialEffectMessage
.class public sequential ansi sealed beforefieldinit aag.Natives.Lib.Primitives.UnitSpecialEffectMessage
       extends [mscorlib]System.ValueType
{
  .field public initonly uint16 serializedEffectType
  .field public initonly int16 unit
  .field public initonly valuetype aag.Natives.AttachmentPoint attachmentPoint
  .method public hidebysig specialname rtspecialname
          instance void  .ctor(uint16 serializedEffectType,
                               int16 unit,
                               valuetype aag.Natives.AttachmentPoint attachmentPoint) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method UnitSpecialEffectMessage::.ctor
} // end of class aag.Natives.Lib.Primitives.UnitSpecialEffectMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Primitives.ForceSyncUnitMessage
       extends [mscorlib]System.Object
{
  .field public bool isNewUnit
  .field public int64 tick
  .field public int16 unit
  .field public int16 towerUnit
  .field public int16 summonerTowerUnit
  .field public valuetype aag.Natives.Lib.Primitives.Point position
  .field public valuetype aag.Natives.Lib.Primitives.Velocity lastVelocity
  .field public valuetype aag.Natives.Lib.Primitives.AngleValue facing
  .field public string unitType
  .field public uint16 owner
  .field public uint16 color
  .field public float32 lastLife
  .field public float32 lastRegen
  .field public float32 maxLife
  .field public float32 lastMana
  .field public float32 lastManaRegen
  .field public float32 maxMana
  .field public valuetype aag.Natives.Lib.Primitives.MoveSpeed speed
  .field public int32 baseDamage
  .field public float32 bonusDamage
  .field public float32 damageReduction
  .field public float32 flatDamageReduction
  .field public float32 lifesteal
  .field public int32 flatLifesteal
  .field public int16 attackTarget
  .field public class [System.Core]System.Collections.Generic.HashSet`1<int16> attackTargetedBy
  .field public valuetype aag.Natives.TargetFilter 'flags'
  .field public class [mscorlib]System.Collections.Generic.List`1<uint16> extraAbilities
  .field public class [mscorlib]System.Collections.Generic.List`1<uint16> extraBuffs
  .field public string buildingsBuilt
  .field public string unitsTrained
  .field public float32 firstItemProgress
  .field public class [mscorlib]System.Collections.Generic.IList`1<string> trainingQueueTypes
  .field public string unitsSold
  .field public class [mscorlib]System.Collections.Generic.IList`1<int32> supplierCounts
  .field public class [mscorlib]System.Collections.Generic.IList`1<float32> supplierProgresses
  .field public float32 modelScale
  .field public valuetype aag.Natives.Lib.Primitives.AttackRange attackRange
  .field public valuetype aag.Natives.Lib.Primitives.Point creationPosition
  .field public int32 totalUnitValue
  .field public int32 extraValueFromBoosts
} // end of class aag.Natives.Lib.Primitives.ForceSyncUnitMessage
.class public sequential ansi sealed beforefieldinit aag.Natives.Lib.Primitives.Point
       extends [mscorlib]System.ValueType
       implements class [mscorlib]System.IEquatable`1<valuetype aag.Natives.Lib.Primitives.Point>
{
  .field public initonly float32 x
  .field public initonly float32 z
  .field public static valuetype aag.Natives.Lib.Primitives.Point Zero
  .method public hidebysig specialname rtspecialname
          instance void  .ctor(float32 x,
                               float32 z) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Point::.ctor
  .method public hidebysig specialname static
          valuetype [UnityEngine]UnityEngine.Vector3
          op_Implicit(valuetype aag.Natives.Lib.Primitives.Point point) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Point::op_Implicit
  .method public hidebysig specialname static
          bool  op_Equality(valuetype aag.Natives.Lib.Primitives.Point a,
                            valuetype aag.Natives.Lib.Primitives.Point b) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Point::op_Equality
  .method public hidebysig specialname static
          bool  op_Inequality(valuetype aag.Natives.Lib.Primitives.Point a,
                              valuetype aag.Natives.Lib.Primitives.Point b) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Point::op_Inequality
} // end of class aag.Natives.Lib.Primitives.Point
.class public sequential ansi sealed beforefieldinit aag.Natives.Lib.Primitives.PositionVelocity
       extends [mscorlib]System.ValueType
{
  .field public initonly valuetype aag.Natives.Lib.Primitives.Point Position
  .field public initonly valuetype aag.Natives.Lib.Primitives.Velocity Velocity
  .field public initonly int32 MessageNumber
  .method public hidebysig specialname rtspecialname
          instance void  .ctor(valuetype aag.Natives.Lib.Primitives.Point position,
                               valuetype aag.Natives.Lib.Primitives.Velocity velocity,
                               int32 messageNumber) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method PositionVelocity::.ctor
} // end of class aag.Natives.Lib.Primitives.PositionVelocity
.class public auto ansi beforefieldinit aag.Natives.Lib.Primitives.PostGameBuildData
       extends [mscorlib]System.Object
{
  .field public class [mscorlib]System.Collections.Generic.List`1<uint16> players
  .field public class [mscorlib]System.Collections.Generic.List`1<class aag.Natives.Lib.Primitives.PostGameBuildWaveData> builds
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method PostGameBuildData::.ctor
} // end of class aag.Natives.Lib.Primitives.PostGameBuildData
.class public auto ansi beforefieldinit aag.Natives.Lib.Primitives.PostGameBuildFighterData
       extends [mscorlib]System.Object
{
  .field public uint16 player
  .field public class [mscorlib]System.Collections.Generic.List`1<class aag.Natives.Lib.ViewObjects.FighterPosition> fighters
  .field public class [mscorlib]System.Collections.Generic.List`1<string> mercenariesReceived
  .field public class [mscorlib]System.Collections.Generic.List`1<string> unitsLeaked
  .field public float32 workers
  .field public float32 workersThisWave
  .field public int32 'value'
  .field public class [mscorlib]System.Collections.Generic.List`1<uint16> rolls
  .field public int32 income
  .field public int32 netWorth
  .field public float32 percentLeakedThisWave
  .field public int32 recommendedValue
  .field public float32 spellX
  .field public float32 spellY
  .field public float32 championX
  .field public float32 championY
  .field public int32 shiftedGold
  .field public int32 shiftedMythium
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method PostGameBuildFighterData::.ctor
} // end of class aag.Natives.Lib.Primitives.PostGameBuildFighterData
.class public auto ansi beforefieldinit aag.Natives.Lib.Primitives.PostGameBuildWaveData
       extends [mscorlib]System.Object
{
  .field public int32 number
  .field public float32 leftKingPercentHp
  .field public float32 rightKingPercentHp
  .field public float32 leftKingUpgradeCount
  .field public float32 rightKingUpgradeCount
  .field public class [mscorlib]System.Collections.Generic.List`1<class aag.Natives.Lib.Primitives.PostGameBuildFighterData> playerBuilds
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method PostGameBuildWaveData::.ctor
} // end of class aag.Natives.Lib.Primitives.PostGameBuildWaveData
.class public sequential ansi sealed beforefieldinit aag.Natives.Lib.Primitives.Rectangle
       extends [mscorlib]System.ValueType
       implements class [mscorlib]System.Collections.Generic.IEqualityComparer`1<valuetype aag.Natives.Lib.Primitives.Rectangle>
{
  .field public initonly valuetype aag.Natives.Lib.Primitives.Point BottomLeft
  .field public initonly valuetype aag.Natives.Lib.Primitives.Point TopRight
  .field public initonly valuetype aag.Natives.Lib.Primitives.Point BottomRight
  .field public initonly valuetype aag.Natives.Lib.Primitives.Point TopLeft
  .field public initonly valuetype aag.Natives.Lib.Primitives.Point Center
  .field public initonly float32 Width
  .field public initonly float32 Height
  .method public hidebysig specialname rtspecialname
          instance void  .ctor(valuetype aag.Natives.Lib.Primitives.Point bottomLeft,
                               valuetype aag.Natives.Lib.Primitives.Point topRight) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Rectangle::.ctor
  .method public hidebysig instance bool
          ContainsPoint(valuetype aag.Natives.Lib.Primitives.Point point) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Rectangle::ContainsPoint
  .method public hidebysig instance bool
          ContainsPoint(float32 x,
                        float32 z) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Rectangle::ContainsPoint
} // end of class aag.Natives.Lib.Primitives.Rectangle
.class public auto ansi beforefieldinit aag.Natives.Lib.Primitives.Region
       extends [mscorlib]System.Object
{
  .field public initonly valuetype aag.Natives.Lib.Primitives.Rectangle Area
} // end of class aag.Natives.Lib.Primitives.Region
.class public sequential ansi sealed beforefieldinit aag.Natives.Lib.Primitives.Rgb
       extends [mscorlib]System.ValueType
{
  .field public initonly valuetype [UnityEngine]UnityEngine.Color Color
  .field public initonly string Hex
} // end of class aag.Natives.Lib.Primitives.Rgb
.class public auto ansi beforefieldinit aag.Natives.Lib.Primitives.Size
       extends [mscorlib]System.Object
{
  .field public initonly float32 Radius
  .field public initonly float32 SelectionRadius
  .field public initonly float32 SelectionHeight
  .field public initonly float32 SelectionOffset
  .field public static class aag.Natives.Lib.Primitives.Size Default
  .method public hidebysig static class aag.Natives.Lib.Primitives.Size
          GetSize(string descriptor) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Size::GetSize
} // end of class aag.Natives.Lib.Primitives.Size
.class public sequential ansi sealed beforefieldinit aag.Natives.Lib.Primitives.Velocity
       extends [mscorlib]System.ValueType
{
  .field public initonly float32 x
  .field public initonly float32 z
  .field public static valuetype aag.Natives.Lib.Primitives.Velocity Zero
  .method public hidebysig specialname rtspecialname
          instance void  .ctor(float32 x,
                               float32 z) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Velocity::.ctor
} // end of class aag.Natives.Lib.Primitives.Velocity
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Wrappers.DarkRift1NetworkServer
       extends [mscorlib]System.Object
       implements aag.Natives.Lib.Networking.Common.INetworkServer
{
  .method public hidebysig newslot specialname virtual final
          instance void  add_OnConnected(class aag.Natives.SimpleNetworkConnectionEvent 'value') cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method DarkRift1NetworkServer::add_OnConnected
  .method public hidebysig newslot specialname virtual final
          instance void  remove_OnConnected(class aag.Natives.SimpleNetworkConnectionEvent 'value') cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method DarkRift1NetworkServer::remove_OnConnected
  .method public hidebysig newslot specialname virtual final
          instance void  add_OnDisconnected(class aag.Natives.SimpleNetworkConnectionEvent 'value') cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method DarkRift1NetworkServer::add_OnDisconnected
  .method public hidebysig newslot specialname virtual final
          instance void  remove_OnDisconnected(class aag.Natives.SimpleNetworkConnectionEvent 'value') cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method DarkRift1NetworkServer::remove_OnDisconnected
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method DarkRift1NetworkServer::.ctor
  .method public hidebysig newslot virtual final
          instance void  StartServer(uint16 port) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method DarkRift1NetworkServer::StartServer
  .method public hidebysig newslot virtual final
          instance void  SendMessage(uint8 tag,
                                     uint16 subject,
                                     class aag.Natives.Lib.Networking.Common.INetworkWriter writer,
                                     uint16 connectionId) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method DarkRift1NetworkServer::SendMessage
  .method public hidebysig newslot virtual final
          instance void  Listen(class aag.Natives.NetworkClientMessageReceivedEvent listener) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method DarkRift1NetworkServer::Listen
  .method public hidebysig newslot virtual final
          instance void  Boot(uint16 connectionId) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method DarkRift1NetworkServer::Boot
  .method public hidebysig newslot virtual final
          instance uint16[]  GetAllConnections() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method DarkRift1NetworkServer::GetAllConnections
  .method public hidebysig newslot virtual final
          instance class aag.Natives.Lib.Networking.Common.INetworkWriter
          CreateWriter(class aag.Natives.Lib.Networking.Common.GenericMessage m) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method DarkRift1NetworkServer::CreateWriter
  .event aag.Natives.SimpleNetworkConnectionEvent OnConnected
  {
    .addon instance void aag.Natives.Lib.Networking.Wrappers.DarkRift1NetworkServer::add_OnConnected(class aag.Natives.SimpleNetworkConnectionEvent)
    .removeon instance void aag.Natives.Lib.Networking.Wrappers.DarkRift1NetworkServer::remove_OnConnected(class aag.Natives.SimpleNetworkConnectionEvent)
  } // end of event DarkRift1NetworkServer::OnConnected
  .event aag.Natives.SimpleNetworkConnectionEvent OnDisconnected
  {
    .addon instance void aag.Natives.Lib.Networking.Wrappers.DarkRift1NetworkServer::add_OnDisconnected(class aag.Natives.SimpleNetworkConnectionEvent)
    .removeon instance void aag.Natives.Lib.Networking.Wrappers.DarkRift1NetworkServer::remove_OnDisconnected(class aag.Natives.SimpleNetworkConnectionEvent)
  } // end of event DarkRift1NetworkServer::OnDisconnected
} // end of class aag.Natives.Lib.Networking.Wrappers.DarkRift1NetworkServer
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.AbilityCommandMessage
       extends aag.Natives.Lib.Networking.Common.GenericMessage
{
  .field public valuetype [GameData]aag.GameData.Actions.OrderStrings orderString
  .field public int16[] units
  .field public int16 target
  .field public valuetype aag.Natives.Lib.Primitives.Point point
  .field public string abilityType
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method AbilityCommandMessage::.ctor
} // end of class aag.Natives.Lib.Networking.Messages.AbilityCommandMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.AbilityMissileBatchMessage
       extends aag.Natives.Lib.Networking.Common.GenericMessage
{
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method AbilityMissileBatchMessage::.ctor
} // end of class aag.Natives.Lib.Networking.Messages.AbilityMissileBatchMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.AckAckServerTimeMessage
       extends aag.Natives.Lib.Networking.Common.GenericMessage
{
  .field public int64 currentTime
  .field public int64 rtt
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method AckAckServerTimeMessage::.ctor
} // end of class aag.Natives.Lib.Networking.Messages.AckAckServerTimeMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.AckServerTimeMessage
       extends aag.Natives.Lib.Networking.Common.GenericMessage
{
  .field public int64 tick
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method AckServerTimeMessage::.ctor
} // end of class aag.Natives.Lib.Networking.Messages.AckServerTimeMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.AuthenticatedMessage
       extends aag.Natives.Lib.Networking.Common.GenericMessage
{
  .field public bool authenticated
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method AuthenticatedMessage::.ctor
} // end of class aag.Natives.Lib.Networking.Messages.AuthenticatedMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.AuthenticateSessionTicketMessage
       extends aag.Natives.Lib.Networking.Common.GenericMessage
{
  .field public string playFabId
  .field public string sessionTicket
  .field public bool isSpectate
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method AuthenticateSessionTicketMessage::.ctor
} // end of class aag.Natives.Lib.Networking.Messages.AuthenticateSessionTicketMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.AutoAttackMissileBatchMessage
       extends aag.Natives.Lib.Networking.Common.GenericMessage
{
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method AutoAttackMissileBatchMessage::.ctor
} // end of class aag.Natives.Lib.Networking.Messages.AutoAttackMissileBatchMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.BuildMessage
       extends aag.Natives.Lib.Networking.Common.GenericMessage
{
  .field public int16 builder
  .field public string unitType
  .field public valuetype aag.Natives.Lib.Primitives.Point point
  .field public valuetype aag.Natives.Lib.Primitives.AngleValue facing
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method BuildMessage::.ctor
} // end of class aag.Natives.Lib.Networking.Messages.BuildMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.CancelTrainMessage
       extends aag.Natives.Lib.Networking.Common.GenericMessage
{
  .field public int16 unit
} // end of class aag.Natives.Lib.Networking.Messages.CancelTrainMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.ChooseExtraGoldVariantMessage
       extends aag.Natives.Lib.Networking.Common.GenericMessage
{
  .field public int32 variantNumber
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method ChooseExtraGoldVariantMessage::.ctor
} // end of class aag.Natives.Lib.Networking.Messages.ChooseExtraGoldVariantMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.ChooseMastermindVariantMessage
       extends aag.Natives.Lib.Networking.Common.GenericMessage
{
  .field public valuetype aag.Natives.MastermindVariant 'variant'
  .field public string[] unitTypes
  .field public int32[] excludedVariants
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method ChooseMastermindVariantMessage::.ctor
} // end of class aag.Natives.Lib.Networking.Messages.ChooseMastermindVariantMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.ChoosePowerupMessage
       extends aag.Natives.Lib.Networking.Common.GenericMessage
{
  .field public string powerupType
  .field public bool isSubpowerup
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method ChoosePowerupMessage::.ctor
} // end of class aag.Natives.Lib.Networking.Messages.ChoosePowerupMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.ClientTimeSyncedGameLoadMessage
       extends aag.Natives.Lib.Networking.Common.GenericMessage
{
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method ClientTimeSyncedGameLoadMessage::.ctor
} // end of class aag.Natives.Lib.Networking.Messages.ClientTimeSyncedGameLoadMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.ConfirmMoneyLendMessage
       extends aag.Natives.Lib.Networking.Common.GenericMessage
{
  .field public int32 lendedGold
  .field public int32 penalty
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method ConfirmMoneyLendMessage::.ctor
} // end of class aag.Natives.Lib.Networking.Messages.ConfirmMoneyLendMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.ConfirmUnitHiredMessage
       extends aag.Natives.Lib.Networking.Common.GenericMessage
{
  .field public uint16 player
  .field public int16 unit
  .field public string unitType
  .field public bool fromQueue
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method ConfirmUnitHiredMessage::.ctor
} // end of class aag.Natives.Lib.Networking.Messages.ConfirmUnitHiredMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.ConfirmUnitTrainedMessage
       extends aag.Natives.Lib.Networking.Common.GenericMessage
{
  .field public uint16 player
  .field public int16 unit
  .field public string unitType
  .field public bool canceled
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method ConfirmUnitTrainedMessage::.ctor
} // end of class aag.Natives.Lib.Networking.Messages.ConfirmUnitTrainedMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.ConsoleLogMessage
       extends aag.Natives.Lib.Networking.Common.GenericMessage
{
  .field public string output
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method ConsoleLogMessage::.ctor
} // end of class aag.Natives.Lib.Networking.Messages.ConsoleLogMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.CreateFloatingTextMessage
       extends aag.Natives.Lib.Networking.Common.GenericMessage
{
  .field public valuetype aag.Natives.Lib.Primitives.Point point
  .field public valuetype aag.Natives.Lib.Primitives.Point sourcePoint
  .field public string message
  .field public valuetype aag.Natives.FloatingTextStyle presetStyle
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method CreateFloatingTextMessage::.ctor
} // end of class aag.Natives.Lib.Networking.Messages.CreateFloatingTextMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.CreateTutorialArrowTextMessage
       extends aag.Natives.Lib.Networking.Common.GenericMessage
{
  .field public string id
  .field public string uiKey
  .field public valuetype aag.Natives.Lib.Primitives.Point point
  .field public int16 unit
  .field public string message
  .field public valuetype aag.Natives.TutorialEvents successTrigger
  .field public string idIfSuccess
  .field public valuetype aag.Natives.TutorialEvents failTrigger
  .field public string idIfFail
  .field public valuetype aag.Natives.ArrowTextFlags 'flags'
  .field public string arg1
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method CreateTutorialArrowTextMessage::.ctor
} // end of class aag.Natives.Lib.Networking.Messages.CreateTutorialArrowTextMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.CustomEventMessage
       extends aag.Natives.Lib.Networking.Common.GenericMessage
{
  .field public int64 tick
  .field public int32 eventIndex
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method CustomEventMessage::.ctor
} // end of class aag.Natives.Lib.Networking.Messages.CustomEventMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.DisplayGameTextMessage
       extends aag.Natives.Lib.Networking.Common.GenericMessage
{
  .field public string header
  .field public string content
  .field public float32 duration
  .field public string image
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method DisplayGameTextMessage::.ctor
} // end of class aag.Natives.Lib.Networking.Messages.DisplayGameTextMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.DisplayPlayerClearedTextMessage
       extends aag.Natives.Lib.Networking.Common.GenericMessage
{
  .field public string header
  .field public string content
  .field public float32 duration
  .field public string image
  .field public float32 clearTime
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method DisplayPlayerClearedTextMessage::.ctor
} // end of class aag.Natives.Lib.Networking.Messages.DisplayPlayerClearedTextMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.DisplayPlayerLeakedTextMessage
       extends aag.Natives.Lib.Networking.Common.GenericMessage
{
  .field public string header
  .field public string content
  .field public float32 duration
  .field public string image
  .field public float32 leakTime
  .field public string[] mercenariesReceived
  .field public bool[] mercenariesReceivedDead
  .field public int32 shutdownGold
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method DisplayPlayerLeakedTextMessage::.ctor
} // end of class aag.Natives.Lib.Networking.Messages.DisplayPlayerLeakedTextMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.DoneLoadingGameMessage
       extends aag.Natives.Lib.Networking.Common.GenericMessage
{
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method DoneLoadingGameMessage::.ctor
} // end of class aag.Natives.Lib.Networking.Messages.DoneLoadingGameMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.FinishedLoadingScreenMessage
       extends aag.Natives.Lib.Networking.Common.GenericMessage
{
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method FinishedLoadingScreenMessage::.ctor
} // end of class aag.Natives.Lib.Networking.Messages.FinishedLoadingScreenMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.ForceHideUnitMessage
       extends aag.Natives.Lib.Networking.Common.GenericMessage
{
  .field public int64 tick
  .field public int16 unit
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method ForceHideUnitMessage::.ctor
} // end of class aag.Natives.Lib.Networking.Messages.ForceHideUnitMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.ForcePickLegionMessage
       extends aag.Natives.Lib.Networking.Common.GenericMessage
{
  .field public int32 legionType
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method ForcePickLegionMessage::.ctor
} // end of class aag.Natives.Lib.Networking.Messages.ForcePickLegionMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.ForceSelectUnitMessage
       extends aag.Natives.Lib.Networking.Common.GenericMessage
{
  .field public int16 unit
  .field public int16 expectCurrentSelectedUnit
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method ForceSelectUnitMessage::.ctor
} // end of class aag.Natives.Lib.Networking.Messages.ForceSelectUnitMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.ForceSetPlayerIdMessage
       extends aag.Natives.Lib.Networking.Common.GenericMessage
{
} // end of class aag.Natives.Lib.Networking.Messages.ForceSetPlayerIdMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.ForceSyncPlayerMessage
       extends aag.Natives.Lib.Networking.Common.GenericMessage
{
  .field public int64 tick
  .field public uint16 player
  .field public string name
  .field public string controller
  .field public string image
  .field public int32 gold
  .field public int32 mythium
  .field public int32 foodUsed
  .field public int32 foodCap
  .field public int32 income
  .field public float32 workers
  .field public int32 'value'
  .field public bool isConnected
  .field public uint16 defenderPlayer
  .field public uint16 attackerPlayer
  .field public class [mscorlib]System.Collections.Generic.List`1<string> powerupChoices
  .field public string powerupSelected
  .field public class [mscorlib]System.Collections.Generic.List`1<string> rolls
  .field public string legionUnitType
  .field public class [mscorlib]System.Collections.Generic.List`1<string> partyMembers
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method ForceSyncPlayerMessage::.ctor
} // end of class aag.Natives.Lib.Networking.Messages.ForceSyncPlayerMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.ForceSyncUnitBatchMessage
       extends aag.Natives.Lib.Networking.Common.GenericMessage
{
  .field public int64 currentTick
  .field public class [mscorlib]System.Collections.Generic.IList`1<class aag.Natives.Lib.Primitives.ForceSyncUnitMessage> keyframesList
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method ForceSyncUnitBatchMessage::.ctor
} // end of class aag.Natives.Lib.Networking.Messages.ForceSyncUnitBatchMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.GameServerReadyMessage
       extends aag.Natives.Lib.Networking.Common.GenericMessage
{
} // end of class aag.Natives.Lib.Networking.Messages.GameServerReadyMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.GameServerWelcomeMessage
       extends aag.Natives.Lib.Networking.Common.GenericMessage
{
  .field public uint16 connectionId
  .field public class aag.Natives.Lib.Matchmaking.Common.Match matchInfo
  .field public int64 GameStartTime
  .field public string GameVersionString
  .field public string hostname
  .field public uint32 tcpPort
  .field public uint32 udpPort
  .field public string[] slotIds
  .field public string[] displayNames
  .field public int32[] totalXps
  .field public float32[] ratings
  .field public string[] avatars
  .field public valuetype aag.Natives.LoadingScreenProfileModifier[] profileModifiers
  .field public bool isReconnect
  .field public bool isSpectate
  .field public string hexGameId
  .field public string debugInfo
  .field public string buildId
  .field public string serverId
  .field public int64 startedTicks
  .field public string missionId
  .field public int32[] incomeBonuses
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method GameServerWelcomeMessage::.ctor
} // end of class aag.Natives.Lib.Networking.Messages.GameServerWelcomeMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.GameStartedMessage
       extends aag.Natives.Lib.Networking.Common.GenericMessage
{
  .field public int64 tick
  .field public bool showPregame
  .field public string missionId
  .field public class aag.Natives.Lib.ViewObjects.CustomGameSettingsProperties settings
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method GameStartedMessage::.ctor
} // end of class aag.Natives.Lib.Networking.Messages.GameStartedMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.HireMessage
       extends aag.Natives.Lib.Networking.Common.GenericMessage
{
  .field public int16 builder
  .field public string unitType
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method HireMessage::.ctor
} // end of class aag.Natives.Lib.Networking.Messages.HireMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.LeavePartyMessage
       extends aag.Natives.Lib.Networking.Common.SimpleNetworkMessage
{
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method LeavePartyMessage::.ctor
} // end of class aag.Natives.Lib.Networking.Messages.LeavePartyMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.LendMoneyMessage
       extends aag.Natives.Lib.Networking.Common.GenericMessage
{
  .field public int32 expectedGold
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method LendMoneyMessage::.ctor
} // end of class aag.Natives.Lib.Networking.Messages.LendMoneyMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.LoadSavedTowerBuildMessage
       extends aag.Natives.Lib.Networking.Common.GenericMessage
{
  .field public string serializedBuild
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method LoadSavedTowerBuildMessage::.ctor
} // end of class aag.Natives.Lib.Networking.Messages.LoadSavedTowerBuildMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.LoudAnnouncementMessage
       extends aag.Natives.Lib.Networking.Common.GenericMessage
{
  .field public string serializedMessage
  .field public string tag
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method LoudAnnouncementMessage::.ctor
} // end of class aag.Natives.Lib.Networking.Messages.LoudAnnouncementMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.MakeSquaresBuildableMessage
       extends aag.Natives.Lib.Networking.Common.GenericMessage
{
  .field public class [mscorlib]System.Collections.Generic.List`1<valuetype aag.Natives.Lib.Primitives.Point> points
  .field public bool buildable
  .field public bool enableGrid
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method MakeSquaresBuildableMessage::.ctor
} // end of class aag.Natives.Lib.Networking.Messages.MakeSquaresBuildableMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.MaphackEnabledMessage
       extends aag.Natives.Lib.Networking.Common.SimpleNetworkMessage
{
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method MaphackEnabledMessage::.ctor
} // end of class aag.Natives.Lib.Networking.Messages.MaphackEnabledMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.MapMessage
       extends aag.Natives.Lib.Networking.Common.GenericMessage
{
  .field public string mapName
  .field public string hash64
  .field public uint16 player
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method MapMessage::.ctor
} // end of class aag.Natives.Lib.Networking.Messages.MapMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.MapPingMessage
       extends aag.Natives.Lib.Networking.Common.GenericMessage
{
  .field public uint16 player
  .field public valuetype aag.Natives.PingType pingType
  .field public valuetype aag.Natives.Lib.Primitives.Point point
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method MapPingMessage::.ctor
} // end of class aag.Natives.Lib.Networking.Messages.MapPingMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.MatchmakingPlayerAllReadyMessage
       extends aag.Natives.Lib.Networking.Common.GenericMessage
{
  .field public int32 expectedPlayers
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method MatchmakingPlayerAllReadyMessage::.ctor
} // end of class aag.Natives.Lib.Networking.Messages.MatchmakingPlayerAllReadyMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.MatchmakingPlayerReadyMessage
       extends aag.Natives.Lib.Networking.Common.GenericMessage
{
  .field public int32 readyPlayers
  .field public int32 expectedPlayers
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method MatchmakingPlayerReadyMessage::.ctor
} // end of class aag.Natives.Lib.Networking.Messages.MatchmakingPlayerReadyMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.PlayGlobalSoundMessage
       extends aag.Natives.Lib.Networking.Common.GenericMessage
{
  .field public string sfxPath
  .field public bool announcer
  .field public bool ui
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method PlayGlobalSoundMessage::.ctor
} // end of class aag.Natives.Lib.Networking.Messages.PlayGlobalSoundMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.PlaySoundAtPointMessage
       extends aag.Natives.Lib.Networking.Common.GenericMessage
{
  .field public string sfxPath
  .field public valuetype aag.Natives.Lib.Primitives.Point point
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method PlaySoundAtPointMessage::.ctor
} // end of class aag.Natives.Lib.Networking.Messages.PlaySoundAtPointMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.PlaySoundFromUnitMessage
       extends aag.Natives.Lib.Networking.Common.GenericMessage
{
  .field public int16 unit
  .field public valuetype aag.Natives.UnitSoundTypes soundType
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method PlaySoundFromUnitMessage::.ctor
} // end of class aag.Natives.Lib.Networking.Messages.PlaySoundFromUnitMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.PlaySpecialThemeMessage
       extends aag.Natives.Lib.Networking.Common.GenericMessage
{
  .field public string sfxPath
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method PlaySpecialThemeMessage::.ctor
} // end of class aag.Natives.Lib.Networking.Messages.PlaySpecialThemeMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.PostGameStatsMessage
       extends aag.Natives.Lib.Networking.Common.GenericMessage
{
  .field public uint16 localPlayer
  .field public valuetype aag.Natives.Lib.Matchmaking.Common.QueueType queueType
  .field public valuetype aag.Natives.PostGameResult postGameResult
  .field public valuetype aag.Natives.GameResult gameResult
  .field public int32 wave
  .field public int32 gameTimeSeconds
  .field public string openingUnitType
  .field public int64 dateTimeUtcTicks
  .field public string gameId
  .field public class [mscorlib]System.Collections.Generic.List`1<class aag.Natives.Lib.ViewObjects.PostGameStatsRowProperties> leftTeamRows
  .field public class [mscorlib]System.Collections.Generic.List`1<class aag.Natives.Lib.ViewObjects.PostGameStatsRowProperties> rightTeamRows
  .field public class aag.Natives.Lib.Primitives.PostGameBuildData buildData
  .field public class aag.Natives.Lib.ViewObjects.PostGameGraphsProperties graphData
  .field public string missionId
  .field public int32 missionStarNumber
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method PostGameStatsMessage::.ctor
} // end of class aag.Natives.Lib.Networking.Messages.PostGameStatsMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.PromptLockInMessage
       extends aag.Natives.Lib.Networking.Common.GenericMessage
{
  .field public int32 numChoices
} // end of class aag.Natives.Lib.Networking.Messages.PromptLockInMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.QueueActionMessage
       extends aag.Natives.Lib.Networking.Common.GenericMessage
{
  .field public int16 sourceUnit
  .field public valuetype aag.Natives.QueueActionType queueActionType
  .field public string id
  .field public bool isCancel
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method QueueActionMessage::.ctor
} // end of class aag.Natives.Lib.Networking.Messages.QueueActionMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.ReceiveEmoteMessage
       extends aag.Natives.Lib.Networking.Common.GenericMessage
{
  .field public int32 emoteIndex
  .field public uint16 player
  .field public string animationType
  .field public valuetype aag.Natives.Lib.Primitives.Point point
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method ReceiveEmoteMessage::.ctor
} // end of class aag.Natives.Lib.Networking.Messages.ReceiveEmoteMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.RefreshAreaOfInterestMessage
       extends aag.Natives.Lib.Networking.Common.GenericMessage
{
  .field public valuetype aag.Natives.Lib.Primitives.Rectangle area
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method RefreshAreaOfInterestMessage::.ctor
} // end of class aag.Natives.Lib.Networking.Messages.RefreshAreaOfInterestMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.RefreshAutosendEnabledMessage
       extends aag.Natives.Lib.Networking.Common.GenericMessage
{
  .field public bool enabled
  .field public valuetype aag.Natives.SendDecision decision
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method RefreshAutosendEnabledMessage::.ctor
} // end of class aag.Natives.Lib.Networking.Messages.RefreshAutosendEnabledMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.RefreshAutoSendMercsMessage
       extends aag.Natives.Lib.Networking.Common.GenericMessage
{
  .field public uint16 player
  .field public int32 sendDecision
  .field public string[] sendPreview
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method RefreshAutoSendMercsMessage::.ctor
} // end of class aag.Natives.Lib.Networking.Messages.RefreshAutoSendMercsMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.RefreshAutosendStatusMessage
       extends aag.Natives.Lib.Networking.Common.GenericMessage
{
  .field public bool enabled
  .field public uint16 player
  .field public valuetype aag.Natives.SendDecision decision
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method RefreshAutosendStatusMessage::.ctor
} // end of class aag.Natives.Lib.Networking.Messages.RefreshAutosendStatusMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.RefreshClassicModeEnabledMessage
       extends aag.Natives.Lib.Networking.Common.GenericMessage
{
  .field public bool incomeAndChillEnabled
  .field public int32 modeIndex
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method RefreshClassicModeEnabledMessage::.ctor
} // end of class aag.Natives.Lib.Networking.Messages.RefreshClassicModeEnabledMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.RefreshDeployStacksMessage
       extends aag.Natives.Lib.Networking.Common.GenericMessage
{
  .field public class [mscorlib]System.Collections.Generic.Dictionary`2<string,int32> StacksTable
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method RefreshDeployStacksMessage::.ctor
} // end of class aag.Natives.Lib.Networking.Messages.RefreshDeployStacksMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.RefreshExtraGoldCountersMessage
       extends aag.Natives.Lib.Networking.Common.GenericMessage
{
  .field public uint16 player
  .field public int32 fiestaGold
  .field public int32 dwarfBankerGold
  .field public int32 chloropixieMythium
  .field public int32 executionerGold
  .field public int32 hybridGold
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method RefreshExtraGoldCountersMessage::.ctor
} // end of class aag.Natives.Lib.Networking.Messages.RefreshExtraGoldCountersMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.RefreshGoldBountyRemainingMessage
       extends aag.Natives.Lib.Networking.Common.GenericMessage
{
  .field public int32 goldBountyRemaining
  .field public int32 leakGoldRemaining
  .field public int32 cartelGold
  .field public int32 castleGold
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method RefreshGoldBountyRemainingMessage::.ctor
} // end of class aag.Natives.Lib.Networking.Messages.RefreshGoldBountyRemainingMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.RefreshLeakRatioMessage
       extends aag.Natives.Lib.Networking.Common.GenericMessage
{
  .field public uint16 player
  .field public int32 leakRatioFirstNumber
  .field public int32 leakRatioSecondNumber
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method RefreshLeakRatioMessage::.ctor
} // end of class aag.Natives.Lib.Networking.Messages.RefreshLeakRatioMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.RefreshLoadingProgressMessage
       extends aag.Natives.Lib.Networking.Common.GenericMessage
{
  .field public uint16 player
  .field public float32 progress
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method RefreshLoadingProgressMessage::.ctor
} // end of class aag.Natives.Lib.Networking.Messages.RefreshLoadingProgressMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.RefreshMercenariesReceivedMessage
       extends aag.Natives.Lib.Networking.Common.GenericMessage
{
  .field public class [mscorlib]System.Collections.Generic.List`1<int32> mythiumReceived
  .field public class [mscorlib]System.Collections.Generic.List`1<int32> mythiumSent
  .field public class [mscorlib]System.Collections.Generic.List`1<class [mscorlib]System.Collections.Generic.List`1<uint16>> mercenariesReceived
  .field public bool hideNotifications
  .field public class [mscorlib]System.Collections.Generic.List`1<class [mscorlib]System.Collections.Generic.List`1<uint16>> kingUpgrades
  .field public class [mscorlib]System.Collections.Generic.List`1<class [mscorlib]System.Collections.Generic.List`1<uint16>> opponentKingUpgrades
  .field public class [mscorlib]System.Collections.Generic.List`1<int32> opponentKingUpgradesValue
  .field public class [mscorlib]System.Collections.Generic.List`1<class [mscorlib]System.Collections.Generic.List`1<string>> opponentExtraIcons
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method RefreshMercenariesReceivedMessage::.ctor
} // end of class aag.Natives.Lib.Networking.Messages.RefreshMercenariesReceivedMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.RefreshMonumentsMessage
       extends aag.Natives.Lib.Networking.Common.GenericMessage
{
  .field public uint16 player
  .field public class [mscorlib]System.Collections.Generic.List`1<class aag.Natives.Lib.Primitives.MonumentInfo> monuments
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method RefreshMonumentsMessage::.ctor
} // end of class aag.Natives.Lib.Networking.Messages.RefreshMonumentsMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.RefreshObjectivesMessage
       extends aag.Natives.Lib.Networking.Common.GenericMessage
{
  .field public class [mscorlib]System.Collections.Generic.List`1<class aag.Natives.Lib.ViewObjects.CampaignObjectiveProperties> objectives
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method RefreshObjectivesMessage::.ctor
} // end of class aag.Natives.Lib.Networking.Messages.RefreshObjectivesMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.RefreshPlaybackRateMessage
       extends aag.Natives.Lib.Networking.Common.GenericMessage
{
  .field public float32 playbackRate
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method RefreshPlaybackRateMessage::.ctor
} // end of class aag.Natives.Lib.Networking.Messages.RefreshPlaybackRateMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.RefreshPlayerDamageTrackerMessage
       extends aag.Natives.Lib.Networking.Common.GenericMessage
{
  .field public class aag.Natives.Lib.Misc.PlayerDamageTracker tracker
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method RefreshPlayerDamageTrackerMessage::.ctor
} // end of class aag.Natives.Lib.Networking.Messages.RefreshPlayerDamageTrackerMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.RefreshPlayerOpeningsMessage
       extends aag.Natives.Lib.Networking.Common.GenericMessage
{
  .field public uint16 player
  .field public class [mscorlib]System.Collections.Generic.List`1<string> unitTypes
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method RefreshPlayerOpeningsMessage::.ctor
} // end of class aag.Natives.Lib.Networking.Messages.RefreshPlayerOpeningsMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.RefreshPlayerStackrankMessage
       extends aag.Natives.Lib.Networking.Common.GenericMessage
{
  .field public class [mscorlib]System.Collections.Generic.List`1<class aag.Natives.Lib.ViewObjects.PlayerStackrankProperties> stackrankProperties
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method RefreshPlayerStackrankMessage::.ctor
} // end of class aag.Natives.Lib.Networking.Messages.RefreshPlayerStackrankMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.RefreshSpectatorWinProbabilitiesMessage
       extends aag.Natives.Lib.Networking.Common.GenericMessage
{
  .field public int32 westWinProbability
  .field public int32 eastWinProbability
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method RefreshSpectatorWinProbabilitiesMessage::.ctor
} // end of class aag.Natives.Lib.Networking.Messages.RefreshSpectatorWinProbabilitiesMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.RefreshSuddenDeathCountMessage
       extends aag.Natives.Lib.Networking.Common.GenericMessage
{
  .field public int32 suddenDeathCount
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method RefreshSuddenDeathCountMessage::.ctor
} // end of class aag.Natives.Lib.Networking.Messages.RefreshSuddenDeathCountMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.RequestSyncUnitMessage
       extends aag.Natives.Lib.Networking.Common.GenericMessage
{
  .field public int16 unit
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method RequestSyncUnitMessage::.ctor
} // end of class aag.Natives.Lib.Networking.Messages.RequestSyncUnitMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.ResearchMessage
       extends aag.Natives.Lib.Networking.Common.GenericMessage
{
  .field public string researchType
  .field public int32 level
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method ResearchMessage::.ctor
} // end of class aag.Natives.Lib.Networking.Messages.ResearchMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.SavedTowerBuildMessage
       extends aag.Natives.Lib.Networking.Common.GenericMessage
{
  .field public string serializedBuild
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method SavedTowerBuildMessage::.ctor
} // end of class aag.Natives.Lib.Networking.Messages.SavedTowerBuildMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.SelectMessage
       extends aag.Natives.Lib.Networking.Common.GenericMessage
{
  .field public int16 unit
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method SelectMessage::.ctor
} // end of class aag.Natives.Lib.Networking.Messages.SelectMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.SendEmoteMessage
       extends aag.Natives.Lib.Networking.Common.GenericMessage
{
  .field public int32 emoteIndex
  .field public string animationType
  .field public valuetype aag.Natives.Lib.Primitives.Point point
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method SendEmoteMessage::.ctor
} // end of class aag.Natives.Lib.Networking.Messages.SendEmoteMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.SendGameChatMessage
       extends aag.Natives.Lib.Networking.Common.GenericMessage
{
  .field public bool allChat
  .field public valuetype aag.Natives.ChatMessageType messageType
  .field public string message
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method SendGameChatMessage::.ctor
} // end of class aag.Natives.Lib.Networking.Messages.SendGameChatMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.SendLaneSkinMessage
       extends aag.Natives.Lib.Networking.Common.GenericMessage
{
  .field public string modId
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method SendLaneSkinMessage::.ctor
} // end of class aag.Natives.Lib.Networking.Messages.SendLaneSkinMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.SendRefreshLoadingProgressMessage
       extends aag.Natives.Lib.Networking.Common.GenericMessage
{
  .field public float32 progress
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method SendRefreshLoadingProgressMessage::.ctor
} // end of class aag.Natives.Lib.Networking.Messages.SendRefreshLoadingProgressMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.SendServerTimeMessage
       extends aag.Natives.Lib.Networking.Common.GenericMessage
{
  .field public int64 currentTime
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method SendServerTimeMessage::.ctor
} // end of class aag.Natives.Lib.Networking.Messages.SendServerTimeMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.SetBarracksEnabledMessage
       extends aag.Natives.Lib.Networking.Common.GenericMessage
{
  .field public bool barracksEnabled
  .field public bool kingUpgradesEnabled
  .field public string barracksDisabledDescription
  .field public string kingUpgradesDisabledDescription
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method SetBarracksEnabledMessage::.ctor
} // end of class aag.Natives.Lib.Networking.Messages.SetBarracksEnabledMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.SetCameraPositionMessage
       extends aag.Natives.Lib.Networking.Common.GenericMessage
{
  .field public valuetype aag.Natives.Lib.Primitives.Point point
  .field public int16 unit
  .field public bool locked
  .field public bool instant
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method SetCameraPositionMessage::.ctor
} // end of class aag.Natives.Lib.Networking.Messages.SetCameraPositionMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.SetEastEnemiesRemainingTextMessage
       extends aag.Natives.Lib.Networking.Common.GenericMessage
{
  .field public int32 amount
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method SetEastEnemiesRemainingTextMessage::.ctor
} // end of class aag.Natives.Lib.Networking.Messages.SetEastEnemiesRemainingTextMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.SetHudSourceMessage
       extends aag.Natives.Lib.Networking.Common.GenericMessage
{
  .field public int64 tick
  .field public valuetype aag.Natives.HudSection section
  .field public int16 unit
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method SetHudSourceMessage::.ctor
} // end of class aag.Natives.Lib.Networking.Messages.SetHudSourceMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.SetMinimapImageMessage
       extends aag.Natives.Lib.Networking.Common.GenericMessage
{
  .field public string minimapPath
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method SetMinimapImageMessage::.ctor
} // end of class aag.Natives.Lib.Networking.Messages.SetMinimapImageMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.SetPickedMastermind
       extends aag.Natives.Lib.Networking.Common.GenericMessage
{
  .field public valuetype aag.Natives.MastermindVariant 'variant'
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method SetPickedMastermind::.ctor
} // end of class aag.Natives.Lib.Networking.Messages.SetPickedMastermind
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.SetRegionHiddenMessage
       extends aag.Natives.Lib.Networking.Common.GenericMessage
{
  .field public int64 tick
  .field public uint16 player
  .field public class aag.Natives.Lib.Misc.VisibilityShape shape
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method SetRegionHiddenMessage::.ctor
} // end of class aag.Natives.Lib.Networking.Messages.SetRegionHiddenMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.SetRegionVisibleMessage
       extends aag.Natives.Lib.Networking.Common.GenericMessage
{
  .field public int64 tick
  .field public uint16 player
  .field public class aag.Natives.Lib.Misc.VisibilityShape shape
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method SetRegionVisibleMessage::.ctor
} // end of class aag.Natives.Lib.Networking.Messages.SetRegionVisibleMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.SetWaveNumberMessage
       extends aag.Natives.Lib.Networking.Common.GenericMessage
{
  .field public int32 waveNumber
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method SetWaveNumberMessage::.ctor
} // end of class aag.Natives.Lib.Networking.Messages.SetWaveNumberMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.SetWaveTimeMessage
       extends aag.Natives.Lib.Networking.Common.GenericMessage
{
  .field public int64 endTick
  .field public bool isPaused
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method SetWaveTimeMessage::.ctor
} // end of class aag.Natives.Lib.Networking.Messages.SetWaveTimeMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.SetWestEnemiesRemainingTextMessage
       extends aag.Natives.Lib.Networking.Common.GenericMessage
{
  .field public int32 amount
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method SetWestEnemiesRemainingTextMessage::.ctor
} // end of class aag.Natives.Lib.Networking.Messages.SetWestEnemiesRemainingTextMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.ShowChallengeVictoryWindowMessage
       extends aag.Natives.Lib.Networking.Common.GenericMessage
{
  .field public class aag.Natives.Lib.Misc.WeeklyChallengeBuild challengeBuild
  .field public class aag.Natives.Lib.Misc.SavedTowerBuild myBuild
  .field public float32 challengeScore
  .field public float32 myLeakPercent
  .field public int32 myGold
  .field public int32 myScore
  .field public bool firstTimeBeatingGoal
  .field public string message
  .field public bool playSound
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method ShowChallengeVictoryWindowMessage::.ctor
} // end of class aag.Natives.Lib.Networking.Messages.ShowChallengeVictoryWindowMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.ShowExtraGoldVariantMenuMessage
       extends aag.Natives.Lib.Networking.Common.SimpleNetworkMessage
{
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method ShowExtraGoldVariantMenuMessage::.ctor
} // end of class aag.Natives.Lib.Networking.Messages.ShowExtraGoldVariantMenuMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.ShowInspectorMessage
       extends aag.Natives.Lib.Networking.Common.GenericMessage
{
  .field public bool enabled
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method ShowInspectorMessage::.ctor
} // end of class aag.Natives.Lib.Networking.Messages.ShowInspectorMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.ShowMastermindVariantWindowMessage
       extends aag.Natives.Lib.Networking.Common.GenericMessage
{
  .field public class [mscorlib]System.Collections.Generic.List`1<valuetype aag.Natives.MastermindPlaystyleStatus> mastermindPlaystyleStatuses
  .field public int32 classicSpecialModeIndex
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method ShowMastermindVariantWindowMessage::.ctor
} // end of class aag.Natives.Lib.Networking.Messages.ShowMastermindVariantWindowMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.ShowPowerupsWindowMessage
       extends aag.Natives.Lib.Networking.Common.GenericMessage
{
  .field public class [mscorlib]System.Collections.Generic.List`1<string> powerupTypes
  .field public bool forced
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method ShowPowerupsWindowMessage::.ctor
} // end of class aag.Natives.Lib.Networking.Messages.ShowPowerupsWindowMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.ShowRerollWindowMessage
       extends aag.Natives.Lib.Networking.Common.GenericMessage
{
  .field public class [mscorlib]System.Collections.Generic.List`1<string> unitTypes
  .field public class [mscorlib]System.Collections.Generic.List`1<string> guaranteedUnitTypes
  .field public int32 mulligansRemaining
  .field public bool enableAutopick
  .field public bool isAristocrat
  .field public bool isLockIn
  .field public bool isSwarm
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method ShowRerollWindowMessage::.ctor
} // end of class aag.Natives.Lib.Networking.Messages.ShowRerollWindowMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.ShowVersusOverlayMessage
       extends aag.Natives.Lib.Networking.Common.GenericMessage
{
  .field public class [mscorlib]System.Collections.Generic.List`1<class aag.Natives.Lib.Misc.PlayerVersusInfo> versusInfos
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method ShowVersusOverlayMessage::.ctor
} // end of class aag.Natives.Lib.Networking.Messages.ShowVersusOverlayMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.SpecialEffectBatchMessage
       extends aag.Natives.Lib.Networking.Common.GenericMessage
{
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method SpecialEffectBatchMessage::.ctor
} // end of class aag.Natives.Lib.Networking.Messages.SpecialEffectBatchMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.SyncInspectorMessage
       extends aag.Natives.Lib.Networking.Common.GenericMessage
{
  .field public int64 tick
  .field public int16 unit
  .field public string unitType
  .field public valuetype aag.Natives.Lib.Primitives.Point currentPosition
  .field public valuetype aag.Natives.Lib.Primitives.Velocity currentVelocity
  .field public valuetype aag.Natives.Lib.Primitives.Point goal
  .field public valuetype aag.Natives.Lib.Primitives.Point waypoint
  .field public int32 unitFlags
  .field public string currentOrderString
  .field public valuetype aag.Natives.Lib.Primitives.AngleValue facing
  .field public string[] orderNames
  .field public valuetype aag.Natives.Lib.Primitives.Point[] orderGoals
  .field public int32 customValue
  .field public valuetype aag.Natives.Lib.Primitives.Point customPoint
  .field public int16 currentlyAcquiredTarget
  .field public int64 patience
  .field public int16[] nearbyTargets
  .field public int16[] nearbyUnits
  .field public valuetype aag.Natives.Lib.Primitives.Velocity sumVelocity
  .field public valuetype aag.Natives.Lib.Primitives.Velocity seekVelocity
  .field public valuetype aag.Natives.Lib.Primitives.Velocity avoidWallsVelocity
  .field public valuetype aag.Natives.Lib.Primitives.Velocity separationVelocity
  .field public valuetype aag.Natives.Lib.Primitives.Velocity spreadVelocity
  .field public valuetype aag.Natives.Lib.Primitives.Velocity cohesionVelocity
  .field public valuetype aag.Natives.Lib.Primitives.Velocity alignVelocity
  .field public valuetype aag.Natives.Lib.Primitives.Velocity avoidVelocity
  .field public valuetype aag.Natives.Lib.Primitives.Velocity shadow1Velocity
  .field public valuetype aag.Natives.Lib.Primitives.Velocity shadow2Velocity
  .field public valuetype aag.Natives.Lib.Primitives.Point attackMoveDestination
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method SyncInspectorMessage::.ctor
} // end of class aag.Natives.Lib.Networking.Messages.SyncInspectorMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.SyncMoneyLendMessage
       extends aag.Natives.Lib.Networking.Common.GenericMessage
{
  .field public bool enabled
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method SyncMoneyLendMessage::.ctor
} // end of class aag.Natives.Lib.Networking.Messages.SyncMoneyLendMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.SyncPlayerControllerMessage
       extends aag.Natives.Lib.Networking.Common.GenericMessage
{
  .field public int64 tick
  .field public uint16 player
  .field public string controller
  .field public string name
  .field public bool muted
  .field public class [mscorlib]System.Collections.Generic.List`1<uint16> customizationIds
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method SyncPlayerControllerMessage::.ctor
} // end of class aag.Natives.Lib.Networking.Messages.SyncPlayerControllerMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.SyncQueueStateMessage
       extends aag.Natives.Lib.Networking.Common.GenericMessage
{
  .field public uint16 player
  .field public int16 sourceUnit
  .field public valuetype aag.Natives.QueueActionType queueActionType
  .field public string[] ids
  .field public int32[] queueAmounts
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method SyncQueueStateMessage::.ctor
} // end of class aag.Natives.Lib.Networking.Messages.SyncQueueStateMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.SyncTimeHeartbeatMessage
       extends aag.Natives.Lib.Networking.Common.GenericMessage
{
  .field public int64 currentTime
  .field public bool forced
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method SyncTimeHeartbeatMessage::.ctor
} // end of class aag.Natives.Lib.Networking.Messages.SyncTimeHeartbeatMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.SyncUnitGarrisonMessage
       extends aag.Natives.Lib.Networking.Common.GenericMessage
{
  .field public int16 unit
  .field public class [mscorlib]System.Collections.Generic.IList`1<string> supplierTypes
  .field public class [mscorlib]System.Collections.Generic.IList`1<int32> supplierCounts
  .field public class [mscorlib]System.Collections.Generic.IList`1<float32> supplierProgresses
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method SyncUnitGarrisonMessage::.ctor
} // end of class aag.Natives.Lib.Networking.Messages.SyncUnitGarrisonMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.TrainMessage
       extends aag.Natives.Lib.Networking.Common.GenericMessage
{
  .field public int16 builder
  .field public string unitType
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method TrainMessage::.ctor
} // end of class aag.Natives.Lib.Networking.Messages.TrainMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.TryPauseGameMessage
       extends aag.Natives.Lib.Networking.Common.GenericMessage
{
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method TryPauseGameMessage::.ctor
} // end of class aag.Natives.Lib.Networking.Messages.TryPauseGameMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.UnitKeyframesBatchMessage
       extends aag.Natives.Lib.Networking.Common.GenericMessage
{
  .field public class [mscorlib]System.Collections.Generic.IList`1<valuetype aag.Natives.Lib.Primitives.UnitKeyframeMessage> keyframesList
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method UnitKeyframesBatchMessage::.ctor
} // end of class aag.Natives.Lib.Networking.Messages.UnitKeyframesBatchMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.UnitKilledEventMessage
       extends aag.Natives.Lib.Networking.Common.GenericMessage
{
  .field public int64 tick
  .field public int16 unit
  .field public int16 killer
  .field public int32 bounty
  .field public uint16 bountyReceiver
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method UnitKilledEventMessage::.ctor
} // end of class aag.Natives.Lib.Networking.Messages.UnitKilledEventMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.UnitSpecialEffectBatchMessage
       extends aag.Natives.Lib.Networking.Common.GenericMessage
{
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method UnitSpecialEffectBatchMessage::.ctor
} // end of class aag.Natives.Lib.Networking.Messages.UnitSpecialEffectBatchMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.UpdateChatTimelineMessage
       extends aag.Natives.Lib.Networking.Common.GenericMessage
{
  .field public int64 timestamp
  .field public uint16 player
  .field public string message
  .field public bool allChat
  .field public valuetype aag.Natives.ChatMessageType messageType
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method UpdateChatTimelineMessage::.ctor
} // end of class aag.Natives.Lib.Networking.Messages.UpdateChatTimelineMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.UpdatePlayerAttackerPlayerTimelineMessage
       extends aag.Natives.Lib.Networking.Common.GenericMessage
{
  .field public int64 tick
  .field public uint16 player
  .field public uint16 'value'
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method UpdatePlayerAttackerPlayerTimelineMessage::.ctor
} // end of class aag.Natives.Lib.Networking.Messages.UpdatePlayerAttackerPlayerTimelineMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.UpdatePlayerConnectedTimelineMessage
       extends aag.Natives.Lib.Networking.Common.GenericMessage
{
  .field public int64 tick
  .field public uint16 player
  .field public bool 'value'
} // end of class aag.Natives.Lib.Networking.Messages.UpdatePlayerConnectedTimelineMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.UpdatePlayerControllerTimelineMessage
       extends aag.Natives.Lib.Networking.Common.GenericMessage
{
  .field public uint16 player
  .field public string 'value'
} // end of class aag.Natives.Lib.Networking.Messages.UpdatePlayerControllerTimelineMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.UpdatePlayerDefenderPlayerTimelineMessage
       extends aag.Natives.Lib.Networking.Common.GenericMessage
{
  .field public int64 tick
  .field public uint16 player
  .field public uint16 'value'
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method UpdatePlayerDefenderPlayerTimelineMessage::.ctor
} // end of class aag.Natives.Lib.Networking.Messages.UpdatePlayerDefenderPlayerTimelineMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.UpdatePlayerDualBuildingMessage
       extends aag.Natives.Lib.Networking.Common.GenericMessage
{
  .field public int64 tick
  .field public uint16 player
  .field public bool 'value'
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method UpdatePlayerDualBuildingMessage::.ctor
} // end of class aag.Natives.Lib.Networking.Messages.UpdatePlayerDualBuildingMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.UpdatePlayerExtraRecommendedValueMessage
       extends aag.Natives.Lib.Networking.Common.GenericMessage
{
  .field public int64 tick
  .field public uint16 player
  .field public int32 'value'
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method UpdatePlayerExtraRecommendedValueMessage::.ctor
} // end of class aag.Natives.Lib.Networking.Messages.UpdatePlayerExtraRecommendedValueMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.UpdatePlayerFoodCapTimelineMessage
       extends aag.Natives.Lib.Networking.Common.GenericMessage
{
  .field public int64 tick
  .field public uint16 player
  .field public int32 'value'
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method UpdatePlayerFoodCapTimelineMessage::.ctor
} // end of class aag.Natives.Lib.Networking.Messages.UpdatePlayerFoodCapTimelineMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.UpdatePlayerFoodUsedTimelineMessage
       extends aag.Natives.Lib.Networking.Common.GenericMessage
{
  .field public int64 tick
  .field public uint16 player
  .field public int32 'value'
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method UpdatePlayerFoodUsedTimelineMessage::.ctor
} // end of class aag.Natives.Lib.Networking.Messages.UpdatePlayerFoodUsedTimelineMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.UpdatePlayerGoldTimelineMessage
       extends aag.Natives.Lib.Networking.Common.GenericMessage
{
  .field public int64 tick
  .field public uint16 player
  .field public int32 'value'
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method UpdatePlayerGoldTimelineMessage::.ctor
} // end of class aag.Natives.Lib.Networking.Messages.UpdatePlayerGoldTimelineMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.UpdatePlayerImageTimelineMessage
       extends aag.Natives.Lib.Networking.Common.GenericMessage
{
  .field public int64 tick
  .field public uint16 player
  .field public string 'value'
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method UpdatePlayerImageTimelineMessage::.ctor
} // end of class aag.Natives.Lib.Networking.Messages.UpdatePlayerImageTimelineMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.UpdatePlayerIncomeTimelineMessage
       extends aag.Natives.Lib.Networking.Common.GenericMessage
{
  .field public int64 tick
  .field public uint16 player
  .field public int32 'value'
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method UpdatePlayerIncomeTimelineMessage::.ctor
} // end of class aag.Natives.Lib.Networking.Messages.UpdatePlayerIncomeTimelineMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.UpdatePlayerLaneSkinMessage
       extends aag.Natives.Lib.Networking.Common.GenericMessage
{
  .field public uint16 player
  .field public string modId
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method UpdatePlayerLaneSkinMessage::.ctor
} // end of class aag.Natives.Lib.Networking.Messages.UpdatePlayerLaneSkinMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.UpdatePlayerLeakedPercentOnWaveMessage
       extends aag.Natives.Lib.Networking.Common.GenericMessage
{
  .field public uint16 player
  .field public int32 waveNumber
  .field public float32 percent
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method UpdatePlayerLeakedPercentOnWaveMessage::.ctor
} // end of class aag.Natives.Lib.Networking.Messages.UpdatePlayerLeakedPercentOnWaveMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.UpdatePlayerLegionUnitTypeMessage
       extends aag.Natives.Lib.Networking.Common.GenericMessage
{
  .field public int64 tick
  .field public uint16 player
  .field public string 'value'
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method UpdatePlayerLegionUnitTypeMessage::.ctor
} // end of class aag.Natives.Lib.Networking.Messages.UpdatePlayerLegionUnitTypeMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.UpdatePlayerMythiumGatherRateMessage
       extends aag.Natives.Lib.Networking.Common.GenericMessage
{
  .field public int64 tick
  .field public uint16 player
  .field public float32 'value'
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method UpdatePlayerMythiumGatherRateMessage::.ctor
} // end of class aag.Natives.Lib.Networking.Messages.UpdatePlayerMythiumGatherRateMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.UpdatePlayerMythiumTimelineMessage
       extends aag.Natives.Lib.Networking.Common.GenericMessage
{
  .field public int64 tick
  .field public uint16 player
  .field public int32 'value'
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method UpdatePlayerMythiumTimelineMessage::.ctor
} // end of class aag.Natives.Lib.Networking.Messages.UpdatePlayerMythiumTimelineMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.UpdatePlayerPowerupChoicesTimelineMessage
       extends aag.Natives.Lib.Networking.Common.GenericMessage
{
  .field public int64 tick
  .field public uint16 player
  .field public class [mscorlib]System.Collections.Generic.List`1<string> 'value'
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method UpdatePlayerPowerupChoicesTimelineMessage::.ctor
} // end of class aag.Natives.Lib.Networking.Messages.UpdatePlayerPowerupChoicesTimelineMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.UpdatePlayerPowerupSelectedTimelineMessage
       extends aag.Natives.Lib.Networking.Common.GenericMessage
{
  .field public int64 tick
  .field public uint16 player
  .field public string 'value'
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method UpdatePlayerPowerupSelectedTimelineMessage::.ctor
} // end of class aag.Natives.Lib.Networking.Messages.UpdatePlayerPowerupSelectedTimelineMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.UpdatePlayerRollsTimelineMessage
       extends aag.Natives.Lib.Networking.Common.GenericMessage
{
  .field public int64 tick
  .field public uint16 player
  .field public class [mscorlib]System.Collections.Generic.List`1<string> 'value'
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method UpdatePlayerRollsTimelineMessage::.ctor
} // end of class aag.Natives.Lib.Networking.Messages.UpdatePlayerRollsTimelineMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.UpdatePlayerTotalEnemyTeamGoldFromYourLeaksMessage
       extends aag.Natives.Lib.Networking.Common.GenericMessage
{
  .field public int64 tick
  .field public uint16 player
  .field public int32 'value'
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method UpdatePlayerTotalEnemyTeamGoldFromYourLeaksMessage::.ctor
} // end of class aag.Natives.Lib.Networking.Messages.UpdatePlayerTotalEnemyTeamGoldFromYourLeaksMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.UpdatePlayerTotalGoldFromCatchingLeaksMessage
       extends aag.Natives.Lib.Networking.Common.GenericMessage
{
  .field public int64 tick
  .field public uint16 player
  .field public int32 'value'
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method UpdatePlayerTotalGoldFromCatchingLeaksMessage::.ctor
} // end of class aag.Natives.Lib.Networking.Messages.UpdatePlayerTotalGoldFromCatchingLeaksMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.UpdatePlayerTotalGoldFromEnemyLeaksMessage
       extends aag.Natives.Lib.Networking.Common.GenericMessage
{
  .field public int64 tick
  .field public uint16 player
  .field public int32 'value'
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method UpdatePlayerTotalGoldFromEnemyLeaksMessage::.ctor
} // end of class aag.Natives.Lib.Networking.Messages.UpdatePlayerTotalGoldFromEnemyLeaksMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.UpdatePlayerTotalGoldFromIncomeMessage
       extends aag.Natives.Lib.Networking.Common.GenericMessage
{
  .field public int64 tick
  .field public uint16 player
  .field public int32 'value'
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method UpdatePlayerTotalGoldFromIncomeMessage::.ctor
} // end of class aag.Natives.Lib.Networking.Messages.UpdatePlayerTotalGoldFromIncomeMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.UpdatePlayerTotalGoldLostToLeaksMessage
       extends aag.Natives.Lib.Networking.Common.GenericMessage
{
  .field public int64 tick
  .field public uint16 player
  .field public int32 'value'
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method UpdatePlayerTotalGoldLostToLeaksMessage::.ctor
} // end of class aag.Natives.Lib.Networking.Messages.UpdatePlayerTotalGoldLostToLeaksMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.UpdatePlayerTotalMythiumTimelineMessage
       extends aag.Natives.Lib.Networking.Common.GenericMessage
{
  .field public int64 tick
  .field public uint16 player
  .field public int32 'value'
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method UpdatePlayerTotalMythiumTimelineMessage::.ctor
} // end of class aag.Natives.Lib.Networking.Messages.UpdatePlayerTotalMythiumTimelineMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.UpdatePlayerValueTimelineMessage
       extends aag.Natives.Lib.Networking.Common.GenericMessage
{
  .field public int64 tick
  .field public uint16 player
  .field public int32 'value'
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method UpdatePlayerValueTimelineMessage::.ctor
} // end of class aag.Natives.Lib.Networking.Messages.UpdatePlayerValueTimelineMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.UpdatePlayerWorkersTimelineMessage
       extends aag.Natives.Lib.Networking.Common.GenericMessage
{
  .field public int64 tick
  .field public uint16 player
  .field public float32 'value'
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method UpdatePlayerWorkersTimelineMessage::.ctor
} // end of class aag.Natives.Lib.Networking.Messages.UpdatePlayerWorkersTimelineMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.UpdateReadyPlayersMessage
       extends aag.Natives.Lib.Networking.Common.GenericMessage
{
  .field public bool active
  .field public string message
  .field public int32 readyPlayers
  .field public int32 totalPlayers
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method UpdateReadyPlayersMessage::.ctor
} // end of class aag.Natives.Lib.Networking.Messages.UpdateReadyPlayersMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.UpdateResearchLevelMessage
       extends aag.Natives.Lib.Networking.Common.GenericMessage
{
  .field public string researchType
  .field public int32 level
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method UpdateResearchLevelMessage::.ctor
} // end of class aag.Natives.Lib.Networking.Messages.UpdateResearchLevelMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.UpdateSquareOccupyTimelineMessage
       extends aag.Natives.Lib.Networking.Common.GenericMessage
{
  .field public int64 tick
  .field public uint16 player
  .field public valuetype aag.Natives.Lib.Primitives.ConstructionInfo constructionInfo
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method UpdateSquareOccupyTimelineMessage::.ctor
} // end of class aag.Natives.Lib.Networking.Messages.UpdateSquareOccupyTimelineMessage
.class public auto ansi beforefieldinit aag.Natives.Lib.Networking.Messages.UpgradeBatchMessage
       extends aag.Natives.Lib.Networking.Common.GenericMessage
{
  .field public string unitType
  .field public int16[] units
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method UpgradeBatchMessage::.ctor
} // end of class aag.Natives.Lib.Networking.Messages.UpgradeBatchMessage
.class public abstract auto ansi beforefieldinit aag.Natives.Lib.Networking.Common.GenericMessage
       extends [mscorlib]System.Object
{
  .method public hidebysig newslot specialname abstract virtual
          instance uint8  get_Tag() cil managed
  {
  } // end of method GenericMessage::get_Tag
  .method public hidebysig newslot specialname abstract virtual
          instance uint16  get_Subject() cil managed
  {
  } // end of method GenericMessage::get_Subject
  .method public hidebysig newslot abstract virtual
          instance void  DeserializePayload(class aag.Natives.Lib.Networking.Common.INetworkReader& reader) cil managed
  {
  } // end of method GenericMessage::DeserializePayload
  .method public hidebysig newslot abstract virtual
          instance void  SerializePayload(class aag.Natives.Lib.Networking.Common.INetworkWriter& writer) cil managed
  {
  } // end of method GenericMessage::SerializePayload
  .property instance callconv(8) uint8 Tag()
  {
    .get instance uint8 aag.Natives.Lib.Networking.Common.GenericMessage::get_Tag()
  } // end of property GenericMessage::Tag
  .property instance callconv(8) uint16 Subject()
  {
    .get instance uint16 aag.Natives.Lib.Networking.Common.GenericMessage::get_Subject()
  } // end of property GenericMessage::Subject
} // end of class aag.Natives.Lib.Networking.Common.GenericMessage
.class interface public abstract auto ansi beforefieldinit aag.Natives.Lib.Networking.Common.INetworkReader
{
} // end of class aag.Natives.Lib.Networking.Common.INetworkReader
.class interface public abstract auto ansi beforefieldinit aag.Natives.Lib.Networking.Common.INetworkServer
{
} // end of class aag.Natives.Lib.Networking.Common.INetworkServer
.class interface public abstract auto ansi beforefieldinit aag.Natives.Lib.Networking.Common.INetworkWriter
{
  .method public hidebysig newslot specialname abstract virtual
          instance object  get_BaseWriter() cil managed
  {
  } // end of method INetworkWriter::get_BaseWriter
  .method public hidebysig newslot abstract virtual
          instance void  Write(bool 'value') cil managed
  {
  } // end of method INetworkWriter::Write
  .method public hidebysig newslot abstract virtual
          instance void  Write(int16 'value') cil managed
  {
  } // end of method INetworkWriter::Write
  .method public hidebysig newslot abstract virtual
          instance void  Write(int32 'value') cil managed
  {
  } // end of method INetworkWriter::Write
  .method public hidebysig newslot abstract virtual
          instance void  Write(int64 'value') cil managed
  {
  } // end of method INetworkWriter::Write
  .method public hidebysig newslot abstract virtual
          instance void  Write(string 'value') cil managed
  {
  } // end of method INetworkWriter::Write
  .method public hidebysig newslot abstract virtual
          instance void  Write(uint16 'value') cil managed
  {
  } // end of method INetworkWriter::Write
  .method public hidebysig newslot abstract virtual
          instance void  Write(float32 'value') cil managed
  {
  } // end of method INetworkWriter::Write
  .method public hidebysig newslot abstract virtual
          instance void  Write(int16[] 'value') cil managed
  {
  } // end of method INetworkWriter::Write
  .method public hidebysig newslot abstract virtual
          instance void  Write(int32[] 'value') cil managed
  {
  } // end of method INetworkWriter::Write
  .method public hidebysig newslot abstract virtual
          instance void  Write(string[] 'value') cil managed
  {
  } // end of method INetworkWriter::Write
  .method public hidebysig newslot abstract virtual
          instance void  Write(uint16[] 'value') cil managed
  {
  } // end of method INetworkWriter::Write
  .method public hidebysig newslot abstract virtual
          instance void  Write(float32[] 'value') cil managed
  {
  } // end of method INetworkWriter::Write
  .property instance callconv(8) object BaseWriter()
  {
    .get instance object aag.Natives.Lib.Networking.Common.INetworkWriter::get_BaseWriter()
  } // end of property INetworkWriter::BaseWriter
} // end of class aag.Natives.Lib.Networking.Common.INetworkWriter
.class public abstract auto ansi beforefieldinit aag.Natives.Lib.Networking.Common.SimpleNetworkMessage
       extends aag.Natives.Lib.Networking.Common.GenericMessage
{
} // end of class aag.Natives.Lib.Networking.Common.SimpleNetworkMessage
.class interface private abstract auto ansi beforefieldinit aag.Natives.Lib.Matchmaking.Common.IPlayerGroup
{
} // end of class aag.Natives.Lib.Matchmaking.Common.IPlayerGroup
.class public auto ansi beforefieldinit aag.Natives.Lib.Matchmaking.Common.Match
       extends [mscorlib]System.Object
       implements aag.Natives.Lib.Matchmaking.Common.IPlayerGroup
{
  .field public class aag.Natives.Lib.Matchmaking.Common.Team LeftTeam
  .field public class aag.Natives.Lib.Matchmaking.Common.Team RightTeam
  .field public valuetype aag.Natives.Lib.Matchmaking.Common.QueueType QueueType
  .method public hidebysig specialname rtspecialname
          instance void  .ctor(class aag.Natives.Lib.Matchmaking.Common.Team leftTeam,
                               class aag.Natives.Lib.Matchmaking.Common.Team rightTeam,
                               valuetype aag.Natives.Lib.Matchmaking.Common.QueueType queueType) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Match::.ctor
} // end of class aag.Natives.Lib.Matchmaking.Common.Match
.class public auto ansi beforefieldinit aag.Natives.Lib.Matchmaking.Common.MatchedPlayer
       extends [mscorlib]System.Object
{
  .method public hidebysig specialname instance string
          get_Name() cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method MatchedPlayer::get_Name
  .method public hidebysig specialname instance void
          set_Name(string 'value') cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method MatchedPlayer::set_Name
  .method public hidebysig specialname instance string
          get_PlayFabId() cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method MatchedPlayer::get_PlayFabId
  .method public hidebysig specialname instance void
          set_PlayFabId(string 'value') cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method MatchedPlayer::set_PlayFabId
  .method public hidebysig static class aag.Natives.Lib.Matchmaking.Common.MatchedPlayer
          Create(string playFabId) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method MatchedPlayer::Create
  .method public hidebysig static class aag.Natives.Lib.Matchmaking.Common.MatchedPlayer
          Create(string playFabId,
                 string name) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method MatchedPlayer::Create
  .property instance callconv(8) string Name()
  {
    .get instance string aag.Natives.Lib.Matchmaking.Common.MatchedPlayer::get_Name()
    .set instance void aag.Natives.Lib.Matchmaking.Common.MatchedPlayer::set_Name(string)
  } // end of property MatchedPlayer::Name
  .property instance callconv(8) string PlayFabId()
  {
    .get instance string aag.Natives.Lib.Matchmaking.Common.MatchedPlayer::get_PlayFabId()
    .set instance void aag.Natives.Lib.Matchmaking.Common.MatchedPlayer::set_PlayFabId(string)
  } // end of property MatchedPlayer::PlayFabId
} // end of class aag.Natives.Lib.Matchmaking.Common.MatchedPlayer
.class public auto ansi sealed aag.Natives.Lib.Matchmaking.Common.QueueType
       extends [mscorlib]System.Enum
{
  .field public specialname rtspecialname int32 value__
  .field public static literal valuetype aag.Natives.Lib.Matchmaking.Common.QueueType Normal = int32(0x00000000)
  .field public static literal valuetype aag.Natives.Lib.Matchmaking.Common.QueueType Casual = int32(0x00000001)
  .field public static literal valuetype aag.Natives.Lib.Matchmaking.Common.QueueType Practice = int32(0x00000002)
  .field public static literal valuetype aag.Natives.Lib.Matchmaking.Common.QueueType Custom = int32(0x00000003)
  .field public static literal valuetype aag.Natives.Lib.Matchmaking.Common.QueueType Sandbox = int32(0x00000004)
  .field public static literal valuetype aag.Natives.Lib.Matchmaking.Common.QueueType CasualNoob = int32(0x00000005)
  .field public static literal valuetype aag.Natives.Lib.Matchmaking.Common.QueueType Classic = int32(0x00000006)
  .field public static literal valuetype aag.Natives.Lib.Matchmaking.Common.QueueType ClassicNoob = int32(0x00000007)
  .field public static literal valuetype aag.Natives.Lib.Matchmaking.Common.QueueType ClassicSortaNoob = int32(0x00000008)
  .field public static literal valuetype aag.Natives.Lib.Matchmaking.Common.QueueType Arcade = int32(0x00000009)
  .field public static literal valuetype aag.Natives.Lib.Matchmaking.Common.QueueType BeginnerBots = int32(0x0000000A)
  .field public static literal valuetype aag.Natives.Lib.Matchmaking.Common.QueueType VeryEasyBots = int32(0x0000000B)
  .field public static literal valuetype aag.Natives.Lib.Matchmaking.Common.QueueType EasyBots = int32(0x0000000C)
  .field public static literal valuetype aag.Natives.Lib.Matchmaking.Common.QueueType MediumBots = int32(0x0000000D)
  .field public static literal valuetype aag.Natives.Lib.Matchmaking.Common.QueueType HardBots = int32(0x0000000E)
  .field public static literal valuetype aag.Natives.Lib.Matchmaking.Common.QueueType InsaneBots = int32(0x0000000F)
  .field public static literal valuetype aag.Natives.Lib.Matchmaking.Common.QueueType ExpertBots = int32(0x00000010)
  .field public static literal valuetype aag.Natives.Lib.Matchmaking.Common.QueueType MasterBots = int32(0x00000011)
  .field public static literal valuetype aag.Natives.Lib.Matchmaking.Common.QueueType SeniorMasterBots = int32(0x00000012)
  .field public static literal valuetype aag.Natives.Lib.Matchmaking.Common.QueueType GrandmasterBots = int32(0x00000013)
  .field public static literal valuetype aag.Natives.Lib.Matchmaking.Common.QueueType QuickMatch = int32(0x00000014)
  .field public static literal valuetype aag.Natives.Lib.Matchmaking.Common.QueueType Challenge = int32(0x00000015)
  .field public static literal valuetype aag.Natives.Lib.Matchmaking.Common.QueueType None = int32(0x00000016)
  .field public static literal valuetype aag.Natives.Lib.Matchmaking.Common.QueueType Pve = int32(0x00000017)
} // end of class aag.Natives.Lib.Matchmaking.Common.QueueType
.class public auto ansi beforefieldinit aag.Natives.Lib.Matchmaking.Common.Party
       extends [mscorlib]System.Object
       implements aag.Natives.Lib.Matchmaking.Common.IPlayerGroup
{
  .method public hidebysig specialname rtspecialname
          instance void  .ctor(class [mscorlib]System.Collections.Generic.List`1<class aag.Natives.Lib.Matchmaking.Common.MatchedPlayer> players) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Party::.ctor
} // end of class aag.Natives.Lib.Matchmaking.Common.Party
.class public auto ansi beforefieldinit aag.Natives.Lib.Matchmaking.Common.Team
       extends [mscorlib]System.Object
       implements aag.Natives.Lib.Matchmaking.Common.IPlayerGroup
{
  .method public hidebysig specialname rtspecialname
          instance void  .ctor(class aag.Natives.Lib.Matchmaking.Common.Party party) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Team::.ctor
  .method public hidebysig newslot virtual final
          instance class [mscorlib]System.Collections.Generic.IList`1<class aag.Natives.Lib.Matchmaking.Common.MatchedPlayer>
          GetPlayers() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Team::GetPlayers
} // end of class aag.Natives.Lib.Matchmaking.Common.Team
.class public auto ansi aag.Natives.Lib.Collections.ActionTimeline
       extends [mscorlib]System.Object
{
} // end of class aag.Natives.Lib.Collections.ActionTimeline
.class public auto ansi beforefieldinit aag.Natives.Lib.Collections.AngleTimeline
       extends class aag.Natives.Lib.Collections.Timeline`1<valuetype aag.Natives.Lib.Primitives.AngleValue>
{
} // end of class aag.Natives.Lib.Collections.AngleTimeline
.class public auto ansi beforefieldinit aag.Natives.Lib.Collections.Buffs
       extends [mscorlib]System.Object
{
  .method public hidebysig specialname instance class [mscorlib]System.Collections.Generic.IList`1<string>
          get_UniqueBuffTypes() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Buffs::get_UniqueBuffTypes
  .method public hidebysig instance int32
          GetCount(string buffType) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Buffs::GetCount
  .property instance callconv(8) class [mscorlib]System.Collections.Generic.IList`1<string>
          UniqueBuffTypes()
  {
    .get instance class [mscorlib]System.Collections.Generic.IList`1<string> aag.Natives.Lib.Collections.Buffs::get_UniqueBuffTypes()
  } // end of property Buffs::UniqueBuffTypes
} // end of class aag.Natives.Lib.Collections.Buffs
.class public auto ansi beforefieldinit aag.Natives.Lib.Collections.CosmeticBuffs
       extends [mscorlib]System.Object
{
  .method public hidebysig specialname instance class [mscorlib]System.Collections.Generic.IList`1<string>
          get_Values() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method CosmeticBuffs::get_Values
  .method public hidebysig instance void
          Add(string buffType) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method CosmeticBuffs::Add
  .method public hidebysig instance void
          Remove(string buffType) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method CosmeticBuffs::Remove
  .method public hidebysig instance void
          Clear() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method CosmeticBuffs::Clear
  .method public hidebysig instance int32
          GetCount(string buffType) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method CosmeticBuffs::GetCount
  .property instance callconv(8) class [mscorlib]System.Collections.Generic.IList`1<string>
          Values()
  {
    .get instance class [mscorlib]System.Collections.Generic.IList`1<string> aag.Natives.Lib.Collections.CosmeticBuffs::get_Values()
  } // end of property CosmeticBuffs::Values
} // end of class aag.Natives.Lib.Collections.CosmeticBuffs
.class interface public abstract auto ansi beforefieldinit aag.Natives.Lib.Collections.IPositionTracker
{
  .custom instance void [mscorlib]System.Reflection.DefaultMemberAttribute::.ctor(string)
           = {string('Item')}
  .method public hidebysig newslot abstract virtual
          instance void  Add(valuetype aag.Natives.Lib.Primitives.Point point,
                             int16 unit) cil managed
  {
  } // end of method IPositionTracker::Add
  .method public hidebysig newslot abstract virtual
          instance void  Remove(int16 unit) cil managed
  {
  } // end of method IPositionTracker::Remove
  .method public hidebysig newslot specialname abstract virtual
          instance valuetype aag.Natives.Lib.Primitives.Point
          get_Item(int16 unit) cil managed
  {
  } // end of method IPositionTracker::get_Item
  .method public hidebysig newslot specialname abstract virtual
          instance void  set_Item(int16 unit,
                                  valuetype aag.Natives.Lib.Primitives.Point 'value') cil managed
  {
  } // end of method IPositionTracker::set_Item
  .property instance callconv(8) valuetype aag.Natives.Lib.Primitives.Point
          Item(int16)
  {
    .get instance valuetype aag.Natives.Lib.Primitives.Point aag.Natives.Lib.Collections.IPositionTracker::get_Item(int16)
    .set instance void aag.Natives.Lib.Collections.IPositionTracker::set_Item(int16,
                                                                              valuetype aag.Natives.Lib.Primitives.Point)
  } // end of property IPositionTracker::Item
} // end of class aag.Natives.Lib.Collections.IPositionTracker
.class public auto ansi beforefieldinit aag.Natives.Lib.Collections.Kit
       extends [mscorlib]System.Object
{
  .custom instance void [mscorlib]System.Reflection.DefaultMemberAttribute::.ctor(string)
           = {string('Item')}
  .method public hidebysig specialname instance class [mscorlib]System.Collections.Generic.IList`1<class aag.Natives.Lib.Properties.AbilityProperties>
          get_Abilities() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Kit::get_Abilities
  .method public hidebysig instance void
          Clear() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Kit::Clear
  .property instance callconv(8) class [mscorlib]System.Collections.Generic.IList`1<class aag.Natives.Lib.Properties.AbilityProperties>
          Abilities()
  {
    .get instance class [mscorlib]System.Collections.Generic.IList`1<class aag.Natives.Lib.Properties.AbilityProperties> aag.Natives.Lib.Collections.Kit::get_Abilities()
  } // end of property Kit::Abilities
} // end of class aag.Natives.Lib.Collections.Kit
.class public auto ansi beforefieldinit aag.Natives.Lib.Collections.LifeTimeline
       extends [mscorlib]System.Object
{
  .method public hidebysig instance float32
          GetLife(int64 t) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method LifeTimeline::GetLife
  .method public hidebysig specialname instance float32
          get_CurrentLife() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method LifeTimeline::get_CurrentLife
  .method public hidebysig instance float32
          GetMaxLife(int64 t) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method LifeTimeline::GetMaxLife
  .property instance callconv(8) float32 CurrentLife()
  {
    .get instance float32 aag.Natives.Lib.Collections.LifeTimeline::get_CurrentLife()
  } // end of property LifeTimeline::CurrentLife
} // end of class aag.Natives.Lib.Collections.LifeTimeline
.class public auto ansi beforefieldinit aag.Natives.Lib.Collections.MovementTimeline
       extends [mscorlib]System.Object
{
  .method public hidebysig instance valuetype aag.Natives.Lib.Primitives.Point
          GetPosition(int64 t) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method MovementTimeline::GetPosition
  .method public hidebysig instance valuetype aag.Natives.Lib.Primitives.Point
          GetMostRecentPosition() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method MovementTimeline::GetMostRecentPosition
  .method public hidebysig specialname instance valuetype aag.Natives.Lib.Primitives.Point
          get_CurrentPosition() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method MovementTimeline::get_CurrentPosition
  .method public hidebysig instance valuetype aag.Natives.Lib.Primitives.Velocity
          GetLastVelocity(int64 t) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method MovementTimeline::GetLastVelocity
  .property instance callconv(8) valuetype aag.Natives.Lib.Primitives.Point
          CurrentPosition()
  {
    .get instance valuetype aag.Natives.Lib.Primitives.Point aag.Natives.Lib.Collections.MovementTimeline::get_CurrentPosition()
  } // end of property MovementTimeline::CurrentPosition
} // end of class aag.Natives.Lib.Collections.MovementTimeline
.class public auto ansi beforefieldinit aag.Natives.Lib.Collections.PulseTimeline`1<T>
       extends [mscorlib]System.Object
{
} // end of class aag.Natives.Lib.Collections.PulseTimeline`1
.class public auto ansi beforefieldinit aag.Natives.Lib.Collections.StepTimeline`1<T>
       extends class aag.Natives.Lib.Collections.Timeline`1<!T>
{
  .method public hidebysig instance void
          CheckIfChanged() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method StepTimeline`1::CheckIfChanged
} // end of class aag.Natives.Lib.Collections.StepTimeline`1
.class public auto ansi beforefieldinit aag.Natives.Lib.Collections.StringListTimeline
       extends [mscorlib]System.Object
{
  .method public hidebysig specialname instance class [mscorlib]System.Collections.Generic.IList`1<string>
          get_Values() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method StringListTimeline::get_Values
  .method public hidebysig instance class [mscorlib]System.Collections.Generic.IList`1<string>
          Get() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method StringListTimeline::Get
  .method public hidebysig instance class [mscorlib]System.Collections.Generic.IList`1<string>
          Get(int64 tick) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method StringListTimeline::Get
  .property instance callconv(8) class [mscorlib]System.Collections.Generic.IList`1<string>
          Values()
  {
    .get instance class [mscorlib]System.Collections.Generic.IList`1<string> aag.Natives.Lib.Collections.StringListTimeline::get_Values()
  } // end of property StringListTimeline::Values
} // end of class aag.Natives.Lib.Collections.StringListTimeline
.class public abstract auto ansi beforefieldinit aag.Natives.Lib.Collections.Timeline`1<T>
       extends [mscorlib]System.Object
{
  .method public hidebysig specialname instance class [mscorlib]System.Collections.Generic.IList`1<int64>
          get_Keys() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Timeline`1::get_Keys
  .method public hidebysig specialname instance class [mscorlib]System.Collections.Generic.IList`1<!T>
          get_Values() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Timeline`1::get_Values
  .method public hidebysig instance void
          Set(!T 'value') cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Timeline`1::Set
  .method public hidebysig specialname static
          !T  op_Implicit(class aag.Natives.Lib.Collections.Timeline`1<!T> timeline) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Timeline`1::op_Implicit
  .method public hidebysig instance !T  Get() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Timeline`1::Get
  .method public hidebysig instance !T  GetMostRecentValue() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Timeline`1::GetMostRecentValue
  .method public hidebysig instance int64
          GetMostRecentValueTick() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Timeline`1::GetMostRecentValueTick
  .property instance callconv(8) class [mscorlib]System.Collections.Generic.IList`1<int64>
          Keys()
  {
    .get instance class [mscorlib]System.Collections.Generic.IList`1<int64> aag.Natives.Lib.Collections.Timeline`1::get_Keys()
  } // end of property Timeline`1::Keys
  .property instance callconv(8) class [mscorlib]System.Collections.Generic.IList`1<!T>
          Values()
  {
    .get instance class [mscorlib]System.Collections.Generic.IList`1<!T> aag.Natives.Lib.Collections.Timeline`1::get_Values()
  } // end of property Timeline`1::Values
} // end of class aag.Natives.Lib.Collections.Timeline`1
.class public auto ansi beforefieldinit aag.Natives.Lib.Collections.TrainingQueue
       extends [mscorlib]System.Object
{
  .method public hidebysig specialname instance bool
          get_Empty() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method TrainingQueue::get_Empty
  .property instance callconv(8) bool Empty()
  {
    .get instance bool aag.Natives.Lib.Collections.TrainingQueue::get_Empty()
  } // end of property TrainingQueue::Empty
} // end of class aag.Natives.Lib.Collections.TrainingQueue
.class public auto ansi beforefieldinit aag.Natives.Lib.Collections.UserDataCache`1<T>
       extends [mscorlib]System.Object
{
  .method public hidebysig instance void
          RefreshAndRun(string playFabId,
                        string 'field',
                        class [mscorlib]System.Action`1<!T> action) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method UserDataCache`1::RefreshAndRun
  .method public hidebysig instance void
          Set(string playFabId,
              string 'field',
              !T 'value') cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method UserDataCache`1::Set
  .method public hidebysig instance !T  GetLastValue(string playFabId,
                                                     string 'field') cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method UserDataCache`1::GetLastValue
} // end of class aag.Natives.Lib.Collections.UserDataCache`1
.class public abstract auto ansi sealed beforefieldinit aag.Natives.Lib.Misc.BannedWords
       extends [mscorlib]System.Object
{
  .method public hidebysig static string
          GetFilteredString(string message) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method BannedWords::GetFilteredString
} // end of class aag.Natives.Lib.Misc.BannedWords
.class public auto ansi beforefieldinit aag.Natives.Lib.Misc.CosmeticInfo
       extends [mscorlib]System.Object
{
  .field public initonly string Icon
  .field public initonly string HudIcon
  .method public hidebysig static class aag.Natives.Lib.Misc.CosmeticInfo
          GetCosmeticInfo(string unitType) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method CosmeticInfo::GetCosmeticInfo
} // end of class aag.Natives.Lib.Misc.CosmeticInfo
.class public abstract auto ansi sealed aag.Natives.Lib.Misc.LoadPlayerMapOverrides
       extends [mscorlib]System.Object
{
  .method public hidebysig static bool  IsCustomization(string itemType) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method LoadPlayerMapOverrides::IsCustomization
  .method public hidebysig static bool  IsEquipped(class [mscorlib]System.Collections.Generic.Dictionary`2<string,string> itemInstanceCustomData) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method LoadPlayerMapOverrides::IsEquipped
} // end of class aag.Natives.Lib.Misc.LoadPlayerMapOverrides
.class public auto ansi aag.Natives.Lib.Misc.Localization
       extends [mscorlib]System.Object
{
  .method public hidebysig specialname static
          valuetype aag.Natives.SupportedLanguageType
          get_Language() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Localization::get_Language
  .method public hidebysig specialname static
          void  set_Language(valuetype aag.Natives.SupportedLanguageType 'value') cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Localization::set_Language
  .method public hidebysig static string
          Fetch(string apexId) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Localization::Fetch
  .method public hidebysig static string
          FetchAttackTypeProperName(valuetype aag.Natives.AttackType attackType) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Localization::FetchAttackTypeProperName
  .method public hidebysig static string
          FetchArmorTypeProperName(valuetype aag.Natives.ArmorType armorType) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Localization::FetchArmorTypeProperName
  .property callconv(8) valuetype aag.Natives.SupportedLanguageType
          Language()
  {
    .get valuetype aag.Natives.SupportedLanguageType aag.Natives.Lib.Misc.Localization::get_Language()
    .set void aag.Natives.Lib.Misc.Localization::set_Language(valuetype aag.Natives.SupportedLanguageType)
  } // end of property Localization::Language
} // end of class aag.Natives.Lib.Misc.Localization
.class public auto ansi beforefieldinit aag.Natives.Lib.Misc.MastermindAutoPicker
       extends [mscorlib]System.Object
{
  .method public hidebysig specialname instance bool
          get_IsBotRoll() cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method MastermindAutoPicker::get_IsBotRoll
  .method public hidebysig specialname instance void
          set_IsBotRoll(bool 'value') cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method MastermindAutoPicker::set_IsBotRoll
  .method public hidebysig specialname rtspecialname
          instance void  .ctor(class [mscorlib]System.Collections.Generic.List`1<string> unitTypes) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method MastermindAutoPicker::.ctor
  .method public hidebysig instance class aag.Natives.Lib.Misc.MastermindAutoPickerResult
          GetScore(class [mscorlib]System.Collections.Generic.List`1<string> selectedUnitTypes,
                   [opt] bool isLockin,
                   [opt] bool isAristocrat,
                   [opt] bool isSwarm) cil managed
  {
    .param [2] = bool(false)
    .param [3] = bool(false)
    .param [4] = bool(false)
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method MastermindAutoPicker::GetScore
  .property instance callconv(8) bool IsBotRoll()
  {
    .get instance bool aag.Natives.Lib.Misc.MastermindAutoPicker::get_IsBotRoll()
    .set instance void aag.Natives.Lib.Misc.MastermindAutoPicker::set_IsBotRoll(bool)
  } // end of property MastermindAutoPicker::IsBotRoll
} // end of class aag.Natives.Lib.Misc.MastermindAutoPicker
.class public auto ansi beforefieldinit aag.Natives.Lib.Misc.MastermindAutoPickerResult
       extends [mscorlib]System.Object
{
  .field public float32 score
} // end of class aag.Natives.Lib.Misc.MastermindAutoPickerResult
.class public auto ansi beforefieldinit aag.Natives.Lib.Misc.MastermindBuilderV2
       extends [mscorlib]System.Object
{
} // end of class aag.Natives.Lib.Misc.MastermindBuilderV2
.class public auto ansi beforefieldinit aag.Natives.Lib.Misc.MastermindGroupsEvaluator
       extends [mscorlib]System.Object
{
  .field public initonly class [mscorlib]System.Collections.Generic.List`1<string> AllTypes
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method MastermindGroupsEvaluator::.ctor
} // end of class aag.Natives.Lib.Misc.MastermindGroupsEvaluator
.class public auto ansi beforefieldinit aag.Natives.Lib.Misc.MatchHistory
       extends [mscorlib]System.Object
{
  .field public static literal int32 MaxMatches = int32(0x00000014)
  .field public static literal string EnvelopePrefix = "MH2:"
  .field public static literal string SummaryKey = "mhSummary"
  .field public static literal string FullKeyPrefix = "mhFull"
  .field public static literal string LegacyKeyPrefix = "matchHistory"
  .field public class [mscorlib]System.Collections.Generic.List`1<class aag.Natives.Lib.Networking.Messages.PostGameStatsMessage> matches
} // end of class aag.Natives.Lib.Misc.MatchHistory
.class public auto ansi beforefieldinit aag.Natives.Lib.Misc.PlayerDamageTracker
       extends [mscorlib]System.Object
{
  .field public class [mscorlib]System.Collections.Generic.Dictionary`2<int16,class aag.Natives.Lib.Misc.PlayerDamageTrackerValue> table
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method PlayerDamageTracker::.ctor
} // end of class aag.Natives.Lib.Misc.PlayerDamageTracker
.class public auto ansi beforefieldinit aag.Natives.Lib.Misc.PlayerDamageTrackerValue
       extends [mscorlib]System.Object
{
  .field public float32 damage
  .field public float32 abilityDamage
  .field public float32 damageTaken
  .field public bool isMercenary
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method PlayerDamageTrackerValue::.ctor
} // end of class aag.Natives.Lib.Misc.PlayerDamageTrackerValue
.class public auto ansi beforefieldinit aag.Natives.Lib.Misc.PlayerEmailEncodedInfo
       extends [mscorlib]System.Object
{
  .field public static literal string HiddenCountryCode = "none"
  .field public static class aag.Natives.Lib.Misc.PlayerEmailEncodedInfo Empty
} // end of class aag.Natives.Lib.Misc.PlayerEmailEncodedInfo
.class public auto ansi beforefieldinit aag.Natives.Lib.Misc.PlayerVersusInfo
       extends [mscorlib]System.Object
{
  .field public uint16 player
  .field public string tagline
  .field public string guildAbbr
  .field public string openingUnitType
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method PlayerVersusInfo::.ctor
} // end of class aag.Natives.Lib.Misc.PlayerVersusInfo
.class public auto ansi beforefieldinit aag.Natives.Lib.Misc.SavedTowerBuild
       extends [mscorlib]System.Object
{
  .field public class [mscorlib]System.Collections.Generic.List`1<class aag.Natives.Lib.Misc.SavedTowerPosition> Towers
  .field public class [mscorlib]System.Collections.Generic.List`1<string> Rolls
  .field public string LegionSpell
  .field public float32 LegionSpellPositionX
  .field public float32 LegionSpellPositionZ
  .field public bool HasChampion
  .field public float32 ChampionX
  .field public float32 ChampionZ
  .method public hidebysig specialname instance int32
          get_Gold() cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method SavedTowerBuild::get_Gold
  .method public hidebysig specialname instance void
          set_Gold(int32 'value') cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method SavedTowerBuild::set_Gold
  .method public hidebysig specialname instance int32
          get_Mythium() cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method SavedTowerBuild::get_Mythium
  .method public hidebysig specialname instance void
          set_Mythium(int32 'value') cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method SavedTowerBuild::set_Mythium
  .method public hidebysig specialname instance int32
          get_Wave() cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method SavedTowerBuild::get_Wave
  .method public hidebysig specialname instance void
          set_Wave(int32 'value') cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method SavedTowerBuild::set_Wave
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method SavedTowerBuild::.ctor
  .property instance callconv(8) int32 Gold()
  {
    .get instance int32 aag.Natives.Lib.Misc.SavedTowerBuild::get_Gold()
    .set instance void aag.Natives.Lib.Misc.SavedTowerBuild::set_Gold(int32)
  } // end of property SavedTowerBuild::Gold
  .property instance callconv(8) int32 Mythium()
  {
    .get instance int32 aag.Natives.Lib.Misc.SavedTowerBuild::get_Mythium()
    .set instance void aag.Natives.Lib.Misc.SavedTowerBuild::set_Mythium(int32)
  } // end of property SavedTowerBuild::Mythium
  .property instance callconv(8) int32 Wave()
  {
    .get instance int32 aag.Natives.Lib.Misc.SavedTowerBuild::get_Wave()
    .set instance void aag.Natives.Lib.Misc.SavedTowerBuild::set_Wave(int32)
  } // end of property SavedTowerBuild::Wave
} // end of class aag.Natives.Lib.Misc.SavedTowerBuild
.class public auto ansi beforefieldinit aag.Natives.Lib.Misc.SavedTowerPosition
       extends [mscorlib]System.Object
{
  .method public hidebysig specialname instance string
          get_T() cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method SavedTowerPosition::get_T
  .method public hidebysig specialname instance void
          set_T(string 'value') cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method SavedTowerPosition::set_T
  .method public hidebysig specialname instance float32
          get_X() cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method SavedTowerPosition::get_X
  .method public hidebysig specialname instance void
          set_X(float32 'value') cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method SavedTowerPosition::set_X
  .method public hidebysig specialname instance float32
          get_Z() cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method SavedTowerPosition::get_Z
  .method public hidebysig specialname instance void
          set_Z(float32 'value') cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method SavedTowerPosition::set_Z
  .method public hidebysig specialname instance float32
          get_S() cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method SavedTowerPosition::get_S
  .method public hidebysig specialname instance void
          set_S(float32 'value') cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method SavedTowerPosition::set_S
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method SavedTowerPosition::.ctor
  .property instance callconv(8) string T()
  {
    .get instance string aag.Natives.Lib.Misc.SavedTowerPosition::get_T()
    .set instance void aag.Natives.Lib.Misc.SavedTowerPosition::set_T(string)
  } // end of property SavedTowerPosition::T
  .property instance callconv(8) float32 X()
  {
    .get instance float32 aag.Natives.Lib.Misc.SavedTowerPosition::get_X()
    .set instance void aag.Natives.Lib.Misc.SavedTowerPosition::set_X(float32)
  } // end of property SavedTowerPosition::X
  .property instance callconv(8) float32 Z()
  {
    .get instance float32 aag.Natives.Lib.Misc.SavedTowerPosition::get_Z()
    .set instance void aag.Natives.Lib.Misc.SavedTowerPosition::set_Z(float32)
  } // end of property SavedTowerPosition::Z
  .property instance callconv(8) float32 S()
  {
    .get instance float32 aag.Natives.Lib.Misc.SavedTowerPosition::get_S()
    .set instance void aag.Natives.Lib.Misc.SavedTowerPosition::set_S(float32)
  } // end of property SavedTowerPosition::S
} // end of class aag.Natives.Lib.Misc.SavedTowerPosition
.class public auto ansi aag.Natives.Lib.Misc.VisibilityShape
       extends [mscorlib]System.Object
{
  .method public hidebysig static class aag.Natives.Lib.Misc.VisibilityShape
          CreateOrReturnCached(valuetype aag.Natives.Lib.Primitives.Rectangle rectangle,
                               class [mscorlib]System.Collections.Generic.List`1<valuetype aag.Natives.Lib.Primitives.Rectangle> excludedRectangles) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method VisibilityShape::CreateOrReturnCached
} // end of class aag.Natives.Lib.Misc.VisibilityShape
.class public auto ansi aag.Natives.Lib.Misc.WaveInfo
       extends [mscorlib]System.Object
{
  .class auto ansi nested public beforefieldinit RecommendedValueThresholds
         extends [mscorlib]System.Object
  {
    .field public int32 yellowMin
    .field public int32 greenMin
    .field public int32 greenMax
    .field public int32 yellowMax
  } // end of class RecommendedValueThresholds
  .field public initonly int32 WaveNumber
  .field public initonly string UnitType
  .field public initonly string Icon
  .field public initonly string DescriptionId
  .method public hidebysig static class aag.Natives.Lib.Misc.WaveInfo
          GetWaveInfo(int32 waveNumber) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method WaveInfo::GetWaveInfo
  .method public hidebysig instance class aag.Natives.Lib.Misc.WaveInfo/RecommendedValueThresholds
          GetRecommendedValueThresholds(uint16 player,
                                        int32 targetRecommendedValue) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method WaveInfo::GetRecommendedValueThresholds
} // end of class aag.Natives.Lib.Misc.WaveInfo
.class public auto ansi beforefieldinit aag.Natives.Lib.Misc.WeeklyChallengeBuild
       extends [mscorlib]System.Object
{
  .field public valuetype [mscorlib]System.DateTime timestamp
  .field public string playFabId
  .field public string displayName
  .field public string avatar
  .field public int32 rating
  .field public int32 'value'
  .field public class aag.Natives.Lib.Misc.SavedTowerBuild towerBuild
  .field public float32 leakPercent
  .field public class [mscorlib]System.Collections.Generic.List`1<string> mercenariesReceived
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method WeeklyChallengeBuild::.ctor
} // end of class aag.Natives.Lib.Misc.WeeklyChallengeBuild
.class public auto ansi beforefieldinit aag.Natives.Lib.Misc.XpTable
       extends [mscorlib]System.Object
{
  .field public static literal int32 Max_Level = int32(0x00000064)
  .field public static literal int32 InfiniteLevel_XpPerLevel = int32(0x0000EA60)
  .method public hidebysig specialname rtspecialname
          instance void  .ctor(int32 totalXp) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method XpTable::.ctor
} // end of class aag.Natives.Lib.Misc.XpTable
.class public abstract auto ansi sealed aag.Natives.Api.MapApi
       extends [mscorlib]System.Object
{
  .method public hidebysig static class [GameData]aag.GameData.Reader.FieldValue
          Get(string module,
              string entity,
              string 'field') cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method MapApi::Get
  .method public hidebysig static class [GameData]aag.GameData.Reader.FieldValue
          Get(uint16 player,
              string module,
              string entity,
              string 'field') cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method MapApi::Get
  .method public hidebysig static valuetype aag.Natives.TargetFilter
          GetTargetFilter(string[] raw) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method MapApi::GetTargetFilter
  .method public hidebysig static valuetype aag.Natives.AttackType
          GetUnitAttackType(string unitType) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method MapApi::GetUnitAttackType
  .method public hidebysig static valuetype aag.Natives.ArmorType
          GetUnitArmorType(string unitType) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method MapApi::GetUnitArmorType
  .method public hidebysig static valuetype [GameData]aag.GameData.Actions.OrderStrings
          GetOrderString(string abilityType) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method MapApi::GetOrderString
  .method public hidebysig static float32
          GetAttackTypeMultiplier(valuetype aag.Natives.AttackType attackType,
                                  valuetype aag.Natives.ArmorType armorType) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method MapApi::GetAttackTypeMultiplier
  .method public hidebysig static float32
          GetFighterEffectiveness(string unitType,
                                  int32 wave) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method MapApi::GetFighterEffectiveness
  .method public hidebysig static float32
          GetFighterTankiness(string unitType) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method MapApi::GetFighterTankiness
  .method public hidebysig static bool  IsPointOutOfBounds(valuetype aag.Natives.Lib.Primitives.Point point) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method MapApi::IsPointOutOfBounds
  .method public hidebysig static valuetype aag.Natives.Lib.Primitives.Rectangle
          GetPlayableMapArea() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method MapApi::GetPlayableMapArea
  .method public hidebysig static uint16
          SerializeUnitType(string deserializedType) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method MapApi::SerializeUnitType
  .method public hidebysig static string
          DeserializeUnitType(uint16 serializedType) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method MapApi::DeserializeUnitType
  .method public hidebysig static uint16
          SerializeBuffType(string deserializedType) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method MapApi::SerializeBuffType
  .method public hidebysig static uint16
          SerializeAbilityType(string deserializedType) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method MapApi::SerializeAbilityType
  .method public hidebysig static uint16
          SerializeEffectType(string deserializedType) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method MapApi::SerializeEffectType
  .method public hidebysig static uint16
          SerializeResearchType(string deserializedType) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method MapApi::SerializeResearchType
  .method public hidebysig static string
          DeserializeResearchType(uint16 serializedType) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method MapApi::DeserializeResearchType
  .method public hidebysig static uint16
          SerializeItemType(string deserializedType) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method MapApi::SerializeItemType
  .method public hidebysig static void  SetPlayerOverrideInt(uint16 player,
                                                             string module,
                                                             string entity,
                                                             string 'field',
                                                             int32 'value') cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method MapApi::SetPlayerOverrideInt
  .method public hidebysig static void  SetPlayerOverrideString(uint16 player,
                                                                string module,
                                                                string entity,
                                                                string 'field',
                                                                string 'value') cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method MapApi::SetPlayerOverrideString
  .method public hidebysig static class [mscorlib]System.Collections.Generic.List`1<string>
          GetBuildableTypesCombined(bool returnClone) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method MapApi::GetBuildableTypesCombined
  .method public hidebysig static class [mscorlib]System.Collections.Generic.List`1<string>[]
          GetBuildableTypes(bool returnClone) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method MapApi::GetBuildableTypes
} // end of class aag.Natives.Api.MapApi
.class public abstract auto ansi sealed aag.Natives.Api.PlayerApi
       extends [mscorlib]System.Object
{
  .method public hidebysig specialname static
          void  add_OnChatMessageReceived(class aag.Natives.PlayerChatMessageEvent 'value') cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method PlayerApi::add_OnChatMessageReceived
  .method public hidebysig specialname static
          void  remove_OnChatMessageReceived(class aag.Natives.PlayerChatMessageEvent 'value') cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method PlayerApi::remove_OnChatMessageReceived
  .method public hidebysig specialname static
          void  add_OnRequirementFailed(class aag.Natives.UnitTypeRequirementFailedEvent 'value') cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method PlayerApi::add_OnRequirementFailed
  .method public hidebysig specialname static
          void  remove_OnRequirementFailed(class aag.Natives.UnitTypeRequirementFailedEvent 'value') cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method PlayerApi::remove_OnRequirementFailed
  .method public hidebysig specialname static
          void  add_OnResearchRequirementFailed(class aag.Natives.ResearchTypeRequirementFailedEvent 'value') cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method PlayerApi::add_OnResearchRequirementFailed
  .method public hidebysig specialname static
          void  remove_OnResearchRequirementFailed(class aag.Natives.ResearchTypeRequirementFailedEvent 'value') cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method PlayerApi::remove_OnResearchRequirementFailed
  .method public hidebysig static bool  IsPlayerAlly(uint16 player,
                                                     uint16 other) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method PlayerApi::IsPlayerAlly
  .method public hidebysig static bool  IsPlayerEnemy(uint16 player,
                                                      uint16 other) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method PlayerApi::IsPlayerEnemy
  .method public hidebysig static int32  GetResearchLevel(uint16 player,
                                                          string researchType) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method PlayerApi::GetResearchLevel
  .method public hidebysig static valuetype aag.Natives.ActionRequirement
          CanPlayerAffordUnit(uint16 player,
                              int16 builder,
                              string unitType,
                              bool raiseRequirementFailedEvent) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method PlayerApi::CanPlayerAffordUnit
  .method public hidebysig static valuetype aag.Natives.ActionRequirement
          CanPlayerAffordResearch(uint16 player,
                                  string researchType,
                                  int32 level,
                                  int32 waveNumber,
                                  bool raiseRequirementFailedEvent) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method PlayerApi::CanPlayerAffordResearch
  .method public hidebysig static class [mscorlib]System.Collections.Generic.IList`1<uint16>
          GetPlayingPlayers() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method PlayerApi::GetPlayingPlayers
  .event aag.Natives.PlayerChatMessageEvent OnChatMessageReceived
  {
    .addon void aag.Natives.Api.PlayerApi::add_OnChatMessageReceived(class aag.Natives.PlayerChatMessageEvent)
    .removeon void aag.Natives.Api.PlayerApi::remove_OnChatMessageReceived(class aag.Natives.PlayerChatMessageEvent)
  } // end of event PlayerApi::OnChatMessageReceived
  .event aag.Natives.UnitTypeRequirementFailedEvent OnRequirementFailed
  {
    .addon void aag.Natives.Api.PlayerApi::add_OnRequirementFailed(class aag.Natives.UnitTypeRequirementFailedEvent)
    .removeon void aag.Natives.Api.PlayerApi::remove_OnRequirementFailed(class aag.Natives.UnitTypeRequirementFailedEvent)
  } // end of event PlayerApi::OnRequirementFailed
  .event aag.Natives.ResearchTypeRequirementFailedEvent OnResearchRequirementFailed
  {
    .addon void aag.Natives.Api.PlayerApi::add_OnResearchRequirementFailed(class aag.Natives.ResearchTypeRequirementFailedEvent)
    .removeon void aag.Natives.Api.PlayerApi::remove_OnResearchRequirementFailed(class aag.Natives.ResearchTypeRequirementFailedEvent)
  } // end of event PlayerApi::OnResearchRequirementFailed
} // end of class aag.Natives.Api.PlayerApi
.class public abstract auto ansi sealed aag.Natives.Api.SquareApi
       extends [mscorlib]System.Object
{
  .method public hidebysig static valuetype aag.Natives.SquareFlag
          GetSquareFlags(valuetype aag.Natives.Lib.Primitives.Point point) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method SquareApi::GetSquareFlags
  .method public hidebysig static bool  IsSquareBuildable(uint16 player,
                                                          valuetype aag.Natives.Lib.Primitives.Point point) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method SquareApi::IsSquareBuildable
  .method public hidebysig static bool  RegionExists(string name) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method SquareApi::RegionExists
  .method public hidebysig static class aag.Natives.Lib.Primitives.Region
          GetRegion(string name) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method SquareApi::GetRegion
  .method public hidebysig static class [mscorlib]System.Collections.Generic.IList`1<string>
          GetRegionNames() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method SquareApi::GetRegionNames
  .method public hidebysig static valuetype [UnityEngine]UnityEngine.Vector3
          GetGroundPosition(valuetype aag.Natives.Lib.Primitives.Point point) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method SquareApi::GetGroundPosition
  .method public hidebysig static class [mscorlib]System.Collections.Generic.IList`1<valuetype aag.Natives.Lib.Primitives.Rectangle>
          GetBuildableAreas(uint16 player) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method SquareApi::GetBuildableAreas
} // end of class aag.Natives.Api.SquareApi
.class public abstract auto ansi sealed beforefieldinit aag.Natives.Api.ValidationApi
       extends [mscorlib]System.Object
{
  .method public hidebysig static bool  UnitExists(int16 unit) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method ValidationApi::UnitExists
} // end of class aag.Natives.Api.ValidationApi
.class public abstract auto ansi sealed aag.Natives.Api.VisibilityApi
       extends [mscorlib]System.Object
{
  .method public hidebysig specialname static
          bool  get_CachedIsBattlePhase() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method VisibilityApi::get_CachedIsBattlePhase
  .method public hidebysig specialname static
          void  set_CachedIsBattlePhase(bool 'value') cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method VisibilityApi::set_CachedIsBattlePhase
  .property callconv(8) bool CachedIsBattlePhase()
  {
    .get bool aag.Natives.Api.VisibilityApi::get_CachedIsBattlePhase()
    .set void aag.Natives.Api.VisibilityApi::set_CachedIsBattlePhase(bool)
  } // end of property VisibilityApi::CachedIsBattlePhase
} // end of class aag.Natives.Api.VisibilityApi
