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
        CuratedFields.Field("data", FieldType.String, typeof(string), doc: "Its data, sent as JSON text."),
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

    public static readonly EventSpec TooltipShown = new("tooltip.shown", EventOrigin.Curated, new[]
    {
        CuratedFields.Field("action", FieldType.Integer, typeof(int), doc: "The HUD action whose tooltip shows: a button of the bottom bar (a fighter, a mercenary, an upgrade, a king upgrade)."),
        CuratedFields.Field("header", FieldType.String, typeof(string), doc: "Its title, as plain text."),
        CuratedFields.Field("subheader", FieldType.String, typeof(string), doc: "Its second line, as plain text."),
        CuratedFields.Field("text", FieldType.String, typeof(string), doc: "Its text, as plain text."),
        CuratedFields.Field("long_text", FieldType.String, typeof(string), doc: "Its extended text (what Ctrl shows), as plain text; empty when it has none."),
    }, cancellable: false, postOnly: true, doc: "The tooltip of a HUD action shows (the cursor moves onto its button). ui.extend_tooltip shows its extended text.");

    public static readonly EventSpec TooltipHidden = new("tooltip.hidden", EventOrigin.Curated, new[]
    {
        CuratedFields.Field("action", FieldType.Integer, typeof(int), doc: "The HUD action whose tooltip went."),
    }, cancellable: false, postOnly: true, doc: "The tooltip of a HUD action goes (the cursor leaves its button).");

    public static readonly IReadOnlyList<EventSpec> All = new[] { Click, Hover, Key, ModeTold, ModelHovered, ModelUnhovered, ModelClicked, TooltipShown, TooltipHidden };
}
