using System.Collections.Generic;
using ProLeak.Core.Events;

namespace ProLeak.Core.Curated;

/// <summary>Mouse and keyboard events. Handlers observe; the game's own input still runs.</summary>
public static class InputSpecs
{
    public static readonly EventSpec Click = new("input.click", EventOrigin.Curated, new[]
    {
        new FieldSpec("button", FieldType.Integer, typeof(int), doc: "0 left, 1 right, 2 middle."),
        new FieldSpec("screen_x", FieldType.Float, typeof(float), doc: "Screen x in pixels."),
        new FieldSpec("screen_y", FieldType.Float, typeof(float), doc: "Screen y in pixels."),
        new FieldSpec("world_x", FieldType.Float, typeof(float), doc: "Map x under the cursor (NaN when nothing is hit)."),
        new FieldSpec("world_z", FieldType.Float, typeof(float), doc: "Map z under the cursor (NaN when nothing is hit)."),
        new FieldSpec("unit", FieldType.Integer, typeof(int), doc: "Unit under the cursor, -1 when none."),
    }, cancellable: false, doc: "The player clicks.");

    public static readonly EventSpec Hover = new("input.hover", EventOrigin.Curated, new[]
    {
        new FieldSpec("unit", FieldType.Integer, typeof(int), doc: "Unit now under the cursor."),
    }, cancellable: false, doc: "The cursor moves onto a unit.");

    public static readonly EventSpec Key = new("input.key", EventOrigin.Curated, new[]
    {
        new FieldSpec("key", FieldType.String, typeof(string), doc: "Unity KeyCode name, for example F8."),
        new FieldSpec("shift", FieldType.Bool, typeof(bool), doc: "Shift held."),
        new FieldSpec("ctrl", FieldType.Bool, typeof(bool), doc: "Control held."),
        new FieldSpec("alt", FieldType.Bool, typeof(bool), doc: "Alt held."),
    }, cancellable: false, doc: "A key some plugin watches is pressed (also while typing in chat).");

    public static readonly IReadOnlyList<EventSpec> All = new[] { Click, Hover, Key };
}
