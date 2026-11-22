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
.assembly UnityEngine.TerrainModule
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
.module UnityEngine.TerrainModule.dll
.imagebase 0x00400000
.file alignment 0x00000200
.stackreserve 0x00100000
.subsystem 0x0003       // WINDOWS_CUI
.corflags 0x00000001    //  ILONLY
.class public auto ansi sealed beforefieldinit UnityEngine.Terrain
       extends [UnityEngine.CoreModule]UnityEngine.Behaviour
{
  .method public hidebysig specialname instance class UnityEngine.TerrainData
          get_terrainData() cil managed internalcall
  {
  } // end of method Terrain::get_terrainData
  .method public hidebysig specialname instance void
          set_terrainData(class UnityEngine.TerrainData 'value') cil managed internalcall
  {
  } // end of method Terrain::set_terrainData
  .method public hidebysig specialname instance bool
          get_drawHeightmap() cil managed internalcall
  {
  } // end of method Terrain::get_drawHeightmap
  .method public hidebysig specialname instance void
          set_drawHeightmap(bool 'value') cil managed internalcall
  {
  } // end of method Terrain::set_drawHeightmap
  .method public hidebysig specialname instance bool
          get_drawTreesAndFoliage() cil managed internalcall
  {
  } // end of method Terrain::get_drawTreesAndFoliage
  .method public hidebysig specialname instance void
          set_drawTreesAndFoliage(bool 'value') cil managed internalcall
  {
  } // end of method Terrain::set_drawTreesAndFoliage
  .method public hidebysig instance valuetype [UnityEngine.CoreModule]UnityEngine.Vector3
          GetPosition() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method Terrain::GetPosition
  .method public hidebysig specialname static
          class UnityEngine.Terrain  get_activeTerrain() cil managed internalcall
  {
  } // end of method Terrain::get_activeTerrain
  .method public hidebysig specialname static
          class UnityEngine.Terrain[]  get_activeTerrains() cil managed internalcall
  {
  } // end of method Terrain::get_activeTerrains
  .property instance callconv(8) class UnityEngine.TerrainData
          terrainData()
  {
    .get instance class UnityEngine.TerrainData UnityEngine.Terrain::get_terrainData()
    .set instance void UnityEngine.Terrain::set_terrainData(class UnityEngine.TerrainData)
  } // end of property Terrain::terrainData
  .property instance callconv(8) bool drawHeightmap()
  {
    .get instance bool UnityEngine.Terrain::get_drawHeightmap()
    .set instance void UnityEngine.Terrain::set_drawHeightmap(bool)
  } // end of property Terrain::drawHeightmap
  .property instance callconv(8) bool drawTreesAndFoliage()
  {
    .get instance bool UnityEngine.Terrain::get_drawTreesAndFoliage()
    .set instance void UnityEngine.Terrain::set_drawTreesAndFoliage(bool)
  } // end of property Terrain::drawTreesAndFoliage
  .property callconv(8) class UnityEngine.Terrain
          activeTerrain()
  {
    .get class UnityEngine.Terrain UnityEngine.Terrain::get_activeTerrain()
  } // end of property Terrain::activeTerrain
  .property callconv(8) class UnityEngine.Terrain[]
          activeTerrains()
  {
    .get class UnityEngine.Terrain[] UnityEngine.Terrain::get_activeTerrains()
  } // end of property Terrain::activeTerrains
} // end of class UnityEngine.Terrain
.class public sequential ansi sealed beforefieldinit UnityEngine.TreePrototype
       extends [netstandard]System.Object
{
  .method public hidebysig specialname instance class [UnityEngine.CoreModule]UnityEngine.GameObject
          get_prefab() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method TreePrototype::get_prefab
  .method public hidebysig specialname instance void
          set_prefab(class [UnityEngine.CoreModule]UnityEngine.GameObject 'value') cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method TreePrototype::set_prefab
  .property instance callconv(8) class [UnityEngine.CoreModule]UnityEngine.GameObject
          prefab()
  {
    .get instance class [UnityEngine.CoreModule]UnityEngine.GameObject UnityEngine.TreePrototype::get_prefab()
    .set instance void UnityEngine.TreePrototype::set_prefab(class [UnityEngine.CoreModule]UnityEngine.GameObject)
  } // end of property TreePrototype::prefab
} // end of class UnityEngine.TreePrototype
.class public sequential ansi sealed beforefieldinit UnityEngine.TreeInstance
       extends [netstandard]System.ValueType
{
  .field public valuetype [UnityEngine.CoreModule]UnityEngine.Vector3 position
  .field public float32 widthScale
  .field public float32 heightScale
  .field public float32 rotation
  .field public valuetype [UnityEngine.CoreModule]UnityEngine.Color32 color
  .field public valuetype [UnityEngine.CoreModule]UnityEngine.Color32 lightmapColor
  .field public int32 prototypeIndex
} // end of class UnityEngine.TreeInstance
.class public auto ansi sealed beforefieldinit UnityEngine.TerrainData
       extends [UnityEngine.CoreModule]UnityEngine.Object
{
  .method public hidebysig specialname instance valuetype [UnityEngine.CoreModule]UnityEngine.Vector3
          get_size() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method TerrainData::get_size
  .method public hidebysig specialname instance void
          set_size(valuetype [UnityEngine.CoreModule]UnityEngine.Vector3 'value') cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method TerrainData::set_size
  .method public hidebysig specialname instance valuetype UnityEngine.TreeInstance[]
          get_treeInstances() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method TerrainData::get_treeInstances
  .method public hidebysig specialname instance void
          set_treeInstances(valuetype UnityEngine.TreeInstance[] 'value') cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method TerrainData::set_treeInstances
  .method public hidebysig specialname instance int32
          get_treeInstanceCount() cil managed internalcall
  {
  } // end of method TerrainData::get_treeInstanceCount
  .method public hidebysig specialname instance class UnityEngine.TreePrototype[]
          get_treePrototypes() cil managed internalcall
  {
  } // end of method TerrainData::get_treePrototypes
  .method public hidebysig specialname instance void
          set_treePrototypes(class UnityEngine.TreePrototype[] 'value') cil managed internalcall
  {
  } // end of method TerrainData::set_treePrototypes
  .property instance callconv(8) valuetype [UnityEngine.CoreModule]UnityEngine.Vector3
          size()
  {
    .get instance valuetype [UnityEngine.CoreModule]UnityEngine.Vector3 UnityEngine.TerrainData::get_size()
    .set instance void UnityEngine.TerrainData::set_size(valuetype [UnityEngine.CoreModule]UnityEngine.Vector3)
  } // end of property TerrainData::size
  .property instance callconv(8) valuetype UnityEngine.TreeInstance[]
          treeInstances()
  {
    .get instance valuetype UnityEngine.TreeInstance[] UnityEngine.TerrainData::get_treeInstances()
    .set instance void UnityEngine.TerrainData::set_treeInstances(valuetype UnityEngine.TreeInstance[])
  } // end of property TerrainData::treeInstances
  .property instance callconv(8) int32 treeInstanceCount()
  {
    .get instance int32 UnityEngine.TerrainData::get_treeInstanceCount()
  } // end of property TerrainData::treeInstanceCount
  .property instance callconv(8) class UnityEngine.TreePrototype[]
          treePrototypes()
  {
    .get instance class UnityEngine.TreePrototype[] UnityEngine.TerrainData::get_treePrototypes()
    .set instance void UnityEngine.TerrainData::set_treePrototypes(class UnityEngine.TreePrototype[])
  } // end of property TerrainData::treePrototypes
} // end of class UnityEngine.TerrainData
