using System.Collections.Generic;
using ProLeak.Core.Events;

namespace ProLeak.Core.Curated;

/// <summary>Mouse and keyboard events. Handlers observe; the game's own input still runs.</summary>
public static class InputSpecs
{
    public static readonly EventSpec Click = new("input.click", EventOrigin.Curated, new[]
    {
        CuratedFields.Field("button", FieldType.Integer, typeof(int), doc: "0 left, 1 right, 2 middle."),
        CuratedFields.Field("screen_x", FieldType.Float, typeof(float), doc: "Screen x in pixels."),
        CuratedFields.Field("screen_y", FieldType.Float, typeof(float), doc: "Screen y in pixels."),
        CuratedFields.Field("world_x", FieldType.Float, typeof(float), doc: "Map x under the cursor (NaN when nothing is hit)."),
        CuratedFields.Field("world_z", FieldType.Float, typeof(float), doc: "Map z under the cursor (NaN when nothing is hit)."),
        CuratedFields.Field("unit", FieldType.Integer, typeof(int), doc: "Unit under the cursor, None when there is none."),
    }, cancellable: false, postOnly: true, doc: "The player clicks.");

    public static readonly EventSpec Hover = new("input.hover", EventOrigin.Curated, new[]
    {
        CuratedFields.Field("unit", FieldType.Integer, typeof(int), doc: "Unit now under the cursor."),
    }, cancellable: false, postOnly: true, doc: "The cursor moves onto a unit.");

    public static readonly EventSpec Key = new("input.key", EventOrigin.Curated, new[]
    {
        CuratedFields.Field("key", FieldType.String, typeof(string), doc: "Unity KeyCode name, for example F8."),
        CuratedFields.Field("shift", FieldType.Bool, typeof(bool), doc: "Shift held."),
        CuratedFields.Field("ctrl", FieldType.Bool, typeof(bool), doc: "Control held."),
        CuratedFields.Field("alt", FieldType.Bool, typeof(bool), doc: "Alt held."),
    }, cancellable: false, postOnly: true, doc: "A key some plugin watches is pressed (also while typing in chat).");

    public static readonly EventSpec ModeTold = new("mode.told", EventOrigin.Curated, new[]
    {
        CuratedFields.Field("message", FieldType.String, typeof(string), doc: "The message's name."),
        CuratedFields.Field("data", FieldType.String, typeof(string), doc: "Its data, as JSON text."),
    }, cancellable: false, postOnly: true, doc: "The running mode's server-scope code sent this player's client a message with game.tell, from this computer or from a friend's host.");

    public static readonly EventSpec ModelHovered = new("model.hovered", EventOrigin.Curated, new[]
    {
        CuratedFields.Field("model", FieldType.String, typeof(string), doc: "The placed model's path, as its Doodad.path."),
    }, cancellable: false, postOnly: true, doc: "The cursor moves onto a pickable placed model (assets.place_unit with pickable=True).");

    public static readonly EventSpec ModelUnhovered = new("model.unhovered", EventOrigin.Curated, new[]
    {
        CuratedFields.Field("model", FieldType.String, typeof(string), doc: "The placed model's path, as its Doodad.path."),
    }, cancellable: false, postOnly: true, doc: "The cursor leaves a pickable placed model, or the model goes from under it.");

    public static readonly EventSpec ModelClicked = new("model.clicked", EventOrigin.Curated, new[]
    {
        CuratedFields.Field("model", FieldType.String, typeof(string), doc: "The placed model's path, as its Doodad.path."),
        CuratedFields.Field("button", FieldType.Integer, typeof(int), doc: "0 left, 1 right, 2 middle."),
    }, cancellable: false, postOnly: true, doc: "The player clicks a pickable placed model. The game takes the click as one on a unit: it gives no ground order.");

    public static readonly IReadOnlyList<EventSpec> All = new[] { Click, Hover, Key, ModeTold, ModelHovered, ModelUnhovered, ModelClicked };
}
