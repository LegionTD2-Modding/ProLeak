.assembly extern netstandard
{
  .publickeytoken = (CC 7B 13 FF CD 2D DD 51 )                         // .{...-.Q
  .ver 2:1:0:0
}
.assembly extern UnityEngine.CoreModule
{
  .ver 0:0:0:0
}
.assembly extern UnityEngine.SharedInternalsModule
{
  .ver 0:0:0:0
}
.assembly UnityEngine.AudioModule
{
  .custom instance void [netstandard]System.Runtime.CompilerServices.RuntimeCompatibilityAttribute::.ctor()
           = {property bool 'WrapNonExceptionThrows' = bool(true)}
  .custom instance void [netstandard]System.Runtime.CompilerServices.CompilationRelaxationsAttribute::.ctor(int32)
           = {int32(8)}
  .custom instance void [netstandard]System.Runtime.CompilerServices.ExtensionAttribute::.ctor()
           = {}
  .custom instance void [netstandard]System.Runtime.CompilerServices.ReferenceAssemblyAttribute::.ctor()
           = {}
  .hash algorithm 0x00008004
  .ver 0:0:0:0
}
.module UnityEngine.AudioModule.dll
.imagebase 0x00400000
.file alignment 0x00000200
.stackreserve 0x00100000
.subsystem 0x0003       // WINDOWS_CUI
.corflags 0x00000001    //  ILONLY
.class public auto ansi sealed UnityEngine.AudioDataLoadState
       extends [netstandard]System.Enum
{
  .field public specialname rtspecialname int32 value__
  .field public static literal valuetype UnityEngine.AudioDataLoadState Unloaded = int32(0x00000000)
  .field public static literal valuetype UnityEngine.AudioDataLoadState Loading = int32(0x00000001)
  .field public static literal valuetype UnityEngine.AudioDataLoadState Loaded = int32(0x00000002)
  .field public static literal valuetype UnityEngine.AudioDataLoadState Failed = int32(0x00000003)
} // end of class UnityEngine.AudioDataLoadState
.class public auto ansi sealed beforefieldinit UnityEngine.AudioClip
       extends [UnityEngine.CoreModule]UnityEngine.Object
{
  .method public hidebysig instance bool
          LoadAudioData() cil managed internalcall
  {
  } // end of method AudioClip::LoadAudioData
  .method public hidebysig specialname instance valuetype UnityEngine.AudioDataLoadState
          get_loadState() cil managed internalcall
  {
  } // end of method AudioClip::get_loadState
  .property instance callconv(8) valuetype UnityEngine.AudioDataLoadState
          loadState()
  {
    .get instance valuetype UnityEngine.AudioDataLoadState UnityEngine.AudioClip::get_loadState()
  } // end of property AudioClip::loadState
} // end of class UnityEngine.AudioClip
.class public auto ansi beforefieldinit UnityEngine.AudioBehaviour
       extends [UnityEngine.CoreModule]UnityEngine.Behaviour
{
} // end of class UnityEngine.AudioBehaviour
.class public auto ansi sealed beforefieldinit UnityEngine.AudioListener
       extends UnityEngine.AudioBehaviour
{
  .method public hidebysig specialname static
          float32  get_volume() cil managed internalcall
  {
  } // end of method AudioListener::get_volume
  .method public hidebysig specialname static
          void  set_volume(float32 'value') cil managed internalcall
  {
  } // end of method AudioListener::set_volume
  .property callconv(8) float32 volume()
  {
    .get float32 UnityEngine.AudioListener::get_volume()
    .set void UnityEngine.AudioListener::set_volume(float32)
  } // end of property AudioListener::volume
} // end of class UnityEngine.AudioListener
.class public auto ansi sealed beforefieldinit UnityEngine.AudioSource
       extends UnityEngine.AudioBehaviour
{
  .method public hidebysig specialname instance float32
          get_volume() cil managed internalcall
  {
  } // end of method AudioSource::get_volume
  .method public hidebysig specialname instance void
          set_volume(float32 'value') cil managed internalcall
  {
  } // end of method AudioSource::set_volume
  .method public hidebysig specialname instance float32
          get_maxDistance() cil managed internalcall
  {
  } // end of method AudioSource::get_maxDistance
  .method public hidebysig specialname instance void
          set_maxDistance(float32 'value') cil managed internalcall
  {
  } // end of method AudioSource::set_maxDistance
  .property instance callconv(8) float32 volume()
  {
    .get instance float32 UnityEngine.AudioSource::get_volume()
    .set instance void UnityEngine.AudioSource::set_volume(float32)
  } // end of property AudioSource::volume
  .property instance callconv(8) float32 maxDistance()
  {
    .get instance float32 UnityEngine.AudioSource::get_maxDistance()
    .set instance void UnityEngine.AudioSource::set_maxDistance(float32)
  } // end of property AudioSource::maxDistance
} // end of class UnityEngine.AudioSource
