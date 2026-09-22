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
.assembly UnityEngine.ImageConversionModule
{
  .custom instance void [netstandard]System.Runtime.CompilerServices.ExtensionAttribute::.ctor()
           = {}
  .custom instance void [netstandard]System.Runtime.CompilerServices.CompilationRelaxationsAttribute::.ctor(int32)
           = {int32(8)}
  .custom instance void [netstandard]System.Runtime.CompilerServices.RuntimeCompatibilityAttribute::.ctor()
           = {property bool 'WrapNonExceptionThrows' = bool(true)}
  .custom instance void [netstandard]System.Runtime.CompilerServices.ReferenceAssemblyAttribute::.ctor()
           = {}
  .hash algorithm 0x00008004
  .ver 0:0:0:0
}
.module UnityEngine.ImageConversionModule.dll
.imagebase 0x00400000
.file alignment 0x00000200
.stackreserve 0x00100000
.subsystem 0x0003       // WINDOWS_CUI
.corflags 0x00000001    //  ILONLY
.class public abstract auto ansi sealed beforefieldinit UnityEngine.ImageConversion
       extends [netstandard]System.Object
{
  .custom instance void [netstandard]System.Runtime.CompilerServices.ExtensionAttribute::.ctor()
           = {}
  .method public hidebysig static uint8[]
          EncodeToPNG(class [UnityEngine.CoreModule]UnityEngine.Texture2D tex) cil managed internalcall
  {
    .custom instance void [netstandard]System.Runtime.CompilerServices.ExtensionAttribute::.ctor()
             = {}
  } // end of method ImageConversion::EncodeToPNG
  .method public hidebysig static bool  LoadImage(class [UnityEngine.CoreModule]UnityEngine.Texture2D tex,
                                                  uint8[] data) cil managed
  {
    .custom instance void [netstandard]System.Runtime.CompilerServices.ExtensionAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method ImageConversion::LoadImage
} // end of class UnityEngine.ImageConversion
