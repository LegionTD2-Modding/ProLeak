using ProLeak.Core.Events;

namespace ProLeak.Core.Curated;

/// <summary>Unit lifecycle events, raised from the client's own unit callbacks.</summary>
public static class UnitSpecs
{
    public static readonly EventSpec Spawned = new("unit.spawned", EventOrigin.Curated, new[]
    {
        CuratedFields.Field("unit", FieldType.Integer, typeof(int), doc: "Unit id (reused after the unit dies)."),
        CuratedFields.Field("type", FieldType.String, typeof(string), doc: "Unit type id, for example pirate_skeleton_unit_id."),
        CuratedFields.Field("owner", FieldType.Integer, typeof(int), doc: "Owning player slot."),
        CuratedFields.Field("x", FieldType.Float, typeof(float), doc: "Map x position where the unit came in."),
        CuratedFields.Field("z", FieldType.Float, typeof(float), doc: "Map z position where the unit came in."),
    }, cancellable: false, postOnly: true, doc: "A unit appears on the map: a placed fighter, a wave fighter, a mercenary, a wave unit, a worker or a king.");

    public static readonly EventSpec Died = new("unit.died", EventOrigin.Curated, new[]
    {
        CuratedFields.Field("unit", FieldType.Integer, typeof(int), doc: "Unit id."),
        CuratedFields.Field("killer", FieldType.Integer, typeof(int), doc: "Killing unit id."),
        CuratedFields.Field("bounty", FieldType.Integer, typeof(int), doc: "Gold bounty paid."),
        CuratedFields.Field("bounty_receiver", FieldType.Integer, typeof(int), doc: "Player slot that got the bounty."),
        CuratedFields.Field("placed", FieldType.Integer, typeof(int), doc: "For a wave fighter, the placed fighter it fights for (the unit unit.built named); else -1."),
    }, cancellable: false, postOnly: true, doc: "A unit dies.");

    public static readonly EventSpec TowerBuilt = new("unit.built", EventOrigin.Curated, new[]
    {
        CuratedFields.Field("player", FieldType.Integer, typeof(int), doc: "Player slot that placed it."),
        CuratedFields.Field("unit", FieldType.Integer, typeof(int), doc: "Unit id of the placed fighter. In waves another unit fights for it."),
        CuratedFields.Field("type", FieldType.String, typeof(string), doc: "Unit type id, for example mudman_unit_id."),
        CuratedFields.Field("x", FieldType.Float, typeof(float), doc: "Map x position."),
        CuratedFields.Field("z", FieldType.Float, typeof(float), doc: "Map z position."),
    }, cancellable: false, postOnly: true, doc: "A player places a fighter on their grid (any player).");

    public static readonly EventSpec TowerSold = new("unit.sold", EventOrigin.Curated, new[]
    {
        CuratedFields.Field("player", FieldType.Integer, typeof(int), doc: "Owner slot."),
        CuratedFields.Field("unit", FieldType.Integer, typeof(int), doc: "Unit id of the placed fighter."),
        CuratedFields.Field("type", FieldType.String, typeof(string), doc: "Unit type id."),
    }, cancellable: false, postOnly: true, doc: "A placed fighter of yours or a teammate's left the grid: sold, or removed by the game.");

    public static readonly EventSpec FighterDied = new("fighter.died", EventOrigin.Curated, new[]
    {
        CuratedFields.Field("unit", FieldType.Integer, typeof(int), doc: "The wave fighter that died."),
        CuratedFields.Field("placed", FieldType.Integer, typeof(int), doc: "The placed fighter it fought for."),
        CuratedFields.Field("player", FieldType.Integer, typeof(int), doc: "Owner slot."),
        CuratedFields.Field("wave", FieldType.Integer, typeof(int), doc: "Wave."),
    }, cancellable: false, postOnly: true, doc: "A fighter died during a wave (it comes back for the next one).");
}
