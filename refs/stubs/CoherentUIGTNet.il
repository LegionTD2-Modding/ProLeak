.module extern CoherentUIGT_Native
.module extern libc
.assembly extern mscorlib
{
  .publickeytoken = (B7 7A 5C 56 19 34 E0 89 )                         // .z\V.4..
  .ver 2:0:0:0
}
.assembly extern System.Core
{
  .publickeytoken = (B7 7A 5C 56 19 34 E0 89 )                         // .z\V.4..
  .ver 3:5:0:0
}
.assembly CoherentUIGTNet
{
  .custom instance void [System.Core]System.Runtime.CompilerServices.ExtensionAttribute::.ctor()
           = {}
  .custom instance void [mscorlib]System.Runtime.CompilerServices.RuntimeCompatibilityAttribute::.ctor()
           = {property bool 'WrapNonExceptionThrows' = bool(true)}
  .custom instance void [mscorlib]System.Runtime.CompilerServices.ReferenceAssemblyAttribute::.ctor()
           = {}
  .publickey = (00 24 00 00 04 80 00 00 94 00 00 00 06 02 00 00   // .$..............
                00 24 00 00 52 53 41 31 00 04 00 00 01 00 01 00   // .$..RSA1........
                D7 37 BD 3B 9F A3 15 71 85 75 10 0C D5 DD 21 36   // .7.;...q.u....!6
                58 7B 96 90 2B 56 DE AC 19 66 E7 65 B1 45 B2 77   // X{..+V...f.e.E.w
                A5 73 04 85 74 55 42 54 8D 63 6F B3 C2 37 C3 81   // .s..tUBT.co..7..
                54 B9 66 C0 E7 F9 F7 B9 30 77 A8 11 8D 39 8B B7   // T.f.....0w...9..
                D3 57 D5 91 43 02 9D AE 3F EE 36 39 26 40 42 DA   // .W..C...?.69&@B.
                61 A3 36 ED 04 93 26 8C 42 FA C0 A2 DD 76 F4 A4   // a.6...&.B....v..
                5F A7 DA DC 52 E0 8E E0 1E 41 79 8A 46 35 3A B0   // _...R....Ay.F5:.
                F8 35 7F 06 8F 83 8D 94 E9 12 13 7A B3 F5 FC B6 ) // .5.........z....
  .hash algorithm 0x00008004
  .ver 1:18:0:5
}
.module CoherentUIGTNet.dll
.imagebase 0x00400000
.file alignment 0x00000200
.stackreserve 0x00100000
.subsystem 0x0003       // WINDOWS_CUI
.corflags 0x00000001    //  ILONLY
.class public abstract auto ansi sealed beforefieldinit Coherent.UIGT.ViewExtensions
       extends [mscorlib]System.Object
{
  .custom instance void [System.Core]System.Runtime.CompilerServices.ExtensionAttribute::.ctor()
           = {}
  .method public hidebysig static void  TriggerEvent<T1>(class Coherent.UIGT.View view,
                                                         string name,
                                                         !!T1 argument1) cil managed
  {
    .custom instance void [System.Core]System.Runtime.CompilerServices.ExtensionAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method ViewExtensions::TriggerEvent
  .method public hidebysig static void  TriggerEvent<T1,T2>(class Coherent.UIGT.View view,
                                                            string name,
                                                            !!T1 argument1,
                                                            !!T2 argument2) cil managed
  {
    .custom instance void [System.Core]System.Runtime.CompilerServices.ExtensionAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method ViewExtensions::TriggerEvent
} // end of class Coherent.UIGT.ViewExtensions
.class public auto ansi beforefieldinit Coherent.UIGT.View
       extends [mscorlib]System.Object
       implements [mscorlib]System.IDisposable
{
} // end of class Coherent.UIGT.View
