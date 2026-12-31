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
.assembly UnityEngine.PhysicsModule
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
.module UnityEngine.PhysicsModule.dll
.imagebase 0x00400000
.file alignment 0x00000200
.stackreserve 0x00100000
.subsystem 0x0003       // WINDOWS_CUI
.corflags 0x00000001    //  ILONLY
.class public auto ansi beforefieldinit UnityEngine.Collider
       extends [UnityEngine.CoreModule]UnityEngine.Component
{
} // end of class UnityEngine.Collider
.class public auto ansi beforefieldinit UnityEngine.CapsuleCollider
       extends UnityEngine.Collider
{
  .method public hidebysig specialname instance float32
          get_radius() cil managed internalcall
  {
  } // end of method CapsuleCollider::get_radius
  .method public hidebysig specialname instance void
          set_radius(float32 'value') cil managed internalcall
  {
  } // end of method CapsuleCollider::set_radius
  .method public hidebysig specialname instance float32
          get_height() cil managed internalcall
  {
  } // end of method CapsuleCollider::get_height
  .method public hidebysig specialname instance void
          set_height(float32 'value') cil managed internalcall
  {
  } // end of method CapsuleCollider::set_height
  .property instance callconv(8) float32 radius()
  {
    .get instance float32 UnityEngine.CapsuleCollider::get_radius()
    .set instance void UnityEngine.CapsuleCollider::set_radius(float32)
  } // end of property CapsuleCollider::radius
  .property instance callconv(8) float32 height()
  {
    .get instance float32 UnityEngine.CapsuleCollider::get_height()
    .set instance void UnityEngine.CapsuleCollider::set_height(float32)
  } // end of property CapsuleCollider::height
} // end of class UnityEngine.CapsuleCollider
