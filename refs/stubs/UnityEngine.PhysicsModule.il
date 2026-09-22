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
.class public auto ansi beforefieldinit UnityEngine.Physics
       extends [netstandard]System.Object
{
  .field public static literal int32 IgnoreRaycastLayer = int32(0x00000004)
  .field public static literal int32 DefaultRaycastLayers = int32(0xFFFFFFFB)
  .field public static literal int32 AllLayers = int32(0xFFFFFFFF)
  .field public static literal int32 kIgnoreRaycastLayer = int32(0x00000004)
  .custom instance void [netstandard]System.ObsoleteAttribute::.ctor(string,
                                                                     bool) = {string('Please use Physics.IgnoreRaycastLayer instead. (UnityUpgradable) -> IgnoreRaycastLayer')
                                                                              bool(true)}
  .field public static literal int32 kDefaultRaycastLayers = int32(0xFFFFFFFB)
  .custom instance void [netstandard]System.ObsoleteAttribute::.ctor(string,
                                                                     bool) = {string('Please use Physics.DefaultRaycastLayers instead. (UnityUpgradable) -> DefaultRaycastLayers')
                                                                              bool(true)}
  .field public static literal int32 kAllLayers = int32(0xFFFFFFFF)
  .custom instance void [netstandard]System.ObsoleteAttribute::.ctor(string,
                                                                     bool) = {string('Please use Physics.AllLayers instead. (UnityUpgradable) -> AllLayers')
                                                                              bool(true)}
  .method public hidebysig static bool  Raycast(valuetype [UnityEngine.CoreModule]UnityEngine.Ray ray,
                                                [out] valuetype UnityEngine.RaycastHit& hitInfo,
                                                float32 maxDistance) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Physics::Raycast
} // end of class UnityEngine.Physics
.class public sequential ansi sealed beforefieldinit UnityEngine.RaycastHit
       extends [netstandard]System.ValueType
{
  .pack 0
  .size 1
  .method public hidebysig specialname instance valuetype [UnityEngine.CoreModule]UnityEngine.Vector3
          get_point() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method RaycastHit::get_point
  .method public hidebysig specialname instance void
          set_point(valuetype [UnityEngine.CoreModule]UnityEngine.Vector3 'value') cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method RaycastHit::set_point
  .property instance callconv(8) valuetype [UnityEngine.CoreModule]UnityEngine.Vector3
          point()
  {
    .get instance valuetype [UnityEngine.CoreModule]UnityEngine.Vector3 UnityEngine.RaycastHit::get_point()
    .set instance void UnityEngine.RaycastHit::set_point(valuetype [UnityEngine.CoreModule]UnityEngine.Vector3)
  } // end of property RaycastHit::point
} // end of class UnityEngine.RaycastHit
.class public auto ansi beforefieldinit UnityEngine.Collider
       extends [UnityEngine.CoreModule]UnityEngine.Component
{
} // end of class UnityEngine.Collider
