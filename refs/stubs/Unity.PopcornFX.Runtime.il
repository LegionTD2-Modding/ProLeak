.module extern 'PK-UnityPlugin'
.assembly extern UnityEngine.CoreModule
{
  .ver 0:0:0:0
}
.assembly extern mscorlib
{
  .publickeytoken = (B7 7A 5C 56 19 34 E0 89 )                         // .z\V.4..
  .ver 4:0:0:0
}
.assembly extern UnityEngine.AudioModule
{
  .ver 0:0:0:0
}
.assembly extern System
{
  .publickeytoken = (B7 7A 5C 56 19 34 E0 89 )                         // .z\V.4..
  .ver 4:0:0:0
}
.assembly Unity.PopcornFX.Runtime
{
  .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilationRelaxationsAttribute::.ctor(int32)
           = {int32(8)}
  .custom instance void [mscorlib]System.Runtime.CompilerServices.RuntimeCompatibilityAttribute::.ctor()
           = {property bool 'WrapNonExceptionThrows' = bool(true)}
  .hash algorithm 0x00008004
  .ver 0:0:0:0
}
.module Unity.PopcornFX.Runtime.dll
.imagebase 0x00400000
.file alignment 0x00000200
.stackreserve 0x00100000
.subsystem 0x0003       // WINDOWS_CUI
.corflags 0x00000001    //  ILONLY
.class public auto ansi beforefieldinit PopcornFX.PKFxEmitter
       extends [UnityEngine.CoreModule]UnityEngine.MonoBehaviour
{
  .method public hidebysig static void  PreloadEffectFromAsset(class PopcornFX.PKFxEffectAsset fxAsset) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method PKFxEmitter::PreloadEffectFromAsset
  .method public hidebysig specialname instance bool
          get_Alive() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method PKFxEmitter::get_Alive
  .method public hidebysig specialname instance string
          get_EffectName() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method PKFxEmitter::get_EffectName
  .method public hidebysig specialname instance void
          set_EffectName(string 'value') cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method PKFxEmitter::set_EffectName
  .method public hidebysig instance void
          StartEffect() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method PKFxEmitter::StartEffect
  .method public hidebysig instance void
          TerminateEffect() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method PKFxEmitter::TerminateEffect
  .method public hidebysig instance void
          StopEffect() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method PKFxEmitter::StopEffect
  .method public hidebysig instance void
          KillEffect() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method PKFxEmitter::KillEffect
  .property instance callconv(8) bool Alive()
  {
    .get instance bool PopcornFX.PKFxEmitter::get_Alive()
  } // end of property PKFxEmitter::Alive
  .property instance callconv(8) string EffectName()
  {
    .get instance string PopcornFX.PKFxEmitter::get_EffectName()
    .set instance void PopcornFX.PKFxEmitter::set_EffectName(string)
  } // end of property PKFxEmitter::EffectName
} // end of class PopcornFX.PKFxEmitter
.class public auto ansi beforefieldinit PopcornFX.PKFxAsset
       extends [UnityEngine.CoreModule]UnityEngine.ScriptableObject
{
} // end of class PopcornFX.PKFxAsset
.class public auto ansi beforefieldinit PopcornFX.PKFxEffectAsset
       extends PopcornFX.PKFxAsset
{
} // end of class PopcornFX.PKFxEffectAsset
