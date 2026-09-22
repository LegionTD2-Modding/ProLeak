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
.assembly UnityEngine.TextRenderingModule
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
.module UnityEngine.TextRenderingModule.dll
.imagebase 0x00400000
.file alignment 0x00000200
.stackreserve 0x00100000
.subsystem 0x0003       // WINDOWS_CUI
.corflags 0x00000001    //  ILONLY
