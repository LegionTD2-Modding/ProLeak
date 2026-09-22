.assembly extern UnityEngine.UnityWebRequestModule
{
  .ver 0:0:0:0
}
.assembly extern UnityEngine.CoreModule
{
  .ver 0:0:0:0
}
.assembly extern netstandard
{
  .publickeytoken = (CC 7B 13 FF CD 2D DD 51 )                         // .{...-.Q
  .ver 2:1:0:0
}
.assembly extern UnityEngine.AudioModule
{
  .ver 0:0:0:0
}
.assembly extern UnityEngine.SharedInternalsModule
{
  .ver 0:0:0:0
}
.assembly UnityEngine.UnityWebRequestAudioModule
{
  .custom instance void [netstandard]System.Runtime.CompilerServices.CompilationRelaxationsAttribute::.ctor(int32)
           = {int32(8)}
  .custom instance void [netstandard]System.Runtime.CompilerServices.RuntimeCompatibilityAttribute::.ctor()
           = {property bool 'WrapNonExceptionThrows' = bool(true)}
  .hash algorithm 0x00008004
  .ver 0:0:0:0
}
.module UnityEngine.UnityWebRequestAudioModule.dll
.imagebase 0x00400000
.file alignment 0x00000200
.stackreserve 0x00100000
.subsystem 0x0003       // WINDOWS_CUI
.corflags 0x00000001    //  ILONLY
.class public sequential ansi sealed beforefieldinit UnityEngine.Networking.DownloadHandlerAudioClip
       extends [UnityEngine.UnityWebRequestModule]UnityEngine.Networking.DownloadHandler
{
  .method public hidebysig static class [UnityEngine.AudioModule]UnityEngine.AudioClip
          GetContent(class [UnityEngine.UnityWebRequestModule]UnityEngine.Networking.UnityWebRequest www) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method DownloadHandlerAudioClip::GetContent
} // end of class UnityEngine.Networking.DownloadHandlerAudioClip
.class public abstract auto ansi sealed beforefieldinit UnityEngine.Networking.UnityWebRequestMultimedia
       extends [netstandard]System.Object
{
  .method public hidebysig static class [UnityEngine.UnityWebRequestModule]UnityEngine.Networking.UnityWebRequest
          GetAudioClip(string uri,
                       valuetype [UnityEngine.CoreModule]UnityEngine.AudioType audioType) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method UnityWebRequestMultimedia::GetAudioClip
} // end of class UnityEngine.Networking.UnityWebRequestMultimedia
