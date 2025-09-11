using ProLeak.Core.Events;

namespace ProLeak.Core.Curated;

/// <summary>Unit lifecycle events, raised from the client's own unit callbacks.</summary>
public static class UnitSpecs
{
    public static readonly EventSpec Spawned = new("unit.spawned", EventOrigin.Curated, new[]
    {
        new FieldSpec("unit", FieldType.Integer, typeof(int), doc: "Unit id (reused after the unit dies)."),
        new FieldSpec("type", FieldType.String, typeof(string), doc: "Unit type id, for example pirate_skeleton_unit_id."),
        new FieldSpec("owner", FieldType.Integer, typeof(int), doc: "Owning player slot."),
        new FieldSpec("x", FieldType.Float, typeof(float), doc: "Map x position."),
        new FieldSpec("z", FieldType.Float, typeof(float), doc: "Map z position."),
    }, cancellable: false, doc: "A unit appears on the map (tower, fighter, mercenary, wave unit, king).");

    public static readonly EventSpec Died = new("unit.died", EventOrigin.Curated, new[]
    {
        new FieldSpec("unit", FieldType.Integer, typeof(int), doc: "Unit id."),
        new FieldSpec("killer", FieldType.Integer, typeof(int), doc: "Killing unit id."),
        new FieldSpec("bounty", FieldType.Integer, typeof(int), doc: "Gold bounty paid."),
        new FieldSpec("bounty_receiver", FieldType.Integer, typeof(int), doc: "Player slot that got the bounty."),
        new FieldSpec("tower", FieldType.Integer, typeof(int), doc: "For a wave fighter, the tower it fights for (the unit tower.built named); else -1."),
    }, cancellable: false, doc: "A unit dies.");

    public static readonly EventSpec TowerBuilt = new("tower.built", EventOrigin.Curated, new[]
    {
        new FieldSpec("player", FieldType.Integer, typeof(int), doc: "Player slot that placed it."),
        new FieldSpec("unit", FieldType.Integer, typeof(int), doc: "Unit id of the placed tower. In waves its fighter is another unit."),
        new FieldSpec("type", FieldType.String, typeof(string), doc: "Unit type id, for example mudman_unit_id."),
        new FieldSpec("x", FieldType.Float, typeof(float), doc: "Map x position."),
        new FieldSpec("z", FieldType.Float, typeof(float), doc: "Map z position."),
    }, cancellable: false, doc: "A player places a fighter on their grid (any player).");
}
