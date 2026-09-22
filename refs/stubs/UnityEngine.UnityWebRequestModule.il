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
.assembly UnityEngine.UnityWebRequestModule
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
.module UnityEngine.UnityWebRequestModule.dll
.imagebase 0x00400000
.file alignment 0x00000200
.stackreserve 0x00100000
.subsystem 0x0003       // WINDOWS_CUI
.corflags 0x00000001    //  ILONLY
.class public sequential ansi beforefieldinit UnityEngine.Networking.DownloadHandler
       extends [netstandard]System.Object
       implements [netstandard]System.IDisposable
{
} // end of class UnityEngine.Networking.DownloadHandler
.class public sequential ansi beforefieldinit UnityEngine.Networking.UnityWebRequestAsyncOperation
       extends [UnityEngine.CoreModule]UnityEngine.AsyncOperation
{
} // end of class UnityEngine.Networking.UnityWebRequestAsyncOperation
.class public sequential ansi beforefieldinit UnityEngine.Networking.UnityWebRequest
       extends [netstandard]System.Object
       implements [netstandard]System.IDisposable
{
  .class auto ansi sealed nested public Result
         extends [netstandard]System.Enum
  {
    .field public specialname rtspecialname int32 value__
    .field public static literal valuetype UnityEngine.Networking.UnityWebRequest/Result InProgress = int32(0x00000000)
    .field public static literal valuetype UnityEngine.Networking.UnityWebRequest/Result Success = int32(0x00000001)
    .field public static literal valuetype UnityEngine.Networking.UnityWebRequest/Result ConnectionError = int32(0x00000002)
    .field public static literal valuetype UnityEngine.Networking.UnityWebRequest/Result ProtocolError = int32(0x00000003)
    .field public static literal valuetype UnityEngine.Networking.UnityWebRequest/Result DataProcessingError = int32(0x00000004)
  } // end of class Result
  .field public static literal string kHttpVerbGET = "GET"
  .field public static literal string kHttpVerbHEAD = "HEAD"
  .field public static literal string kHttpVerbPOST = "POST"
  .field public static literal string kHttpVerbPUT = "PUT"
  .field public static literal string kHttpVerbCREATE = "CREATE"
  .field public static literal string kHttpVerbDELETE = "DELETE"
  .method public hidebysig newslot virtual final
          instance void  Dispose() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method UnityWebRequest::Dispose
  .method public hidebysig instance class UnityEngine.Networking.UnityWebRequestAsyncOperation
          SendWebRequest() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method UnityWebRequest::SendWebRequest
  .method public hidebysig specialname instance string
          get_error() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method UnityWebRequest::get_error
  .method public hidebysig specialname instance bool
          get_isDone() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method UnityWebRequest::get_isDone
  .method public hidebysig specialname instance valuetype UnityEngine.Networking.UnityWebRequest/Result
          get_result() cil managed internalcall
  {
  } // end of method UnityWebRequest::get_result
  .property instance callconv(8) string 'error'()
  {
    .get instance string UnityEngine.Networking.UnityWebRequest::get_error()
  } // end of property UnityWebRequest::'error'
  .property instance callconv(8) bool isDone()
  {
    .get instance bool UnityEngine.Networking.UnityWebRequest::get_isDone()
  } // end of property UnityWebRequest::isDone
  .property instance callconv(8) valuetype UnityEngine.Networking.UnityWebRequest/Result
          result()
  {
    .get instance valuetype UnityEngine.Networking.UnityWebRequest/Result UnityEngine.Networking.UnityWebRequest::get_result()
  } // end of property UnityWebRequest::result
} // end of class UnityEngine.Networking.UnityWebRequest
