.module extern 'discord-rpc'
.module extern user32.dll
.assembly extern mscorlib
{
  .publickeytoken = (B7 7A 5C 56 19 34 E0 89 )                         // .z\V.4..
  .ver 4:0:0:0
}
.assembly extern UnityEngine.CoreModule
{
  .ver 0:0:0:0
}
.assembly extern UnityEngine.UI
{
  .ver 1:0:0:0
}
.assembly extern 'Assembly-CSharp-firstpass'
{
  .ver 0:0:0:0
}
.assembly extern com.rlabrecque.steamworks.net
{
  .ver 0:0:0:0
}
.assembly extern System
{
  .publickeytoken = (B7 7A 5C 56 19 34 E0 89 )                         // .z\V.4..
  .ver 4:0:0:0
}
.assembly extern UnityEngine.UIModule
{
  .ver 0:0:0:0
}
.assembly extern UnityEngine.ParticleSystemModule
{
  .ver 0:0:0:0
}
.assembly extern UnityEngine.AudioModule
{
  .ver 0:0:0:0
}
.assembly extern UnityEngine.PhysicsModule
{
  .ver 0:0:0:0
}
.assembly extern System.Core
{
  .publickeytoken = (B7 7A 5C 56 19 34 E0 89 )                         // .z\V.4..
  .ver 4:0:0:0
}
.assembly extern Photon3Unity3D
{
  .ver 4:1:2:14
}
.assembly extern Natives
{
  .ver 1:0:0:0
}
.assembly extern CoherentUIGTNet
{
  .publickeytoken = (06 C4 00 A2 84 F0 F0 FD )
  .ver 1:18:0:5
}
.assembly extern PlayFab
{
  .ver 0:0:0:0
}
.assembly extern Unity.PopcornFX.Runtime
{
  .ver 0:0:0:0
}
.assembly extern UnityEngine.AnimationModule
{
  .ver 0:0:0:0
}
.assembly extern GameData
{
  .ver 1:0:0:0
}
.assembly extern Newtonsoft.Json
{
  .publickeytoken = (30 AD 4F E6 B2 A6 AE ED )                         // 0.O.....
  .ver 13:0:0:0
}
.assembly extern UnityEngine.TextRenderingModule
{
  .ver 0:0:0:0
}
.assembly extern Unity.InputSystem
{
  .ver 1:19:0:0
}
.assembly extern Modio
{
  .ver 0:0:0:0
}
.assembly extern UnityEngine.VideoModule
{
  .ver 0:0:0:0
}
.assembly extern Unity.TextMeshPro
{
  .ver 0:0:0:0
}
.assembly extern Modio.Unity.UI
{
  .ver 0:0:0:0
}
.assembly extern UnityEngine.TerrainModule
{
  .ver 0:0:0:0
}
.assembly extern Unity.Postprocessing.Runtime
{
  .ver 0:0:0:0
}
.assembly extern com.Epic.OnlineServices
{
  .ver 0:0:0:0
}
.assembly extern UnityEngine.IMGUIModule
{
  .ver 0:0:0:0
}
.assembly extern System.Net.Http
{
  .publickeytoken = (B0 3F 5F 7F 11 D5 0A 3A )                         // .?_....:
  .ver 4:2:0:0
}
.assembly extern DarkRift1
{
  .ver 1:0:1:0
}
.assembly extern UnityEngine.UnityWebRequestModule
{
  .ver 0:0:0:0
}
.assembly extern com.playeveryware.eos.core
{
  .ver 0:0:0:0
}
.assembly extern SdkMarker
{
  .ver 1:0:0:0
}
.assembly 'Assembly-CSharp'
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
  .ver 0:0:0:0
}
.module 'Assembly-CSharp.dll'
.imagebase 0x00400000
.file alignment 0x00000200
.stackreserve 0x00100000
.subsystem 0x0003       // WINDOWS_CUI
.corflags 0x00000001    //  ILONLY
.class public auto ansi beforefieldinit BillBoard
       extends [UnityEngine.CoreModule]UnityEngine.MonoBehaviour
{
} // end of class BillBoard
.class public auto ansi sealed Assets.HitboxEvent
       extends [mscorlib]System.MulticastDelegate
{
  .method public hidebysig specialname rtspecialname
          instance void  .ctor(object 'object',
                               native int 'method') runtime managed
  {
  } // end of method HitboxEvent::.ctor
  .method public hidebysig newslot virtual
          instance void  Invoke(valuetype Assets.MouseButtonType clickType) runtime managed
  {
  } // end of method HitboxEvent::Invoke
  .method public hidebysig newslot virtual
          instance class [mscorlib]System.IAsyncResult
          BeginInvoke(valuetype Assets.MouseButtonType clickType,
                      class [mscorlib]System.AsyncCallback callback,
                      object 'object') runtime managed
  {
  } // end of method HitboxEvent::BeginInvoke
  .method public hidebysig newslot virtual
          instance void  EndInvoke(class [mscorlib]System.IAsyncResult result) runtime managed
  {
  } // end of method HitboxEvent::EndInvoke
} // end of class Assets.HitboxEvent
.class public auto ansi sealed Assets.GameTextMessageEvent
       extends [mscorlib]System.MulticastDelegate
{
  .method public hidebysig specialname rtspecialname
          instance void  .ctor(object 'object',
                               native int 'method') runtime managed
  {
  } // end of method GameTextMessageEvent::.ctor
  .method public hidebysig newslot virtual
          instance void  Invoke(string header,
                                string content,
                                float32 duration,
                                string image) runtime managed
  {
  } // end of method GameTextMessageEvent::Invoke
  .method public hidebysig newslot virtual
          instance class [mscorlib]System.IAsyncResult
          BeginInvoke(string header,
                      string content,
                      float32 duration,
                      string image,
                      class [mscorlib]System.AsyncCallback callback,
                      object 'object') runtime managed
  {
  } // end of method GameTextMessageEvent::BeginInvoke
  .method public hidebysig newslot virtual
          instance void  EndInvoke(class [mscorlib]System.IAsyncResult result) runtime managed
  {
  } // end of method GameTextMessageEvent::EndInvoke
} // end of class Assets.GameTextMessageEvent
.class public auto ansi sealed Assets.EmoteEvent
       extends [mscorlib]System.MulticastDelegate
{
  .method public hidebysig specialname rtspecialname
          instance void  .ctor(object 'object',
                               native int 'method') runtime managed
  {
  } // end of method EmoteEvent::.ctor
  .method public hidebysig newslot virtual
          instance void  Invoke(uint16 player,
                                string emote,
                                string animationType,
                                valuetype [Natives]aag.Natives.Lib.Primitives.Point point) runtime managed
  {
  } // end of method EmoteEvent::Invoke
  .method public hidebysig newslot virtual
          instance class [mscorlib]System.IAsyncResult
          BeginInvoke(uint16 player,
                      string emote,
                      string animationType,
                      valuetype [Natives]aag.Natives.Lib.Primitives.Point point,
                      class [mscorlib]System.AsyncCallback callback,
                      object 'object') runtime managed
  {
  } // end of method EmoteEvent::BeginInvoke
  .method public hidebysig newslot virtual
          instance void  EndInvoke(class [mscorlib]System.IAsyncResult result) runtime managed
  {
  } // end of method EmoteEvent::EndInvoke
} // end of class Assets.EmoteEvent
.class public auto ansi sealed Assets.InputType
       extends [mscorlib]System.Enum
{
  .field public specialname rtspecialname int32 value__
  .field public static literal valuetype Assets.InputType Hardcoded = int32(0x00000000)
  .field public static literal valuetype Assets.InputType DisabledIfMenu = int32(0x00000001)
  .field public static literal valuetype Assets.InputType DisabledIfMenuOrOnView = int32(0x00000002)
  .field public static literal valuetype Assets.InputType DisabledIfMenuOrChat = int32(0x00000003)
  .field public static literal valuetype Assets.InputType MenuOnly = int32(0x00000004)
  .field public static literal valuetype Assets.InputType Controller = int32(0x00000005)
} // end of class Assets.InputType
.class public auto ansi sealed Assets.InputPressedType
       extends [mscorlib]System.Enum
{
  .field public specialname rtspecialname int32 value__
  .field public static literal valuetype Assets.InputPressedType Up = int32(0x00000000)
  .field public static literal valuetype Assets.InputPressedType Down = int32(0x00000001)
  .field public static literal valuetype Assets.InputPressedType Held = int32(0x00000002)
} // end of class Assets.InputPressedType
.class public auto ansi sealed Assets.MouseButtonType
       extends [mscorlib]System.Enum
{
  .field public specialname rtspecialname int32 value__
  .field public static literal valuetype Assets.MouseButtonType Left = int32(0x00000000)
  .field public static literal valuetype Assets.MouseButtonType Right = int32(0x00000001)
  .field public static literal valuetype Assets.MouseButtonType Middle = int32(0x00000002)
} // end of class Assets.MouseButtonType
.class public auto ansi sealed Assets.FullScreenEffectType
       extends [mscorlib]System.Enum
{
  .field public specialname rtspecialname int32 value__
  .field public static literal valuetype Assets.FullScreenEffectType None = int32(0x00000000)
  .field public static literal valuetype Assets.FullScreenEffectType OnFire = int32(0x00000001)
  .field public static literal valuetype Assets.FullScreenEffectType SelectLegionSpell = int32(0x00000002)
  .field public static literal valuetype Assets.FullScreenEffectType Wave21 = int32(0x00000003)
  .field public static literal valuetype Assets.FullScreenEffectType KingTakesDamage = int32(0x00000004)
  .field public static literal valuetype Assets.FullScreenEffectType Victory = int32(0x00000005)
  .field public static literal valuetype Assets.FullScreenEffectType Defeat = int32(0x00000006)
} // end of class Assets.FullScreenEffectType
.class public auto ansi sealed Assets.ClickLayer
       extends [mscorlib]System.Enum
{
  .custom instance void [mscorlib]System.FlagsAttribute::.ctor() = {}
  .field public specialname rtspecialname int32 value__
  .field public static literal valuetype Assets.ClickLayer Unclickable = int32(0x00000100)
  .field public static literal valuetype Assets.ClickLayer Terrain = int32(0x00000200)
  .field public static literal valuetype Assets.ClickLayer Standard = int32(0x00000400)
  .field public static literal valuetype Assets.ClickLayer Menu = int32(0x00000800)
  .field public static literal valuetype Assets.ClickLayer Dots = int32(0x00010000)
  .field public static literal valuetype Assets.ClickLayer Floating = int32(0x01000000)
} // end of class Assets.ClickLayer
.class public abstract auto ansi sealed Assets.Helpers
       extends [mscorlib]System.Object
{
  .custom instance void [mscorlib]System.Runtime.CompilerServices.ExtensionAttribute::.ctor()
           = {}
  .method public hidebysig static int32  LayerToInt(valuetype Assets.ClickLayer layer) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Helpers::LayerToInt
  .method public hidebysig static void  InitializeVfx(class [Unity.PopcornFX.Runtime]PopcornFX.PKFxEmitter fx,
                                                      string fxPath) cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.ExtensionAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Helpers::InitializeVfx
} // end of class Assets.Helpers
.class public abstract auto ansi beforefieldinit Assets.States.Objects.Aimer
       extends [mscorlib]System.Object
{
} // end of class Assets.States.Objects.Aimer
.class public auto ansi Assets.States.Objects.BuildAimer
       extends Assets.States.Objects.GridAimer
{
  .field public static class [mscorlib]System.Collections.Generic.List`1<class Assets.States.Objects.Unit> previewUnits
} // end of class Assets.States.Objects.BuildAimer
.class public abstract auto ansi beforefieldinit Assets.States.Objects.GridAimer
       extends Assets.States.Objects.Aimer
{
} // end of class Assets.States.Objects.GridAimer
.class public auto ansi beforefieldinit Assets.States.Objects.HudUnitProperties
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
  } // end of method HudUnitProperties::get_name
  .method public hidebysig specialname instance void
          set_name(string 'value') cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method HudUnitProperties::set_name
  .method public hidebysig static class Assets.States.Objects.HudUnitProperties
          Create(int16 unit) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method HudUnitProperties::Create
  .property instance callconv(8) string name()
  {
    .get instance string Assets.States.Objects.HudUnitProperties::get_name()
    .set instance void Assets.States.Objects.HudUnitProperties::set_name(string)
  } // end of property HudUnitProperties::name
} // end of class Assets.States.Objects.HudUnitProperties
.class public auto ansi Assets.States.Objects.StyledText
       extends [mscorlib]System.Object
{
  .method public hidebysig static class Assets.States.Objects.StyledText
          Create(string raw) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method StyledText::Create
  .method public hidebysig static class Assets.States.Objects.StyledText
          CreateDefenseTooltip(int16 unit) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method StyledText::CreateDefenseTooltip
  .method public hidebysig static class Assets.States.Objects.StyledText
          CreateDamageReductionText(int16 unit) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method StyledText::CreateDamageReductionText
} // end of class Assets.States.Objects.StyledText
.class public auto ansi beforefieldinit Assets.States.Objects.Unit
       extends [mscorlib]System.Object
{
  .class auto ansi nested public beforefieldinit AttachmentPointSet
         extends [mscorlib]System.Object
  {
    .custom instance void [mscorlib]System.Reflection.DefaultMemberAttribute::.ctor(string)
             = {string('Item')}
    .method public hidebysig specialname
            instance class [UnityEngine.CoreModule]UnityEngine.Transform
            get_Head() cil managed
    {
      .maxstack  8
      IL_0000:  ldnull
      IL_0001:  throw
    } // end of method AttachmentPointSet::get_Head
    .method public hidebysig specialname
            instance class [UnityEngine.CoreModule]UnityEngine.Transform
            get_Origin() cil managed
    {
      .maxstack  8
      IL_0000:  ldnull
      IL_0001:  throw
    } // end of method AttachmentPointSet::get_Origin
    .method public hidebysig specialname
            instance class [UnityEngine.CoreModule]UnityEngine.Transform
            get_Overhead() cil managed
    {
      .maxstack  8
      IL_0000:  ldnull
      IL_0001:  throw
    } // end of method AttachmentPointSet::get_Overhead
    .method public hidebysig instance void
            Hide() cil managed
    {
      .maxstack  8
      IL_0000:  ldnull
      IL_0001:  throw
    } // end of method AttachmentPointSet::Hide
    .method public hidebysig instance void
            Unhide() cil managed
    {
      .maxstack  8
      IL_0000:  ldnull
      IL_0001:  throw
    } // end of method AttachmentPointSet::Unhide
    .property instance callconv(8) class [UnityEngine.CoreModule]UnityEngine.Transform
            Head()
    {
      .get instance class [UnityEngine.CoreModule]UnityEngine.Transform Assets.States.Objects.Unit/AttachmentPointSet::get_Head()
    } // end of property AttachmentPointSet::Head
    .property instance callconv(8) class [UnityEngine.CoreModule]UnityEngine.Transform
            Origin()
    {
      .get instance class [UnityEngine.CoreModule]UnityEngine.Transform Assets.States.Objects.Unit/AttachmentPointSet::get_Origin()
    } // end of property AttachmentPointSet::Origin
    .property instance callconv(8) class [UnityEngine.CoreModule]UnityEngine.Transform
            Overhead()
    {
      .get instance class [UnityEngine.CoreModule]UnityEngine.Transform Assets.States.Objects.Unit/AttachmentPointSet::get_Overhead()
    } // end of property AttachmentPointSet::Overhead
  } // end of class AttachmentPointSet
  .field public initonly class [UnityEngine.CoreModule]UnityEngine.GameObject Container
  .field public initonly class Assets.States.Objects.Unit/AttachmentPointSet AttachmentPoints
  .method public hidebysig specialname instance class [UnityEngine.CoreModule]UnityEngine.GameObject
          get_Model() cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Unit::get_Model
  .method public hidebysig specialname instance class [UnityEngine.CoreModule]UnityEngine.Renderer[]
          get_SkinnedMeshRenderers() cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Unit::get_SkinnedMeshRenderers
  .method public hidebysig specialname instance class [UnityEngine.CoreModule]UnityEngine.MeshRenderer[]
          get_MeshRenderers() cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Unit::get_MeshRenderers
  .property instance callconv(8) class [UnityEngine.CoreModule]UnityEngine.GameObject
          Model()
  {
    .get instance class [UnityEngine.CoreModule]UnityEngine.GameObject Assets.States.Objects.Unit::get_Model()
  } // end of property Unit::Model
  .property instance callconv(8) class [UnityEngine.CoreModule]UnityEngine.Renderer[]
          SkinnedMeshRenderers()
  {
    .get instance class [UnityEngine.CoreModule]UnityEngine.Renderer[] Assets.States.Objects.Unit::get_SkinnedMeshRenderers()
  } // end of property Unit::SkinnedMeshRenderers
  .property instance callconv(8) class [UnityEngine.CoreModule]UnityEngine.MeshRenderer[]
          MeshRenderers()
  {
    .get instance class [UnityEngine.CoreModule]UnityEngine.MeshRenderer[] Assets.States.Objects.Unit::get_MeshRenderers()
  } // end of property Unit::MeshRenderers
} // end of class Assets.States.Objects.Unit
.class public auto ansi beforefieldinit Assets.States.Components.DebugFrame
       extends [mscorlib]System.Object
{
  .method public hidebysig instance void
          SetText(string text) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method DebugFrame::SetText
  .method public hidebysig instance void
          SetActive(bool enabled) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method DebugFrame::SetActive
  .method public hidebysig instance bool
          IsActive() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method DebugFrame::IsActive
} // end of class Assets.States.Components.DebugFrame
.class public auto ansi beforefieldinit Assets.States.Components.EmoteIconHandler
       extends [UnityEngine.CoreModule]UnityEngine.MonoBehaviour
{
  .field public uint16 player
  .field public static initonly class [mscorlib]System.Collections.Generic.List`1<class Assets.States.Components.EmoteIconHandler> Active
  .method public hidebysig specialname instance class [UnityEngine.CoreModule]UnityEngine.Renderer
          get_Renderer() cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method EmoteIconHandler::get_Renderer
  .property instance callconv(8) class [UnityEngine.CoreModule]UnityEngine.Renderer
          Renderer()
  {
    .get instance class [UnityEngine.CoreModule]UnityEngine.Renderer Assets.States.Components.EmoteIconHandler::get_Renderer()
  } // end of property EmoteIconHandler::Renderer
} // end of class Assets.States.Components.EmoteIconHandler
.class public auto ansi beforefieldinit Assets.States.Components.MercenaryIconHandler
       extends [UnityEngine.CoreModule]UnityEngine.MonoBehaviour
{
  .field public float32 degrees
} // end of class Assets.States.Components.MercenaryIconHandler
.class public abstract auto ansi sealed Assets.Features.Lobby.PostGameStats
       extends [mscorlib]System.Object
{
  .field public static class [Natives]aag.Natives.PostGameEndedEvent OnGameDecidedInGame
  .method public hidebysig specialname static
          bool  get_HasPostGameStats() cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method PostGameStats::get_HasPostGameStats
  .property callconv(8) bool HasPostGameStats()
  {
    .get bool Assets.Features.Lobby.PostGameStats::get_HasPostGameStats()
  } // end of property PostGameStats::HasPostGameStats
} // end of class Assets.Features.Lobby.PostGameStats
.class public abstract auto ansi sealed Assets.Features.Hud.CardEquips
       extends [mscorlib]System.Object
{
  .field public static class [System.Core]System.Collections.Generic.HashSet`1<int16> MonumentUnits
} // end of class Assets.Features.Hud.CardEquips
.class public abstract auto ansi sealed Assets.Features.Hud.HudActions
       extends [mscorlib]System.Object
{
  .class auto ansi nested public beforefieldinit HudActionProperties
         extends [mscorlib]System.Object
  {
    .method public hidebysig specialname
            instance string  get_header() cil managed
    {
      .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
               = {}
      .maxstack  8
      IL_0000:  ldnull
      IL_0001:  throw
    } // end of method HudActionProperties::get_header
    .method public hidebysig specialname
            instance void  set_header(string 'value') cil managed
    {
      .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
               = {}
      .maxstack  8
      IL_0000:  ldnull
      IL_0001:  throw
    } // end of method HudActionProperties::set_header
    .method public hidebysig specialname
            instance string  get_subheader() cil managed
    {
      .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
               = {}
      .maxstack  8
      IL_0000:  ldnull
      IL_0001:  throw
    } // end of method HudActionProperties::get_subheader
    .method public hidebysig specialname
            instance void  set_subheader(string 'value') cil managed
    {
      .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
               = {}
      .maxstack  8
      IL_0000:  ldnull
      IL_0001:  throw
    } // end of method HudActionProperties::set_subheader
    .method public hidebysig specialname
            instance string  get_description() cil managed
    {
      .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
               = {}
      .maxstack  8
      IL_0000:  ldnull
      IL_0001:  throw
    } // end of method HudActionProperties::get_description
    .method public hidebysig specialname
            instance void  set_description(string 'value') cil managed
    {
      .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
               = {}
      .maxstack  8
      IL_0000:  ldnull
      IL_0001:  throw
    } // end of method HudActionProperties::set_description
    .method public hidebysig specialname
            instance string  get_longDescription() cil managed
    {
      .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
               = {}
      .maxstack  8
      IL_0000:  ldnull
      IL_0001:  throw
    } // end of method HudActionProperties::get_longDescription
    .method public hidebysig specialname
            instance void  set_longDescription(string 'value') cil managed
    {
      .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
               = {}
      .maxstack  8
      IL_0000:  ldnull
      IL_0001:  throw
    } // end of method HudActionProperties::set_longDescription
    .method public hidebysig static class Assets.Features.Hud.HudActions/HudActionProperties
            CreateFromUnit(int32 actionId,
                           int32 buttonPosition,
                           string unitType,
                           string headerPrefix,
                           int32 waveNumber,
                           int32 nextWaveNumber,
                           [opt] bool skipCacheOthers,
                           [opt] bool isUpgrade) cil managed
    {
      .param [7] = bool(false)
      .param [8] = bool(false)
      .maxstack  8
      IL_0000:  ldnull
      IL_0001:  throw
    } // end of method HudActionProperties::CreateFromUnit
    .property instance callconv(8) string
            header()
    {
      .get instance string Assets.Features.Hud.HudActions/HudActionProperties::get_header()
      .set instance void Assets.Features.Hud.HudActions/HudActionProperties::set_header(string)
    } // end of property HudActionProperties::header
    .property instance callconv(8) string
            subheader()
    {
      .get instance string Assets.Features.Hud.HudActions/HudActionProperties::get_subheader()
      .set instance void Assets.Features.Hud.HudActions/HudActionProperties::set_subheader(string)
    } // end of property HudActionProperties::subheader
    .property instance callconv(8) string
            description()
    {
      .get instance string Assets.Features.Hud.HudActions/HudActionProperties::get_description()
      .set instance void Assets.Features.Hud.HudActions/HudActionProperties::set_description(string)
    } // end of property HudActionProperties::description
    .property instance callconv(8) string
            longDescription()
    {
      .get instance string Assets.Features.Hud.HudActions/HudActionProperties::get_longDescription()
      .set instance void Assets.Features.Hud.HudActions/HudActionProperties::set_longDescription(string)
    } // end of property HudActionProperties::longDescription
  } // end of class HudActionProperties
  .field public static literal int32 DashboardSize = int32(0x00000006)
  .field public static literal int32 WindshieldSize = int32(0x00000018)
  .field public static literal int32 GloveboxSize = int32(0x00000002)
  .field public static literal int32 LeftboxSize = int32(0x00000003)
  .field public static literal int32 NumberOfActions = int32(0x00000023)
} // end of class Assets.Features.Hud.HudActions
.class public abstract auto ansi sealed Assets.Features.Hud.HudAutosend
       extends [mscorlib]System.Object
{
  .field public static valuetype [Natives]aag.Natives.SendDecision[] SendDecisionStatus
  .method public hidebysig static valuetype [Natives]aag.Natives.SendDecision
          GetPlayerSendDecision(uint16 player) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method HudAutosend::GetPlayerSendDecision
} // end of class Assets.Features.Hud.HudAutosend
.class public abstract auto ansi sealed Assets.Features.Hud.HudLoadingScreen
       extends [mscorlib]System.Object
{
  .field public static class [Natives]aag.Natives.Lib.ViewObjects.LoadingStickerProperties[] lastLoadingStickerProperties
} // end of class Assets.Features.Hud.HudLoadingScreen
.class public abstract auto ansi sealed Assets.Features.Hud.HudMatchHistory
       extends [mscorlib]System.Object
{
  .class auto ansi nested public beforefieldinit CompactMatchHistoryCombined
         extends [mscorlib]System.Object
  {
    .field public int32 wins
  } // end of class CompactMatchHistoryCombined
  .method public hidebysig static class [Natives]aag.Natives.Lib.Misc.MatchHistory
          GetCachedSummaryMatchHistory(string playFabId,
                                       class [mscorlib]System.Collections.Generic.IDictionary`2<string,string> userData) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method HudMatchHistory::GetCachedSummaryMatchHistory
} // end of class Assets.Features.Hud.HudMatchHistory
.class public abstract auto ansi sealed Assets.Features.Hud.HudModeVoting
       extends [mscorlib]System.Object
{
  .field public static int32 EnabledClassicSpecialMode
} // end of class Assets.Features.Hud.HudModeVoting
.class public abstract auto ansi sealed Assets.Features.Hud.HudMute
       extends [mscorlib]System.Object
{
  .method public hidebysig static bool  IsPlayerMuted(string playerName) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method HudMute::IsPlayerMuted
  .method public hidebysig static bool  IsPlayerPingMuted(string playerName) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method HudMute::IsPlayerPingMuted
} // end of class Assets.Features.Hud.HudMute
.class public abstract auto ansi sealed Assets.Features.Hud.HudPlayerStackrank
       extends [mscorlib]System.Object
{
  .method public hidebysig specialname static
          void  add_OnTriggerEmote(class Assets.EmoteEvent 'value') cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method HudPlayerStackrank::add_OnTriggerEmote
  .method public hidebysig specialname static
          void  remove_OnTriggerEmote(class Assets.EmoteEvent 'value') cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method HudPlayerStackrank::remove_OnTriggerEmote
  .event Assets.EmoteEvent OnTriggerEmote
  {
    .addon void Assets.Features.Hud.HudPlayerStackrank::add_OnTriggerEmote(class Assets.EmoteEvent)
    .removeon void Assets.Features.Hud.HudPlayerStackrank::remove_OnTriggerEmote(class Assets.EmoteEvent)
  } // end of event HudPlayerStackrank::OnTriggerEmote
} // end of class Assets.Features.Hud.HudPlayerStackrank
.class public abstract auto ansi sealed Assets.Features.Hud.HudVfx
       extends [mscorlib]System.Object
{
  .method public hidebysig static void  EnableFullScreenEffect(valuetype Assets.FullScreenEffectType fset,
                                                               bool enabled) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method HudVfx::EnableFullScreenEffect
} // end of class Assets.Features.Hud.HudVfx
.class public abstract auto ansi sealed Assets.Features.Hud.MouseCursor
       extends [mscorlib]System.Object
{
  .method public hidebysig static void  Set(string resourcePath,
                                            [opt] bool force) cil managed
  {
    .param [2] = bool(false)
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method MouseCursor::Set
  .method public hidebysig static void  RefreshCursorLock() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method MouseCursor::RefreshCursorLock
} // end of class Assets.Features.Hud.MouseCursor
.class public abstract auto ansi sealed Assets.Features.Hud.PingWheel
       extends [mscorlib]System.Object
{
  .class auto ansi nested public beforefieldinit EmoteItem
         extends [mscorlib]System.Object
  {
    .field public string image
    .field public string requiredItemType
    .field public bool enabled
    .field public bool 'on'
  } // end of class EmoteItem
  .field public static class [mscorlib]System.Collections.Generic.Dictionary`2<string,int32> GameCoachTypeToEmoteIndex
} // end of class Assets.Features.Hud.PingWheel
.class public abstract auto ansi sealed Assets.Features.Hud.Scoreboard
       extends [mscorlib]System.Object
{
  .class auto ansi nested public beforefieldinit ScoreboardGridData
         extends [mscorlib]System.Object
  {
    .field public string Image
    .field public int32 Amount
    .field public int16 UnitId
    .field public string UnitType
    .field public int64 PlacedAt
  } // end of class ScoreboardGridData
  .method public hidebysig static string
          GetName(uint16 player) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Scoreboard::GetName
  .method public hidebysig static class [mscorlib]System.Collections.Generic.Dictionary`2<valuetype [Natives]aag.Natives.Lib.Primitives.IntVector2,class Assets.Features.Hud.Scoreboard/ScoreboardGridData>
          GetGridData(uint16 player) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Scoreboard::GetGridData
  .method public hidebysig static class [mscorlib]System.Collections.Generic.Dictionary`2<int32,class Assets.Features.Hud.Scoreboard/ScoreboardGridData>
          GetBottomBoxData(uint16 player) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Scoreboard::GetBottomBoxData
} // end of class Assets.Features.Hud.Scoreboard
.class public abstract auto ansi sealed Assets.Features.Hud.WaveTimer
       extends [mscorlib]System.Object
{
  .field public static int64 endTick
  .method public hidebysig specialname static
          bool  get_IsActive() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method WaveTimer::get_IsActive
  .method public hidebysig specialname static
          bool  get_IsPaused() cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method WaveTimer::get_IsPaused
  .property callconv(8) bool IsActive()
  {
    .get bool Assets.Features.Hud.WaveTimer::get_IsActive()
  } // end of property WaveTimer::IsActive
  .property callconv(8) bool IsPaused()
  {
    .get bool Assets.Features.Hud.WaveTimer::get_IsPaused()
  } // end of property WaveTimer::IsPaused
} // end of class Assets.Features.Hud.WaveTimer
.class public abstract auto ansi sealed Assets.Features.Gameplay.AreaOfInterest
       extends [mscorlib]System.Object
{
  .method public hidebysig static valuetype [Natives]aag.Natives.Lib.Primitives.Rectangle
          GetAreaOfInterest() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method AreaOfInterest::GetAreaOfInterest
} // end of class Assets.Features.Gameplay.AreaOfInterest
.class public abstract auto ansi sealed Assets.Features.Gameplay.GameCamera
       extends [mscorlib]System.Object
{
  .field public static bool StreamKeepLocked
  .method public hidebysig specialname static
          bool  get_IsInverted() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method GameCamera::get_IsInverted
  .method public hidebysig specialname static
          valuetype [UnityEngine.CoreModule]UnityEngine.Vector3
          get_CameraPosition() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method GameCamera::get_CameraPosition
  .method public hidebysig specialname static
          class [UnityEngine.CoreModule]UnityEngine.Camera
          get_DebugMainCameraComponent() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method GameCamera::get_DebugMainCameraComponent
  .method public hidebysig static void  SetLockedCameraLayout(valuetype [UnityEngine.CoreModule]UnityEngine.Vector3 primaryPosition,
                                                              bool splitEnabled,
                                                              valuetype [UnityEngine.CoreModule]UnityEngine.Vector3 secondaryPosition,
                                                              bool secondaryOnLeft,
                                                              bool preservePrimaryFullScreen,
                                                              [opt] bool animateTransition,
                                                              [opt] bool cropPrimary) cil managed
  {
    .param [6] = bool(true)
    .param [7] = bool(false)
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method GameCamera::SetLockedCameraLayout
  .property callconv(8) bool IsInverted()
  {
    .get bool Assets.Features.Gameplay.GameCamera::get_IsInverted()
  } // end of property GameCamera::IsInverted
  .property callconv(8) valuetype [UnityEngine.CoreModule]UnityEngine.Vector3
          CameraPosition()
  {
    .get valuetype [UnityEngine.CoreModule]UnityEngine.Vector3 Assets.Features.Gameplay.GameCamera::get_CameraPosition()
  } // end of property GameCamera::CameraPosition
  .property callconv(8) class [UnityEngine.CoreModule]UnityEngine.Camera
          DebugMainCameraComponent()
  {
    .get class [UnityEngine.CoreModule]UnityEngine.Camera Assets.Features.Gameplay.GameCamera::get_DebugMainCameraComponent()
  } // end of property GameCamera::DebugMainCameraComponent
} // end of class Assets.Features.Gameplay.GameCamera
.class public abstract auto ansi sealed Assets.Features.Gameplay.LevelData
       extends [mscorlib]System.Object
{
  .method public hidebysig specialname static
          void  add_OnGameBegun(class [Natives]aag.Natives.BoolEvent 'value') cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method LevelData::add_OnGameBegun
  .method public hidebysig specialname static
          void  remove_OnGameBegun(class [Natives]aag.Natives.BoolEvent 'value') cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method LevelData::remove_OnGameBegun
  .method public hidebysig specialname static
          void  add_OnFloorplansDoneLoading(class [Natives]aag.Natives.SimpleEvent 'value') cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method LevelData::add_OnFloorplansDoneLoading
  .method public hidebysig specialname static
          void  remove_OnFloorplansDoneLoading(class [Natives]aag.Natives.SimpleEvent 'value') cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method LevelData::remove_OnFloorplansDoneLoading
  .event [Natives]aag.Natives.BoolEvent OnGameBegun
  {
    .addon void Assets.Features.Gameplay.LevelData::add_OnGameBegun(class [Natives]aag.Natives.BoolEvent)
    .removeon void Assets.Features.Gameplay.LevelData::remove_OnGameBegun(class [Natives]aag.Natives.BoolEvent)
  } // end of event LevelData::OnGameBegun
  .event [Natives]aag.Natives.SimpleEvent OnFloorplansDoneLoading
  {
    .addon void Assets.Features.Gameplay.LevelData::add_OnFloorplansDoneLoading(class [Natives]aag.Natives.SimpleEvent)
    .removeon void Assets.Features.Gameplay.LevelData::remove_OnFloorplansDoneLoading(class [Natives]aag.Natives.SimpleEvent)
  } // end of event LevelData::OnFloorplansDoneLoading
} // end of class Assets.Features.Gameplay.LevelData
.class public abstract auto ansi sealed Assets.Features.Gameplay.Researches
       extends [mscorlib]System.Object
{
  .class auto ansi nested public beforefieldinit KingUpgradeStacks
         extends [mscorlib]System.Object
  {
    .field public int32 attack
    .field public int32 regen
    .field public int32 spell
  } // end of class KingUpgradeStacks
  .method public hidebysig specialname static
          class Assets.Features.Gameplay.Researches/KingUpgradeStacks
          get_LastLeftKingStacks() cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Researches::get_LastLeftKingStacks
  .method public hidebysig specialname static
          class Assets.Features.Gameplay.Researches/KingUpgradeStacks
          get_LastRightKingStacks() cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Researches::get_LastRightKingStacks
  .property callconv(8) class Assets.Features.Gameplay.Researches/KingUpgradeStacks
          LastLeftKingStacks()
  {
    .get class Assets.Features.Gameplay.Researches/KingUpgradeStacks Assets.Features.Gameplay.Researches::get_LastLeftKingStacks()
  } // end of property Researches::LastLeftKingStacks
  .property callconv(8) class Assets.Features.Gameplay.Researches/KingUpgradeStacks
          LastRightKingStacks()
  {
    .get class Assets.Features.Gameplay.Researches/KingUpgradeStacks Assets.Features.Gameplay.Researches::get_LastRightKingStacks()
  } // end of property Researches::LastRightKingStacks
} // end of class Assets.Features.Gameplay.Researches
.class public abstract auto ansi sealed Assets.Features.Gameplay.SceneManagement
       extends [mscorlib]System.Object
{
  .field public static initonly class [UnityEngine.CoreModule]UnityEngine.GameObject Texts
  .field public static initonly class [UnityEngine.CoreModule]UnityEngine.GameObject Planes
  .field public static class [UnityEngine.CoreModule]UnityEngine.GameObject Doodads
} // end of class Assets.Features.Gameplay.SceneManagement
.class public abstract auto ansi sealed Assets.Features.Gameplay.UnitLifebars
       extends [mscorlib]System.Object
{
  .method public hidebysig static void  SetGameCameraRendering(bool enabled) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method UnitLifebars::SetGameCameraRendering
} // end of class Assets.Features.Gameplay.UnitLifebars
.class public abstract auto ansi sealed Assets.Features.Gameplay.UnitPurchasingQueues
       extends [mscorlib]System.Object
{
  .field public static class [mscorlib]System.Collections.Generic.Dictionary`2<string,int32>[] AlliedMercenaryQueueCounts
  .field public static class [mscorlib]System.Collections.Generic.Dictionary`2<string,int32>[] AlliedResearchQueueCounts
  .field public static class [mscorlib]System.Collections.Generic.Dictionary`2<string,int32>[] AlliedWorkerQueueCounts
} // end of class Assets.Features.Gameplay.UnitPurchasingQueues
.class public abstract auto ansi sealed Assets.Features.Dev.SyncInspector
       extends [mscorlib]System.Object
{
  .method public hidebysig specialname static
          bool  get_Enabled() cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method SyncInspector::get_Enabled
  .property callconv(8) bool Enabled()
  {
    .get bool Assets.Features.Dev.SyncInspector::get_Enabled()
  } // end of property SyncInspector::Enabled
} // end of class Assets.Features.Dev.SyncInspector
.class public abstract auto ansi sealed Assets.Features.Core.MapData
       extends [mscorlib]System.Object
{
  .method public hidebysig specialname static
          void  add_OnPostSceneLoaded(class [Natives]aag.Natives.SimpleEvent 'value') cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method MapData::add_OnPostSceneLoaded
  .method public hidebysig specialname static
          void  remove_OnPostSceneLoaded(class [Natives]aag.Natives.SimpleEvent 'value') cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method MapData::remove_OnPostSceneLoaded
  .event [Natives]aag.Natives.SimpleEvent OnPostSceneLoaded
  {
    .addon void Assets.Features.Core.MapData::add_OnPostSceneLoaded(class [Natives]aag.Natives.SimpleEvent)
    .removeon void Assets.Features.Core.MapData::remove_OnPostSceneLoaded(class [Natives]aag.Natives.SimpleEvent)
  } // end of event MapData::OnPostSceneLoaded
} // end of class Assets.Features.Core.MapData
.class public abstract auto ansi sealed Assets.Features.Core.Rendering
       extends [mscorlib]System.Object
{
  .method public hidebysig static class Assets.States.Objects.Unit
          CreatePreviewModel(string unitType,
                             valuetype [Natives]aag.Natives.Lib.Primitives.Point point,
                             bool isCodexPreview,
                             bool applyBuildEffects) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Rendering::CreatePreviewModel
  .method public hidebysig static void  DestroyModel(class Assets.States.Objects.Unit unitState) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Rendering::DestroyModel
  .method public hidebysig static void  DestroyInstancedMaterials(class [UnityEngine.CoreModule]UnityEngine.GameObject go) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Rendering::DestroyInstancedMaterials
  .method public hidebysig static void  ForceTriggerOnUnitUnhidden(int16 unit) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Rendering::ForceTriggerOnUnitUnhidden
} // end of class Assets.Features.Core.Rendering
.class public abstract auto ansi sealed beforefieldinit Assets.Api.CameraApi
       extends [mscorlib]System.Object
{
  .method public hidebysig static void  FocusCameraOnUnit(int16 unit,
                                                          bool forced) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method CameraApi::FocusCameraOnUnit
  .method public hidebysig static void  FocusCameraOnPoint(valuetype [Natives]aag.Natives.Lib.Primitives.Point point,
                                                           float32 height,
                                                           float32 duration) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method CameraApi::FocusCameraOnPoint
  .method public hidebysig static void  ResetCamera() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method CameraApi::ResetCamera
  .method public hidebysig static void  SetCameraPosition(valuetype [UnityEngine.CoreModule]UnityEngine.Vector3 position) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method CameraApi::SetCameraPosition
  .method public hidebysig static void  SetCameraRotation(valuetype [UnityEngine.CoreModule]UnityEngine.Quaternion rotation) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method CameraApi::SetCameraRotation
  .method public hidebysig static void  InvertCamera() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method CameraApi::InvertCamera
  .method public hidebysig static void  InvertCameraOff() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method CameraApi::InvertCameraOff
} // end of class Assets.Api.CameraApi
.class public abstract auto ansi sealed beforefieldinit Assets.Api.ClientApi
       extends [mscorlib]System.Object
{
  .method public hidebysig static uint16
          GetLocalPlayer() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method ClientApi::GetLocalPlayer
  .method public hidebysig static bool  IsSpectator() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method ClientApi::IsSpectator
  .method public hidebysig static void  QuitApplication() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method ClientApi::QuitApplication
  .method public hidebysig static void  UninspectAll() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method ClientApi::UninspectAll
  .method public hidebysig static bool  Is2v2Map() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method ClientApi::Is2v2Map
} // end of class Assets.Api.ClientApi
.class public abstract auto ansi sealed Assets.Api.ConfigApi
       extends [mscorlib]System.Object
{
  .field public static initonly bool EnableDirectConnection
  .field public static initonly bool EnableStreamControlApi
  .method public hidebysig specialname static
          int32  get_MaxZoom() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method ConfigApi::get_MaxZoom
  .method public hidebysig specialname static
          string  get_PlayFabId() cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method ConfigApi::get_PlayFabId
  .method public hidebysig specialname static
          void  set_PlayFabId(string 'value') cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method ConfigApi::set_PlayFabId
  .method public hidebysig specialname static
          bool  get_GoldRushEnabled() cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method ConfigApi::get_GoldRushEnabled
  .method public hidebysig specialname static
          void  set_GoldRushEnabled(bool 'value') cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method ConfigApi::set_GoldRushEnabled
  .method public hidebysig specialname static
          bool  get_GoldRushEnabledAnd4v4() cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method ConfigApi::get_GoldRushEnabledAnd4v4
  .method public hidebysig specialname static
          void  set_GoldRushEnabledAnd4v4(bool 'value') cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method ConfigApi::set_GoldRushEnabledAnd4v4
  .method public hidebysig specialname static
          class [Natives]aag.Natives.Lib.Misc.WeeklyChallengeBuild
          get_LastWeekWinner() cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method ConfigApi::get_LastWeekWinner
  .method public hidebysig specialname static
          void  set_LastWeekWinner(class [Natives]aag.Natives.Lib.Misc.WeeklyChallengeBuild 'value') cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method ConfigApi::set_LastWeekWinner
  .method public hidebysig specialname static
          string  get_GameCoach() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method ConfigApi::get_GameCoach
  .method public hidebysig specialname static
          void  set_GameCoach(string 'value') cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method ConfigApi::set_GameCoach
  .method public hidebysig specialname static
          class [mscorlib]System.Collections.Generic.List`1<int32>
          get_ExcludedMastermindVariants() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method ConfigApi::get_ExcludedMastermindVariants
  .method public hidebysig specialname static
          void  set_ExcludedMastermindVariants(class [mscorlib]System.Collections.Generic.List`1<int32> 'value') cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method ConfigApi::set_ExcludedMastermindVariants
  .method public hidebysig specialname static
          string  get_SavedUsername() cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method ConfigApi::get_SavedUsername
  .method public hidebysig specialname static
          void  set_SavedUsername(string 'value') cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method ConfigApi::set_SavedUsername
  .method public hidebysig specialname static
          string  get_GameId() cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method ConfigApi::get_GameId
  .method public hidebysig specialname static
          void  set_GameId(string 'value') cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method ConfigApi::set_GameId
  .method public hidebysig specialname static
          class [mscorlib]System.Collections.Generic.List`1<string>
          get_PartyMembers() cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method ConfigApi::get_PartyMembers
  .method public hidebysig specialname static
          void  set_PartyMembers(class [mscorlib]System.Collections.Generic.List`1<string> 'value') cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method ConfigApi::set_PartyMembers
  .method public hidebysig specialname static
          int64  get_PartyJoinTime() cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method ConfigApi::get_PartyJoinTime
  .method public hidebysig specialname static
          void  set_PartyJoinTime(int64 'value') cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method ConfigApi::set_PartyJoinTime
  .property callconv(8) int32 MaxZoom()
  {
    .get int32 Assets.Api.ConfigApi::get_MaxZoom()
  } // end of property ConfigApi::MaxZoom
  .property callconv(8) string PlayFabId()
  {
    .get string Assets.Api.ConfigApi::get_PlayFabId()
    .set void Assets.Api.ConfigApi::set_PlayFabId(string)
  } // end of property ConfigApi::PlayFabId
  .property callconv(8) bool GoldRushEnabled()
  {
    .get bool Assets.Api.ConfigApi::get_GoldRushEnabled()
    .set void Assets.Api.ConfigApi::set_GoldRushEnabled(bool)
  } // end of property ConfigApi::GoldRushEnabled
  .property callconv(8) bool GoldRushEnabledAnd4v4()
  {
    .get bool Assets.Api.ConfigApi::get_GoldRushEnabledAnd4v4()
    .set void Assets.Api.ConfigApi::set_GoldRushEnabledAnd4v4(bool)
  } // end of property ConfigApi::GoldRushEnabledAnd4v4
  .property callconv(8) class [Natives]aag.Natives.Lib.Misc.WeeklyChallengeBuild
          LastWeekWinner()
  {
    .get class [Natives]aag.Natives.Lib.Misc.WeeklyChallengeBuild Assets.Api.ConfigApi::get_LastWeekWinner()
    .set void Assets.Api.ConfigApi::set_LastWeekWinner(class [Natives]aag.Natives.Lib.Misc.WeeklyChallengeBuild)
  } // end of property ConfigApi::LastWeekWinner
  .property callconv(8) string GameCoach()
  {
    .get string Assets.Api.ConfigApi::get_GameCoach()
    .set void Assets.Api.ConfigApi::set_GameCoach(string)
  } // end of property ConfigApi::GameCoach
  .property callconv(8) class [mscorlib]System.Collections.Generic.List`1<int32>
          ExcludedMastermindVariants()
  {
    .get class [mscorlib]System.Collections.Generic.List`1<int32> Assets.Api.ConfigApi::get_ExcludedMastermindVariants()
    .set void Assets.Api.ConfigApi::set_ExcludedMastermindVariants(class [mscorlib]System.Collections.Generic.List`1<int32>)
  } // end of property ConfigApi::ExcludedMastermindVariants
  .property callconv(8) string SavedUsername()
  {
    .get string Assets.Api.ConfigApi::get_SavedUsername()
    .set void Assets.Api.ConfigApi::set_SavedUsername(string)
  } // end of property ConfigApi::SavedUsername
  .property callconv(8) string GameId()
  {
    .get string Assets.Api.ConfigApi::get_GameId()
    .set void Assets.Api.ConfigApi::set_GameId(string)
  } // end of property ConfigApi::GameId
  .property callconv(8) class [mscorlib]System.Collections.Generic.List`1<string>
          PartyMembers()
  {
    .get class [mscorlib]System.Collections.Generic.List`1<string> Assets.Api.ConfigApi::get_PartyMembers()
    .set void Assets.Api.ConfigApi::set_PartyMembers(class [mscorlib]System.Collections.Generic.List`1<string>)
  } // end of property ConfigApi::PartyMembers
  .property callconv(8) int64 PartyJoinTime()
  {
    .get int64 Assets.Api.ConfigApi::get_PartyJoinTime()
    .set void Assets.Api.ConfigApi::set_PartyJoinTime(int64)
  } // end of property ConfigApi::PartyJoinTime
} // end of class Assets.Api.ConfigApi
.class public abstract auto ansi sealed Assets.Api.EnvironmentApi
       extends [mscorlib]System.Object
{
  .method public hidebysig specialname static
          void  add_OnSetLightingTheme(class [Natives]aag.Natives.TextEvent 'value') cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method EnvironmentApi::add_OnSetLightingTheme
  .method public hidebysig specialname static
          void  remove_OnSetLightingTheme(class [Natives]aag.Natives.TextEvent 'value') cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method EnvironmentApi::remove_OnSetLightingTheme
  .method public hidebysig specialname static
          void  add_OnEnableGridOverlay(class [Natives]aag.Natives.BoolEvent 'value') cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method EnvironmentApi::add_OnEnableGridOverlay
  .method public hidebysig specialname static
          void  remove_OnEnableGridOverlay(class [Natives]aag.Natives.BoolEvent 'value') cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method EnvironmentApi::remove_OnEnableGridOverlay
  .method public hidebysig static void  EnableGridOverlay(bool enabled) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method EnvironmentApi::EnableGridOverlay
  .method public hidebysig static valuetype [UnityEngine.CoreModule]UnityEngine.Vector3
          GetRenderPosition(valuetype [Natives]aag.Natives.Lib.Primitives.Point point) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method EnvironmentApi::GetRenderPosition
  .method public hidebysig static valuetype [UnityEngine.CoreModule]UnityEngine.Vector3
          GetTerrainPosition(valuetype [Natives]aag.Natives.Lib.Primitives.Point point) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method EnvironmentApi::GetTerrainPosition
  .method public hidebysig static void  SetLightingTheme(string theme) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method EnvironmentApi::SetLightingTheme
  .event [Natives]aag.Natives.TextEvent OnSetLightingTheme
  {
    .addon void Assets.Api.EnvironmentApi::add_OnSetLightingTheme(class [Natives]aag.Natives.TextEvent)
    .removeon void Assets.Api.EnvironmentApi::remove_OnSetLightingTheme(class [Natives]aag.Natives.TextEvent)
  } // end of event EnvironmentApi::OnSetLightingTheme
  .event [Natives]aag.Natives.BoolEvent OnEnableGridOverlay
  {
    .addon void Assets.Api.EnvironmentApi::add_OnEnableGridOverlay(class [Natives]aag.Natives.BoolEvent)
    .removeon void Assets.Api.EnvironmentApi::remove_OnEnableGridOverlay(class [Natives]aag.Natives.BoolEvent)
  } // end of event EnvironmentApi::OnEnableGridOverlay
} // end of class Assets.Api.EnvironmentApi
.class public abstract auto ansi sealed Assets.Api.HudApi
       extends [mscorlib]System.Object
{
  .method public hidebysig specialname static
          string  get_CurrentView() cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method HudApi::get_CurrentView
  .method public hidebysig specialname static
          string  get_CurrentPopup() cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method HudApi::get_CurrentPopup
  .method public hidebysig specialname static
          int32  get_WestEnemiesRemaining() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method HudApi::get_WestEnemiesRemaining
  .method public hidebysig specialname static
          int32  get_EastEnemiesRemaining() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method HudApi::get_EastEnemiesRemaining
  .method public hidebysig specialname static
          void  add_OnSetWaveNumber(class [Natives]aag.Natives.IntEvent 'value') cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method HudApi::add_OnSetWaveNumber
  .method public hidebysig specialname static
          void  remove_OnSetWaveNumber(class [Natives]aag.Natives.IntEvent 'value') cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method HudApi::remove_OnSetWaveNumber
  .method public hidebysig specialname static
          void  add_OnSetWaveTimerEndTick(class [Natives]aag.Natives.SetWaveTimerTickEvent 'value') cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method HudApi::add_OnSetWaveTimerEndTick
  .method public hidebysig specialname static
          void  remove_OnSetWaveTimerEndTick(class [Natives]aag.Natives.SetWaveTimerTickEvent 'value') cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method HudApi::remove_OnSetWaveTimerEndTick
  .method public hidebysig specialname static
          void  add_OnSetHudTheme(class [Natives]aag.Natives.TextEvent 'value') cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method HudApi::add_OnSetHudTheme
  .method public hidebysig specialname static
          void  remove_OnSetHudTheme(class [Natives]aag.Natives.TextEvent 'value') cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method HudApi::remove_OnSetHudTheme
  .method public hidebysig specialname static
          void  add_OnPostSetHudTheme(class [Natives]aag.Natives.TextEvent 'value') cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method HudApi::add_OnPostSetHudTheme
  .method public hidebysig specialname static
          void  remove_OnPostSetHudTheme(class [Natives]aag.Natives.TextEvent 'value') cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method HudApi::remove_OnPostSetHudTheme
  .method public hidebysig specialname static
          void  add_OnRefreshSpectatorLeaks(class [Natives]aag.Natives.SimpleEvent 'value') cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method HudApi::add_OnRefreshSpectatorLeaks
  .method public hidebysig specialname static
          void  remove_OnRefreshSpectatorLeaks(class [Natives]aag.Natives.SimpleEvent 'value') cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method HudApi::remove_OnRefreshSpectatorLeaks
  .method public hidebysig specialname static
          void  add_OnDisplayGameText(class Assets.GameTextMessageEvent 'value') cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method HudApi::add_OnDisplayGameText
  .method public hidebysig specialname static
          void  remove_OnDisplayGameText(class Assets.GameTextMessageEvent 'value') cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method HudApi::remove_OnDisplayGameText
  .method public hidebysig static void  SetWaveNumber(int32 n) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method HudApi::SetWaveNumber
  .method public hidebysig static int32  GetWaveNumber() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method HudApi::GetWaveNumber
  .method public hidebysig static int32  GetNextWaveNumber() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method HudApi::GetNextWaveNumber
  .method public hidebysig static void  SendThrottledPingMessage(string message,
                                                                 valuetype [Natives]aag.Natives.ChatMessageType chatMessageType) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method HudApi::SendThrottledPingMessage
  .method public hidebysig static void  SendInGameChatMessage(string message) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method HudApi::SendInGameChatMessage
  .method public hidebysig static void  SetSavedHudSource(valuetype [Natives]aag.Natives.HudSection section,
                                                          int16 unit) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method HudApi::SetSavedHudSource
  .method public hidebysig static void  RefreshHudSource(valuetype [Natives]aag.Natives.HudSection section) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method HudApi::RefreshHudSource
  .method public hidebysig static int16  GetHudSourceUnit(valuetype [Natives]aag.Natives.HudSection section) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method HudApi::GetHudSourceUnit
  .method public hidebysig static int16  GetSavedHudSourceUnit(valuetype [Natives]aag.Natives.HudSection section) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method HudApi::GetSavedHudSourceUnit
  .method public hidebysig static int16  GetHudShortcutUnit(valuetype [Natives]aag.Natives.HudShortcut section) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method HudApi::GetHudShortcutUnit
  .method public hidebysig static bool  TryHireUnit(int16 unit,
                                                    string unitType) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method HudApi::TryHireUnit
  .method public hidebysig static bool  TryTrainUnit(int16 unit,
                                                     string unitType) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method HudApi::TryTrainUnit
  .method public hidebysig static bool  TryLearnResearch(string researchType,
                                                         int32 level) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method HudApi::TryLearnResearch
  .method public hidebysig static void  WriteGameChatOutput(string output) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method HudApi::WriteGameChatOutput
  .method public hidebysig static void  WriteChatOutput(string output) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method HudApi::WriteChatOutput
  .method public hidebysig static void  SetScoreboardGridIcon(uint16 player,
                                                              int32 x,
                                                              int32 y,
                                                              string icon) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method HudApi::SetScoreboardGridIcon
  .method public hidebysig static void  SetScoreboardGridUnitId(uint16 player,
                                                                int32 x,
                                                                int32 y,
                                                                int16 unitId,
                                                                string unitType) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method HudApi::SetScoreboardGridUnitId
  .method public hidebysig static void  LoadView(string view) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method HudApi::LoadView
  .method public hidebysig static void  LoadUnclickablePopup(string header,
                                                             string description) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method HudApi::LoadUnclickablePopup
  .method public hidebysig static void  TriggerHudEvent(string eventName,
                                                        string arg) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method HudApi::TriggerHudEvent
  .method public hidebysig static void  TriggerHudEvent(string eventName,
                                                        bool arg) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method HudApi::TriggerHudEvent
  .method public hidebysig static void  ForceRefreshFullUnitTooltipCache() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method HudApi::ForceRefreshFullUnitTooltipCache
  .method public hidebysig static void  ForceRefreshSpecificUnitTooltipCache(string unitType,
                                                                             [opt] bool alsoClearActions) cil managed
  {
    .param [2] = bool(false)
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method HudApi::ForceRefreshSpecificUnitTooltipCache
  .event [Natives]aag.Natives.IntEvent OnSetWaveNumber
  {
    .addon void Assets.Api.HudApi::add_OnSetWaveNumber(class [Natives]aag.Natives.IntEvent)
    .removeon void Assets.Api.HudApi::remove_OnSetWaveNumber(class [Natives]aag.Natives.IntEvent)
  } // end of event HudApi::OnSetWaveNumber
  .event [Natives]aag.Natives.SetWaveTimerTickEvent OnSetWaveTimerEndTick
  {
    .addon void Assets.Api.HudApi::add_OnSetWaveTimerEndTick(class [Natives]aag.Natives.SetWaveTimerTickEvent)
    .removeon void Assets.Api.HudApi::remove_OnSetWaveTimerEndTick(class [Natives]aag.Natives.SetWaveTimerTickEvent)
  } // end of event HudApi::OnSetWaveTimerEndTick
  .event [Natives]aag.Natives.TextEvent OnSetHudTheme
  {
    .addon void Assets.Api.HudApi::add_OnSetHudTheme(class [Natives]aag.Natives.TextEvent)
    .removeon void Assets.Api.HudApi::remove_OnSetHudTheme(class [Natives]aag.Natives.TextEvent)
  } // end of event HudApi::OnSetHudTheme
  .event [Natives]aag.Natives.TextEvent OnPostSetHudTheme
  {
    .addon void Assets.Api.HudApi::add_OnPostSetHudTheme(class [Natives]aag.Natives.TextEvent)
    .removeon void Assets.Api.HudApi::remove_OnPostSetHudTheme(class [Natives]aag.Natives.TextEvent)
  } // end of event HudApi::OnPostSetHudTheme
  .event [Natives]aag.Natives.SimpleEvent OnRefreshSpectatorLeaks
  {
    .addon void Assets.Api.HudApi::add_OnRefreshSpectatorLeaks(class [Natives]aag.Natives.SimpleEvent)
    .removeon void Assets.Api.HudApi::remove_OnRefreshSpectatorLeaks(class [Natives]aag.Natives.SimpleEvent)
  } // end of event HudApi::OnRefreshSpectatorLeaks
  .event Assets.GameTextMessageEvent OnDisplayGameText
  {
    .addon void Assets.Api.HudApi::add_OnDisplayGameText(class Assets.GameTextMessageEvent)
    .removeon void Assets.Api.HudApi::remove_OnDisplayGameText(class Assets.GameTextMessageEvent)
  } // end of event HudApi::OnDisplayGameText
  .property callconv(8) string CurrentView()
  {
    .get string Assets.Api.HudApi::get_CurrentView()
  } // end of property HudApi::CurrentView
  .property callconv(8) string CurrentPopup()
  {
    .get string Assets.Api.HudApi::get_CurrentPopup()
  } // end of property HudApi::CurrentPopup
  .property callconv(8) int32 WestEnemiesRemaining()
  {
    .get int32 Assets.Api.HudApi::get_WestEnemiesRemaining()
  } // end of property HudApi::WestEnemiesRemaining
  .property callconv(8) int32 EastEnemiesRemaining()
  {
    .get int32 Assets.Api.HudApi::get_EastEnemiesRemaining()
  } // end of property HudApi::EastEnemiesRemaining
} // end of class Assets.Api.HudApi
.class public abstract auto ansi sealed Assets.Api.InputApi
       extends [mscorlib]System.Object
{
  .method public hidebysig static void  BindHardcodedKey(valuetype [UnityEngine.CoreModule]UnityEngine.KeyCode k,
                                                         valuetype Assets.InputPressedType s,
                                                         valuetype Assets.InputType 'type',
                                                         class [mscorlib]System.Action response) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method InputApi::BindHardcodedKey
} // end of class Assets.Api.InputApi
.class public abstract auto ansi sealed Assets.Api.LobbyApi
       extends [mscorlib]System.Object
{
  .method public hidebysig specialname static
          class [Natives]aag.Natives.Lib.Matchmaking.Common.Match
          get_MatchInfo() cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method LobbyApi::get_MatchInfo
  .method public hidebysig specialname static
          void  set_MatchInfo(class [Natives]aag.Natives.Lib.Matchmaking.Common.Match 'value') cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method LobbyApi::set_MatchInfo
  .method public hidebysig specialname static
          string  get_MissionId() cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method LobbyApi::get_MissionId
  .method public hidebysig specialname static
          void  set_MissionId(string 'value') cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method LobbyApi::set_MissionId
  .method public hidebysig specialname static
          class [Natives]aag.Natives.Lib.ViewObjects.CustomGameSettingsProperties
          get_CustomGameSettings() cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method LobbyApi::get_CustomGameSettings
  .method public hidebysig specialname static
          void  set_CustomGameSettings(class [Natives]aag.Natives.Lib.ViewObjects.CustomGameSettingsProperties 'value') cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method LobbyApi::set_CustomGameSettings
  .property callconv(8) class [Natives]aag.Natives.Lib.Matchmaking.Common.Match
          MatchInfo()
  {
    .get class [Natives]aag.Natives.Lib.Matchmaking.Common.Match Assets.Api.LobbyApi::get_MatchInfo()
    .set void Assets.Api.LobbyApi::set_MatchInfo(class [Natives]aag.Natives.Lib.Matchmaking.Common.Match)
  } // end of property LobbyApi::MatchInfo
  .property callconv(8) string MissionId()
  {
    .get string Assets.Api.LobbyApi::get_MissionId()
    .set void Assets.Api.LobbyApi::set_MissionId(string)
  } // end of property LobbyApi::MissionId
  .property callconv(8) class [Natives]aag.Natives.Lib.ViewObjects.CustomGameSettingsProperties
          CustomGameSettings()
  {
    .get class [Natives]aag.Natives.Lib.ViewObjects.CustomGameSettingsProperties Assets.Api.LobbyApi::get_CustomGameSettings()
    .set void Assets.Api.LobbyApi::set_CustomGameSettings(class [Natives]aag.Natives.Lib.ViewObjects.CustomGameSettingsProperties)
  } // end of property LobbyApi::CustomGameSettings
} // end of class Assets.Api.LobbyApi
.class public abstract auto ansi sealed Assets.Api.NetworkApi
       extends [mscorlib]System.Object
{
  .method public hidebysig static void  SendMessage(class [Natives]aag.Natives.Lib.Networking.Common.GenericMessage m) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method NetworkApi::SendMessage
} // end of class Assets.Api.NetworkApi
.class public abstract auto ansi sealed Assets.Api.PlayFabApi
       extends [mscorlib]System.Object
{
  .field public static initonly class [mscorlib]System.Collections.Generic.Dictionary`2<string,int32> TotalXpCache
  .field public static initonly class [Natives]aag.Natives.Lib.Collections.UserDataCache`1<string> StringCache
  .field public static initonly class [Natives]aag.Natives.Lib.Collections.UserDataCache`1<class [Natives]aag.Natives.Lib.Misc.PlayerEmailEncodedInfo> EmailCache
  .field public static initonly class [Natives]aag.Natives.Lib.Collections.UserDataCache`1<int32> IntCache
  .field public static initonly class [Natives]aag.Natives.Lib.Collections.UserDataCache`1<class [Natives]aag.Natives.Lib.Misc.XpTable> XpTableCache
  .field public static initonly class [Natives]aag.Natives.Lib.Collections.UserDataCache`1<class [mscorlib]System.Collections.Generic.Dictionary`2<string,int32>> UserStatsCache
  .field public static initonly class [Natives]aag.Natives.Lib.Collections.UserDataCache`1<class [mscorlib]System.Collections.Generic.Dictionary`2<string,int32>> UserRanksCache
} // end of class Assets.Api.PlayFabApi
.class public abstract auto ansi sealed Assets.Api.SfxApi
       extends [mscorlib]System.Object
{
  .method public hidebysig static void  PlaySoundFromUnit(string sfxPath,
                                                          int16 unit) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method SfxApi::PlaySoundFromUnit
  .method public hidebysig static void  PlayUnitWhatSound(int16 unit) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method SfxApi::PlayUnitWhatSound
  .method public hidebysig static void  PlaySoundAtPoint(string sfxPath,
                                                         valuetype [Natives]aag.Natives.Lib.Primitives.Point point,
                                                         int16 sourceUnit) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method SfxApi::PlaySoundAtPoint
  .method public hidebysig static void  PlayGlobalSound(string sfxPath) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method SfxApi::PlayGlobalSound
  .method public hidebysig static void  PlayUISound(string name) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method SfxApi::PlayUISound
  .method public hidebysig static void  PlayUISound(string name,
                                                    bool announcer) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method SfxApi::PlayUISound
  .method public hidebysig static void  PlayBackgroundMusic(class [UnityEngine.AudioModule]UnityEngine.AudioClip[] clips) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method SfxApi::PlayBackgroundMusic
  .method public hidebysig static void  StopBackgroundMusic() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method SfxApi::StopBackgroundMusic
} // end of class Assets.Api.SfxApi
.class public abstract auto ansi sealed Assets.Api.UnitApi
       extends [mscorlib]System.Object
{
  .method public hidebysig specialname static
          int32  get_HighestIndex() cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method UnitApi::get_HighestIndex
  .method public hidebysig specialname static
          void  set_HighestIndex(int32 'value') cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method UnitApi::set_HighestIndex
  .method public hidebysig static bool  TryBuildUnitAtPoint(int16 builder,
                                                            string unitType,
                                                            valuetype [Natives]aag.Natives.Lib.Primitives.Point point) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method UnitApi::TryBuildUnitAtPoint
  .property callconv(8) int32 HighestIndex()
  {
    .get int32 Assets.Api.UnitApi::get_HighestIndex()
    .set void Assets.Api.UnitApi::set_HighestIndex(int32)
  } // end of property UnitApi::HighestIndex
} // end of class Assets.Api.UnitApi
.class public abstract auto ansi sealed Assets.Api.VfxApi
       extends [mscorlib]System.Object
{
  .custom instance void [mscorlib]System.Runtime.CompilerServices.ExtensionAttribute::.ctor()
           = {}
  .method public hidebysig static void  UpdateAttribute(class [Unity.PopcornFX.Runtime]PopcornFX.PKFxEmitter fx,
                                                        string attributeName,
                                                        float32 'value') cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.ExtensionAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method VfxApi::UpdateAttribute
  .method public hidebysig static void  UpdateAttribute(class [Unity.PopcornFX.Runtime]PopcornFX.PKFxEmitter fx,
                                                        string attributeName,
                                                        valuetype [UnityEngine.CoreModule]UnityEngine.Color 'value') cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.ExtensionAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method VfxApi::UpdateAttribute
  .method public hidebysig static float32
          GetAttachmentPointScale(valuetype [Natives]aag.Natives.AttachmentPoint ap,
                                  float32 effectScale) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method VfxApi::GetAttachmentPointScale
} // end of class Assets.Api.VfxApi
