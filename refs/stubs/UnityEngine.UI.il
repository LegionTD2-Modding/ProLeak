.assembly extern mscorlib
{
  .publickeytoken = (B7 7A 5C 56 19 34 E0 89 )                         // .z\V.4..
  .ver 4:0:0:0
}
.assembly extern UnityEngine.CoreModule
{
  .ver 0:0:0:0
}
.assembly extern UnityEngine.UIModule
{
  .ver 0:0:0:0
}
.assembly extern UnityEngine.TextRenderingModule
{
  .ver 0:0:0:0
}
.assembly extern System.Core
{
  .publickeytoken = (B7 7A 5C 56 19 34 E0 89 )                         // .z\V.4..
  .ver 4:0:0:0
}
.assembly extern UnityEngine.IMGUIModule
{
  .ver 0:0:0:0
}
.assembly extern UnityEngine.AnimationModule
{
  .ver 0:0:0:0
}
.assembly extern UnityEngine.UIElementsModule
{
  .ver 0:0:0:0
}
.assembly extern UnityEngine.InputLegacyModule
{
  .ver 0:0:0:0
}
.assembly extern UnityEngine.Physics2DModule
{
  .ver 0:0:0:0
}
.assembly extern UnityEngine.PhysicsModule
{
  .ver 0:0:0:0
}
.assembly extern System
{
  .publickeytoken = (B7 7A 5C 56 19 34 E0 89 )                         // .z\V.4..
  .ver 4:0:0:0
}
.assembly UnityEngine.UI
{
  .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilationRelaxationsAttribute::.ctor(int32)
           = {int32(8)}
  .custom instance void [mscorlib]System.Runtime.CompilerServices.RuntimeCompatibilityAttribute::.ctor()
           = {property bool 'WrapNonExceptionThrows' = bool(true)}
  .custom instance void [mscorlib]System.Runtime.CompilerServices.ReferenceAssemblyAttribute::.ctor()
           = {}
  .hash algorithm 0x00008004
  .ver 1:0:0:0
}
.module UnityEngine.UI.dll
.imagebase 0x00400000
.file alignment 0x00000200
.stackreserve 0x00100000
.subsystem 0x0003       // WINDOWS_CUI
.corflags 0x00000001    //  ILONLY
.class interface public abstract auto ansi UnityEngine.UI.ICanvasElement
{
} // end of class UnityEngine.UI.ICanvasElement
.class interface public abstract auto ansi UnityEngine.UI.IClippable
{
} // end of class UnityEngine.UI.IClippable
.class public abstract auto ansi beforefieldinit UnityEngine.UI.Graphic
       extends UnityEngine.EventSystems.UIBehaviour
       implements UnityEngine.UI.ICanvasElement
{
  .method public hidebysig newslot specialname virtual
          instance valuetype [UnityEngine.CoreModule]UnityEngine.Color
          get_color() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Graphic::get_color
  .method public hidebysig newslot specialname virtual
          instance void  set_color(valuetype [UnityEngine.CoreModule]UnityEngine.Color 'value') cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Graphic::set_color
  .method public hidebysig newslot specialname virtual
          instance bool  get_raycastTarget() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Graphic::get_raycastTarget
  .method public hidebysig newslot specialname virtual
          instance void  set_raycastTarget(bool 'value') cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Graphic::set_raycastTarget
  .method public hidebysig newslot specialname virtual final
          instance class [UnityEngine.CoreModule]UnityEngine.RectTransform
          get_rectTransform() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Graphic::get_rectTransform
  .property instance callconv(8) valuetype [UnityEngine.CoreModule]UnityEngine.Color
          color()
  {
    .get instance valuetype [UnityEngine.CoreModule]UnityEngine.Color UnityEngine.UI.Graphic::get_color()
    .set instance void UnityEngine.UI.Graphic::set_color(valuetype [UnityEngine.CoreModule]UnityEngine.Color)
  } // end of property Graphic::color
  .property instance callconv(8) bool raycastTarget()
  {
    .get instance bool UnityEngine.UI.Graphic::get_raycastTarget()
    .set instance void UnityEngine.UI.Graphic::set_raycastTarget(bool)
  } // end of property Graphic::raycastTarget
  .property instance callconv(8) class [UnityEngine.CoreModule]UnityEngine.RectTransform
          rectTransform()
  {
    .get instance class [UnityEngine.CoreModule]UnityEngine.RectTransform UnityEngine.UI.Graphic::get_rectTransform()
  } // end of property Graphic::rectTransform
} // end of class UnityEngine.UI.Graphic
.class public auto ansi beforefieldinit UnityEngine.UI.Image
       extends UnityEngine.UI.MaskableGraphic
       implements [UnityEngine.CoreModule]UnityEngine.ISerializationCallbackReceiver,
                  UnityEngine.UI.ILayoutElement,
                  [UnityEngine.UIModule]UnityEngine.ICanvasRaycastFilter
{
} // end of class UnityEngine.UI.Image
.class interface public abstract auto ansi UnityEngine.UI.IMaskable
{
} // end of class UnityEngine.UI.IMaskable
.class interface public abstract auto ansi UnityEngine.UI.ILayoutElement
{
} // end of class UnityEngine.UI.ILayoutElement
.class public abstract auto ansi beforefieldinit UnityEngine.UI.MaskableGraphic
       extends UnityEngine.UI.Graphic
       implements UnityEngine.UI.IClippable,
                  UnityEngine.UI.IMaskable,
                  UnityEngine.UI.IMaterialModifier
{
} // end of class UnityEngine.UI.MaskableGraphic
.class interface public abstract auto ansi UnityEngine.UI.IMaterialModifier
{
} // end of class UnityEngine.UI.IMaterialModifier
.class public auto ansi beforefieldinit UnityEngine.UI.Text
       extends UnityEngine.UI.MaskableGraphic
       implements UnityEngine.UI.ILayoutElement
{
  .method public hidebysig newslot specialname virtual
          instance string  get_text() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Text::get_text
  .method public hidebysig newslot specialname virtual
          instance void  set_text(string 'value') cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Text::set_text
  .property instance callconv(8) string text()
  {
    .get instance string UnityEngine.UI.Text::get_text()
    .set instance void UnityEngine.UI.Text::set_text(string)
  } // end of property Text::text
} // end of class UnityEngine.UI.Text
.class public abstract auto ansi beforefieldinit UnityEngine.UI.BaseMeshEffect
       extends UnityEngine.EventSystems.UIBehaviour
       implements UnityEngine.UI.IMeshModifier
{
} // end of class UnityEngine.UI.BaseMeshEffect
.class interface public abstract auto ansi UnityEngine.UI.IMeshModifier
{
} // end of class UnityEngine.UI.IMeshModifier
.class public auto ansi beforefieldinit UnityEngine.UI.Outline
       extends UnityEngine.UI.Shadow
{
} // end of class UnityEngine.UI.Outline
.class public auto ansi beforefieldinit UnityEngine.UI.Shadow
       extends UnityEngine.UI.BaseMeshEffect
{
  .method public hidebysig specialname instance valuetype [UnityEngine.CoreModule]UnityEngine.Color
          get_effectColor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Shadow::get_effectColor
  .method public hidebysig specialname instance void
          set_effectColor(valuetype [UnityEngine.CoreModule]UnityEngine.Color 'value') cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Shadow::set_effectColor
  .property instance callconv(8) valuetype [UnityEngine.CoreModule]UnityEngine.Color
          effectColor()
  {
    .get instance valuetype [UnityEngine.CoreModule]UnityEngine.Color UnityEngine.UI.Shadow::get_effectColor()
    .set instance void UnityEngine.UI.Shadow::set_effectColor(valuetype [UnityEngine.CoreModule]UnityEngine.Color)
  } // end of property Shadow::effectColor
} // end of class UnityEngine.UI.Shadow
.class public abstract auto ansi beforefieldinit UnityEngine.EventSystems.UIBehaviour
       extends [UnityEngine.CoreModule]UnityEngine.MonoBehaviour
{
} // end of class UnityEngine.EventSystems.UIBehaviour
