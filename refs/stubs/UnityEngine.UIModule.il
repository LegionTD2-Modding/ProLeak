.assembly extern UnityEngine.CoreModule
{
  .ver 0:0:0:0
}
.assembly extern netstandard
{
  .publickeytoken = (CC 7B 13 FF CD 2D DD 51 )                         // .{...-.Q
  .ver 2:1:0:0
}
.assembly extern UnityEngine.TextRenderingModule
{
  .ver 0:0:0:0
}
.assembly extern UnityEngine.SharedInternalsModule
{
  .ver 0:0:0:0
}
.assembly UnityEngine.UIModule
{
  .custom instance void [netstandard]System.Runtime.CompilerServices.RuntimeCompatibilityAttribute::.ctor()
           = {property bool 'WrapNonExceptionThrows' = bool(true)}
  .custom instance void [netstandard]System.Runtime.CompilerServices.CompilationRelaxationsAttribute::.ctor(int32)
           = {int32(8)}
  .hash algorithm 0x00008004
  .ver 0:0:0:0
}
.module UnityEngine.UIModule.dll
.imagebase 0x00400000
.file alignment 0x00000200
.stackreserve 0x00100000
.subsystem 0x0003       // WINDOWS_CUI
.corflags 0x00000001    //  ILONLY
.class interface public abstract auto ansi UnityEngine.ICanvasRaycastFilter
{
} // end of class UnityEngine.ICanvasRaycastFilter
.class public auto ansi sealed UnityEngine.RenderMode
       extends [netstandard]System.Enum
{
  .field public specialname rtspecialname int32 value__
  .field public static literal valuetype UnityEngine.RenderMode ScreenSpaceOverlay = int32(0x00000000)
  .field public static literal valuetype UnityEngine.RenderMode ScreenSpaceCamera = int32(0x00000001)
  .field public static literal valuetype UnityEngine.RenderMode WorldSpace = int32(0x00000002)
} // end of class UnityEngine.RenderMode
.class public auto ansi sealed beforefieldinit UnityEngine.Canvas
       extends [UnityEngine.CoreModule]UnityEngine.Behaviour
{
  .method public hidebysig specialname instance valuetype UnityEngine.RenderMode
          get_renderMode() cil managed internalcall
  {
  } // end of method Canvas::get_renderMode
  .method public hidebysig specialname instance void
          set_renderMode(valuetype UnityEngine.RenderMode 'value') cil managed internalcall
  {
  } // end of method Canvas::set_renderMode
  .method public hidebysig specialname instance int32
          get_sortingOrder() cil managed internalcall
  {
  } // end of method Canvas::get_sortingOrder
  .method public hidebysig specialname instance void
          set_sortingOrder(int32 'value') cil managed internalcall
  {
  } // end of method Canvas::set_sortingOrder
  .property instance callconv(8) valuetype UnityEngine.RenderMode
          renderMode()
  {
    .get instance valuetype UnityEngine.RenderMode UnityEngine.Canvas::get_renderMode()
    .set instance void UnityEngine.Canvas::set_renderMode(valuetype UnityEngine.RenderMode)
  } // end of property Canvas::renderMode
  .property instance callconv(8) int32 sortingOrder()
  {
    .get instance int32 UnityEngine.Canvas::get_sortingOrder()
    .set instance void UnityEngine.Canvas::set_sortingOrder(int32)
  } // end of property Canvas::sortingOrder
} // end of class UnityEngine.Canvas
