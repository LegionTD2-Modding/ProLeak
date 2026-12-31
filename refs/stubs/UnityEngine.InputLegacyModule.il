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
.assembly UnityEngine.InputLegacyModule
{
  .custom instance void [netstandard]System.Runtime.CompilerServices.RuntimeCompatibilityAttribute::.ctor()
           = {property bool 'WrapNonExceptionThrows' = bool(true)}
  .custom instance void [netstandard]System.Runtime.CompilerServices.CompilationRelaxationsAttribute::.ctor(int32)
           = {int32(8)}
  .custom instance void [netstandard]System.Runtime.CompilerServices.ReferenceAssemblyAttribute::.ctor()
           = {}
  .hash algorithm 0x00008004
  .ver 0:0:0:0
}
.module UnityEngine.InputLegacyModule.dll
.imagebase 0x00400000
.file alignment 0x00000200
.stackreserve 0x00100000
.subsystem 0x0003       // WINDOWS_CUI
.corflags 0x00000001    //  ILONLY
.class public auto ansi beforefieldinit UnityEngine.Input
       extends [netstandard]System.Object
{
  .method public hidebysig static float32
          GetAxis(string axisName) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Input::GetAxis
  .method public hidebysig static bool  GetMouseButton(int32 button) cil managed internalcall
  {
  } // end of method Input::GetMouseButton
  .method public hidebysig static bool  GetMouseButtonDown(int32 button) cil managed internalcall
  {
  } // end of method Input::GetMouseButtonDown
  .method public hidebysig static bool  GetMouseButtonUp(int32 button) cil managed internalcall
  {
  } // end of method Input::GetMouseButtonUp
  .method public hidebysig static bool  GetKey(valuetype [UnityEngine.CoreModule]UnityEngine.KeyCode key) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Input::GetKey
  .method public hidebysig static bool  GetKeyUp(valuetype [UnityEngine.CoreModule]UnityEngine.KeyCode key) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Input::GetKeyUp
  .method public hidebysig static bool  GetKeyDown(valuetype [UnityEngine.CoreModule]UnityEngine.KeyCode key) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Input::GetKeyDown
  .method public hidebysig specialname static
          valuetype [UnityEngine.CoreModule]UnityEngine.Vector3
          get_mousePosition() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Input::get_mousePosition
  .method public hidebysig specialname static
          valuetype [UnityEngine.CoreModule]UnityEngine.Vector2
          get_mouseScrollDelta() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Input::get_mouseScrollDelta
  .property callconv(8) valuetype [UnityEngine.CoreModule]UnityEngine.Vector3
          mousePosition()
  {
    .get valuetype [UnityEngine.CoreModule]UnityEngine.Vector3 UnityEngine.Input::get_mousePosition()
  } // end of property Input::mousePosition
  .property callconv(8) valuetype [UnityEngine.CoreModule]UnityEngine.Vector2
          mouseScrollDelta()
  {
    .get valuetype [UnityEngine.CoreModule]UnityEngine.Vector2 UnityEngine.Input::get_mouseScrollDelta()
  } // end of property Input::mouseScrollDelta
} // end of class UnityEngine.Input
