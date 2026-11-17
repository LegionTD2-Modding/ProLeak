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
.assembly extern System.Xml
{
  .publickeytoken = (B7 7A 5C 56 19 34 E0 89 )                         // .z\V.4..
  .ver 2:0:0:0
}
.assembly extern Ionic.Zip
{
  .publickeytoken = (ED BE 51 AD 94 2A 3F 5C )                         // ..Q..*?\
  .ver 1:9:1:8
}
.assembly GameData
{
  .custom instance void [System.Core]System.Runtime.CompilerServices.ExtensionAttribute::.ctor()
           = {}
  .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilationRelaxationsAttribute::.ctor(int32)
           = {int32(8)}
  .custom instance void [mscorlib]System.Runtime.CompilerServices.RuntimeCompatibilityAttribute::.ctor()
           = {property bool 'WrapNonExceptionThrows' = bool(true)}
  .custom instance void [mscorlib]System.Runtime.CompilerServices.ReferenceAssemblyAttribute::.ctor()
           = {}
  .hash algorithm 0x00008004
  .ver 1:0:0:0
}
.module GameData.dll
.imagebase 0x00400000
.file alignment 0x00000200
.stackreserve 0x00100000
.subsystem 0x0003       // WINDOWS_CUI
.corflags 0x00000001    //  ILONLY
.class public sequential ansi sealed beforefieldinit aag.GameData.Reader.FieldKey
       extends [mscorlib]System.ValueType
{
  .field public initonly string module
  .field public initonly string entity
  .field public initonly string 'field'
} // end of class aag.GameData.Reader.FieldKey
.class public auto ansi beforefieldinit aag.GameData.Reader.FieldTable
       extends [mscorlib]System.Object
{
  .method public hidebysig instance int32
          GetKeyCount() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method FieldTable::GetKeyCount
  .method public hidebysig instance bool
          ContainsKey(string moduleName,
                      string entityName,
                      string fieldName) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method FieldTable::ContainsKey
  .method public hidebysig instance class aag.GameData.Reader.FieldValue
          Get(string moduleName,
              string entityName,
              string fieldName) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method FieldTable::Get
} // end of class aag.GameData.Reader.FieldTable
.class public auto ansi beforefieldinit aag.GameData.Reader.FieldValue
       extends [mscorlib]System.Object
{
  .method public hidebysig specialname instance string
          get_Value() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method FieldValue::get_Value
  .method public hidebysig specialname instance void
          set_Value(string 'value') cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method FieldValue::set_Value
  .method public hidebysig specialname static
          bool  op_Implicit(class aag.GameData.Reader.FieldValue val) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method FieldValue::op_Implicit
  .method public hidebysig specialname static
          int32  op_Implicit(class aag.GameData.Reader.FieldValue val) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method FieldValue::op_Implicit
  .method public hidebysig specialname static
          float32  op_Implicit(class aag.GameData.Reader.FieldValue val) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method FieldValue::op_Implicit
  .method public hidebysig specialname static
          string  op_Implicit(class aag.GameData.Reader.FieldValue val) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method FieldValue::op_Implicit
  .method public hidebysig instance class [mscorlib]System.Collections.Generic.List`1<string>
          ToStringList() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method FieldValue::ToStringList
  .property instance callconv(8) string Value()
  {
    .get instance string aag.GameData.Reader.FieldValue::get_Value()
    .set instance void aag.GameData.Reader.FieldValue::set_Value(string)
  } // end of property FieldValue::Value
} // end of class aag.GameData.Reader.FieldValue
.class public abstract auto ansi sealed beforefieldinit aag.GameData.Reader.ReaderApi
       extends [mscorlib]System.Object
{
  .method public hidebysig specialname static
          bool  get_Loaded() cil managed
  {
    .custom instance void [mscorlib]System.Runtime.CompilerServices.CompilerGeneratedAttribute::.ctor()
             = {}
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method ReaderApi::get_Loaded
  .method public hidebysig static class aag.GameData.Reader.FieldTable
          GetDataTable() cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method ReaderApi::GetDataTable
  .method public hidebysig static class [mscorlib]System.Collections.Generic.IList`1<string>
          GetModuleEntities(string moduleName) cil managed
  {
    .maxstack  8
    IL_0000:  ldnull
    IL_0001:  throw
  } // end of method ReaderApi::GetModuleEntities
  .property callconv(8) bool Loaded()
  {
    .get bool aag.GameData.Reader.ReaderApi::get_Loaded()
  } // end of property ReaderApi::Loaded
} // end of class aag.GameData.Reader.ReaderApi
.class public auto ansi sealed aag.GameData.Actions.OrderStrings
       extends [mscorlib]System.Enum
{
  .field public specialname rtspecialname int32 value__
  .field public static literal valuetype aag.GameData.Actions.OrderStrings None = int32(0x00000000)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings Attack = int32(0x00000001)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings Move = int32(0x00000002)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings AttackMove = int32(0x00000003)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings AttackMoveApproachTarget = int32(0x00000004)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings TowerAutoAttack = int32(0x00000005)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings HoldPosition = int32(0x00000006)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings Build = int32(0x00000007)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings Sell = int32(0x00000008)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings Cancel = int32(0x00000009)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings CancelUpgrade = int32(0x0000000A)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings Harvest = int32(0x0000000B)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings Deliver = int32(0x0000000C)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings AcceptMythium = int32(0x0000000D)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings AcceptGold = int32(0x0000000E)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings SimpleAura = int32(0x0000000F)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings Bash = int32(0x00000010)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings BounceAttack = int32(0x00000011)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings EmpoweredAttack = int32(0x00000012)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings SplashAttack = int32(0x00000013)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings VioletWind = int32(0x00000014)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings NaturesTouch = int32(0x00000015)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings SummonChaosHound = int32(0x00000016)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings ConjureDragon = int32(0x00000017)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings RaiseImp = int32(0x00000018)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings SkullStew = int32(0x00000019)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings BloodRush = int32(0x0000001A)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings ManaShield = int32(0x0000001B)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings Overheat = int32(0x0000001C)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings Fatality = int32(0x0000001D)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings Necromancy = int32(0x0000001E)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings MagneticAccelerator = int32(0x0000001F)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings Anaphylaxis = int32(0x00000020)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings Frenzy = int32(0x00000021)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings CrushingBlow = int32(0x00000022)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings StoneForm = int32(0x00000023)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings Mindwarp = int32(0x00000024)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings Shrapnel = int32(0x00000025)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings Hotblood = int32(0x00000026)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings RangedDamageReduction = int32(0x00000027)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings SpellDamageReduction = int32(0x00000028)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings AutoAttackDamageReduction = int32(0x00000029)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings KillingSpree = int32(0x0000002A)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings Wither = int32(0x0000002B)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings GiantSlayer = int32(0x0000002C)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings Thorns = int32(0x0000002D)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings RampingDamage = int32(0x0000002E)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings Sacrifice = int32(0x0000002F)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings Hero = int32(0x00000030)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings Ambush = int32(0x00000031)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings Oracle = int32(0x00000032)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings JuiceUp = int32(0x00000033)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings Generator = int32(0x00000034)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings IonicForce = int32(0x00000035)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings CellRegrowth = int32(0x00000036)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings Icewind = int32(0x00000037)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings SearingArrows = int32(0x00000038)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings GiantSlayerCurrentHealth = int32(0x00000039)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings Delicacy = int32(0x0000003A)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings ExplodeOnAttackTargetDeath = int32(0x0000003B)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings Adapt = int32(0x0000003C)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings FishermanTraining = int32(0x0000003D)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings ManaTransferOnUpgrade = int32(0x0000003E)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings EliteFisherman = int32(0x0000003F)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings BigGameHunter = int32(0x00000040)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings Intellect = int32(0x00000041)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings Incubation = int32(0x00000042)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings SplitOnDeath = int32(0x00000043)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings BurstAttack = int32(0x00000044)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings SearchForTreasure = int32(0x00000045)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings SearchForTreasureEffect = int32(0x00000046)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings LevelUp = int32(0x00000047)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings Acrobatics = int32(0x00000048)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings SearchForTreasureUndo = int32(0x00000049)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings Dominion = int32(0x0000004A)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings ChainHeal = int32(0x0000004B)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings GaiaShield = int32(0x0000004C)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings Immolation = int32(0x0000004D)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings Stampede = int32(0x0000004E)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings LightningHammer = int32(0x0000004F)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings ExplodeOnDeath = int32(0x00000050)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings AncientPower = int32(0x00000051)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings SilentScream = int32(0x00000052)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings Bipolar = int32(0x00000053)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings SpiritOffering = int32(0x00000054)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings ArmWithShuriken = int32(0x00000055)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings ManaTransferOnBecomesFighter = int32(0x00000056)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings ResetManaOnBecomesTower = int32(0x00000057)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings ThrowShuriken = int32(0x00000058)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings Evasion = int32(0x00000059)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings BloodPrice = int32(0x0000005A)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings DimensionalRift = int32(0x0000005B)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings ActivateRageMode = int32(0x0000005C)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings ManaBlessing = int32(0x0000005D)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings Plunder = int32(0x0000005E)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings ManaBurn = int32(0x0000005F)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings DisableManaRegen = int32(0x00000060)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings Aegis = int32(0x00000061)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings FullThrottle = int32(0x00000062)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings SplashAttackAroundMe = int32(0x00000063)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings MetalForm = int32(0x00000064)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings EarlyHarvest = int32(0x00000065)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings Superbloom = int32(0x00000066)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings SimpleBuff = int32(0x00000067)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings MythiumOnAttack = int32(0x00000068)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings Shadowbreeder = int32(0x00000069)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings Tenacity = int32(0x0000006A)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings Exuberance = int32(0x0000006B)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings Devotion = int32(0x0000006C)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings ForbiddenFruit = int32(0x0000006D)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings EMP = int32(0x0000006E)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings CompoundInterest = int32(0x0000006F)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings ShortSelling = int32(0x00000070)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings PotOHoney = int32(0x00000071)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings SecretStash = int32(0x00000072)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings Champion = int32(0x00000073)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings UndoSpiritOffering = int32(0x00000074)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings ExecutionerExecute = int32(0x00000075)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings DivineBlessing = int32(0x00000076)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings Executioner = int32(0x00000077)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings GlacialTouch = int32(0x00000078)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings Magician = int32(0x00000079)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings Protector = int32(0x0000007A)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings Pulverizer = int32(0x0000007B)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings Sorcerer = int32(0x0000007C)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings Titan = int32(0x0000007D)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings Vampire = int32(0x0000007E)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings Villain = int32(0x0000007F)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings Wolverine = int32(0x00000080)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings Artillery = int32(0x00000081)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings AtomicAcceleration = int32(0x00000082)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings RadiantShielding = int32(0x00000083)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings TriumOfPower = int32(0x00000084)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings Rage = int32(0x00000085)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings Reposition = int32(0x00000086)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings Evolve = int32(0x00000087)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings UndoSpell = int32(0x00000088)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings RotatingPotions = int32(0x00000089)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings RotatingPotionHeal = int32(0x0000008A)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings RotatingPotionMana = int32(0x0000008B)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings RotatingPotionAtkSpd = int32(0x0000008C)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings Sniper = int32(0x0000008D)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings PortalOfTrash = int32(0x0000008E)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings Buzzinator = int32(0x0000008F)
  .field public static literal valuetype aag.GameData.Actions.OrderStrings EternalFlame = int32(0x00000090)
} // end of class aag.GameData.Actions.OrderStrings
