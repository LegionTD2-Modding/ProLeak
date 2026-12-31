.assembly extern netstandard
{
  .publickeytoken = (CC 7B 13 FF CD 2D DD 51 )                         // .{...-.Q
  .ver 2:1:0:0
}
.assembly extern UnityEngine.SharedInternalsModule
{
  .ver 0:0:0:0
}
.assembly UnityEngine.CoreModule
{
  .custom instance void [netstandard]System.Runtime.CompilerServices.CompilationRelaxationsAttribute::.ctor(int32)
           = {int32(8)}
  .custom instance void [netstandard]System.Runtime.CompilerServices.RuntimeCompatibilityAttribute::.ctor()
           = {property bool 'WrapNonExceptionThrows' = bool(true)}
  .custom instance void [netstandard]System.Runtime.CompilerServices.ExtensionAttribute::.ctor()
           = {}
  .custom instance void [netstandard]System.Runtime.CompilerServices.ReferenceAssemblyAttribute::.ctor()
           = {}
  .hash algorithm 0x00008004
  .ver 0:0:0:0
}
.module UnityEngine.CoreModule.dll
.imagebase 0x00400000
.file alignment 0x00000200
.stackreserve 0x00100000
.subsystem 0x0003       // WINDOWS_CUI
.corflags 0x00000001    //  ILONLY
.class public auto ansi beforefieldinit UnityEngine.Application
       extends [netstandard]System.Object
{
  .method public hidebysig specialname static
          string  get_streamingAssetsPath() cil managed internalcall
  {
  } // end of method Application::get_streamingAssetsPath
  .method public hidebysig static void  OpenURL(string url) cil managed internalcall
  {
  } // end of method Application::OpenURL
  .property callconv(8) string streamingAssetsPath()
  {
    .get string UnityEngine.Application::get_streamingAssetsPath()
  } // end of property Application::streamingAssetsPath
} // end of class UnityEngine.Application
.class public auto ansi sealed UnityEngine.AudioType
       extends [netstandard]System.Enum
{
  .field public specialname rtspecialname int32 value__
  .field public static literal valuetype UnityEngine.AudioType UNKNOWN = int32(0x00000000)
  .field public static literal valuetype UnityEngine.AudioType ACC = int32(0x00000001)
  .field public static literal valuetype UnityEngine.AudioType AIFF = int32(0x00000002)
  .field public static literal valuetype UnityEngine.AudioType IT = int32(0x0000000A)
  .field public static literal valuetype UnityEngine.AudioType MOD = int32(0x0000000C)
  .field public static literal valuetype UnityEngine.AudioType MPEG = int32(0x0000000D)
  .field public static literal valuetype UnityEngine.AudioType OGGVORBIS = int32(0x0000000E)
  .field public static literal valuetype UnityEngine.AudioType S3M = int32(0x00000011)
  .field public static literal valuetype UnityEngine.AudioType WAV = int32(0x00000014)
  .field public static literal valuetype UnityEngine.AudioType XM = int32(0x00000015)
  .field public static literal valuetype UnityEngine.AudioType XMA = int32(0x00000016)
  .field public static literal valuetype UnityEngine.AudioType VAG = int32(0x00000017)
  .field public static literal valuetype UnityEngine.AudioType AUDIOQUEUE = int32(0x00000018)
} // end of class UnityEngine.AudioType
.class public auto ansi sealed UnityEngine.PrimitiveType
       extends [netstandard]System.Enum
{
  .field public specialname rtspecialname int32 value__
  .field public static literal valuetype UnityEngine.PrimitiveType Sphere = int32(0x00000000)
  .field public static literal valuetype UnityEngine.PrimitiveType Capsule = int32(0x00000001)
  .field public static literal valuetype UnityEngine.PrimitiveType Cylinder = int32(0x00000002)
  .field public static literal valuetype UnityEngine.PrimitiveType Cube = int32(0x00000003)
  .field public static literal valuetype UnityEngine.PrimitiveType Plane = int32(0x00000004)
  .field public static literal valuetype UnityEngine.PrimitiveType Quad = int32(0x00000005)
} // end of class UnityEngine.PrimitiveType
.class public auto ansi sealed beforefieldinit UnityEngine.Camera
       extends UnityEngine.Behaviour
{
  .class auto ansi sealed nested public CameraCallback
         extends [netstandard]System.MulticastDelegate
  {
    .method public hidebysig specialname rtspecialname
            instance void  .ctor(object 'object',
                                 native int 'method') runtime managed
    {
    } // end of method CameraCallback::.ctor
    .method public hidebysig newslot virtual
            instance void  Invoke(class UnityEngine.Camera cam) runtime managed
    {
    } // end of method CameraCallback::Invoke
    .method public hidebysig newslot virtual
            instance class [netstandard]System.IAsyncResult
            BeginInvoke(class UnityEngine.Camera cam,
                        class [netstandard]System.AsyncCallback callback,
                        object 'object') runtime managed
    {
    } // end of method CameraCallback::BeginInvoke
    .method public hidebysig newslot virtual
            instance void  EndInvoke(class [netstandard]System.IAsyncResult result) runtime managed
    {
    } // end of method CameraCallback::EndInvoke
  } // end of class CameraCallback
  .field public static literal float32 kMinAperture = float32(0.69999999)
  .field public static literal float32 kMaxAperture = float32(32.000000)
  .field public static literal int32 kMinBladeCount = int32(0x00000003)
  .field public static literal int32 kMaxBladeCount = int32(0x0000000B)
  .field public static class UnityEngine.Camera/CameraCallback onPreCull
  .field public static class UnityEngine.Camera/CameraCallback onPostRender
  .method public hidebysig specialname instance float32
          get_nearClipPlane() cil managed internalcall
  {
  } // end of method Camera::get_nearClipPlane
  .method public hidebysig specialname instance void
          set_nearClipPlane(float32 'value') cil managed internalcall
  {
  } // end of method Camera::set_nearClipPlane
  .method public hidebysig specialname instance float32
          get_farClipPlane() cil managed internalcall
  {
  } // end of method Camera::get_farClipPlane
  .method public hidebysig specialname instance void
          set_farClipPlane(float32 'value') cil managed internalcall
  {
  } // end of method Camera::set_farClipPlane
  .method public hidebysig specialname instance float32
          get_fieldOfView() cil managed internalcall
  {
  } // end of method Camera::get_fieldOfView
  .method public hidebysig specialname instance void
          set_fieldOfView(float32 'value') cil managed internalcall
  {
  } // end of method Camera::set_fieldOfView
  .method public hidebysig specialname instance bool
          get_allowHDR() cil managed internalcall
  {
  } // end of method Camera::get_allowHDR
  .method public hidebysig specialname instance void
          set_allowHDR(bool 'value') cil managed internalcall
  {
  } // end of method Camera::set_allowHDR
  .method public hidebysig specialname instance bool
          get_allowMSAA() cil managed internalcall
  {
  } // end of method Camera::get_allowMSAA
  .method public hidebysig specialname instance void
          set_allowMSAA(bool 'value') cil managed internalcall
  {
  } // end of method Camera::set_allowMSAA
  .method public hidebysig specialname instance float32
          get_orthographicSize() cil managed internalcall
  {
  } // end of method Camera::get_orthographicSize
  .method public hidebysig specialname instance void
          set_orthographicSize(float32 'value') cil managed internalcall
  {
  } // end of method Camera::set_orthographicSize
  .method public hidebysig specialname instance bool
          get_orthographic() cil managed internalcall
  {
  } // end of method Camera::get_orthographic
  .method public hidebysig specialname instance void
          set_orthographic(bool 'value') cil managed internalcall
  {
  } // end of method Camera::set_orthographic
  .method public hidebysig specialname instance float32
          get_depth() cil managed internalcall
  {
  } // end of method Camera::get_depth
  .method public hidebysig specialname instance void
          set_depth(float32 'value') cil managed internalcall
  {
  } // end of method Camera::set_depth
  .method public hidebysig specialname instance float32
          get_aspect() cil managed internalcall
  {
  } // end of method Camera::get_aspect
  .method public hidebysig specialname instance void
          set_aspect(float32 'value') cil managed internalcall
  {
  } // end of method Camera::set_aspect
  .method public hidebysig specialname instance int32
          get_cullingMask() cil managed internalcall
  {
  } // end of method Camera::get_cullingMask
  .method public hidebysig specialname instance void
          set_cullingMask(int32 'value') cil managed internalcall
  {
  } // end of method Camera::set_cullingMask
  .method public hidebysig specialname instance int32
          get_eventMask() cil managed internalcall
  {
  } // end of method Camera::get_eventMask
  .method public hidebysig specialname instance void
          set_eventMask(int32 'value') cil managed internalcall
  {
  } // end of method Camera::set_eventMask
  .method public hidebysig specialname instance bool
          get_useOcclusionCulling() cil managed internalcall
  {
  } // end of method Camera::get_useOcclusionCulling
  .method public hidebysig specialname instance void
          set_useOcclusionCulling(bool 'value') cil managed internalcall
  {
  } // end of method Camera::set_useOcclusionCulling
  .method public hidebysig specialname instance valuetype UnityEngine.Color
          get_backgroundColor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Camera::get_backgroundColor
  .method public hidebysig specialname instance void
          set_backgroundColor(valuetype UnityEngine.Color 'value') cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Camera::set_backgroundColor
  .method public hidebysig specialname instance valuetype UnityEngine.CameraClearFlags
          get_clearFlags() cil managed internalcall
  {
  } // end of method Camera::get_clearFlags
  .method public hidebysig specialname instance void
          set_clearFlags(valuetype UnityEngine.CameraClearFlags 'value') cil managed internalcall
  {
  } // end of method Camera::set_clearFlags
  .method public hidebysig specialname instance valuetype UnityEngine.Rect
          get_rect() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Camera::get_rect
  .method public hidebysig specialname instance void
          set_rect(valuetype UnityEngine.Rect 'value') cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Camera::set_rect
  .method public hidebysig specialname instance valuetype UnityEngine.Rect
          get_pixelRect() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Camera::get_pixelRect
  .method public hidebysig specialname instance void
          set_pixelRect(valuetype UnityEngine.Rect 'value') cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Camera::set_pixelRect
  .method public hidebysig specialname instance class UnityEngine.RenderTexture
          get_targetTexture() cil managed internalcall
  {
  } // end of method Camera::get_targetTexture
  .method public hidebysig specialname instance void
          set_targetTexture(class UnityEngine.RenderTexture 'value') cil managed internalcall
  {
  } // end of method Camera::set_targetTexture
  .method public hidebysig specialname instance valuetype UnityEngine.Matrix4x4
          get_worldToCameraMatrix() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Camera::get_worldToCameraMatrix
  .method public hidebysig specialname instance void
          set_worldToCameraMatrix(valuetype UnityEngine.Matrix4x4 'value') cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Camera::set_worldToCameraMatrix
  .method public hidebysig specialname instance valuetype UnityEngine.Matrix4x4
          get_projectionMatrix() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Camera::get_projectionMatrix
  .method public hidebysig specialname instance void
          set_projectionMatrix(valuetype UnityEngine.Matrix4x4 'value') cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Camera::set_projectionMatrix
  .method public hidebysig instance void
          ResetWorldToCameraMatrix() cil managed internalcall
  {
  } // end of method Camera::ResetWorldToCameraMatrix
  .method public hidebysig instance void
          ResetProjectionMatrix() cil managed internalcall
  {
  } // end of method Camera::ResetProjectionMatrix
  .method public hidebysig instance valuetype UnityEngine.Vector3
          WorldToViewportPoint(valuetype UnityEngine.Vector3 position) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Camera::WorldToViewportPoint
  .method public hidebysig instance valuetype UnityEngine.Ray
          ScreenPointToRay(valuetype UnityEngine.Vector3 pos) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Camera::ScreenPointToRay
  .method public hidebysig specialname static
          class UnityEngine.Camera  get_main() cil managed internalcall
  {
  } // end of method Camera::get_main
  .method public hidebysig specialname static
          class UnityEngine.Camera[]  get_allCameras() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Camera::get_allCameras
  .method public hidebysig instance void
          Render() cil managed internalcall
  {
  } // end of method Camera::Render
  .method public hidebysig instance void
          CopyFrom(class UnityEngine.Camera other) cil managed internalcall
  {
  } // end of method Camera::CopyFrom
  .property instance callconv(8) float32 nearClipPlane()
  {
    .get instance float32 UnityEngine.Camera::get_nearClipPlane()
    .set instance void UnityEngine.Camera::set_nearClipPlane(float32)
  } // end of property Camera::nearClipPlane
  .property instance callconv(8) float32 farClipPlane()
  {
    .get instance float32 UnityEngine.Camera::get_farClipPlane()
    .set instance void UnityEngine.Camera::set_farClipPlane(float32)
  } // end of property Camera::farClipPlane
  .property instance callconv(8) float32 fieldOfView()
  {
    .get instance float32 UnityEngine.Camera::get_fieldOfView()
    .set instance void UnityEngine.Camera::set_fieldOfView(float32)
  } // end of property Camera::fieldOfView
  .property instance callconv(8) bool allowHDR()
  {
    .get instance bool UnityEngine.Camera::get_allowHDR()
    .set instance void UnityEngine.Camera::set_allowHDR(bool)
  } // end of property Camera::allowHDR
  .property instance callconv(8) bool allowMSAA()
  {
    .get instance bool UnityEngine.Camera::get_allowMSAA()
    .set instance void UnityEngine.Camera::set_allowMSAA(bool)
  } // end of property Camera::allowMSAA
  .property instance callconv(8) float32 orthographicSize()
  {
    .get instance float32 UnityEngine.Camera::get_orthographicSize()
    .set instance void UnityEngine.Camera::set_orthographicSize(float32)
  } // end of property Camera::orthographicSize
  .property instance callconv(8) bool orthographic()
  {
    .get instance bool UnityEngine.Camera::get_orthographic()
    .set instance void UnityEngine.Camera::set_orthographic(bool)
  } // end of property Camera::orthographic
  .property instance callconv(8) float32 depth()
  {
    .get instance float32 UnityEngine.Camera::get_depth()
    .set instance void UnityEngine.Camera::set_depth(float32)
  } // end of property Camera::depth
  .property instance callconv(8) float32 aspect()
  {
    .get instance float32 UnityEngine.Camera::get_aspect()
    .set instance void UnityEngine.Camera::set_aspect(float32)
  } // end of property Camera::aspect
  .property instance callconv(8) int32 cullingMask()
  {
    .get instance int32 UnityEngine.Camera::get_cullingMask()
    .set instance void UnityEngine.Camera::set_cullingMask(int32)
  } // end of property Camera::cullingMask
  .property instance callconv(8) int32 eventMask()
  {
    .get instance int32 UnityEngine.Camera::get_eventMask()
    .set instance void UnityEngine.Camera::set_eventMask(int32)
  } // end of property Camera::eventMask
  .property instance callconv(8) bool useOcclusionCulling()
  {
    .get instance bool UnityEngine.Camera::get_useOcclusionCulling()
    .set instance void UnityEngine.Camera::set_useOcclusionCulling(bool)
  } // end of property Camera::useOcclusionCulling
  .property instance callconv(8) valuetype UnityEngine.Color
          backgroundColor()
  {
    .get instance valuetype UnityEngine.Color UnityEngine.Camera::get_backgroundColor()
    .set instance void UnityEngine.Camera::set_backgroundColor(valuetype UnityEngine.Color)
  } // end of property Camera::backgroundColor
  .property instance callconv(8) valuetype UnityEngine.CameraClearFlags
          clearFlags()
  {
    .get instance valuetype UnityEngine.CameraClearFlags UnityEngine.Camera::get_clearFlags()
    .set instance void UnityEngine.Camera::set_clearFlags(valuetype UnityEngine.CameraClearFlags)
  } // end of property Camera::clearFlags
  .property instance callconv(8) valuetype UnityEngine.Rect
          rect()
  {
    .get instance valuetype UnityEngine.Rect UnityEngine.Camera::get_rect()
    .set instance void UnityEngine.Camera::set_rect(valuetype UnityEngine.Rect)
  } // end of property Camera::rect
  .property instance callconv(8) valuetype UnityEngine.Rect
          pixelRect()
  {
    .get instance valuetype UnityEngine.Rect UnityEngine.Camera::get_pixelRect()
    .set instance void UnityEngine.Camera::set_pixelRect(valuetype UnityEngine.Rect)
  } // end of property Camera::pixelRect
  .property instance callconv(8) class UnityEngine.RenderTexture
          targetTexture()
  {
    .get instance class UnityEngine.RenderTexture UnityEngine.Camera::get_targetTexture()
    .set instance void UnityEngine.Camera::set_targetTexture(class UnityEngine.RenderTexture)
  } // end of property Camera::targetTexture
  .property instance callconv(8) valuetype UnityEngine.Matrix4x4
          worldToCameraMatrix()
  {
    .get instance valuetype UnityEngine.Matrix4x4 UnityEngine.Camera::get_worldToCameraMatrix()
    .set instance void UnityEngine.Camera::set_worldToCameraMatrix(valuetype UnityEngine.Matrix4x4)
  } // end of property Camera::worldToCameraMatrix
  .property instance callconv(8) valuetype UnityEngine.Matrix4x4
          projectionMatrix()
  {
    .get instance valuetype UnityEngine.Matrix4x4 UnityEngine.Camera::get_projectionMatrix()
    .set instance void UnityEngine.Camera::set_projectionMatrix(valuetype UnityEngine.Matrix4x4)
  } // end of property Camera::projectionMatrix
  .property callconv(8) class UnityEngine.Camera
          main()
  {
    .get class UnityEngine.Camera UnityEngine.Camera::get_main()
  } // end of property Camera::main
  .property callconv(8) class UnityEngine.Camera[]
          allCameras()
  {
    .get class UnityEngine.Camera[] UnityEngine.Camera::get_allCameras()
  } // end of property Camera::allCameras
} // end of class UnityEngine.Camera
.class public sequential ansi sealed beforefieldinit UnityEngine.Bounds
       extends [netstandard]System.ValueType
       implements class [netstandard]System.IEquatable`1<valuetype UnityEngine.Bounds>,
                  [netstandard]System.IFormattable
{
  .pack 0
  .size 1
  .method public hidebysig specialname instance valuetype UnityEngine.Vector3
          get_center() cil managed aggressiveinlining
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Bounds::get_center
  .method public hidebysig specialname instance void
          set_center(valuetype UnityEngine.Vector3 'value') cil managed aggressiveinlining
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Bounds::set_center
  .method public hidebysig specialname instance valuetype UnityEngine.Vector3
          get_size() cil managed aggressiveinlining
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Bounds::get_size
  .method public hidebysig specialname instance void
          set_size(valuetype UnityEngine.Vector3 'value') cil managed aggressiveinlining
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Bounds::set_size
  .method public hidebysig specialname instance valuetype UnityEngine.Vector3
          get_extents() cil managed aggressiveinlining
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Bounds::get_extents
  .method public hidebysig specialname instance void
          set_extents(valuetype UnityEngine.Vector3 'value') cil managed aggressiveinlining
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Bounds::set_extents
  .method public hidebysig specialname instance valuetype UnityEngine.Vector3
          get_min() cil managed aggressiveinlining
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Bounds::get_min
  .method public hidebysig specialname instance void
          set_min(valuetype UnityEngine.Vector3 'value') cil managed aggressiveinlining
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Bounds::set_min
  .method public hidebysig specialname instance valuetype UnityEngine.Vector3
          get_max() cil managed aggressiveinlining
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Bounds::get_max
  .method public hidebysig specialname instance void
          set_max(valuetype UnityEngine.Vector3 'value') cil managed aggressiveinlining
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Bounds::set_max
  .method public hidebysig instance void
          Encapsulate(valuetype UnityEngine.Bounds bounds) cil managed aggressiveinlining
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Bounds::Encapsulate
  .property instance callconv(8) valuetype UnityEngine.Vector3
          center()
  {
    .get instance valuetype UnityEngine.Vector3 UnityEngine.Bounds::get_center()
    .set instance void UnityEngine.Bounds::set_center(valuetype UnityEngine.Vector3)
  } // end of property Bounds::center
  .property instance callconv(8) valuetype UnityEngine.Vector3
          size()
  {
    .get instance valuetype UnityEngine.Vector3 UnityEngine.Bounds::get_size()
    .set instance void UnityEngine.Bounds::set_size(valuetype UnityEngine.Vector3)
  } // end of property Bounds::size
  .property instance callconv(8) valuetype UnityEngine.Vector3
          extents()
  {
    .get instance valuetype UnityEngine.Vector3 UnityEngine.Bounds::get_extents()
    .set instance void UnityEngine.Bounds::set_extents(valuetype UnityEngine.Vector3)
  } // end of property Bounds::extents
  .property instance callconv(8) valuetype UnityEngine.Vector3
          min()
  {
    .get instance valuetype UnityEngine.Vector3 UnityEngine.Bounds::get_min()
    .set instance void UnityEngine.Bounds::set_min(valuetype UnityEngine.Vector3)
  } // end of property Bounds::min
  .property instance callconv(8) valuetype UnityEngine.Vector3
          max()
  {
    .get instance valuetype UnityEngine.Vector3 UnityEngine.Bounds::get_max()
    .set instance void UnityEngine.Bounds::set_max(valuetype UnityEngine.Vector3)
  } // end of property Bounds::max
} // end of class UnityEngine.Bounds
.class public sequential ansi sealed beforefieldinit UnityEngine.Ray
       extends [netstandard]System.ValueType
       implements [netstandard]System.IFormattable
{
  .pack 0
  .size 1
  .method public hidebysig specialname instance valuetype UnityEngine.Vector3
          get_origin() cil managed aggressiveinlining
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Ray::get_origin
  .method public hidebysig specialname instance void
          set_origin(valuetype UnityEngine.Vector3 'value') cil managed aggressiveinlining
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Ray::set_origin
  .method public hidebysig specialname instance valuetype UnityEngine.Vector3
          get_direction() cil managed aggressiveinlining
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Ray::get_direction
  .method public hidebysig specialname instance void
          set_direction(valuetype UnityEngine.Vector3 'value') cil managed aggressiveinlining
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Ray::set_direction
  .property instance callconv(8) valuetype UnityEngine.Vector3
          origin()
  {
    .get instance valuetype UnityEngine.Vector3 UnityEngine.Ray::get_origin()
    .set instance void UnityEngine.Ray::set_origin(valuetype UnityEngine.Vector3)
  } // end of property Ray::origin
  .property instance callconv(8) valuetype UnityEngine.Vector3
          direction()
  {
    .get instance valuetype UnityEngine.Vector3 UnityEngine.Ray::get_direction()
    .set instance void UnityEngine.Ray::set_direction(valuetype UnityEngine.Vector3)
  } // end of property Ray::direction
} // end of class UnityEngine.Ray
.class public sequential ansi sealed beforefieldinit UnityEngine.Rect
       extends [netstandard]System.ValueType
       implements class [netstandard]System.IEquatable`1<valuetype UnityEngine.Rect>,
                  [netstandard]System.IFormattable
{
  .pack 0
  .size 1
  .method public hidebysig specialname rtspecialname
          instance void  .ctor(float32 x,
                               float32 y,
                               float32 width,
                               float32 height) cil managed aggressiveinlining
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Rect::.ctor
  .method public hidebysig specialname instance float32
          get_x() cil managed aggressiveinlining
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Rect::get_x
  .method public hidebysig specialname instance void
          set_x(float32 'value') cil managed aggressiveinlining
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Rect::set_x
  .method public hidebysig specialname instance float32
          get_y() cil managed aggressiveinlining
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Rect::get_y
  .method public hidebysig specialname instance void
          set_y(float32 'value') cil managed aggressiveinlining
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Rect::set_y
  .method public hidebysig specialname instance float32
          get_width() cil managed aggressiveinlining
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Rect::get_width
  .method public hidebysig specialname instance void
          set_width(float32 'value') cil managed aggressiveinlining
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Rect::set_width
  .method public hidebysig specialname instance float32
          get_height() cil managed aggressiveinlining
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Rect::get_height
  .method public hidebysig specialname instance void
          set_height(float32 'value') cil managed aggressiveinlining
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Rect::set_height
  .method public hidebysig specialname instance float32
          get_xMin() cil managed aggressiveinlining
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Rect::get_xMin
  .method public hidebysig specialname instance void
          set_xMin(float32 'value') cil managed aggressiveinlining
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Rect::set_xMin
  .method public hidebysig specialname instance float32
          get_yMin() cil managed aggressiveinlining
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Rect::get_yMin
  .method public hidebysig specialname instance void
          set_yMin(float32 'value') cil managed aggressiveinlining
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Rect::set_yMin
  .method public hidebysig specialname instance float32
          get_xMax() cil managed aggressiveinlining
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Rect::get_xMax
  .method public hidebysig specialname instance void
          set_xMax(float32 'value') cil managed aggressiveinlining
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Rect::set_xMax
  .method public hidebysig specialname instance float32
          get_yMax() cil managed aggressiveinlining
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Rect::get_yMax
  .method public hidebysig specialname instance void
          set_yMax(float32 'value') cil managed aggressiveinlining
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Rect::set_yMax
  .method public hidebysig instance bool
          Contains(valuetype UnityEngine.Vector3 point) cil managed aggressiveinlining
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Rect::Contains
  .method public hidebysig specialname static
          bool  op_Inequality(valuetype UnityEngine.Rect lhs,
                              valuetype UnityEngine.Rect rhs) cil managed aggressiveinlining
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Rect::op_Inequality
  .method public hidebysig specialname static
          bool  op_Equality(valuetype UnityEngine.Rect lhs,
                            valuetype UnityEngine.Rect rhs) cil managed aggressiveinlining
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Rect::op_Equality
  .property instance callconv(8) float32 x()
  {
    .get instance float32 UnityEngine.Rect::get_x()
    .set instance void UnityEngine.Rect::set_x(float32)
  } // end of property Rect::x
  .property instance callconv(8) float32 y()
  {
    .get instance float32 UnityEngine.Rect::get_y()
    .set instance void UnityEngine.Rect::set_y(float32)
  } // end of property Rect::y
  .property instance callconv(8) float32 width()
  {
    .get instance float32 UnityEngine.Rect::get_width()
    .set instance void UnityEngine.Rect::set_width(float32)
  } // end of property Rect::width
  .property instance callconv(8) float32 height()
  {
    .get instance float32 UnityEngine.Rect::get_height()
    .set instance void UnityEngine.Rect::set_height(float32)
  } // end of property Rect::height
  .property instance callconv(8) float32 xMin()
  {
    .get instance float32 UnityEngine.Rect::get_xMin()
    .set instance void UnityEngine.Rect::set_xMin(float32)
  } // end of property Rect::xMin
  .property instance callconv(8) float32 yMin()
  {
    .get instance float32 UnityEngine.Rect::get_yMin()
    .set instance void UnityEngine.Rect::set_yMin(float32)
  } // end of property Rect::yMin
  .property instance callconv(8) float32 xMax()
  {
    .get instance float32 UnityEngine.Rect::get_xMax()
    .set instance void UnityEngine.Rect::set_xMax(float32)
  } // end of property Rect::xMax
  .property instance callconv(8) float32 yMax()
  {
    .get instance float32 UnityEngine.Rect::get_yMax()
    .set instance void UnityEngine.Rect::set_yMax(float32)
  } // end of property Rect::yMax
} // end of class UnityEngine.Rect
.class public auto ansi sealed beforefieldinit UnityEngine.Screen
       extends [netstandard]System.Object
{
  .method public hidebysig specialname static
          int32  get_width() cil managed internalcall
  {
  } // end of method Screen::get_width
  .method public hidebysig specialname static
          int32  get_height() cil managed internalcall
  {
  } // end of method Screen::get_height
  .property callconv(8) int32 width()
  {
    .get int32 UnityEngine.Screen::get_width()
  } // end of property Screen::width
  .property callconv(8) int32 height()
  {
    .get int32 UnityEngine.Screen::get_height()
  } // end of property Screen::height
} // end of class UnityEngine.Screen
.class public auto ansi beforefieldinit UnityEngine.Graphics
       extends [netstandard]System.Object
{
  .method public hidebysig static void  Blit(class UnityEngine.Texture source,
                                             class UnityEngine.RenderTexture dest,
                                             class UnityEngine.Material mat) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Graphics::Blit
} // end of class UnityEngine.Graphics
.class public auto ansi sealed beforefieldinit UnityEngine.GL
       extends [netstandard]System.Object
{
  .field public static literal int32 TRIANGLES = int32(0x00000004)
  .field public static literal int32 TRIANGLE_STRIP = int32(0x00000005)
  .field public static literal int32 QUADS = int32(0x00000007)
  .field public static literal int32 LINES = int32(0x00000001)
  .field public static literal int32 LINE_STRIP = int32(0x00000002)
  .method public hidebysig static void  Clear(bool clearDepth,
                                              bool clearColor,
                                              valuetype UnityEngine.Color backgroundColor) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method GL::Clear
} // end of class UnityEngine.GL
.class public auto ansi sealed beforefieldinit UnityEngine.QualitySettings
       extends UnityEngine.Object
{
  .method public hidebysig specialname static
          float32  get_shadowDistance() cil managed internalcall
  {
  } // end of method QualitySettings::get_shadowDistance
  .method public hidebysig specialname static
          void  set_shadowDistance(float32 'value') cil managed internalcall
  {
  } // end of method QualitySettings::set_shadowDistance
  .property callconv(8) float32 shadowDistance()
  {
    .get float32 UnityEngine.QualitySettings::get_shadowDistance()
    .set void UnityEngine.QualitySettings::set_shadowDistance(float32)
  } // end of property QualitySettings::shadowDistance
} // end of class UnityEngine.QualitySettings
.class public auto ansi sealed beforefieldinit UnityEngine.MaterialPropertyBlock
       extends [netstandard]System.Object
{
  .method public hidebysig instance void
          Clear() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method MaterialPropertyBlock::Clear
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method MaterialPropertyBlock::.ctor
  .method public hidebysig instance void
          SetColor(string name,
                   valuetype UnityEngine.Color 'value') cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method MaterialPropertyBlock::SetColor
  .method public hidebysig instance void
          SetTexture(string name,
                     class UnityEngine.Texture 'value') cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method MaterialPropertyBlock::SetTexture
  .method public hidebysig instance valuetype UnityEngine.Color
          GetColor(string name) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method MaterialPropertyBlock::GetColor
} // end of class UnityEngine.MaterialPropertyBlock
.class public auto ansi beforefieldinit UnityEngine.Renderer
       extends UnityEngine.Component
{
  .method public hidebysig specialname instance valuetype UnityEngine.Bounds
          get_bounds() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Renderer::get_bounds
  .method public hidebysig specialname instance void
          set_bounds(valuetype UnityEngine.Bounds 'value') cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Renderer::set_bounds
  .method public hidebysig instance void
          SetPropertyBlock(class UnityEngine.MaterialPropertyBlock properties) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Renderer::SetPropertyBlock
  .method public hidebysig instance void
          GetPropertyBlock(class UnityEngine.MaterialPropertyBlock properties) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Renderer::GetPropertyBlock
  .method public hidebysig specialname instance bool
          get_enabled() cil managed internalcall
  {
  } // end of method Renderer::get_enabled
  .method public hidebysig specialname instance void
          set_enabled(bool 'value') cil managed internalcall
  {
  } // end of method Renderer::set_enabled
  .method public hidebysig specialname instance valuetype UnityEngine.Rendering.ShadowCastingMode
          get_shadowCastingMode() cil managed internalcall
  {
  } // end of method Renderer::get_shadowCastingMode
  .method public hidebysig specialname instance void
          set_shadowCastingMode(valuetype UnityEngine.Rendering.ShadowCastingMode 'value') cil managed internalcall
  {
  } // end of method Renderer::set_shadowCastingMode
  .method public hidebysig specialname instance bool
          get_forceRenderingOff() cil managed internalcall
  {
  } // end of method Renderer::get_forceRenderingOff
  .method public hidebysig specialname instance void
          set_forceRenderingOff(bool 'value') cil managed internalcall
  {
  } // end of method Renderer::set_forceRenderingOff
  .method public hidebysig specialname instance int32
          get_sortingOrder() cil managed internalcall
  {
  } // end of method Renderer::get_sortingOrder
  .method public hidebysig specialname instance void
          set_sortingOrder(int32 'value') cil managed internalcall
  {
  } // end of method Renderer::set_sortingOrder
  .method public hidebysig specialname instance bool
          get_isPartOfStaticBatch() cil managed internalcall
  {
  } // end of method Renderer::get_isPartOfStaticBatch
  .method public hidebysig specialname instance class UnityEngine.Material
          get_material() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Renderer::get_material
  .method public hidebysig specialname instance void
          set_material(class UnityEngine.Material 'value') cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Renderer::set_material
  .method public hidebysig specialname instance class UnityEngine.Material
          get_sharedMaterial() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Renderer::get_sharedMaterial
  .method public hidebysig specialname instance void
          set_sharedMaterial(class UnityEngine.Material 'value') cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Renderer::set_sharedMaterial
  .property instance callconv(8) valuetype UnityEngine.Bounds
          bounds()
  {
    .get instance valuetype UnityEngine.Bounds UnityEngine.Renderer::get_bounds()
    .set instance void UnityEngine.Renderer::set_bounds(valuetype UnityEngine.Bounds)
  } // end of property Renderer::bounds
  .property instance callconv(8) bool enabled()
  {
    .get instance bool UnityEngine.Renderer::get_enabled()
    .set instance void UnityEngine.Renderer::set_enabled(bool)
  } // end of property Renderer::enabled
  .property instance callconv(8) valuetype UnityEngine.Rendering.ShadowCastingMode
          shadowCastingMode()
  {
    .get instance valuetype UnityEngine.Rendering.ShadowCastingMode UnityEngine.Renderer::get_shadowCastingMode()
    .set instance void UnityEngine.Renderer::set_shadowCastingMode(valuetype UnityEngine.Rendering.ShadowCastingMode)
  } // end of property Renderer::shadowCastingMode
  .property instance callconv(8) bool forceRenderingOff()
  {
    .get instance bool UnityEngine.Renderer::get_forceRenderingOff()
    .set instance void UnityEngine.Renderer::set_forceRenderingOff(bool)
  } // end of property Renderer::forceRenderingOff
  .property instance callconv(8) int32 sortingOrder()
  {
    .get instance int32 UnityEngine.Renderer::get_sortingOrder()
    .set instance void UnityEngine.Renderer::set_sortingOrder(int32)
  } // end of property Renderer::sortingOrder
  .property instance callconv(8) bool isPartOfStaticBatch()
  {
    .get instance bool UnityEngine.Renderer::get_isPartOfStaticBatch()
  } // end of property Renderer::isPartOfStaticBatch
  .property instance callconv(8) class UnityEngine.Material
          material()
  {
    .get instance class UnityEngine.Material UnityEngine.Renderer::get_material()
    .set instance void UnityEngine.Renderer::set_material(class UnityEngine.Material)
  } // end of property Renderer::material
  .property instance callconv(8) class UnityEngine.Material
          sharedMaterial()
  {
    .get instance class UnityEngine.Material UnityEngine.Renderer::get_sharedMaterial()
    .set instance void UnityEngine.Renderer::set_sharedMaterial(class UnityEngine.Material)
  } // end of property Renderer::sharedMaterial
} // end of class UnityEngine.Renderer
.class public auto ansi sealed beforefieldinit UnityEngine.RenderSettings
       extends UnityEngine.Object
{
  .method public hidebysig specialname static
          valuetype UnityEngine.Color  get_ambientLight() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method RenderSettings::get_ambientLight
  .method public hidebysig specialname static
          void  set_ambientLight(valuetype UnityEngine.Color 'value') cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method RenderSettings::set_ambientLight
  .property callconv(8) valuetype UnityEngine.Color
          ambientLight()
  {
    .get valuetype UnityEngine.Color UnityEngine.RenderSettings::get_ambientLight()
    .set void UnityEngine.RenderSettings::set_ambientLight(valuetype UnityEngine.Color)
  } // end of property RenderSettings::ambientLight
} // end of class UnityEngine.RenderSettings
.class public auto ansi sealed beforefieldinit UnityEngine.Shader
       extends UnityEngine.Object
{
  .method public hidebysig static class UnityEngine.Shader
          Find(string name) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Shader::Find
} // end of class UnityEngine.Shader
.class public auto ansi beforefieldinit UnityEngine.Material
       extends UnityEngine.Object
{
  .method public hidebysig specialname rtspecialname
          instance void  .ctor(class UnityEngine.Shader shader) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Material::.ctor
  .method public hidebysig specialname rtspecialname
          instance void  .ctor(class UnityEngine.Material source) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Material::.ctor
  .method public hidebysig specialname instance class UnityEngine.Shader
          get_shader() cil managed internalcall
  {
  } // end of method Material::get_shader
  .method public hidebysig specialname instance void
          set_shader(class UnityEngine.Shader 'value') cil managed internalcall
  {
  } // end of method Material::set_shader
  .method public hidebysig specialname instance valuetype UnityEngine.Color
          get_color() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Material::get_color
  .method public hidebysig specialname instance void
          set_color(valuetype UnityEngine.Color 'value') cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Material::set_color
  .method public hidebysig instance bool
          HasProperty(string name) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Material::HasProperty
  .method public hidebysig specialname instance int32
          get_renderQueue() cil managed internalcall
  {
  } // end of method Material::get_renderQueue
  .method public hidebysig specialname instance void
          set_renderQueue(int32 'value') cil managed internalcall
  {
  } // end of method Material::set_renderQueue
  .method public hidebysig instance void
          SetFloat(string name,
                   float32 'value') cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Material::SetFloat
  .method public hidebysig instance void
          SetVector(string name,
                    valuetype UnityEngine.Vector4 'value') cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Material::SetVector
  .method public hidebysig instance void
          SetMatrix(string name,
                    valuetype UnityEngine.Matrix4x4 'value') cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Material::SetMatrix
  .method public hidebysig instance void
          SetTexture(string name,
                     class UnityEngine.Texture 'value') cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Material::SetTexture
  .method public hidebysig instance void
          SetVectorArray(string name,
                         valuetype UnityEngine.Vector4[] values) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Material::SetVectorArray
  .method public hidebysig instance class UnityEngine.Texture
          GetTexture(string name) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Material::GetTexture
  .property instance callconv(8) class UnityEngine.Shader
          shader()
  {
    .get instance class UnityEngine.Shader UnityEngine.Material::get_shader()
    .set instance void UnityEngine.Material::set_shader(class UnityEngine.Shader)
  } // end of property Material::shader
  .property instance callconv(8) valuetype UnityEngine.Color
          color()
  {
    .get instance valuetype UnityEngine.Color UnityEngine.Material::get_color()
    .set instance void UnityEngine.Material::set_color(valuetype UnityEngine.Color)
  } // end of property Material::color
  .property instance callconv(8) int32 renderQueue()
  {
    .get instance int32 UnityEngine.Material::get_renderQueue()
    .set instance void UnityEngine.Material::set_renderQueue(int32)
  } // end of property Material::renderQueue
} // end of class UnityEngine.Material
.class public auto ansi sealed beforefieldinit UnityEngine.Light
       extends UnityEngine.Behaviour
{
  .method public hidebysig specialname instance valuetype UnityEngine.Color
          get_color() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Light::get_color
  .method public hidebysig specialname instance void
          set_color(valuetype UnityEngine.Color 'value') cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Light::set_color
  .method public hidebysig specialname instance float32
          get_intensity() cil managed internalcall
  {
  } // end of method Light::get_intensity
  .method public hidebysig specialname instance void
          set_intensity(float32 'value') cil managed internalcall
  {
  } // end of method Light::set_intensity
  .property instance callconv(8) valuetype UnityEngine.Color
          color()
  {
    .get instance valuetype UnityEngine.Color UnityEngine.Light::get_color()
    .set instance void UnityEngine.Light::set_color(valuetype UnityEngine.Color)
  } // end of property Light::color
  .property instance callconv(8) float32 intensity()
  {
    .get instance float32 UnityEngine.Light::get_intensity()
    .set instance void UnityEngine.Light::set_intensity(float32)
  } // end of property Light::intensity
} // end of class UnityEngine.Light
.class public auto ansi sealed beforefieldinit UnityEngine.MeshFilter
       extends UnityEngine.Component
{
  .method public hidebysig specialname instance class UnityEngine.Mesh
          get_sharedMesh() cil managed internalcall
  {
  } // end of method MeshFilter::get_sharedMesh
  .method public hidebysig specialname instance void
          set_sharedMesh(class UnityEngine.Mesh 'value') cil managed internalcall
  {
  } // end of method MeshFilter::set_sharedMesh
  .property instance callconv(8) class UnityEngine.Mesh
          sharedMesh()
  {
    .get instance class UnityEngine.Mesh UnityEngine.MeshFilter::get_sharedMesh()
    .set instance void UnityEngine.MeshFilter::set_sharedMesh(class UnityEngine.Mesh)
  } // end of property MeshFilter::sharedMesh
} // end of class UnityEngine.MeshFilter
.class public auto ansi sealed UnityEngine.CameraClearFlags
       extends [netstandard]System.Enum
{
  .field public specialname rtspecialname int32 value__
  .field public static literal valuetype UnityEngine.CameraClearFlags Skybox = int32(0x00000001)
  .field public static literal valuetype UnityEngine.CameraClearFlags Color = int32(0x00000002)
  .field public static literal valuetype UnityEngine.CameraClearFlags SolidColor = int32(0x00000002)
  .field public static literal valuetype UnityEngine.CameraClearFlags Depth = int32(0x00000003)
  .field public static literal valuetype UnityEngine.CameraClearFlags Nothing = int32(0x00000004)
} // end of class UnityEngine.CameraClearFlags
.class public auto ansi sealed UnityEngine.TextureWrapMode
       extends [netstandard]System.Enum
{
  .field public specialname rtspecialname int32 value__
  .field public static literal valuetype UnityEngine.TextureWrapMode Repeat = int32(0x00000000)
  .field public static literal valuetype UnityEngine.TextureWrapMode Clamp = int32(0x00000001)
  .field public static literal valuetype UnityEngine.TextureWrapMode Mirror = int32(0x00000002)
  .field public static literal valuetype UnityEngine.TextureWrapMode MirrorOnce = int32(0x00000003)
} // end of class UnityEngine.TextureWrapMode
.class public auto ansi sealed UnityEngine.TextureFormat
       extends [netstandard]System.Enum
{
  .field public specialname rtspecialname int32 value__
  .field public static literal valuetype UnityEngine.TextureFormat Alpha8 = int32(0x00000001)
  .field public static literal valuetype UnityEngine.TextureFormat ARGB4444 = int32(0x00000002)
  .field public static literal valuetype UnityEngine.TextureFormat RGB24 = int32(0x00000003)
  .field public static literal valuetype UnityEngine.TextureFormat RGBA32 = int32(0x00000004)
  .field public static literal valuetype UnityEngine.TextureFormat ARGB32 = int32(0x00000005)
  .field public static literal valuetype UnityEngine.TextureFormat RGB565 = int32(0x00000007)
  .field public static literal valuetype UnityEngine.TextureFormat R16 = int32(0x00000009)
  .field public static literal valuetype UnityEngine.TextureFormat DXT1 = int32(0x0000000A)
  .field public static literal valuetype UnityEngine.TextureFormat DXT5 = int32(0x0000000C)
  .field public static literal valuetype UnityEngine.TextureFormat RGBA4444 = int32(0x0000000D)
  .field public static literal valuetype UnityEngine.TextureFormat BGRA32 = int32(0x0000000E)
  .field public static literal valuetype UnityEngine.TextureFormat RHalf = int32(0x0000000F)
  .field public static literal valuetype UnityEngine.TextureFormat RGHalf = int32(0x00000010)
  .field public static literal valuetype UnityEngine.TextureFormat RGBAHalf = int32(0x00000011)
  .field public static literal valuetype UnityEngine.TextureFormat RFloat = int32(0x00000012)
  .field public static literal valuetype UnityEngine.TextureFormat RGFloat = int32(0x00000013)
  .field public static literal valuetype UnityEngine.TextureFormat RGBAFloat = int32(0x00000014)
  .field public static literal valuetype UnityEngine.TextureFormat YUY2 = int32(0x00000015)
  .field public static literal valuetype UnityEngine.TextureFormat RGB9e5Float = int32(0x00000016)
  .field public static literal valuetype UnityEngine.TextureFormat BC4 = int32(0x0000001A)
  .field public static literal valuetype UnityEngine.TextureFormat BC5 = int32(0x0000001B)
  .field public static literal valuetype UnityEngine.TextureFormat BC6H = int32(0x00000018)
  .field public static literal valuetype UnityEngine.TextureFormat BC7 = int32(0x00000019)
  .field public static literal valuetype UnityEngine.TextureFormat DXT1Crunched = int32(0x0000001C)
  .field public static literal valuetype UnityEngine.TextureFormat DXT5Crunched = int32(0x0000001D)
  .field public static literal valuetype UnityEngine.TextureFormat PVRTC_RGB2 = int32(0x0000001E)
  .field public static literal valuetype UnityEngine.TextureFormat PVRTC_RGBA2 = int32(0x0000001F)
  .field public static literal valuetype UnityEngine.TextureFormat PVRTC_RGB4 = int32(0x00000020)
  .field public static literal valuetype UnityEngine.TextureFormat PVRTC_RGBA4 = int32(0x00000021)
  .field public static literal valuetype UnityEngine.TextureFormat ETC_RGB4 = int32(0x00000022)
  .field public static literal valuetype UnityEngine.TextureFormat EAC_R = int32(0x00000029)
  .field public static literal valuetype UnityEngine.TextureFormat EAC_R_SIGNED = int32(0x0000002A)
  .field public static literal valuetype UnityEngine.TextureFormat EAC_RG = int32(0x0000002B)
  .field public static literal valuetype UnityEngine.TextureFormat EAC_RG_SIGNED = int32(0x0000002C)
  .field public static literal valuetype UnityEngine.TextureFormat ETC2_RGB = int32(0x0000002D)
  .field public static literal valuetype UnityEngine.TextureFormat ETC2_RGBA1 = int32(0x0000002E)
  .field public static literal valuetype UnityEngine.TextureFormat ETC2_RGBA8 = int32(0x0000002F)
  .field public static literal valuetype UnityEngine.TextureFormat ASTC_4x4 = int32(0x00000030)
  .field public static literal valuetype UnityEngine.TextureFormat ASTC_5x5 = int32(0x00000031)
  .field public static literal valuetype UnityEngine.TextureFormat ASTC_6x6 = int32(0x00000032)
  .field public static literal valuetype UnityEngine.TextureFormat ASTC_8x8 = int32(0x00000033)
  .field public static literal valuetype UnityEngine.TextureFormat ASTC_10x10 = int32(0x00000034)
  .field public static literal valuetype UnityEngine.TextureFormat ASTC_12x12 = int32(0x00000035)
  .field public static literal valuetype UnityEngine.TextureFormat ETC_RGB4_3DS = int32(0x0000003C)
  .custom instance void [netstandard]System.ObsoleteAttribute::.ctor(string) = {string('Nintendo 3DS is no longer supported.')}
  .field public static literal valuetype UnityEngine.TextureFormat ETC_RGBA8_3DS = int32(0x0000003D)
  .custom instance void [netstandard]System.ObsoleteAttribute::.ctor(string) = {string('Nintendo 3DS is no longer supported.')}
  .field public static literal valuetype UnityEngine.TextureFormat RG16 = int32(0x0000003E)
  .field public static literal valuetype UnityEngine.TextureFormat R8 = int32(0x0000003F)
  .field public static literal valuetype UnityEngine.TextureFormat ETC_RGB4Crunched = int32(0x00000040)
  .field public static literal valuetype UnityEngine.TextureFormat ETC2_RGBA8Crunched = int32(0x00000041)
  .field public static literal valuetype UnityEngine.TextureFormat ASTC_HDR_4x4 = int32(0x00000042)
  .field public static literal valuetype UnityEngine.TextureFormat ASTC_HDR_5x5 = int32(0x00000043)
  .field public static literal valuetype UnityEngine.TextureFormat ASTC_HDR_6x6 = int32(0x00000044)
  .field public static literal valuetype UnityEngine.TextureFormat ASTC_HDR_8x8 = int32(0x00000045)
  .field public static literal valuetype UnityEngine.TextureFormat ASTC_HDR_10x10 = int32(0x00000046)
  .field public static literal valuetype UnityEngine.TextureFormat ASTC_HDR_12x12 = int32(0x00000047)
  .field public static literal valuetype UnityEngine.TextureFormat RG32 = int32(0x00000048)
  .field public static literal valuetype UnityEngine.TextureFormat RGB48 = int32(0x00000049)
  .field public static literal valuetype UnityEngine.TextureFormat RGBA64 = int32(0x0000004A)
  .field public static literal valuetype UnityEngine.TextureFormat ASTC_RGB_4x4 = int32(0x00000030)
  .custom instance void [netstandard]System.ObsoleteAttribute::.ctor(string) = {string('Enum member TextureFormat.ASTC_RGB_4x4 has been deprecated. Use ASTC_4x4 instead (UnityUpgradable) -> ASTC_4x4')}
  .field public static literal valuetype UnityEngine.TextureFormat ASTC_RGB_5x5 = int32(0x00000031)
  .custom instance void [netstandard]System.ObsoleteAttribute::.ctor(string) = {string('Enum member TextureFormat.ASTC_RGB_5x5 has been deprecated. Use ASTC_5x5 instead (UnityUpgradable) -> ASTC_5x5')}
  .field public static literal valuetype UnityEngine.TextureFormat ASTC_RGB_6x6 = int32(0x00000032)
  .custom instance void [netstandard]System.ObsoleteAttribute::.ctor(string) = {string('Enum member TextureFormat.ASTC_RGB_6x6 has been deprecated. Use ASTC_6x6 instead (UnityUpgradable) -> ASTC_6x6')}
  .field public static literal valuetype UnityEngine.TextureFormat ASTC_RGB_8x8 = int32(0x00000033)
  .custom instance void [netstandard]System.ObsoleteAttribute::.ctor(string) = {string('Enum member TextureFormat.ASTC_RGB_8x8 has been deprecated. Use ASTC_8x8 instead (UnityUpgradable) -> ASTC_8x8')}
  .field public static literal valuetype UnityEngine.TextureFormat ASTC_RGB_10x10 = int32(0x00000034)
  .custom instance void [netstandard]System.ObsoleteAttribute::.ctor(string) = {string('Enum member TextureFormat.ASTC_RGB_10x10 has been deprecated. Use ASTC_10x10 instead (UnityUpgradable) -> ASTC_10x10')}
  .field public static literal valuetype UnityEngine.TextureFormat ASTC_RGB_12x12 = int32(0x00000035)
  .custom instance void [netstandard]System.ObsoleteAttribute::.ctor(string) = {string('Enum member TextureFormat.ASTC_RGB_12x12 has been deprecated. Use ASTC_12x12 instead (UnityUpgradable) -> ASTC_12x12')}
  .field public static literal valuetype UnityEngine.TextureFormat ASTC_RGBA_4x4 = int32(0x00000036)
  .custom instance void [netstandard]System.ObsoleteAttribute::.ctor(string) = {string('Enum member TextureFormat.ASTC_RGBA_4x4 has been deprecated. Use ASTC_4x4 instead (UnityUpgradable) -> ASTC_4x4')}
  .field public static literal valuetype UnityEngine.TextureFormat ASTC_RGBA_5x5 = int32(0x00000037)
  .custom instance void [netstandard]System.ObsoleteAttribute::.ctor(string) = {string('Enum member TextureFormat.ASTC_RGBA_5x5 has been deprecated. Use ASTC_5x5 instead (UnityUpgradable) -> ASTC_5x5')}
  .field public static literal valuetype UnityEngine.TextureFormat ASTC_RGBA_6x6 = int32(0x00000038)
  .custom instance void [netstandard]System.ObsoleteAttribute::.ctor(string) = {string('Enum member TextureFormat.ASTC_RGBA_6x6 has been deprecated. Use ASTC_6x6 instead (UnityUpgradable) -> ASTC_6x6')}
  .field public static literal valuetype UnityEngine.TextureFormat ASTC_RGBA_8x8 = int32(0x00000039)
  .custom instance void [netstandard]System.ObsoleteAttribute::.ctor(string) = {string('Enum member TextureFormat.ASTC_RGBA_8x8 has been deprecated. Use ASTC_8x8 instead (UnityUpgradable) -> ASTC_8x8')}
  .field public static literal valuetype UnityEngine.TextureFormat ASTC_RGBA_10x10 = int32(0x0000003A)
  .custom instance void [netstandard]System.ObsoleteAttribute::.ctor(string) = {string('Enum member TextureFormat.ASTC_RGBA_10x10 has been deprecated. Use ASTC_10x10 instead (UnityUpgradable) -> ASTC_10x10')}
  .field public static literal valuetype UnityEngine.TextureFormat ASTC_RGBA_12x12 = int32(0x0000003B)
  .custom instance void [netstandard]System.ObsoleteAttribute::.ctor(string) = {string('Enum member TextureFormat.ASTC_RGBA_12x12 has been deprecated. Use ASTC_12x12 instead (UnityUpgradable) -> ASTC_12x12')}
} // end of class UnityEngine.TextureFormat
.class public auto ansi sealed UnityEngine.RenderTextureFormat
       extends [netstandard]System.Enum
{
  .field public specialname rtspecialname int32 value__
  .field public static literal valuetype UnityEngine.RenderTextureFormat ARGB32 = int32(0x00000000)
  .field public static literal valuetype UnityEngine.RenderTextureFormat Depth = int32(0x00000001)
  .field public static literal valuetype UnityEngine.RenderTextureFormat ARGBHalf = int32(0x00000002)
  .field public static literal valuetype UnityEngine.RenderTextureFormat Shadowmap = int32(0x00000003)
  .field public static literal valuetype UnityEngine.RenderTextureFormat RGB565 = int32(0x00000004)
  .field public static literal valuetype UnityEngine.RenderTextureFormat ARGB4444 = int32(0x00000005)
  .field public static literal valuetype UnityEngine.RenderTextureFormat ARGB1555 = int32(0x00000006)
  .field public static literal valuetype UnityEngine.RenderTextureFormat Default = int32(0x00000007)
  .field public static literal valuetype UnityEngine.RenderTextureFormat ARGB2101010 = int32(0x00000008)
  .field public static literal valuetype UnityEngine.RenderTextureFormat DefaultHDR = int32(0x00000009)
  .field public static literal valuetype UnityEngine.RenderTextureFormat ARGB64 = int32(0x0000000A)
  .field public static literal valuetype UnityEngine.RenderTextureFormat ARGBFloat = int32(0x0000000B)
  .field public static literal valuetype UnityEngine.RenderTextureFormat RGFloat = int32(0x0000000C)
  .field public static literal valuetype UnityEngine.RenderTextureFormat RGHalf = int32(0x0000000D)
  .field public static literal valuetype UnityEngine.RenderTextureFormat RFloat = int32(0x0000000E)
  .field public static literal valuetype UnityEngine.RenderTextureFormat RHalf = int32(0x0000000F)
  .field public static literal valuetype UnityEngine.RenderTextureFormat R8 = int32(0x00000010)
  .field public static literal valuetype UnityEngine.RenderTextureFormat ARGBInt = int32(0x00000011)
  .field public static literal valuetype UnityEngine.RenderTextureFormat RGInt = int32(0x00000012)
  .field public static literal valuetype UnityEngine.RenderTextureFormat RInt = int32(0x00000013)
  .field public static literal valuetype UnityEngine.RenderTextureFormat BGRA32 = int32(0x00000014)
  .field public static literal valuetype UnityEngine.RenderTextureFormat RGB111110Float = int32(0x00000016)
  .field public static literal valuetype UnityEngine.RenderTextureFormat RG32 = int32(0x00000017)
  .field public static literal valuetype UnityEngine.RenderTextureFormat RGBAUShort = int32(0x00000018)
  .field public static literal valuetype UnityEngine.RenderTextureFormat RG16 = int32(0x00000019)
  .field public static literal valuetype UnityEngine.RenderTextureFormat BGRA10101010_XR = int32(0x0000001A)
  .field public static literal valuetype UnityEngine.RenderTextureFormat BGR101010_XR = int32(0x0000001B)
  .field public static literal valuetype UnityEngine.RenderTextureFormat R16 = int32(0x0000001C)
} // end of class UnityEngine.RenderTextureFormat
.class public auto ansi beforefieldinit UnityEngine.SkinnedMeshRenderer
       extends UnityEngine.Renderer
{
} // end of class UnityEngine.SkinnedMeshRenderer
.class public auto ansi beforefieldinit UnityEngine.MeshRenderer
       extends UnityEngine.Renderer
{
  .method public hidebysig specialname instance int32
          get_subMeshStartIndex() cil managed internalcall
  {
  } // end of method MeshRenderer::get_subMeshStartIndex
  .property instance callconv(8) int32 subMeshStartIndex()
  {
    .get instance int32 UnityEngine.MeshRenderer::get_subMeshStartIndex()
  } // end of property MeshRenderer::subMeshStartIndex
} // end of class UnityEngine.MeshRenderer
.class public auto ansi sealed beforefieldinit UnityEngine.Mesh
       extends UnityEngine.Object
{
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Mesh::.ctor
  .method public hidebysig specialname instance bool
          get_isReadable() cil managed internalcall
  {
  } // end of method Mesh::get_isReadable
  .method public hidebysig specialname instance int32
          get_subMeshCount() cil managed internalcall
  {
  } // end of method Mesh::get_subMeshCount
  .method public hidebysig specialname instance void
          set_subMeshCount(int32 'value') cil managed internalcall
  {
  } // end of method Mesh::set_subMeshCount
  .method public hidebysig specialname instance valuetype UnityEngine.Bounds
          get_bounds() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Mesh::get_bounds
  .method public hidebysig specialname instance void
          set_bounds(valuetype UnityEngine.Bounds 'value') cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Mesh::set_bounds
  .method public hidebysig specialname instance valuetype UnityEngine.Vector3[]
          get_vertices() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Mesh::get_vertices
  .method public hidebysig specialname instance void
          set_vertices(valuetype UnityEngine.Vector3[] 'value') cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Mesh::set_vertices
  .method public hidebysig specialname instance valuetype UnityEngine.Vector2[]
          get_uv() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Mesh::get_uv
  .method public hidebysig specialname instance void
          set_uv(valuetype UnityEngine.Vector2[] 'value') cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Mesh::set_uv
  .method public hidebysig specialname instance int32[]
          get_triangles() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Mesh::get_triangles
  .method public hidebysig specialname instance void
          set_triangles(int32[] 'value') cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Mesh::set_triangles
  .method public hidebysig instance int32[]
          GetTriangles(int32 submesh) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Mesh::GetTriangles
  .method public hidebysig instance void
          Clear() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Mesh::Clear
  .method public hidebysig instance void
          RecalculateBounds() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Mesh::RecalculateBounds
  .method public hidebysig instance void
          RecalculateNormals() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Mesh::RecalculateNormals
  .method public hidebysig instance void
          MarkDynamic() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Mesh::MarkDynamic
  .property instance callconv(8) bool isReadable()
  {
    .get instance bool UnityEngine.Mesh::get_isReadable()
  } // end of property Mesh::isReadable
  .property instance callconv(8) int32 subMeshCount()
  {
    .get instance int32 UnityEngine.Mesh::get_subMeshCount()
    .set instance void UnityEngine.Mesh::set_subMeshCount(int32)
  } // end of property Mesh::subMeshCount
  .property instance callconv(8) valuetype UnityEngine.Bounds
          bounds()
  {
    .get instance valuetype UnityEngine.Bounds UnityEngine.Mesh::get_bounds()
    .set instance void UnityEngine.Mesh::set_bounds(valuetype UnityEngine.Bounds)
  } // end of property Mesh::bounds
  .property instance callconv(8) valuetype UnityEngine.Vector3[]
          vertices()
  {
    .get instance valuetype UnityEngine.Vector3[] UnityEngine.Mesh::get_vertices()
    .set instance void UnityEngine.Mesh::set_vertices(valuetype UnityEngine.Vector3[])
  } // end of property Mesh::vertices
  .property instance callconv(8) valuetype UnityEngine.Vector2[]
          uv()
  {
    .get instance valuetype UnityEngine.Vector2[] UnityEngine.Mesh::get_uv()
    .set instance void UnityEngine.Mesh::set_uv(valuetype UnityEngine.Vector2[])
  } // end of property Mesh::uv
  .property instance callconv(8) int32[] triangles()
  {
    .get instance int32[] UnityEngine.Mesh::get_triangles()
    .set instance void UnityEngine.Mesh::set_triangles(int32[])
  } // end of property Mesh::triangles
} // end of class UnityEngine.Mesh
.class public auto ansi beforefieldinit UnityEngine.Texture
       extends UnityEngine.Object
{
  .method public hidebysig newslot specialname virtual
          instance int32  get_width() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Texture::get_width
  .method public hidebysig newslot specialname virtual
          instance void  set_width(int32 'value') cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Texture::set_width
  .method public hidebysig newslot specialname virtual
          instance int32  get_height() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Texture::get_height
  .method public hidebysig newslot specialname virtual
          instance void  set_height(int32 'value') cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Texture::set_height
  .method public hidebysig specialname instance valuetype UnityEngine.TextureWrapMode
          get_wrapMode() cil managed internalcall
  {
  } // end of method Texture::get_wrapMode
  .method public hidebysig specialname instance void
          set_wrapMode(valuetype UnityEngine.TextureWrapMode 'value') cil managed internalcall
  {
  } // end of method Texture::set_wrapMode
  .property instance callconv(8) int32 width()
  {
    .get instance int32 UnityEngine.Texture::get_width()
    .set instance void UnityEngine.Texture::set_width(int32)
  } // end of property Texture::width
  .property instance callconv(8) int32 height()
  {
    .get instance int32 UnityEngine.Texture::get_height()
    .set instance void UnityEngine.Texture::set_height(int32)
  } // end of property Texture::height
  .property instance callconv(8) valuetype UnityEngine.TextureWrapMode
          wrapMode()
  {
    .get instance valuetype UnityEngine.TextureWrapMode UnityEngine.Texture::get_wrapMode()
    .set instance void UnityEngine.Texture::set_wrapMode(valuetype UnityEngine.TextureWrapMode)
  } // end of property Texture::wrapMode
} // end of class UnityEngine.Texture
.class public auto ansi sealed beforefieldinit UnityEngine.Texture2D
       extends UnityEngine.Texture
{
  .method public hidebysig specialname static
          class UnityEngine.Texture2D  get_whiteTexture() cil managed internalcall
  {
  } // end of method Texture2D::get_whiteTexture
  .method public hidebysig instance valuetype UnityEngine.Color32[]
          GetPixels32() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Texture2D::GetPixels32
  .method public hidebysig specialname rtspecialname
          instance void  .ctor(int32 width,
                               int32 height,
                               valuetype UnityEngine.TextureFormat textureFormat,
                               bool mipChain) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Texture2D::.ctor
  .method public hidebysig instance void
          Apply(bool updateMipmaps) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Texture2D::Apply
  .method public hidebysig instance void
          SetPixels32(valuetype UnityEngine.Color32[] colors) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Texture2D::SetPixels32
  .property callconv(8) class UnityEngine.Texture2D
          whiteTexture()
  {
    .get class UnityEngine.Texture2D UnityEngine.Texture2D::get_whiteTexture()
  } // end of property Texture2D::whiteTexture
} // end of class UnityEngine.Texture2D
.class public auto ansi beforefieldinit UnityEngine.RenderTexture
       extends UnityEngine.Texture
{
  .method public hidebysig specialname static
          class UnityEngine.RenderTexture
          get_active() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method RenderTexture::get_active
  .method public hidebysig specialname static
          void  set_active(class UnityEngine.RenderTexture 'value') cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method RenderTexture::set_active
  .method public hidebysig instance bool
          Create() cil managed internalcall
  {
  } // end of method RenderTexture::Create
  .method public hidebysig instance void
          Release() cil managed internalcall
  {
  } // end of method RenderTexture::Release
  .method public hidebysig specialname rtspecialname
          instance void  .ctor(int32 width,
                               int32 height,
                               int32 depth,
                               valuetype UnityEngine.RenderTextureFormat format) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method RenderTexture::.ctor
  .property callconv(8) class UnityEngine.RenderTexture
          active()
  {
    .get class UnityEngine.RenderTexture UnityEngine.RenderTexture::get_active()
    .set void UnityEngine.RenderTexture::set_active(class UnityEngine.RenderTexture)
  } // end of property RenderTexture::active
} // end of class UnityEngine.RenderTexture
.class public auto ansi sealed UnityEngine.CursorLockMode
       extends [netstandard]System.Enum
{
  .field public specialname rtspecialname int32 value__
  .field public static literal valuetype UnityEngine.CursorLockMode None = int32(0x00000000)
  .field public static literal valuetype UnityEngine.CursorLockMode Locked = int32(0x00000001)
  .field public static literal valuetype UnityEngine.CursorLockMode Confined = int32(0x00000002)
} // end of class UnityEngine.CursorLockMode
.class public auto ansi beforefieldinit UnityEngine.Cursor
       extends [netstandard]System.Object
{
  .method public hidebysig specialname static
          bool  get_visible() cil managed internalcall
  {
  } // end of method Cursor::get_visible
  .method public hidebysig specialname static
          void  set_visible(bool 'value') cil managed internalcall
  {
  } // end of method Cursor::set_visible
  .method public hidebysig specialname static
          valuetype UnityEngine.CursorLockMode
          get_lockState() cil managed internalcall
  {
  } // end of method Cursor::get_lockState
  .method public hidebysig specialname static
          void  set_lockState(valuetype UnityEngine.CursorLockMode 'value') cil managed internalcall
  {
  } // end of method Cursor::set_lockState
  .property callconv(8) bool visible()
  {
    .get bool UnityEngine.Cursor::get_visible()
    .set void UnityEngine.Cursor::set_visible(bool)
  } // end of property Cursor::visible
  .property callconv(8) valuetype UnityEngine.CursorLockMode
          lockState()
  {
    .get valuetype UnityEngine.CursorLockMode UnityEngine.Cursor::get_lockState()
    .set void UnityEngine.Cursor::set_lockState(valuetype UnityEngine.CursorLockMode)
  } // end of property Cursor::lockState
} // end of class UnityEngine.Cursor
.class public auto ansi sealed UnityEngine.KeyCode
       extends [netstandard]System.Enum
{
  .field public specialname rtspecialname int32 value__
  .field public static literal valuetype UnityEngine.KeyCode None = int32(0x00000000)
  .field public static literal valuetype UnityEngine.KeyCode Backspace = int32(0x00000008)
  .field public static literal valuetype UnityEngine.KeyCode Delete = int32(0x0000007F)
  .field public static literal valuetype UnityEngine.KeyCode Tab = int32(0x00000009)
  .field public static literal valuetype UnityEngine.KeyCode Clear = int32(0x0000000C)
  .field public static literal valuetype UnityEngine.KeyCode Return = int32(0x0000000D)
  .field public static literal valuetype UnityEngine.KeyCode Pause = int32(0x00000013)
  .field public static literal valuetype UnityEngine.KeyCode Escape = int32(0x0000001B)
  .field public static literal valuetype UnityEngine.KeyCode Space = int32(0x00000020)
  .field public static literal valuetype UnityEngine.KeyCode Keypad0 = int32(0x00000100)
  .field public static literal valuetype UnityEngine.KeyCode Keypad1 = int32(0x00000101)
  .field public static literal valuetype UnityEngine.KeyCode Keypad2 = int32(0x00000102)
  .field public static literal valuetype UnityEngine.KeyCode Keypad3 = int32(0x00000103)
  .field public static literal valuetype UnityEngine.KeyCode Keypad4 = int32(0x00000104)
  .field public static literal valuetype UnityEngine.KeyCode Keypad5 = int32(0x00000105)
  .field public static literal valuetype UnityEngine.KeyCode Keypad6 = int32(0x00000106)
  .field public static literal valuetype UnityEngine.KeyCode Keypad7 = int32(0x00000107)
  .field public static literal valuetype UnityEngine.KeyCode Keypad8 = int32(0x00000108)
  .field public static literal valuetype UnityEngine.KeyCode Keypad9 = int32(0x00000109)
  .field public static literal valuetype UnityEngine.KeyCode KeypadPeriod = int32(0x0000010A)
  .field public static literal valuetype UnityEngine.KeyCode KeypadDivide = int32(0x0000010B)
  .field public static literal valuetype UnityEngine.KeyCode KeypadMultiply = int32(0x0000010C)
  .field public static literal valuetype UnityEngine.KeyCode KeypadMinus = int32(0x0000010D)
  .field public static literal valuetype UnityEngine.KeyCode KeypadPlus = int32(0x0000010E)
  .field public static literal valuetype UnityEngine.KeyCode KeypadEnter = int32(0x0000010F)
  .field public static literal valuetype UnityEngine.KeyCode KeypadEquals = int32(0x00000110)
  .field public static literal valuetype UnityEngine.KeyCode UpArrow = int32(0x00000111)
  .field public static literal valuetype UnityEngine.KeyCode DownArrow = int32(0x00000112)
  .field public static literal valuetype UnityEngine.KeyCode RightArrow = int32(0x00000113)
  .field public static literal valuetype UnityEngine.KeyCode LeftArrow = int32(0x00000114)
  .field public static literal valuetype UnityEngine.KeyCode Insert = int32(0x00000115)
  .field public static literal valuetype UnityEngine.KeyCode Home = int32(0x00000116)
  .field public static literal valuetype UnityEngine.KeyCode End = int32(0x00000117)
  .field public static literal valuetype UnityEngine.KeyCode PageUp = int32(0x00000118)
  .field public static literal valuetype UnityEngine.KeyCode PageDown = int32(0x00000119)
  .field public static literal valuetype UnityEngine.KeyCode F1 = int32(0x0000011A)
  .field public static literal valuetype UnityEngine.KeyCode F2 = int32(0x0000011B)
  .field public static literal valuetype UnityEngine.KeyCode F3 = int32(0x0000011C)
  .field public static literal valuetype UnityEngine.KeyCode F4 = int32(0x0000011D)
  .field public static literal valuetype UnityEngine.KeyCode F5 = int32(0x0000011E)
  .field public static literal valuetype UnityEngine.KeyCode F6 = int32(0x0000011F)
  .field public static literal valuetype UnityEngine.KeyCode F7 = int32(0x00000120)
  .field public static literal valuetype UnityEngine.KeyCode F8 = int32(0x00000121)
  .field public static literal valuetype UnityEngine.KeyCode F9 = int32(0x00000122)
  .field public static literal valuetype UnityEngine.KeyCode F10 = int32(0x00000123)
  .field public static literal valuetype UnityEngine.KeyCode F11 = int32(0x00000124)
  .field public static literal valuetype UnityEngine.KeyCode F12 = int32(0x00000125)
  .field public static literal valuetype UnityEngine.KeyCode F13 = int32(0x00000126)
  .field public static literal valuetype UnityEngine.KeyCode F14 = int32(0x00000127)
  .field public static literal valuetype UnityEngine.KeyCode F15 = int32(0x00000128)
  .field public static literal valuetype UnityEngine.KeyCode Alpha0 = int32(0x00000030)
  .field public static literal valuetype UnityEngine.KeyCode Alpha1 = int32(0x00000031)
  .field public static literal valuetype UnityEngine.KeyCode Alpha2 = int32(0x00000032)
  .field public static literal valuetype UnityEngine.KeyCode Alpha3 = int32(0x00000033)
  .field public static literal valuetype UnityEngine.KeyCode Alpha4 = int32(0x00000034)
  .field public static literal valuetype UnityEngine.KeyCode Alpha5 = int32(0x00000035)
  .field public static literal valuetype UnityEngine.KeyCode Alpha6 = int32(0x00000036)
  .field public static literal valuetype UnityEngine.KeyCode Alpha7 = int32(0x00000037)
  .field public static literal valuetype UnityEngine.KeyCode Alpha8 = int32(0x00000038)
  .field public static literal valuetype UnityEngine.KeyCode Alpha9 = int32(0x00000039)
  .field public static literal valuetype UnityEngine.KeyCode Exclaim = int32(0x00000021)
  .field public static literal valuetype UnityEngine.KeyCode DoubleQuote = int32(0x00000022)
  .field public static literal valuetype UnityEngine.KeyCode Hash = int32(0x00000023)
  .field public static literal valuetype UnityEngine.KeyCode Dollar = int32(0x00000024)
  .field public static literal valuetype UnityEngine.KeyCode Percent = int32(0x00000025)
  .field public static literal valuetype UnityEngine.KeyCode Ampersand = int32(0x00000026)
  .field public static literal valuetype UnityEngine.KeyCode Quote = int32(0x00000027)
  .field public static literal valuetype UnityEngine.KeyCode LeftParen = int32(0x00000028)
  .field public static literal valuetype UnityEngine.KeyCode RightParen = int32(0x00000029)
  .field public static literal valuetype UnityEngine.KeyCode Asterisk = int32(0x0000002A)
  .field public static literal valuetype UnityEngine.KeyCode Plus = int32(0x0000002B)
  .field public static literal valuetype UnityEngine.KeyCode Comma = int32(0x0000002C)
  .field public static literal valuetype UnityEngine.KeyCode Minus = int32(0x0000002D)
  .field public static literal valuetype UnityEngine.KeyCode Period = int32(0x0000002E)
  .field public static literal valuetype UnityEngine.KeyCode Slash = int32(0x0000002F)
  .field public static literal valuetype UnityEngine.KeyCode Colon = int32(0x0000003A)
  .field public static literal valuetype UnityEngine.KeyCode Semicolon = int32(0x0000003B)
  .field public static literal valuetype UnityEngine.KeyCode Less = int32(0x0000003C)
  .field public static literal valuetype UnityEngine.KeyCode Equals = int32(0x0000003D)
  .field public static literal valuetype UnityEngine.KeyCode Greater = int32(0x0000003E)
  .field public static literal valuetype UnityEngine.KeyCode Question = int32(0x0000003F)
  .field public static literal valuetype UnityEngine.KeyCode At = int32(0x00000040)
  .field public static literal valuetype UnityEngine.KeyCode LeftBracket = int32(0x0000005B)
  .field public static literal valuetype UnityEngine.KeyCode Backslash = int32(0x0000005C)
  .field public static literal valuetype UnityEngine.KeyCode RightBracket = int32(0x0000005D)
  .field public static literal valuetype UnityEngine.KeyCode Caret = int32(0x0000005E)
  .field public static literal valuetype UnityEngine.KeyCode Underscore = int32(0x0000005F)
  .field public static literal valuetype UnityEngine.KeyCode BackQuote = int32(0x00000060)
  .field public static literal valuetype UnityEngine.KeyCode A = int32(0x00000061)
  .field public static literal valuetype UnityEngine.KeyCode B = int32(0x00000062)
  .field public static literal valuetype UnityEngine.KeyCode C = int32(0x00000063)
  .field public static literal valuetype UnityEngine.KeyCode D = int32(0x00000064)
  .field public static literal valuetype UnityEngine.KeyCode E = int32(0x00000065)
  .field public static literal valuetype UnityEngine.KeyCode F = int32(0x00000066)
  .field public static literal valuetype UnityEngine.KeyCode G = int32(0x00000067)
  .field public static literal valuetype UnityEngine.KeyCode H = int32(0x00000068)
  .field public static literal valuetype UnityEngine.KeyCode I = int32(0x00000069)
  .field public static literal valuetype UnityEngine.KeyCode J = int32(0x0000006A)
  .field public static literal valuetype UnityEngine.KeyCode K = int32(0x0000006B)
  .field public static literal valuetype UnityEngine.KeyCode L = int32(0x0000006C)
  .field public static literal valuetype UnityEngine.KeyCode M = int32(0x0000006D)
  .field public static literal valuetype UnityEngine.KeyCode N = int32(0x0000006E)
  .field public static literal valuetype UnityEngine.KeyCode O = int32(0x0000006F)
  .field public static literal valuetype UnityEngine.KeyCode P = int32(0x00000070)
  .field public static literal valuetype UnityEngine.KeyCode Q = int32(0x00000071)
  .field public static literal valuetype UnityEngine.KeyCode R = int32(0x00000072)
  .field public static literal valuetype UnityEngine.KeyCode S = int32(0x00000073)
  .field public static literal valuetype UnityEngine.KeyCode T = int32(0x00000074)
  .field public static literal valuetype UnityEngine.KeyCode U = int32(0x00000075)
  .field public static literal valuetype UnityEngine.KeyCode V = int32(0x00000076)
  .field public static literal valuetype UnityEngine.KeyCode W = int32(0x00000077)
  .field public static literal valuetype UnityEngine.KeyCode X = int32(0x00000078)
  .field public static literal valuetype UnityEngine.KeyCode Y = int32(0x00000079)
  .field public static literal valuetype UnityEngine.KeyCode Z = int32(0x0000007A)
  .field public static literal valuetype UnityEngine.KeyCode LeftCurlyBracket = int32(0x0000007B)
  .field public static literal valuetype UnityEngine.KeyCode Pipe = int32(0x0000007C)
  .field public static literal valuetype UnityEngine.KeyCode RightCurlyBracket = int32(0x0000007D)
  .field public static literal valuetype UnityEngine.KeyCode Tilde = int32(0x0000007E)
  .field public static literal valuetype UnityEngine.KeyCode Numlock = int32(0x0000012C)
  .field public static literal valuetype UnityEngine.KeyCode CapsLock = int32(0x0000012D)
  .field public static literal valuetype UnityEngine.KeyCode ScrollLock = int32(0x0000012E)
  .field public static literal valuetype UnityEngine.KeyCode RightShift = int32(0x0000012F)
  .field public static literal valuetype UnityEngine.KeyCode LeftShift = int32(0x00000130)
  .field public static literal valuetype UnityEngine.KeyCode RightControl = int32(0x00000131)
  .field public static literal valuetype UnityEngine.KeyCode LeftControl = int32(0x00000132)
  .field public static literal valuetype UnityEngine.KeyCode RightAlt = int32(0x00000133)
  .field public static literal valuetype UnityEngine.KeyCode LeftAlt = int32(0x00000134)
  .field public static literal valuetype UnityEngine.KeyCode LeftMeta = int32(0x00000136)
  .field public static literal valuetype UnityEngine.KeyCode LeftCommand = int32(0x00000136)
  .field public static literal valuetype UnityEngine.KeyCode LeftApple = int32(0x00000136)
  .field public static literal valuetype UnityEngine.KeyCode LeftWindows = int32(0x00000137)
  .field public static literal valuetype UnityEngine.KeyCode RightMeta = int32(0x00000135)
  .field public static literal valuetype UnityEngine.KeyCode RightCommand = int32(0x00000135)
  .field public static literal valuetype UnityEngine.KeyCode RightApple = int32(0x00000135)
  .field public static literal valuetype UnityEngine.KeyCode RightWindows = int32(0x00000138)
  .field public static literal valuetype UnityEngine.KeyCode AltGr = int32(0x00000139)
  .field public static literal valuetype UnityEngine.KeyCode Help = int32(0x0000013B)
  .field public static literal valuetype UnityEngine.KeyCode Print = int32(0x0000013C)
  .field public static literal valuetype UnityEngine.KeyCode SysReq = int32(0x0000013D)
  .field public static literal valuetype UnityEngine.KeyCode Break = int32(0x0000013E)
  .field public static literal valuetype UnityEngine.KeyCode Menu = int32(0x0000013F)
  .field public static literal valuetype UnityEngine.KeyCode F16 = int32(0x0000029E)
  .field public static literal valuetype UnityEngine.KeyCode F17 = int32(0x0000029F)
  .field public static literal valuetype UnityEngine.KeyCode F18 = int32(0x000002A0)
  .field public static literal valuetype UnityEngine.KeyCode F19 = int32(0x000002A1)
  .field public static literal valuetype UnityEngine.KeyCode F20 = int32(0x000002A2)
  .field public static literal valuetype UnityEngine.KeyCode F21 = int32(0x000002A3)
  .field public static literal valuetype UnityEngine.KeyCode F22 = int32(0x000002A4)
  .field public static literal valuetype UnityEngine.KeyCode F23 = int32(0x000002A5)
  .field public static literal valuetype UnityEngine.KeyCode F24 = int32(0x000002A6)
  .field public static literal valuetype UnityEngine.KeyCode Mouse0 = int32(0x00000143)
  .field public static literal valuetype UnityEngine.KeyCode Mouse1 = int32(0x00000144)
  .field public static literal valuetype UnityEngine.KeyCode Mouse2 = int32(0x00000145)
  .field public static literal valuetype UnityEngine.KeyCode Mouse3 = int32(0x00000146)
  .field public static literal valuetype UnityEngine.KeyCode Mouse4 = int32(0x00000147)
  .field public static literal valuetype UnityEngine.KeyCode Mouse5 = int32(0x00000148)
  .field public static literal valuetype UnityEngine.KeyCode Mouse6 = int32(0x00000149)
  .field public static literal valuetype UnityEngine.KeyCode JoystickButton0 = int32(0x0000014A)
  .field public static literal valuetype UnityEngine.KeyCode JoystickButton1 = int32(0x0000014B)
  .field public static literal valuetype UnityEngine.KeyCode JoystickButton2 = int32(0x0000014C)
  .field public static literal valuetype UnityEngine.KeyCode JoystickButton3 = int32(0x0000014D)
  .field public static literal valuetype UnityEngine.KeyCode JoystickButton4 = int32(0x0000014E)
  .field public static literal valuetype UnityEngine.KeyCode JoystickButton5 = int32(0x0000014F)
  .field public static literal valuetype UnityEngine.KeyCode JoystickButton6 = int32(0x00000150)
  .field public static literal valuetype UnityEngine.KeyCode JoystickButton7 = int32(0x00000151)
  .field public static literal valuetype UnityEngine.KeyCode JoystickButton8 = int32(0x00000152)
  .field public static literal valuetype UnityEngine.KeyCode JoystickButton9 = int32(0x00000153)
  .field public static literal valuetype UnityEngine.KeyCode JoystickButton10 = int32(0x00000154)
  .field public static literal valuetype UnityEngine.KeyCode JoystickButton11 = int32(0x00000155)
  .field public static literal valuetype UnityEngine.KeyCode JoystickButton12 = int32(0x00000156)
  .field public static literal valuetype UnityEngine.KeyCode JoystickButton13 = int32(0x00000157)
  .field public static literal valuetype UnityEngine.KeyCode JoystickButton14 = int32(0x00000158)
  .field public static literal valuetype UnityEngine.KeyCode JoystickButton15 = int32(0x00000159)
  .field public static literal valuetype UnityEngine.KeyCode JoystickButton16 = int32(0x0000015A)
  .field public static literal valuetype UnityEngine.KeyCode JoystickButton17 = int32(0x0000015B)
  .field public static literal valuetype UnityEngine.KeyCode JoystickButton18 = int32(0x0000015C)
  .field public static literal valuetype UnityEngine.KeyCode JoystickButton19 = int32(0x0000015D)
  .field public static literal valuetype UnityEngine.KeyCode Joystick1Button0 = int32(0x0000015E)
  .field public static literal valuetype UnityEngine.KeyCode Joystick1Button1 = int32(0x0000015F)
  .field public static literal valuetype UnityEngine.KeyCode Joystick1Button2 = int32(0x00000160)
  .field public static literal valuetype UnityEngine.KeyCode Joystick1Button3 = int32(0x00000161)
  .field public static literal valuetype UnityEngine.KeyCode Joystick1Button4 = int32(0x00000162)
  .field public static literal valuetype UnityEngine.KeyCode Joystick1Button5 = int32(0x00000163)
  .field public static literal valuetype UnityEngine.KeyCode Joystick1Button6 = int32(0x00000164)
  .field public static literal valuetype UnityEngine.KeyCode Joystick1Button7 = int32(0x00000165)
  .field public static literal valuetype UnityEngine.KeyCode Joystick1Button8 = int32(0x00000166)
  .field public static literal valuetype UnityEngine.KeyCode Joystick1Button9 = int32(0x00000167)
  .field public static literal valuetype UnityEngine.KeyCode Joystick1Button10 = int32(0x00000168)
  .field public static literal valuetype UnityEngine.KeyCode Joystick1Button11 = int32(0x00000169)
  .field public static literal valuetype UnityEngine.KeyCode Joystick1Button12 = int32(0x0000016A)
  .field public static literal valuetype UnityEngine.KeyCode Joystick1Button13 = int32(0x0000016B)
  .field public static literal valuetype UnityEngine.KeyCode Joystick1Button14 = int32(0x0000016C)
  .field public static literal valuetype UnityEngine.KeyCode Joystick1Button15 = int32(0x0000016D)
  .field public static literal valuetype UnityEngine.KeyCode Joystick1Button16 = int32(0x0000016E)
  .field public static literal valuetype UnityEngine.KeyCode Joystick1Button17 = int32(0x0000016F)
  .field public static literal valuetype UnityEngine.KeyCode Joystick1Button18 = int32(0x00000170)
  .field public static literal valuetype UnityEngine.KeyCode Joystick1Button19 = int32(0x00000171)
  .field public static literal valuetype UnityEngine.KeyCode Joystick2Button0 = int32(0x00000172)
  .field public static literal valuetype UnityEngine.KeyCode Joystick2Button1 = int32(0x00000173)
  .field public static literal valuetype UnityEngine.KeyCode Joystick2Button2 = int32(0x00000174)
  .field public static literal valuetype UnityEngine.KeyCode Joystick2Button3 = int32(0x00000175)
  .field public static literal valuetype UnityEngine.KeyCode Joystick2Button4 = int32(0x00000176)
  .field public static literal valuetype UnityEngine.KeyCode Joystick2Button5 = int32(0x00000177)
  .field public static literal valuetype UnityEngine.KeyCode Joystick2Button6 = int32(0x00000178)
  .field public static literal valuetype UnityEngine.KeyCode Joystick2Button7 = int32(0x00000179)
  .field public static literal valuetype UnityEngine.KeyCode Joystick2Button8 = int32(0x0000017A)
  .field public static literal valuetype UnityEngine.KeyCode Joystick2Button9 = int32(0x0000017B)
  .field public static literal valuetype UnityEngine.KeyCode Joystick2Button10 = int32(0x0000017C)
  .field public static literal valuetype UnityEngine.KeyCode Joystick2Button11 = int32(0x0000017D)
  .field public static literal valuetype UnityEngine.KeyCode Joystick2Button12 = int32(0x0000017E)
  .field public static literal valuetype UnityEngine.KeyCode Joystick2Button13 = int32(0x0000017F)
  .field public static literal valuetype UnityEngine.KeyCode Joystick2Button14 = int32(0x00000180)
  .field public static literal valuetype UnityEngine.KeyCode Joystick2Button15 = int32(0x00000181)
  .field public static literal valuetype UnityEngine.KeyCode Joystick2Button16 = int32(0x00000182)
  .field public static literal valuetype UnityEngine.KeyCode Joystick2Button17 = int32(0x00000183)
  .field public static literal valuetype UnityEngine.KeyCode Joystick2Button18 = int32(0x00000184)
  .field public static literal valuetype UnityEngine.KeyCode Joystick2Button19 = int32(0x00000185)
  .field public static literal valuetype UnityEngine.KeyCode Joystick3Button0 = int32(0x00000186)
  .field public static literal valuetype UnityEngine.KeyCode Joystick3Button1 = int32(0x00000187)
  .field public static literal valuetype UnityEngine.KeyCode Joystick3Button2 = int32(0x00000188)
  .field public static literal valuetype UnityEngine.KeyCode Joystick3Button3 = int32(0x00000189)
  .field public static literal valuetype UnityEngine.KeyCode Joystick3Button4 = int32(0x0000018A)
  .field public static literal valuetype UnityEngine.KeyCode Joystick3Button5 = int32(0x0000018B)
  .field public static literal valuetype UnityEngine.KeyCode Joystick3Button6 = int32(0x0000018C)
  .field public static literal valuetype UnityEngine.KeyCode Joystick3Button7 = int32(0x0000018D)
  .field public static literal valuetype UnityEngine.KeyCode Joystick3Button8 = int32(0x0000018E)
  .field public static literal valuetype UnityEngine.KeyCode Joystick3Button9 = int32(0x0000018F)
  .field public static literal valuetype UnityEngine.KeyCode Joystick3Button10 = int32(0x00000190)
  .field public static literal valuetype UnityEngine.KeyCode Joystick3Button11 = int32(0x00000191)
  .field public static literal valuetype UnityEngine.KeyCode Joystick3Button12 = int32(0x00000192)
  .field public static literal valuetype UnityEngine.KeyCode Joystick3Button13 = int32(0x00000193)
  .field public static literal valuetype UnityEngine.KeyCode Joystick3Button14 = int32(0x00000194)
  .field public static literal valuetype UnityEngine.KeyCode Joystick3Button15 = int32(0x00000195)
  .field public static literal valuetype UnityEngine.KeyCode Joystick3Button16 = int32(0x00000196)
  .field public static literal valuetype UnityEngine.KeyCode Joystick3Button17 = int32(0x00000197)
  .field public static literal valuetype UnityEngine.KeyCode Joystick3Button18 = int32(0x00000198)
  .field public static literal valuetype UnityEngine.KeyCode Joystick3Button19 = int32(0x00000199)
  .field public static literal valuetype UnityEngine.KeyCode Joystick4Button0 = int32(0x0000019A)
  .field public static literal valuetype UnityEngine.KeyCode Joystick4Button1 = int32(0x0000019B)
  .field public static literal valuetype UnityEngine.KeyCode Joystick4Button2 = int32(0x0000019C)
  .field public static literal valuetype UnityEngine.KeyCode Joystick4Button3 = int32(0x0000019D)
  .field public static literal valuetype UnityEngine.KeyCode Joystick4Button4 = int32(0x0000019E)
  .field public static literal valuetype UnityEngine.KeyCode Joystick4Button5 = int32(0x0000019F)
  .field public static literal valuetype UnityEngine.KeyCode Joystick4Button6 = int32(0x000001A0)
  .field public static literal valuetype UnityEngine.KeyCode Joystick4Button7 = int32(0x000001A1)
  .field public static literal valuetype UnityEngine.KeyCode Joystick4Button8 = int32(0x000001A2)
  .field public static literal valuetype UnityEngine.KeyCode Joystick4Button9 = int32(0x000001A3)
  .field public static literal valuetype UnityEngine.KeyCode Joystick4Button10 = int32(0x000001A4)
  .field public static literal valuetype UnityEngine.KeyCode Joystick4Button11 = int32(0x000001A5)
  .field public static literal valuetype UnityEngine.KeyCode Joystick4Button12 = int32(0x000001A6)
  .field public static literal valuetype UnityEngine.KeyCode Joystick4Button13 = int32(0x000001A7)
  .field public static literal valuetype UnityEngine.KeyCode Joystick4Button14 = int32(0x000001A8)
  .field public static literal valuetype UnityEngine.KeyCode Joystick4Button15 = int32(0x000001A9)
  .field public static literal valuetype UnityEngine.KeyCode Joystick4Button16 = int32(0x000001AA)
  .field public static literal valuetype UnityEngine.KeyCode Joystick4Button17 = int32(0x000001AB)
  .field public static literal valuetype UnityEngine.KeyCode Joystick4Button18 = int32(0x000001AC)
  .field public static literal valuetype UnityEngine.KeyCode Joystick4Button19 = int32(0x000001AD)
  .field public static literal valuetype UnityEngine.KeyCode Joystick5Button0 = int32(0x000001AE)
  .field public static literal valuetype UnityEngine.KeyCode Joystick5Button1 = int32(0x000001AF)
  .field public static literal valuetype UnityEngine.KeyCode Joystick5Button2 = int32(0x000001B0)
  .field public static literal valuetype UnityEngine.KeyCode Joystick5Button3 = int32(0x000001B1)
  .field public static literal valuetype UnityEngine.KeyCode Joystick5Button4 = int32(0x000001B2)
  .field public static literal valuetype UnityEngine.KeyCode Joystick5Button5 = int32(0x000001B3)
  .field public static literal valuetype UnityEngine.KeyCode Joystick5Button6 = int32(0x000001B4)
  .field public static literal valuetype UnityEngine.KeyCode Joystick5Button7 = int32(0x000001B5)
  .field public static literal valuetype UnityEngine.KeyCode Joystick5Button8 = int32(0x000001B6)
  .field public static literal valuetype UnityEngine.KeyCode Joystick5Button9 = int32(0x000001B7)
  .field public static literal valuetype UnityEngine.KeyCode Joystick5Button10 = int32(0x000001B8)
  .field public static literal valuetype UnityEngine.KeyCode Joystick5Button11 = int32(0x000001B9)
  .field public static literal valuetype UnityEngine.KeyCode Joystick5Button12 = int32(0x000001BA)
  .field public static literal valuetype UnityEngine.KeyCode Joystick5Button13 = int32(0x000001BB)
  .field public static literal valuetype UnityEngine.KeyCode Joystick5Button14 = int32(0x000001BC)
  .field public static literal valuetype UnityEngine.KeyCode Joystick5Button15 = int32(0x000001BD)
  .field public static literal valuetype UnityEngine.KeyCode Joystick5Button16 = int32(0x000001BE)
  .field public static literal valuetype UnityEngine.KeyCode Joystick5Button17 = int32(0x000001BF)
  .field public static literal valuetype UnityEngine.KeyCode Joystick5Button18 = int32(0x000001C0)
  .field public static literal valuetype UnityEngine.KeyCode Joystick5Button19 = int32(0x000001C1)
  .field public static literal valuetype UnityEngine.KeyCode Joystick6Button0 = int32(0x000001C2)
  .field public static literal valuetype UnityEngine.KeyCode Joystick6Button1 = int32(0x000001C3)
  .field public static literal valuetype UnityEngine.KeyCode Joystick6Button2 = int32(0x000001C4)
  .field public static literal valuetype UnityEngine.KeyCode Joystick6Button3 = int32(0x000001C5)
  .field public static literal valuetype UnityEngine.KeyCode Joystick6Button4 = int32(0x000001C6)
  .field public static literal valuetype UnityEngine.KeyCode Joystick6Button5 = int32(0x000001C7)
  .field public static literal valuetype UnityEngine.KeyCode Joystick6Button6 = int32(0x000001C8)
  .field public static literal valuetype UnityEngine.KeyCode Joystick6Button7 = int32(0x000001C9)
  .field public static literal valuetype UnityEngine.KeyCode Joystick6Button8 = int32(0x000001CA)
  .field public static literal valuetype UnityEngine.KeyCode Joystick6Button9 = int32(0x000001CB)
  .field public static literal valuetype UnityEngine.KeyCode Joystick6Button10 = int32(0x000001CC)
  .field public static literal valuetype UnityEngine.KeyCode Joystick6Button11 = int32(0x000001CD)
  .field public static literal valuetype UnityEngine.KeyCode Joystick6Button12 = int32(0x000001CE)
  .field public static literal valuetype UnityEngine.KeyCode Joystick6Button13 = int32(0x000001CF)
  .field public static literal valuetype UnityEngine.KeyCode Joystick6Button14 = int32(0x000001D0)
  .field public static literal valuetype UnityEngine.KeyCode Joystick6Button15 = int32(0x000001D1)
  .field public static literal valuetype UnityEngine.KeyCode Joystick6Button16 = int32(0x000001D2)
  .field public static literal valuetype UnityEngine.KeyCode Joystick6Button17 = int32(0x000001D3)
  .field public static literal valuetype UnityEngine.KeyCode Joystick6Button18 = int32(0x000001D4)
  .field public static literal valuetype UnityEngine.KeyCode Joystick6Button19 = int32(0x000001D5)
  .field public static literal valuetype UnityEngine.KeyCode Joystick7Button0 = int32(0x000001D6)
  .field public static literal valuetype UnityEngine.KeyCode Joystick7Button1 = int32(0x000001D7)
  .field public static literal valuetype UnityEngine.KeyCode Joystick7Button2 = int32(0x000001D8)
  .field public static literal valuetype UnityEngine.KeyCode Joystick7Button3 = int32(0x000001D9)
  .field public static literal valuetype UnityEngine.KeyCode Joystick7Button4 = int32(0x000001DA)
  .field public static literal valuetype UnityEngine.KeyCode Joystick7Button5 = int32(0x000001DB)
  .field public static literal valuetype UnityEngine.KeyCode Joystick7Button6 = int32(0x000001DC)
  .field public static literal valuetype UnityEngine.KeyCode Joystick7Button7 = int32(0x000001DD)
  .field public static literal valuetype UnityEngine.KeyCode Joystick7Button8 = int32(0x000001DE)
  .field public static literal valuetype UnityEngine.KeyCode Joystick7Button9 = int32(0x000001DF)
  .field public static literal valuetype UnityEngine.KeyCode Joystick7Button10 = int32(0x000001E0)
  .field public static literal valuetype UnityEngine.KeyCode Joystick7Button11 = int32(0x000001E1)
  .field public static literal valuetype UnityEngine.KeyCode Joystick7Button12 = int32(0x000001E2)
  .field public static literal valuetype UnityEngine.KeyCode Joystick7Button13 = int32(0x000001E3)
  .field public static literal valuetype UnityEngine.KeyCode Joystick7Button14 = int32(0x000001E4)
  .field public static literal valuetype UnityEngine.KeyCode Joystick7Button15 = int32(0x000001E5)
  .field public static literal valuetype UnityEngine.KeyCode Joystick7Button16 = int32(0x000001E6)
  .field public static literal valuetype UnityEngine.KeyCode Joystick7Button17 = int32(0x000001E7)
  .field public static literal valuetype UnityEngine.KeyCode Joystick7Button18 = int32(0x000001E8)
  .field public static literal valuetype UnityEngine.KeyCode Joystick7Button19 = int32(0x000001E9)
  .field public static literal valuetype UnityEngine.KeyCode Joystick8Button0 = int32(0x000001EA)
  .field public static literal valuetype UnityEngine.KeyCode Joystick8Button1 = int32(0x000001EB)
  .field public static literal valuetype UnityEngine.KeyCode Joystick8Button2 = int32(0x000001EC)
  .field public static literal valuetype UnityEngine.KeyCode Joystick8Button3 = int32(0x000001ED)
  .field public static literal valuetype UnityEngine.KeyCode Joystick8Button4 = int32(0x000001EE)
  .field public static literal valuetype UnityEngine.KeyCode Joystick8Button5 = int32(0x000001EF)
  .field public static literal valuetype UnityEngine.KeyCode Joystick8Button6 = int32(0x000001F0)
  .field public static literal valuetype UnityEngine.KeyCode Joystick8Button7 = int32(0x000001F1)
  .field public static literal valuetype UnityEngine.KeyCode Joystick8Button8 = int32(0x000001F2)
  .field public static literal valuetype UnityEngine.KeyCode Joystick8Button9 = int32(0x000001F3)
  .field public static literal valuetype UnityEngine.KeyCode Joystick8Button10 = int32(0x000001F4)
  .field public static literal valuetype UnityEngine.KeyCode Joystick8Button11 = int32(0x000001F5)
  .field public static literal valuetype UnityEngine.KeyCode Joystick8Button12 = int32(0x000001F6)
  .field public static literal valuetype UnityEngine.KeyCode Joystick8Button13 = int32(0x000001F7)
  .field public static literal valuetype UnityEngine.KeyCode Joystick8Button14 = int32(0x000001F8)
  .field public static literal valuetype UnityEngine.KeyCode Joystick8Button15 = int32(0x000001F9)
  .field public static literal valuetype UnityEngine.KeyCode Joystick8Button16 = int32(0x000001FA)
  .field public static literal valuetype UnityEngine.KeyCode Joystick8Button17 = int32(0x000001FB)
  .field public static literal valuetype UnityEngine.KeyCode Joystick8Button18 = int32(0x000001FC)
  .field public static literal valuetype UnityEngine.KeyCode Joystick8Button19 = int32(0x000001FD)
} // end of class UnityEngine.KeyCode
.class public sequential ansi sealed beforefieldinit UnityEngine.Color
       extends [netstandard]System.ValueType
       implements class [netstandard]System.IEquatable`1<valuetype UnityEngine.Color>,
                  [netstandard]System.IFormattable
{
  .custom instance void [netstandard]System.Reflection.DefaultMemberAttribute::.ctor(string)
           = {string('Item')}
  .field public float32 r
  .field public float32 g
  .field public float32 b
  .field public float32 a
  .method public hidebysig specialname rtspecialname
          instance void  .ctor(float32 r,
                               float32 g,
                               float32 b,
                               float32 a) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Color::.ctor
  .method public hidebysig specialname rtspecialname
          instance void  .ctor(float32 r,
                               float32 g,
                               float32 b) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Color::.ctor
  .method public hidebysig specialname static
          valuetype UnityEngine.Color  get_white() cil managed aggressiveinlining
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Color::get_white
  .method public hidebysig specialname static
          valuetype UnityEngine.Color  get_black() cil managed aggressiveinlining
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Color::get_black
  .method public hidebysig specialname static
          valuetype UnityEngine.Color  get_clear() cil managed aggressiveinlining
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Color::get_clear
  .property callconv(8) valuetype UnityEngine.Color
          white()
  {
    .get valuetype UnityEngine.Color UnityEngine.Color::get_white()
  } // end of property Color::white
  .property callconv(8) valuetype UnityEngine.Color
          black()
  {
    .get valuetype UnityEngine.Color UnityEngine.Color::get_black()
  } // end of property Color::black
  .property callconv(8) valuetype UnityEngine.Color
          clear()
  {
    .get valuetype UnityEngine.Color UnityEngine.Color::get_clear()
  } // end of property Color::clear
} // end of class UnityEngine.Color
.class public explicit ansi sealed beforefieldinit UnityEngine.Color32
       extends [netstandard]System.ValueType
       implements [netstandard]System.IFormattable
{
  .custom instance void [netstandard]System.Reflection.DefaultMemberAttribute::.ctor(string)
           = {string('Item')}
  .field [0] public uint8 r
  .field [1] public uint8 g
  .field [2] public uint8 b
  .field [3] public uint8 a
  .method public hidebysig specialname rtspecialname
          instance void  .ctor(uint8 r,
                               uint8 g,
                               uint8 b,
                               uint8 a) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Color32::.ctor
} // end of class UnityEngine.Color32
.class public auto ansi beforefieldinit UnityEngine.ColorUtility
       extends [netstandard]System.Object
{
  .method public hidebysig static bool  TryParseHtmlString(string htmlString,
                                                           [out] valuetype UnityEngine.Color& color) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method ColorUtility::TryParseHtmlString
  .method public hidebysig static string
          ToHtmlStringRGB(valuetype UnityEngine.Color color) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method ColorUtility::ToHtmlStringRGB
} // end of class UnityEngine.ColorUtility
.class public sequential ansi sealed beforefieldinit UnityEngine.Matrix4x4
       extends [netstandard]System.ValueType
       implements class [netstandard]System.IEquatable`1<valuetype UnityEngine.Matrix4x4>,
                  [netstandard]System.IFormattable
{
  .custom instance void [netstandard]System.Reflection.DefaultMemberAttribute::.ctor(string)
           = {string('Item')}
  .field public float32 m00
  .field public float32 m10
  .field public float32 m20
  .field public float32 m30
  .field public float32 m01
  .field public float32 m11
  .field public float32 m21
  .field public float32 m31
  .field public float32 m02
  .field public float32 m12
  .field public float32 m22
  .field public float32 m32
  .field public float32 m03
  .field public float32 m13
  .field public float32 m23
  .field public float32 m33
  .method public hidebysig static valuetype UnityEngine.Matrix4x4
          TRS(valuetype UnityEngine.Vector3 pos,
              valuetype UnityEngine.Quaternion q,
              valuetype UnityEngine.Vector3 s) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Matrix4x4::TRS
  .method public hidebysig specialname instance valuetype UnityEngine.Matrix4x4
          get_inverse() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Matrix4x4::get_inverse
  .method public hidebysig specialname instance float32
          get_Item(int32 row,
                   int32 column) cil managed aggressiveinlining
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Matrix4x4::get_Item
  .method public hidebysig specialname instance void
          set_Item(int32 row,
                   int32 column,
                   float32 'value') cil managed aggressiveinlining
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Matrix4x4::set_Item
  .method public hidebysig specialname static
          valuetype UnityEngine.Matrix4x4
          op_Multiply(valuetype UnityEngine.Matrix4x4 lhs,
                      valuetype UnityEngine.Matrix4x4 rhs) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Matrix4x4::op_Multiply
  .method public hidebysig instance valuetype UnityEngine.Vector3
          MultiplyPoint3x4(valuetype UnityEngine.Vector3 point) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Matrix4x4::MultiplyPoint3x4
  .method public hidebysig instance valuetype UnityEngine.Vector3
          MultiplyVector(valuetype UnityEngine.Vector3 'vector') cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Matrix4x4::MultiplyVector
  .method public hidebysig static valuetype UnityEngine.Matrix4x4
          Scale(valuetype UnityEngine.Vector3 'vector') cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Matrix4x4::Scale
  .method public hidebysig specialname static
          valuetype UnityEngine.Matrix4x4
          get_identity() cil managed aggressiveinlining
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Matrix4x4::get_identity
  .property instance callconv(8) valuetype UnityEngine.Matrix4x4
          inverse()
  {
    .get instance valuetype UnityEngine.Matrix4x4 UnityEngine.Matrix4x4::get_inverse()
  } // end of property Matrix4x4::inverse
  .property instance callconv(8) float32 Item(int32,
                                              int32)
  {
    .get instance float32 UnityEngine.Matrix4x4::get_Item(int32,
                                                          int32)
    .set instance void UnityEngine.Matrix4x4::set_Item(int32,
                                                       int32,
                                                       float32)
  } // end of property Matrix4x4::Item
  .property callconv(8) valuetype UnityEngine.Matrix4x4
          identity()
  {
    .get valuetype UnityEngine.Matrix4x4 UnityEngine.Matrix4x4::get_identity()
  } // end of property Matrix4x4::identity
} // end of class UnityEngine.Matrix4x4
.class public sequential ansi sealed beforefieldinit UnityEngine.Vector3
       extends [netstandard]System.ValueType
       implements class [netstandard]System.IEquatable`1<valuetype UnityEngine.Vector3>,
                  [netstandard]System.IFormattable
{
  .custom instance void [netstandard]System.Reflection.DefaultMemberAttribute::.ctor(string)
           = {string('Item')}
  .field public static literal float32 kEpsilon = float32(9.9999997e-06)
  .field public static literal float32 kEpsilonNormalSqrt = float32(1.0000000e-15)
  .field public float32 x
  .field public float32 y
  .field public float32 z
  .method public hidebysig specialname instance float32
          get_Item(int32 index) cil managed aggressiveinlining
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Vector3::get_Item
  .method public hidebysig specialname instance void
          set_Item(int32 index,
                   float32 'value') cil managed aggressiveinlining
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Vector3::set_Item
  .method public hidebysig specialname rtspecialname
          instance void  .ctor(float32 x,
                               float32 y,
                               float32 z) cil managed aggressiveinlining
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Vector3::.ctor
  .method public hidebysig static valuetype UnityEngine.Vector3
          Scale(valuetype UnityEngine.Vector3 a,
                valuetype UnityEngine.Vector3 b) cil managed aggressiveinlining
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Vector3::Scale
  .method public hidebysig static valuetype UnityEngine.Vector3
          Cross(valuetype UnityEngine.Vector3 lhs,
                valuetype UnityEngine.Vector3 rhs) cil managed aggressiveinlining
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Vector3::Cross
  .method public hidebysig static float32
          Dot(valuetype UnityEngine.Vector3 lhs,
              valuetype UnityEngine.Vector3 rhs) cil managed aggressiveinlining
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Vector3::Dot
  .method public hidebysig specialname instance float32
          get_sqrMagnitude() cil managed aggressiveinlining
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Vector3::get_sqrMagnitude
  .method public hidebysig specialname static
          valuetype UnityEngine.Vector3  get_zero() cil managed aggressiveinlining
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Vector3::get_zero
  .method public hidebysig specialname static
          valuetype UnityEngine.Vector3  get_one() cil managed aggressiveinlining
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Vector3::get_one
  .method public hidebysig specialname static
          valuetype UnityEngine.Vector3  get_forward() cil managed aggressiveinlining
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Vector3::get_forward
  .method public hidebysig specialname static
          valuetype UnityEngine.Vector3  get_up() cil managed aggressiveinlining
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Vector3::get_up
  .method public hidebysig specialname static
          valuetype UnityEngine.Vector3  get_down() cil managed aggressiveinlining
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Vector3::get_down
  .method public hidebysig specialname static
          valuetype UnityEngine.Vector3  get_right() cil managed aggressiveinlining
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Vector3::get_right
  .method public hidebysig specialname static
          valuetype UnityEngine.Vector3  op_Addition(valuetype UnityEngine.Vector3 a,
                                                     valuetype UnityEngine.Vector3 b) cil managed aggressiveinlining
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Vector3::op_Addition
  .method public hidebysig specialname static
          valuetype UnityEngine.Vector3  op_Subtraction(valuetype UnityEngine.Vector3 a,
                                                        valuetype UnityEngine.Vector3 b) cil managed aggressiveinlining
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Vector3::op_Subtraction
  .method public hidebysig specialname static
          valuetype UnityEngine.Vector3  op_Multiply(valuetype UnityEngine.Vector3 a,
                                                     float32 d) cil managed aggressiveinlining
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Vector3::op_Multiply
  .method public hidebysig specialname static
          valuetype UnityEngine.Vector3  op_Division(valuetype UnityEngine.Vector3 a,
                                                     float32 d) cil managed aggressiveinlining
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Vector3::op_Division
  .method public hidebysig specialname static
          bool  op_Equality(valuetype UnityEngine.Vector3 lhs,
                            valuetype UnityEngine.Vector3 rhs) cil managed aggressiveinlining
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Vector3::op_Equality
  .method public hidebysig specialname static
          bool  op_Inequality(valuetype UnityEngine.Vector3 lhs,
                              valuetype UnityEngine.Vector3 rhs) cil managed aggressiveinlining
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Vector3::op_Inequality
  .property instance callconv(8) float32 Item(int32)
  {
    .get instance float32 UnityEngine.Vector3::get_Item(int32)
    .set instance void UnityEngine.Vector3::set_Item(int32,
                                                     float32)
  } // end of property Vector3::Item
  .property instance callconv(8) float32 sqrMagnitude()
  {
    .get instance float32 UnityEngine.Vector3::get_sqrMagnitude()
  } // end of property Vector3::sqrMagnitude
  .property callconv(8) valuetype UnityEngine.Vector3
          zero()
  {
    .get valuetype UnityEngine.Vector3 UnityEngine.Vector3::get_zero()
  } // end of property Vector3::zero
  .property callconv(8) valuetype UnityEngine.Vector3
          one()
  {
    .get valuetype UnityEngine.Vector3 UnityEngine.Vector3::get_one()
  } // end of property Vector3::one
  .property callconv(8) valuetype UnityEngine.Vector3
          forward()
  {
    .get valuetype UnityEngine.Vector3 UnityEngine.Vector3::get_forward()
  } // end of property Vector3::forward
  .property callconv(8) valuetype UnityEngine.Vector3
          up()
  {
    .get valuetype UnityEngine.Vector3 UnityEngine.Vector3::get_up()
  } // end of property Vector3::up
  .property callconv(8) valuetype UnityEngine.Vector3
          down()
  {
    .get valuetype UnityEngine.Vector3 UnityEngine.Vector3::get_down()
  } // end of property Vector3::down
  .property callconv(8) valuetype UnityEngine.Vector3
          right()
  {
    .get valuetype UnityEngine.Vector3 UnityEngine.Vector3::get_right()
  } // end of property Vector3::right
} // end of class UnityEngine.Vector3
.class public sequential ansi sealed beforefieldinit UnityEngine.Quaternion
       extends [netstandard]System.ValueType
       implements class [netstandard]System.IEquatable`1<valuetype UnityEngine.Quaternion>,
                  [netstandard]System.IFormattable
{
  .custom instance void [netstandard]System.Reflection.DefaultMemberAttribute::.ctor(string)
           = {string('Item')}
  .field public float32 x
  .field public float32 y
  .field public float32 z
  .field public float32 w
  .field public static literal float32 kEpsilon = float32(1.0000000e-06)
  .method public hidebysig static valuetype UnityEngine.Quaternion
          Inverse(valuetype UnityEngine.Quaternion rotation) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Quaternion::Inverse
  .method public hidebysig static valuetype UnityEngine.Quaternion
          AngleAxis(float32 angle,
                    valuetype UnityEngine.Vector3 axis) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Quaternion::AngleAxis
  .method public hidebysig static valuetype UnityEngine.Quaternion
          LookRotation(valuetype UnityEngine.Vector3 forward,
                       valuetype UnityEngine.Vector3 upwards) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Quaternion::LookRotation
  .method public hidebysig specialname static
          valuetype UnityEngine.Quaternion
          get_identity() cil managed aggressiveinlining
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Quaternion::get_identity
  .method public hidebysig specialname static
          valuetype UnityEngine.Quaternion
          op_Multiply(valuetype UnityEngine.Quaternion lhs,
                      valuetype UnityEngine.Quaternion rhs) cil managed aggressiveinlining
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Quaternion::op_Multiply
  .method public hidebysig specialname static
          valuetype UnityEngine.Vector3  op_Multiply(valuetype UnityEngine.Quaternion rotation,
                                                     valuetype UnityEngine.Vector3 point) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Quaternion::op_Multiply
  .method public hidebysig specialname static
          bool  op_Inequality(valuetype UnityEngine.Quaternion lhs,
                              valuetype UnityEngine.Quaternion rhs) cil managed aggressiveinlining
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Quaternion::op_Inequality
  .method public hidebysig static float32
          Angle(valuetype UnityEngine.Quaternion a,
                valuetype UnityEngine.Quaternion b) cil managed aggressiveinlining
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Quaternion::Angle
  .method public hidebysig specialname instance valuetype UnityEngine.Vector3
          get_eulerAngles() cil managed aggressiveinlining
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Quaternion::get_eulerAngles
  .method public hidebysig specialname instance void
          set_eulerAngles(valuetype UnityEngine.Vector3 'value') cil managed aggressiveinlining
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Quaternion::set_eulerAngles
  .method public hidebysig static valuetype UnityEngine.Quaternion
          Euler(float32 x,
                float32 y,
                float32 z) cil managed aggressiveinlining
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Quaternion::Euler
  .property callconv(8) valuetype UnityEngine.Quaternion
          identity()
  {
    .get valuetype UnityEngine.Quaternion UnityEngine.Quaternion::get_identity()
  } // end of property Quaternion::identity
  .property instance callconv(8) valuetype UnityEngine.Vector3
          eulerAngles()
  {
    .get instance valuetype UnityEngine.Vector3 UnityEngine.Quaternion::get_eulerAngles()
    .set instance void UnityEngine.Quaternion::set_eulerAngles(valuetype UnityEngine.Vector3)
  } // end of property Quaternion::eulerAngles
} // end of class UnityEngine.Quaternion
.class public sequential ansi sealed beforefieldinit UnityEngine.Mathf
       extends [netstandard]System.ValueType
{
  .pack 0
  .size 1
  .field public static literal float32 PI = float32(3.1415927)
  .field public static literal float32 Infinity = float32(0x7F800000)
  .field public static literal float32 NegativeInfinity = float32(0xFF800000)
  .field public static literal float32 Deg2Rad = float32(0.017453292)
  .field public static literal float32 Rad2Deg = float32(57.295780)
  .method public hidebysig static float32
          Sin(float32 f) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Mathf::Sin
  .method public hidebysig static float32
          Tan(float32 f) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Mathf::Tan
  .method public hidebysig static float32
          Asin(float32 f) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Mathf::Asin
  .method public hidebysig static float32
          Atan(float32 f) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Mathf::Atan
  .method public hidebysig static float32
          Atan2(float32 y,
                float32 x) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Mathf::Atan2
  .method public hidebysig static float32
          Sqrt(float32 f) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Mathf::Sqrt
  .method public hidebysig static float32
          Abs(float32 f) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Mathf::Abs
  .method public hidebysig static float32
          Min(float32 a,
              float32 b) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Mathf::Min
  .method public hidebysig static float32
          Max(float32 a,
              float32 b) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Mathf::Max
  .method public hidebysig static int32  Max(int32 a,
                                             int32 b) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Mathf::Max
  .method public hidebysig static int32  RoundToInt(float32 f) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Mathf::RoundToInt
  .method public hidebysig static float32
          Sign(float32 f) cil managed aggressiveinlining
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Mathf::Sign
  .method public hidebysig static float32
          Clamp(float32 'value',
                float32 min,
                float32 max) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Mathf::Clamp
  .method public hidebysig static int32  Clamp(int32 'value',
                                               int32 min,
                                               int32 max) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Mathf::Clamp
  .method public hidebysig static float32
          Clamp01(float32 'value') cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Mathf::Clamp01
} // end of class UnityEngine.Mathf
.class public sequential ansi sealed beforefieldinit UnityEngine.Vector2
       extends [netstandard]System.ValueType
       implements class [netstandard]System.IEquatable`1<valuetype UnityEngine.Vector2>,
                  [netstandard]System.IFormattable
{
  .custom instance void [netstandard]System.Reflection.DefaultMemberAttribute::.ctor(string)
           = {string('Item')}
  .field public float32 x
  .field public float32 y
  .field public static literal float32 kEpsilon = float32(9.9999997e-06)
  .field public static literal float32 kEpsilonNormalSqrt = float32(1.0000000e-15)
  .method public hidebysig specialname rtspecialname
          instance void  .ctor(float32 x,
                               float32 y) cil managed aggressiveinlining
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Vector2::.ctor
  .method public hidebysig specialname instance float32
          get_sqrMagnitude() cil managed aggressiveinlining
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Vector2::get_sqrMagnitude
  .method public hidebysig specialname static
          valuetype UnityEngine.Vector2  op_Subtraction(valuetype UnityEngine.Vector2 a,
                                                        valuetype UnityEngine.Vector2 b) cil managed aggressiveinlining
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Vector2::op_Subtraction
  .method public hidebysig specialname static
          valuetype UnityEngine.Vector2  op_Division(valuetype UnityEngine.Vector2 a,
                                                     float32 d) cil managed aggressiveinlining
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Vector2::op_Division
  .method public hidebysig specialname static
          valuetype UnityEngine.Vector2  get_zero() cil managed aggressiveinlining
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Vector2::get_zero
  .property instance callconv(8) float32 sqrMagnitude()
  {
    .get instance float32 UnityEngine.Vector2::get_sqrMagnitude()
  } // end of property Vector2::sqrMagnitude
  .property callconv(8) valuetype UnityEngine.Vector2
          zero()
  {
    .get valuetype UnityEngine.Vector2 UnityEngine.Vector2::get_zero()
  } // end of property Vector2::zero
} // end of class UnityEngine.Vector2
.class public sequential ansi sealed beforefieldinit UnityEngine.Vector4
       extends [netstandard]System.ValueType
       implements class [netstandard]System.IEquatable`1<valuetype UnityEngine.Vector4>,
                  [netstandard]System.IFormattable
{
  .custom instance void [netstandard]System.Reflection.DefaultMemberAttribute::.ctor(string)
           = {string('Item')}
  .field public static literal float32 kEpsilon = float32(9.9999997e-06)
  .field public float32 x
  .field public float32 y
  .field public float32 z
  .field public float32 w
  .method public hidebysig specialname rtspecialname
          instance void  .ctor(float32 x,
                               float32 y,
                               float32 z,
                               float32 w) cil managed aggressiveinlining
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Vector4::.ctor
  .method public hidebysig specialname static
          valuetype UnityEngine.Vector4  get_zero() cil managed aggressiveinlining
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Vector4::get_zero
  .property callconv(8) valuetype UnityEngine.Vector4
          zero()
  {
    .get valuetype UnityEngine.Vector4 UnityEngine.Vector4::get_zero()
  } // end of property Vector4::zero
} // end of class UnityEngine.Vector4
.class public sequential ansi beforefieldinit UnityEngine.ResourceRequest
       extends UnityEngine.AsyncOperation
{
  .method public hidebysig specialname instance class UnityEngine.Object
          get_asset() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method ResourceRequest::get_asset
  .property instance callconv(8) class UnityEngine.Object
          asset()
  {
    .get instance class UnityEngine.Object UnityEngine.ResourceRequest::get_asset()
  } // end of property ResourceRequest::asset
} // end of class UnityEngine.ResourceRequest
.class public auto ansi sealed beforefieldinit UnityEngine.Resources
       extends [netstandard]System.Object
{
  .method public hidebysig static class UnityEngine.Object
          Load(string path) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Resources::Load
  .method public hidebysig static class UnityEngine.Object
          Load(string path,
               class [netstandard]System.Type systemTypeInstance) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Resources::Load
  .method public hidebysig static class UnityEngine.ResourceRequest
          LoadAsync(string path) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Resources::LoadAsync
  .method public hidebysig static class UnityEngine.ResourceRequest
          LoadAsync<(UnityEngine.Object) T>(string path) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Resources::LoadAsync
} // end of class UnityEngine.Resources
.class public sequential ansi beforefieldinit UnityEngine.AsyncOperation
       extends UnityEngine.YieldInstruction
{
  .method public hidebysig specialname instance bool
          get_isDone() cil managed internalcall
  {
  } // end of method AsyncOperation::get_isDone
  .property instance callconv(8) bool isDone()
  {
    .get instance bool UnityEngine.AsyncOperation::get_isDone()
  } // end of property AsyncOperation::isDone
} // end of class UnityEngine.AsyncOperation
.class public auto ansi beforefieldinit UnityEngine.Behaviour
       extends UnityEngine.Component
{
  .method public hidebysig specialname instance bool
          get_enabled() cil managed internalcall
  {
  } // end of method Behaviour::get_enabled
  .method public hidebysig specialname instance void
          set_enabled(bool 'value') cil managed internalcall
  {
  } // end of method Behaviour::set_enabled
  .method public hidebysig specialname instance bool
          get_isActiveAndEnabled() cil managed internalcall
  {
  } // end of method Behaviour::get_isActiveAndEnabled
  .property instance callconv(8) bool enabled()
  {
    .get instance bool UnityEngine.Behaviour::get_enabled()
    .set instance void UnityEngine.Behaviour::set_enabled(bool)
  } // end of property Behaviour::enabled
  .property instance callconv(8) bool isActiveAndEnabled()
  {
    .get instance bool UnityEngine.Behaviour::get_isActiveAndEnabled()
  } // end of property Behaviour::isActiveAndEnabled
} // end of class UnityEngine.Behaviour
.class public auto ansi beforefieldinit UnityEngine.Component
       extends UnityEngine.Object
{
  .method public hidebysig specialname instance class UnityEngine.Transform
          get_transform() cil managed internalcall
  {
  } // end of method Component::get_transform
  .method public hidebysig specialname instance class UnityEngine.GameObject
          get_gameObject() cil managed internalcall
  {
  } // end of method Component::get_gameObject
  .method public hidebysig instance class UnityEngine.Component
          GetComponent(class [netstandard]System.Type 'type') cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Component::GetComponent
  .method public hidebysig instance !!T  GetComponent<T>() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Component::GetComponent
  .method public hidebysig instance class UnityEngine.Component
          GetComponent(string 'type') cil managed internalcall
  {
  } // end of method Component::GetComponent
  .method public hidebysig instance !!T  GetComponentInChildren<T>(bool includeInactive) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Component::GetComponentInChildren
  .method public hidebysig instance !!T[]
          GetComponentsInChildren<T>(bool includeInactive) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Component::GetComponentsInChildren
  .method public hidebysig instance !!T[]
          GetComponentsInChildren<T>() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Component::GetComponentsInChildren
  .property instance callconv(8) class UnityEngine.Transform
          transform()
  {
    .get instance class UnityEngine.Transform UnityEngine.Component::get_transform()
  } // end of property Component::transform
  .property instance callconv(8) class UnityEngine.GameObject
          gameObject()
  {
    .get instance class UnityEngine.GameObject UnityEngine.Component::get_gameObject()
  } // end of property Component::gameObject
} // end of class UnityEngine.Component
.class public auto ansi sealed beforefieldinit UnityEngine.GameObject
       extends UnityEngine.Object
{
  .method public hidebysig static class UnityEngine.GameObject
          CreatePrimitive(valuetype UnityEngine.PrimitiveType 'type') cil managed internalcall
  {
  } // end of method GameObject::CreatePrimitive
  .method public hidebysig instance !!T  GetComponent<T>() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method GameObject::GetComponent
  .method public hidebysig instance !!T  GetComponentInChildren<T>(bool includeInactive) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method GameObject::GetComponentInChildren
  .method public hidebysig instance !!T[]
          GetComponentsInChildren<T>(bool includeInactive) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method GameObject::GetComponentsInChildren
  .method public hidebysig instance !!T[]
          GetComponentsInChildren<T>() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method GameObject::GetComponentsInChildren
  .method public hidebysig instance class UnityEngine.Component
          AddComponent(class [netstandard]System.Type componentType) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method GameObject::AddComponent
  .method public hidebysig instance !!T  AddComponent<(UnityEngine.Component) T>() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method GameObject::AddComponent
  .method public hidebysig specialname instance class UnityEngine.Transform
          get_transform() cil managed internalcall
  {
  } // end of method GameObject::get_transform
  .method public hidebysig specialname instance int32
          get_layer() cil managed internalcall
  {
  } // end of method GameObject::get_layer
  .method public hidebysig specialname instance void
          set_layer(int32 'value') cil managed internalcall
  {
  } // end of method GameObject::set_layer
  .method public hidebysig instance void
          SetActive(bool 'value') cil managed internalcall
  {
  } // end of method GameObject::SetActive
  .method public hidebysig specialname instance bool
          get_activeSelf() cil managed internalcall
  {
  } // end of method GameObject::get_activeSelf
  .method public hidebysig specialname instance bool
          get_activeInHierarchy() cil managed internalcall
  {
  } // end of method GameObject::get_activeInHierarchy
  .method public hidebysig specialname rtspecialname
          instance void  .ctor(string name) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method GameObject::.ctor
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method GameObject::.ctor
  .method public hidebysig static class UnityEngine.GameObject
          Find(string name) cil managed internalcall
  {
  } // end of method GameObject::Find
  .method public hidebysig specialname instance valuetype UnityEngine.SceneManagement.Scene
          get_scene() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method GameObject::get_scene
  .property instance callconv(8) class UnityEngine.Transform
          transform()
  {
    .get instance class UnityEngine.Transform UnityEngine.GameObject::get_transform()
  } // end of property GameObject::transform
  .property instance callconv(8) int32 layer()
  {
    .get instance int32 UnityEngine.GameObject::get_layer()
    .set instance void UnityEngine.GameObject::set_layer(int32)
  } // end of property GameObject::layer
  .property instance callconv(8) bool activeSelf()
  {
    .get instance bool UnityEngine.GameObject::get_activeSelf()
  } // end of property GameObject::activeSelf
  .property instance callconv(8) bool activeInHierarchy()
  {
    .get instance bool UnityEngine.GameObject::get_activeInHierarchy()
  } // end of property GameObject::activeInHierarchy
  .property instance callconv(8) valuetype UnityEngine.SceneManagement.Scene
          scene()
  {
    .get instance valuetype UnityEngine.SceneManagement.Scene UnityEngine.GameObject::get_scene()
  } // end of property GameObject::scene
} // end of class UnityEngine.GameObject
.class public auto ansi beforefieldinit UnityEngine.MonoBehaviour
       extends UnityEngine.Behaviour
{
  .method public hidebysig specialname rtspecialname
          instance void  .ctor() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method MonoBehaviour::.ctor
} // end of class UnityEngine.MonoBehaviour
.class public sequential ansi beforefieldinit UnityEngine.ScriptableObject
       extends UnityEngine.Object
{
} // end of class UnityEngine.ScriptableObject
.class public auto ansi sealed UnityEngine.HideFlags
       extends [netstandard]System.Enum
{
  .custom instance void [netstandard]System.FlagsAttribute::.ctor() = {}
  .field public specialname rtspecialname int32 value__
  .field public static literal valuetype UnityEngine.HideFlags None = int32(0x00000000)
  .field public static literal valuetype UnityEngine.HideFlags HideInHierarchy = int32(0x00000001)
  .field public static literal valuetype UnityEngine.HideFlags HideInInspector = int32(0x00000002)
  .field public static literal valuetype UnityEngine.HideFlags DontSaveInEditor = int32(0x00000004)
  .field public static literal valuetype UnityEngine.HideFlags NotEditable = int32(0x00000008)
  .field public static literal valuetype UnityEngine.HideFlags DontSaveInBuild = int32(0x00000010)
  .field public static literal valuetype UnityEngine.HideFlags DontUnloadUnusedAsset = int32(0x00000020)
  .field public static literal valuetype UnityEngine.HideFlags DontSave = int32(0x00000034)
  .field public static literal valuetype UnityEngine.HideFlags HideAndDontSave = int32(0x0000003D)
} // end of class UnityEngine.HideFlags
.class public sequential ansi beforefieldinit UnityEngine.Object
       extends [netstandard]System.Object
{
  .method public hidebysig instance int32
          GetInstanceID() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Object::GetInstanceID
  .method public hidebysig virtual instance int32
          GetHashCode() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Object::GetHashCode
  .method public hidebysig virtual instance bool
          Equals(object other) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Object::Equals
  .method public hidebysig specialname instance string
          get_name() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Object::get_name
  .method public hidebysig specialname instance void
          set_name(string 'value') cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Object::set_name
  .method public hidebysig static !!T  Instantiate<(UnityEngine.Object) T>(!!T original) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Object::Instantiate
  .method public hidebysig static void  Destroy(class UnityEngine.Object obj,
                                                float32 t) cil managed internalcall
  {
  } // end of method Object::Destroy
  .method public hidebysig static void  Destroy(class UnityEngine.Object obj) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Object::Destroy
  .method public hidebysig static void  DestroyImmediate(class UnityEngine.Object obj) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Object::DestroyImmediate
  .method public hidebysig static class UnityEngine.Object[]
          FindObjectsOfType(class [netstandard]System.Type 'type') cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Object::FindObjectsOfType
  .method public hidebysig static void  DontDestroyOnLoad(class UnityEngine.Object target) cil managed internalcall
  {
  } // end of method Object::DontDestroyOnLoad
  .method public hidebysig specialname instance valuetype UnityEngine.HideFlags
          get_hideFlags() cil managed internalcall
  {
  } // end of method Object::get_hideFlags
  .method public hidebysig specialname instance void
          set_hideFlags(valuetype UnityEngine.HideFlags 'value') cil managed internalcall
  {
  } // end of method Object::set_hideFlags
  .method public hidebysig static !!T[]  FindObjectsOfType<(UnityEngine.Object) T>() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Object::FindObjectsOfType
  .method public hidebysig virtual instance string
          ToString() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Object::ToString
  .method public hidebysig specialname static
          bool  op_Equality(class UnityEngine.Object x,
                            class UnityEngine.Object y) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Object::op_Equality
  .method public hidebysig specialname static
          bool  op_Inequality(class UnityEngine.Object x,
                              class UnityEngine.Object y) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Object::op_Inequality
  .property instance callconv(8) string name()
  {
    .get instance string UnityEngine.Object::get_name()
    .set instance void UnityEngine.Object::set_name(string)
  } // end of property Object::name
  .property instance callconv(8) valuetype UnityEngine.HideFlags
          hideFlags()
  {
    .get instance valuetype UnityEngine.HideFlags UnityEngine.Object::get_hideFlags()
    .set instance void UnityEngine.Object::set_hideFlags(valuetype UnityEngine.HideFlags)
  } // end of property Object::hideFlags
} // end of class UnityEngine.Object
.class public sequential ansi beforefieldinit UnityEngine.YieldInstruction
       extends [netstandard]System.Object
{
} // end of class UnityEngine.YieldInstruction
.class interface public abstract auto ansi UnityEngine.ISerializationCallbackReceiver
{
} // end of class UnityEngine.ISerializationCallbackReceiver
.class public auto ansi beforefieldinit UnityEngine.Time
       extends [netstandard]System.Object
{
  .method public hidebysig specialname static
          float32  get_time() cil managed internalcall
  {
  } // end of method Time::get_time
  .method public hidebysig specialname static
          float32  get_timeSinceLevelLoad() cil managed internalcall
  {
  } // end of method Time::get_timeSinceLevelLoad
  .method public hidebysig specialname static
          float32  get_deltaTime() cil managed internalcall
  {
  } // end of method Time::get_deltaTime
  .method public hidebysig specialname static
          float32  get_unscaledTime() cil managed internalcall
  {
  } // end of method Time::get_unscaledTime
  .method public hidebysig specialname static
          float32  get_unscaledDeltaTime() cil managed internalcall
  {
  } // end of method Time::get_unscaledDeltaTime
  .method public hidebysig specialname static
          int32  get_frameCount() cil managed internalcall
  {
  } // end of method Time::get_frameCount
  .method public hidebysig specialname static
          float32  get_realtimeSinceStartup() cil managed internalcall
  {
  } // end of method Time::get_realtimeSinceStartup
  .method public hidebysig specialname static
          float64  get_realtimeSinceStartupAsDouble() cil managed internalcall
  {
  } // end of method Time::get_realtimeSinceStartupAsDouble
  .property callconv(8) float32 time()
  {
    .get float32 UnityEngine.Time::get_time()
  } // end of property Time::time
  .property callconv(8) float32 timeSinceLevelLoad()
  {
    .get float32 UnityEngine.Time::get_timeSinceLevelLoad()
  } // end of property Time::timeSinceLevelLoad
  .property callconv(8) float32 deltaTime()
  {
    .get float32 UnityEngine.Time::get_deltaTime()
  } // end of property Time::deltaTime
  .property callconv(8) float32 unscaledTime()
  {
    .get float32 UnityEngine.Time::get_unscaledTime()
  } // end of property Time::unscaledTime
  .property callconv(8) float32 unscaledDeltaTime()
  {
    .get float32 UnityEngine.Time::get_unscaledDeltaTime()
  } // end of property Time::unscaledDeltaTime
  .property callconv(8) int32 frameCount()
  {
    .get int32 UnityEngine.Time::get_frameCount()
  } // end of property Time::frameCount
  .property callconv(8) float32 realtimeSinceStartup()
  {
    .get float32 UnityEngine.Time::get_realtimeSinceStartup()
  } // end of property Time::realtimeSinceStartup
  .property callconv(8) float64 realtimeSinceStartupAsDouble()
  {
    .get float64 UnityEngine.Time::get_realtimeSinceStartupAsDouble()
  } // end of property Time::realtimeSinceStartupAsDouble
} // end of class UnityEngine.Time
.class public auto ansi sealed beforefieldinit UnityEngine.RectTransform
       extends UnityEngine.Transform
{
  .method public hidebysig specialname instance valuetype UnityEngine.Vector2
          get_anchorMin() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method RectTransform::get_anchorMin
  .method public hidebysig specialname instance void
          set_anchorMin(valuetype UnityEngine.Vector2 'value') cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method RectTransform::set_anchorMin
  .method public hidebysig specialname instance valuetype UnityEngine.Vector2
          get_anchorMax() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method RectTransform::get_anchorMax
  .method public hidebysig specialname instance void
          set_anchorMax(valuetype UnityEngine.Vector2 'value') cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method RectTransform::set_anchorMax
  .method public hidebysig specialname instance valuetype UnityEngine.Vector2
          get_anchoredPosition() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method RectTransform::get_anchoredPosition
  .method public hidebysig specialname instance void
          set_anchoredPosition(valuetype UnityEngine.Vector2 'value') cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method RectTransform::set_anchoredPosition
  .method public hidebysig specialname instance valuetype UnityEngine.Vector2
          get_sizeDelta() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method RectTransform::get_sizeDelta
  .method public hidebysig specialname instance void
          set_sizeDelta(valuetype UnityEngine.Vector2 'value') cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method RectTransform::set_sizeDelta
  .method public hidebysig instance void
          GetWorldCorners(valuetype UnityEngine.Vector3[] fourCornersArray) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method RectTransform::GetWorldCorners
  .property instance callconv(8) valuetype UnityEngine.Vector2
          anchorMin()
  {
    .get instance valuetype UnityEngine.Vector2 UnityEngine.RectTransform::get_anchorMin()
    .set instance void UnityEngine.RectTransform::set_anchorMin(valuetype UnityEngine.Vector2)
  } // end of property RectTransform::anchorMin
  .property instance callconv(8) valuetype UnityEngine.Vector2
          anchorMax()
  {
    .get instance valuetype UnityEngine.Vector2 UnityEngine.RectTransform::get_anchorMax()
    .set instance void UnityEngine.RectTransform::set_anchorMax(valuetype UnityEngine.Vector2)
  } // end of property RectTransform::anchorMax
  .property instance callconv(8) valuetype UnityEngine.Vector2
          anchoredPosition()
  {
    .get instance valuetype UnityEngine.Vector2 UnityEngine.RectTransform::get_anchoredPosition()
    .set instance void UnityEngine.RectTransform::set_anchoredPosition(valuetype UnityEngine.Vector2)
  } // end of property RectTransform::anchoredPosition
  .property instance callconv(8) valuetype UnityEngine.Vector2
          sizeDelta()
  {
    .get instance valuetype UnityEngine.Vector2 UnityEngine.RectTransform::get_sizeDelta()
    .set instance void UnityEngine.RectTransform::set_sizeDelta(valuetype UnityEngine.Vector2)
  } // end of property RectTransform::sizeDelta
} // end of class UnityEngine.RectTransform
.class public auto ansi beforefieldinit UnityEngine.Transform
       extends UnityEngine.Component
       implements [netstandard]System.Collections.IEnumerable
{
  .method public hidebysig specialname instance valuetype UnityEngine.Vector3
          get_position() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Transform::get_position
  .method public hidebysig specialname instance void
          set_position(valuetype UnityEngine.Vector3 'value') cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Transform::set_position
  .method public hidebysig specialname instance valuetype UnityEngine.Vector3
          get_localPosition() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Transform::get_localPosition
  .method public hidebysig specialname instance void
          set_localPosition(valuetype UnityEngine.Vector3 'value') cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Transform::set_localPosition
  .method public hidebysig specialname instance valuetype UnityEngine.Vector3
          get_eulerAngles() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Transform::get_eulerAngles
  .method public hidebysig specialname instance void
          set_eulerAngles(valuetype UnityEngine.Vector3 'value') cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Transform::set_eulerAngles
  .method public hidebysig specialname instance valuetype UnityEngine.Vector3
          get_up() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Transform::get_up
  .method public hidebysig specialname instance void
          set_up(valuetype UnityEngine.Vector3 'value') cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Transform::set_up
  .method public hidebysig specialname instance valuetype UnityEngine.Quaternion
          get_rotation() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Transform::get_rotation
  .method public hidebysig specialname instance void
          set_rotation(valuetype UnityEngine.Quaternion 'value') cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Transform::set_rotation
  .method public hidebysig specialname instance valuetype UnityEngine.Quaternion
          get_localRotation() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Transform::get_localRotation
  .method public hidebysig specialname instance void
          set_localRotation(valuetype UnityEngine.Quaternion 'value') cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Transform::set_localRotation
  .method public hidebysig specialname instance valuetype UnityEngine.Vector3
          get_localScale() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Transform::get_localScale
  .method public hidebysig specialname instance void
          set_localScale(valuetype UnityEngine.Vector3 'value') cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Transform::set_localScale
  .method public hidebysig specialname instance class UnityEngine.Transform
          get_parent() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Transform::get_parent
  .method public hidebysig specialname instance void
          set_parent(class UnityEngine.Transform 'value') cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Transform::set_parent
  .method public hidebysig instance void
          SetParent(class UnityEngine.Transform parent,
                    bool worldPositionStays) cil managed internalcall
  {
  } // end of method Transform::SetParent
  .method public hidebysig specialname instance valuetype UnityEngine.Matrix4x4
          get_worldToLocalMatrix() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Transform::get_worldToLocalMatrix
  .method public hidebysig instance void
          SetPositionAndRotation(valuetype UnityEngine.Vector3 position,
                                 valuetype UnityEngine.Quaternion rotation) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Transform::SetPositionAndRotation
  .method public hidebysig instance valuetype UnityEngine.Vector3
          TransformDirection(valuetype UnityEngine.Vector3 direction) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Transform::TransformDirection
  .method public hidebysig instance valuetype UnityEngine.Vector3
          TransformPoint(valuetype UnityEngine.Vector3 position) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Transform::TransformPoint
  .method public hidebysig instance valuetype UnityEngine.Vector3
          InverseTransformPoint(valuetype UnityEngine.Vector3 position) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Transform::InverseTransformPoint
  .method public hidebysig specialname instance int32
          get_childCount() cil managed internalcall
  {
  } // end of method Transform::get_childCount
  .method public hidebysig instance class UnityEngine.Transform
          Find(string n) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Transform::Find
  .method public hidebysig specialname instance valuetype UnityEngine.Vector3
          get_lossyScale() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Transform::get_lossyScale
  .method public hidebysig newslot virtual final
          instance class [netstandard]System.Collections.IEnumerator
          GetEnumerator() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Transform::GetEnumerator
  .property instance callconv(8) valuetype UnityEngine.Vector3
          position()
  {
    .get instance valuetype UnityEngine.Vector3 UnityEngine.Transform::get_position()
    .set instance void UnityEngine.Transform::set_position(valuetype UnityEngine.Vector3)
  } // end of property Transform::position
  .property instance callconv(8) valuetype UnityEngine.Vector3
          localPosition()
  {
    .get instance valuetype UnityEngine.Vector3 UnityEngine.Transform::get_localPosition()
    .set instance void UnityEngine.Transform::set_localPosition(valuetype UnityEngine.Vector3)
  } // end of property Transform::localPosition
  .property instance callconv(8) valuetype UnityEngine.Vector3
          eulerAngles()
  {
    .get instance valuetype UnityEngine.Vector3 UnityEngine.Transform::get_eulerAngles()
    .set instance void UnityEngine.Transform::set_eulerAngles(valuetype UnityEngine.Vector3)
  } // end of property Transform::eulerAngles
  .property instance callconv(8) valuetype UnityEngine.Vector3
          up()
  {
    .get instance valuetype UnityEngine.Vector3 UnityEngine.Transform::get_up()
    .set instance void UnityEngine.Transform::set_up(valuetype UnityEngine.Vector3)
  } // end of property Transform::up
  .property instance callconv(8) valuetype UnityEngine.Quaternion
          rotation()
  {
    .get instance valuetype UnityEngine.Quaternion UnityEngine.Transform::get_rotation()
    .set instance void UnityEngine.Transform::set_rotation(valuetype UnityEngine.Quaternion)
  } // end of property Transform::rotation
  .property instance callconv(8) valuetype UnityEngine.Quaternion
          localRotation()
  {
    .get instance valuetype UnityEngine.Quaternion UnityEngine.Transform::get_localRotation()
    .set instance void UnityEngine.Transform::set_localRotation(valuetype UnityEngine.Quaternion)
  } // end of property Transform::localRotation
  .property instance callconv(8) valuetype UnityEngine.Vector3
          localScale()
  {
    .get instance valuetype UnityEngine.Vector3 UnityEngine.Transform::get_localScale()
    .set instance void UnityEngine.Transform::set_localScale(valuetype UnityEngine.Vector3)
  } // end of property Transform::localScale
  .property instance callconv(8) class UnityEngine.Transform
          parent()
  {
    .get instance class UnityEngine.Transform UnityEngine.Transform::get_parent()
    .set instance void UnityEngine.Transform::set_parent(class UnityEngine.Transform)
  } // end of property Transform::parent
  .property instance callconv(8) valuetype UnityEngine.Matrix4x4
          worldToLocalMatrix()
  {
    .get instance valuetype UnityEngine.Matrix4x4 UnityEngine.Transform::get_worldToLocalMatrix()
  } // end of property Transform::worldToLocalMatrix
  .property instance callconv(8) int32 childCount()
  {
    .get instance int32 UnityEngine.Transform::get_childCount()
  } // end of property Transform::childCount
  .property instance callconv(8) valuetype UnityEngine.Vector3
          lossyScale()
  {
    .get instance valuetype UnityEngine.Vector3 UnityEngine.Transform::get_lossyScale()
  } // end of property Transform::lossyScale
} // end of class UnityEngine.Transform
.class public auto ansi sealed beforefieldinit UnityEngine.SpriteRenderer
       extends UnityEngine.Renderer
{
} // end of class UnityEngine.SpriteRenderer
.class public auto ansi sealed UnityEngine.Events.UnityAction`1<T0>
       extends [netstandard]System.MulticastDelegate
{
  .method public hidebysig specialname rtspecialname
          instance void  .ctor(object 'object',
                               native int 'method') runtime managed
  {
  } // end of method UnityAction`1::.ctor
  .method public hidebysig newslot virtual
          instance void  Invoke(!T0 arg0) runtime managed
  {
  } // end of method UnityAction`1::Invoke
  .method public hidebysig newslot virtual
          instance class [netstandard]System.IAsyncResult
          BeginInvoke(!T0 arg0,
                      class [netstandard]System.AsyncCallback callback,
                      object 'object') runtime managed
  {
  } // end of method UnityAction`1::BeginInvoke
  .method public hidebysig newslot virtual
          instance void  EndInvoke(class [netstandard]System.IAsyncResult result) runtime managed
  {
  } // end of method UnityAction`1::EndInvoke
} // end of class UnityEngine.Events.UnityAction`1
.class public sequential ansi serializable sealed beforefieldinit UnityEngine.SceneManagement.Scene
       extends [netstandard]System.ValueType
{
  .pack 0
  .size 1
  .method public hidebysig specialname instance int32
          get_handle() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Scene::get_handle
  .method public hidebysig specialname instance bool
          get_isLoaded() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Scene::get_isLoaded
  .property instance callconv(8) int32 handle()
  {
    .get instance int32 UnityEngine.SceneManagement.Scene::get_handle()
  } // end of property Scene::handle
  .property instance callconv(8) bool isLoaded()
  {
    .get instance bool UnityEngine.SceneManagement.Scene::get_isLoaded()
  } // end of property Scene::isLoaded
} // end of class UnityEngine.SceneManagement.Scene
.class public auto ansi beforefieldinit UnityEngine.SceneManagement.SceneManager
       extends [netstandard]System.Object
{
  .method public hidebysig static valuetype UnityEngine.SceneManagement.Scene
          GetSceneByPath(string scenePath) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method SceneManager::GetSceneByPath
  .method public hidebysig specialname static
          void  add_sceneUnloaded(class UnityEngine.Events.UnityAction`1<valuetype UnityEngine.SceneManagement.Scene> 'value') cil managed
  {
    .custom instance void [netstandard]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method SceneManager::add_sceneUnloaded
  .method public hidebysig specialname static
          void  remove_sceneUnloaded(class UnityEngine.Events.UnityAction`1<valuetype UnityEngine.SceneManagement.Scene> 'value') cil managed
  {
    .custom instance void [netstandard]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method SceneManager::remove_sceneUnloaded
  .method public hidebysig static class UnityEngine.AsyncOperation
          LoadSceneAsync(string sceneName,
                         valuetype UnityEngine.SceneManagement.LoadSceneMode mode) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method SceneManager::LoadSceneAsync
  .method public hidebysig static class UnityEngine.AsyncOperation
          UnloadSceneAsync(valuetype UnityEngine.SceneManagement.Scene scene) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method SceneManager::UnloadSceneAsync
  .event class UnityEngine.Events.UnityAction`1<valuetype UnityEngine.SceneManagement.Scene> sceneUnloaded
  {
    .addon void UnityEngine.SceneManagement.SceneManager::add_sceneUnloaded(class UnityEngine.Events.UnityAction`1<valuetype UnityEngine.SceneManagement.Scene>)
    .removeon void UnityEngine.SceneManagement.SceneManager::remove_sceneUnloaded(class UnityEngine.Events.UnityAction`1<valuetype UnityEngine.SceneManagement.Scene>)
  } // end of event SceneManager::sceneUnloaded
} // end of class UnityEngine.SceneManagement.SceneManager
.class public auto ansi sealed UnityEngine.SceneManagement.LoadSceneMode
       extends [netstandard]System.Enum
{
  .field public specialname rtspecialname int32 value__
  .field public static literal valuetype UnityEngine.SceneManagement.LoadSceneMode Single = int32(0x00000000)
  .field public static literal valuetype UnityEngine.SceneManagement.LoadSceneMode Additive = int32(0x00000001)
} // end of class UnityEngine.SceneManagement.LoadSceneMode
.class public auto ansi sealed UnityEngine.Rendering.ShadowCastingMode
       extends [netstandard]System.Enum
{
  .field public specialname rtspecialname int32 value__
  .field public static literal valuetype UnityEngine.Rendering.ShadowCastingMode Off = int32(0x00000000)
  .field public static literal valuetype UnityEngine.Rendering.ShadowCastingMode On = int32(0x00000001)
  .field public static literal valuetype UnityEngine.Rendering.ShadowCastingMode TwoSided = int32(0x00000002)
  .field public static literal valuetype UnityEngine.Rendering.ShadowCastingMode ShadowsOnly = int32(0x00000003)
} // end of class UnityEngine.Rendering.ShadowCastingMode
