.assembly extern mscorlib
{
  .publickeytoken = (B7 7A 5C 56 19 34 E0 89 )                         // .z\V.4..
  .ver 4:0:0:0
}
.assembly extern System
{
  .publickeytoken = (B7 7A 5C 56 19 34 E0 89 )                         // .z\V.4..
  .ver 4:0:0:0
}
.assembly extern UnityEngine.CoreModule
{
  .ver 0:0:0:0
}
.assembly extern UnityEngine.UI
{
  .ver 1:0:0:0
}
.assembly extern UnityEngine.UIModule
{
  .ver 0:0:0:0
}
.assembly extern UnityEngine.TextCoreFontEngineModule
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
.assembly Unity.TextMeshPro
{
  .custom instance void [mscorlib]System.Runtime.CompilerServices.ExtensionAttribute::.ctor()
           = {}
  .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilationRelaxationsAttribute::.ctor(int32)
           = {int32(8)}
  .custom instance void [mscorlib]System.Runtime.CompilerServices.RuntimeCompatibilityAttribute::.ctor()
           = {property bool 'WrapNonExceptionThrows' = bool(true)}
  .custom instance void [mscorlib]System.Runtime.CompilerServices.ReferenceAssemblyAttribute::.ctor()
           = {}
  .hash algorithm 0x00008004
  .ver 0:0:0:0
}
.module Unity.TextMeshPro.dll
.imagebase 0x00400000
.file alignment 0x00000200
.stackreserve 0x00100000
.subsystem 0x0003       // WINDOWS_CUI
.corflags 0x00000001    //  ILONLY
.class public auto ansi beforefieldinit TMPro.TextMeshPro
       extends TMPro.TMP_Text
       implements [UnityEngine.UI]UnityEngine.UI.ILayoutElement
{
  .method public hidebysig specialname instance int32
          get_sortingOrder() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method TextMeshPro::get_sortingOrder
  .method public hidebysig specialname instance void
          set_sortingOrder(int32 'value') cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method TextMeshPro::set_sortingOrder
  .method public hidebysig specialname instance class [UnityEngine.CoreModule]UnityEngine.Transform
          get_transform() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method TextMeshPro::get_transform
  .property instance callconv(8) int32 sortingOrder()
  {
    .get instance int32 TMPro.TextMeshPro::get_sortingOrder()
    .set instance void TMPro.TextMeshPro::set_sortingOrder(int32)
  } // end of property TextMeshPro::sortingOrder
  .property instance callconv(8) class [UnityEngine.CoreModule]UnityEngine.Transform
          transform()
  {
    .get instance class [UnityEngine.CoreModule]UnityEngine.Transform TMPro.TextMeshPro::get_transform()
  } // end of property TextMeshPro::transform
} // end of class TMPro.TextMeshPro
.class public auto ansi sealed TMPro.TextAlignmentOptions
       extends [mscorlib]System.Enum
{
  .field public specialname rtspecialname int32 value__
  .field public static literal valuetype TMPro.TextAlignmentOptions TopLeft = int32(0x00000101)
  .field public static literal valuetype TMPro.TextAlignmentOptions Top = int32(0x00000102)
  .field public static literal valuetype TMPro.TextAlignmentOptions TopRight = int32(0x00000104)
  .field public static literal valuetype TMPro.TextAlignmentOptions TopJustified = int32(0x00000108)
  .field public static literal valuetype TMPro.TextAlignmentOptions TopFlush = int32(0x00000110)
  .field public static literal valuetype TMPro.TextAlignmentOptions TopGeoAligned = int32(0x00000120)
  .field public static literal valuetype TMPro.TextAlignmentOptions Left = int32(0x00000201)
  .field public static literal valuetype TMPro.TextAlignmentOptions Center = int32(0x00000202)
  .field public static literal valuetype TMPro.TextAlignmentOptions Right = int32(0x00000204)
  .field public static literal valuetype TMPro.TextAlignmentOptions Justified = int32(0x00000208)
  .field public static literal valuetype TMPro.TextAlignmentOptions Flush = int32(0x00000210)
  .field public static literal valuetype TMPro.TextAlignmentOptions CenterGeoAligned = int32(0x00000220)
  .field public static literal valuetype TMPro.TextAlignmentOptions BottomLeft = int32(0x00000401)
  .field public static literal valuetype TMPro.TextAlignmentOptions Bottom = int32(0x00000402)
  .field public static literal valuetype TMPro.TextAlignmentOptions BottomRight = int32(0x00000404)
  .field public static literal valuetype TMPro.TextAlignmentOptions BottomJustified = int32(0x00000408)
  .field public static literal valuetype TMPro.TextAlignmentOptions BottomFlush = int32(0x00000410)
  .field public static literal valuetype TMPro.TextAlignmentOptions BottomGeoAligned = int32(0x00000420)
  .field public static literal valuetype TMPro.TextAlignmentOptions BaselineLeft = int32(0x00000801)
  .field public static literal valuetype TMPro.TextAlignmentOptions Baseline = int32(0x00000802)
  .field public static literal valuetype TMPro.TextAlignmentOptions BaselineRight = int32(0x00000804)
  .field public static literal valuetype TMPro.TextAlignmentOptions BaselineJustified = int32(0x00000808)
  .field public static literal valuetype TMPro.TextAlignmentOptions BaselineFlush = int32(0x00000810)
  .field public static literal valuetype TMPro.TextAlignmentOptions BaselineGeoAligned = int32(0x00000820)
  .field public static literal valuetype TMPro.TextAlignmentOptions MidlineLeft = int32(0x00001001)
  .field public static literal valuetype TMPro.TextAlignmentOptions Midline = int32(0x00001002)
  .field public static literal valuetype TMPro.TextAlignmentOptions MidlineRight = int32(0x00001004)
  .field public static literal valuetype TMPro.TextAlignmentOptions MidlineJustified = int32(0x00001008)
  .field public static literal valuetype TMPro.TextAlignmentOptions MidlineFlush = int32(0x00001010)
  .field public static literal valuetype TMPro.TextAlignmentOptions MidlineGeoAligned = int32(0x00001020)
  .field public static literal valuetype TMPro.TextAlignmentOptions CaplineLeft = int32(0x00002001)
  .field public static literal valuetype TMPro.TextAlignmentOptions Capline = int32(0x00002002)
  .field public static literal valuetype TMPro.TextAlignmentOptions CaplineRight = int32(0x00002004)
  .field public static literal valuetype TMPro.TextAlignmentOptions CaplineJustified = int32(0x00002008)
  .field public static literal valuetype TMPro.TextAlignmentOptions CaplineFlush = int32(0x00002010)
  .field public static literal valuetype TMPro.TextAlignmentOptions CaplineGeoAligned = int32(0x00002020)
  .field public static literal valuetype TMPro.TextAlignmentOptions Converted = int32(0x0000FFFF)
} // end of class TMPro.TextAlignmentOptions
.class public auto ansi sealed TMPro.TextOverflowModes
       extends [mscorlib]System.Enum
{
  .field public specialname rtspecialname int32 value__
  .field public static literal valuetype TMPro.TextOverflowModes Overflow = int32(0x00000000)
  .field public static literal valuetype TMPro.TextOverflowModes Ellipsis = int32(0x00000001)
  .field public static literal valuetype TMPro.TextOverflowModes Masking = int32(0x00000002)
  .field public static literal valuetype TMPro.TextOverflowModes Truncate = int32(0x00000003)
  .field public static literal valuetype TMPro.TextOverflowModes ScrollRect = int32(0x00000004)
  .field public static literal valuetype TMPro.TextOverflowModes Page = int32(0x00000005)
  .field public static literal valuetype TMPro.TextOverflowModes Linked = int32(0x00000006)
} // end of class TMPro.TextOverflowModes
.class public auto ansi sealed TMPro.FontStyles
       extends [mscorlib]System.Enum
{
  .custom instance void [mscorlib]System.FlagsAttribute::.ctor() = {}
  .field public specialname rtspecialname int32 value__
  .field public static literal valuetype TMPro.FontStyles Normal = int32(0x00000000)
  .field public static literal valuetype TMPro.FontStyles Bold = int32(0x00000001)
  .field public static literal valuetype TMPro.FontStyles Italic = int32(0x00000002)
  .field public static literal valuetype TMPro.FontStyles Underline = int32(0x00000004)
  .field public static literal valuetype TMPro.FontStyles LowerCase = int32(0x00000008)
  .field public static literal valuetype TMPro.FontStyles UpperCase = int32(0x00000010)
  .field public static literal valuetype TMPro.FontStyles SmallCaps = int32(0x00000020)
  .field public static literal valuetype TMPro.FontStyles Strikethrough = int32(0x00000040)
  .field public static literal valuetype TMPro.FontStyles Superscript = int32(0x00000080)
  .field public static literal valuetype TMPro.FontStyles Subscript = int32(0x00000100)
  .field public static literal valuetype TMPro.FontStyles Highlight = int32(0x00000200)
} // end of class TMPro.FontStyles
.class public abstract auto ansi beforefieldinit TMPro.TMP_Text
       extends [UnityEngine.UI]UnityEngine.UI.MaskableGraphic
{
  .method public hidebysig newslot specialname virtual
          instance string  get_text() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method TMP_Text::get_text
  .method public hidebysig newslot specialname virtual
          instance void  set_text(string 'value') cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method TMP_Text::set_text
  .method public hidebysig specialname instance class [UnityEngine.CoreModule]UnityEngine.Material
          get_fontMaterial() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method TMP_Text::get_fontMaterial
  .method public hidebysig specialname instance void
          set_fontMaterial(class [UnityEngine.CoreModule]UnityEngine.Material 'value') cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method TMP_Text::set_fontMaterial
  .method public hidebysig specialname instance valuetype [UnityEngine.CoreModule]UnityEngine.Color32
          get_outlineColor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method TMP_Text::get_outlineColor
  .method public hidebysig specialname instance void
          set_outlineColor(valuetype [UnityEngine.CoreModule]UnityEngine.Color32 'value') cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method TMP_Text::set_outlineColor
  .method public hidebysig specialname instance float32
          get_outlineWidth() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method TMP_Text::get_outlineWidth
  .method public hidebysig specialname instance void
          set_outlineWidth(float32 'value') cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method TMP_Text::set_outlineWidth
  .method public hidebysig specialname instance float32
          get_fontSize() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method TMP_Text::get_fontSize
  .method public hidebysig specialname instance void
          set_fontSize(float32 'value') cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method TMP_Text::set_fontSize
  .method public hidebysig specialname instance bool
          get_enableAutoSizing() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method TMP_Text::get_enableAutoSizing
  .method public hidebysig specialname instance void
          set_enableAutoSizing(bool 'value') cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method TMP_Text::set_enableAutoSizing
  .method public hidebysig specialname instance float32
          get_fontSizeMin() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method TMP_Text::get_fontSizeMin
  .method public hidebysig specialname instance void
          set_fontSizeMin(float32 'value') cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method TMP_Text::set_fontSizeMin
  .method public hidebysig specialname instance float32
          get_fontSizeMax() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method TMP_Text::get_fontSizeMax
  .method public hidebysig specialname instance void
          set_fontSizeMax(float32 'value') cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method TMP_Text::set_fontSizeMax
  .method public hidebysig specialname instance valuetype TMPro.FontStyles
          get_fontStyle() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method TMP_Text::get_fontStyle
  .method public hidebysig specialname instance void
          set_fontStyle(valuetype TMPro.FontStyles 'value') cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method TMP_Text::set_fontStyle
  .method public hidebysig specialname instance valuetype TMPro.TextAlignmentOptions
          get_alignment() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method TMP_Text::get_alignment
  .method public hidebysig specialname instance void
          set_alignment(valuetype TMPro.TextAlignmentOptions 'value') cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method TMP_Text::set_alignment
  .method public hidebysig specialname instance bool
          get_enableWordWrapping() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method TMP_Text::get_enableWordWrapping
  .method public hidebysig specialname instance void
          set_enableWordWrapping(bool 'value') cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method TMP_Text::set_enableWordWrapping
  .method public hidebysig specialname instance valuetype TMPro.TextOverflowModes
          get_overflowMode() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method TMP_Text::get_overflowMode
  .method public hidebysig specialname instance void
          set_overflowMode(valuetype TMPro.TextOverflowModes 'value') cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method TMP_Text::set_overflowMode
  .method public hidebysig specialname instance bool
          get_richText() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method TMP_Text::get_richText
  .method public hidebysig specialname instance void
          set_richText(bool 'value') cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method TMP_Text::set_richText
  .method public hidebysig specialname instance class [UnityEngine.CoreModule]UnityEngine.RectTransform
          get_rectTransform() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method TMP_Text::get_rectTransform
  .method public hidebysig specialname instance valuetype [UnityEngine.CoreModule]UnityEngine.Bounds
          get_bounds() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method TMP_Text::get_bounds
  .method public hidebysig newslot virtual
          instance void  ForceMeshUpdate([opt] bool ignoreActiveState,
                                         [opt] bool forceTextReparsing) cil managed
  {
    .param [1] = bool(false)
    .param [2] = bool(false)
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method TMP_Text::ForceMeshUpdate
  .property instance callconv(8) string text()
  {
    .get instance string TMPro.TMP_Text::get_text()
    .set instance void TMPro.TMP_Text::set_text(string)
  } // end of property TMP_Text::text
  .property instance callconv(8) class [UnityEngine.CoreModule]UnityEngine.Material
          fontMaterial()
  {
    .get instance class [UnityEngine.CoreModule]UnityEngine.Material TMPro.TMP_Text::get_fontMaterial()
    .set instance void TMPro.TMP_Text::set_fontMaterial(class [UnityEngine.CoreModule]UnityEngine.Material)
  } // end of property TMP_Text::fontMaterial
  .property instance callconv(8) valuetype [UnityEngine.CoreModule]UnityEngine.Color32
          outlineColor()
  {
    .get instance valuetype [UnityEngine.CoreModule]UnityEngine.Color32 TMPro.TMP_Text::get_outlineColor()
    .set instance void TMPro.TMP_Text::set_outlineColor(valuetype [UnityEngine.CoreModule]UnityEngine.Color32)
  } // end of property TMP_Text::outlineColor
  .property instance callconv(8) float32 outlineWidth()
  {
    .get instance float32 TMPro.TMP_Text::get_outlineWidth()
    .set instance void TMPro.TMP_Text::set_outlineWidth(float32)
  } // end of property TMP_Text::outlineWidth
  .property instance callconv(8) float32 fontSize()
  {
    .get instance float32 TMPro.TMP_Text::get_fontSize()
    .set instance void TMPro.TMP_Text::set_fontSize(float32)
  } // end of property TMP_Text::fontSize
  .property instance callconv(8) bool enableAutoSizing()
  {
    .get instance bool TMPro.TMP_Text::get_enableAutoSizing()
    .set instance void TMPro.TMP_Text::set_enableAutoSizing(bool)
  } // end of property TMP_Text::enableAutoSizing
  .property instance callconv(8) float32 fontSizeMin()
  {
    .get instance float32 TMPro.TMP_Text::get_fontSizeMin()
    .set instance void TMPro.TMP_Text::set_fontSizeMin(float32)
  } // end of property TMP_Text::fontSizeMin
  .property instance callconv(8) float32 fontSizeMax()
  {
    .get instance float32 TMPro.TMP_Text::get_fontSizeMax()
    .set instance void TMPro.TMP_Text::set_fontSizeMax(float32)
  } // end of property TMP_Text::fontSizeMax
  .property instance callconv(8) valuetype TMPro.FontStyles
          fontStyle()
  {
    .get instance valuetype TMPro.FontStyles TMPro.TMP_Text::get_fontStyle()
    .set instance void TMPro.TMP_Text::set_fontStyle(valuetype TMPro.FontStyles)
  } // end of property TMP_Text::fontStyle
  .property instance callconv(8) valuetype TMPro.TextAlignmentOptions
          'alignment'()
  {
    .get instance valuetype TMPro.TextAlignmentOptions TMPro.TMP_Text::get_alignment()
    .set instance void TMPro.TMP_Text::set_alignment(valuetype TMPro.TextAlignmentOptions)
  } // end of property TMP_Text::'alignment'
  .property instance callconv(8) bool enableWordWrapping()
  {
    .get instance bool TMPro.TMP_Text::get_enableWordWrapping()
    .set instance void TMPro.TMP_Text::set_enableWordWrapping(bool)
  } // end of property TMP_Text::enableWordWrapping
  .property instance callconv(8) valuetype TMPro.TextOverflowModes
          overflowMode()
  {
    .get instance valuetype TMPro.TextOverflowModes TMPro.TMP_Text::get_overflowMode()
    .set instance void TMPro.TMP_Text::set_overflowMode(valuetype TMPro.TextOverflowModes)
  } // end of property TMP_Text::overflowMode
  .property instance callconv(8) bool richText()
  {
    .get instance bool TMPro.TMP_Text::get_richText()
    .set instance void TMPro.TMP_Text::set_richText(bool)
  } // end of property TMP_Text::richText
  .property instance callconv(8) class [UnityEngine.CoreModule]UnityEngine.RectTransform
          rectTransform()
  {
    .get instance class [UnityEngine.CoreModule]UnityEngine.RectTransform TMPro.TMP_Text::get_rectTransform()
  } // end of property TMP_Text::rectTransform
  .property instance callconv(8) valuetype [UnityEngine.CoreModule]UnityEngine.Bounds
          bounds()
  {
    .get instance valuetype [UnityEngine.CoreModule]UnityEngine.Bounds TMPro.TMP_Text::get_bounds()
  } // end of property TMP_Text::bounds
} // end of class TMPro.TMP_Text
