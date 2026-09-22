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
.assembly UnityEngine.AssetBundleModule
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
.module UnityEngine.AssetBundleModule.dll
.imagebase 0x00400000
.file alignment 0x00000200
.stackreserve 0x00100000
.subsystem 0x0003       // WINDOWS_CUI
.corflags 0x00000001    //  ILONLY
.class public auto ansi beforefieldinit UnityEngine.AssetBundle
       extends [UnityEngine.CoreModule]UnityEngine.Object
{
  .method public hidebysig static class UnityEngine.AssetBundleCreateRequest
          LoadFromFileAsync(string path) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method AssetBundle::LoadFromFileAsync
  .method public hidebysig instance !!T  LoadAsset<([UnityEngine.CoreModule]UnityEngine.Object) T>(string name) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method AssetBundle::LoadAsset
  .method public hidebysig instance void
          Unload(bool unloadAllLoadedObjects) cil managed internalcall
  {
  } // end of method AssetBundle::Unload
  .method public hidebysig instance string[]
          GetAllAssetNames() cil managed internalcall
  {
  } // end of method AssetBundle::GetAllAssetNames
  .method public hidebysig instance string[]
          GetAllScenePaths() cil managed internalcall
  {
  } // end of method AssetBundle::GetAllScenePaths
} // end of class UnityEngine.AssetBundle
.class public sequential ansi beforefieldinit UnityEngine.AssetBundleCreateRequest
       extends [UnityEngine.CoreModule]UnityEngine.AsyncOperation
{
  .method public hidebysig specialname instance class UnityEngine.AssetBundle
          get_assetBundle() cil managed internalcall
  {
  } // end of method AssetBundleCreateRequest::get_assetBundle
  .property instance callconv(8) class UnityEngine.AssetBundle
          assetBundle()
  {
    .get instance class UnityEngine.AssetBundle UnityEngine.AssetBundleCreateRequest::get_assetBundle()
  } // end of property AssetBundleCreateRequest::assetBundle
} // end of class UnityEngine.AssetBundleCreateRequest
