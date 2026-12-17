using System;
using System.Collections.Generic;
using ProLeak.Core.Events;

namespace ProLeak.Core.Curated;

/// <summary>Fields of curated events: the field name says what a value refers to.</summary>
public static class CuratedFields
{
    private static readonly Dictionary<string, string> RefersByName = new(StringComparer.Ordinal)
    {
        ["player"] = "player", ["sender"] = "player", ["target"] = "player", ["owner"] = "player", ["bounty_receiver"] = "player", ["players"] = "player",
        ["unit"] = "unit", ["units"] = "unit", ["builder"] = "unit", ["killer"] = "unit", ["placed"] = "unit", ["king"] = "unit",
        ["team"] = "team",
        ["spell"] = "spell",
        ["mastermind"] = "mastermind", ["excluded"] = "mastermind",
        ["type"] = "unit_type", ["old_type"] = "unit_type", ["new_type"] = "unit_type",
        ["wave"] = "wave",
        ["data"] = "json",
        ["model"] = "model",
    };

    public static string RefersOf(string field) => RefersByName.TryGetValue(field, out var r) ? r : "";

    public static FieldSpec Field(string name, FieldType type, Type clr, string doc = "") =>
        new(name, type, clr, doc: doc, refers: RefersOf(name));
}
