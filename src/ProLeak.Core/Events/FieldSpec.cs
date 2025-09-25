using System;
using System.Collections.Generic;
using System.Linq;

namespace ProLeak.Core.Events;

public enum FieldType { Bool, Integer, Float, String, Enum, Object, List }

public sealed class FieldSpec
{
    public FieldSpec(string name, FieldType type, Type clrType, bool editable = false, bool cosmetic = false,
        IReadOnlyList<string>? enumNames = null, string doc = "", string refers = "")
    {
        if (editable && (type == FieldType.Object || type == FieldType.List))
        {
            throw new ArgumentException($"{name}: object and list fields are read-only");
        }
        Name = name;
        Type = type;
        ClrType = clrType;
        Editable = editable;
        Cosmetic = cosmetic;
        EnumNames = enumNames ?? Array.Empty<string>();
        Doc = doc;
        Refers = refers;
    }

    /// <summary>
    /// What the value names, so the Python side can hand an object: "player" (a slot), "unit" (an
    /// id), "team", "spell", "mastermind" (ids), "unit_type" or "wave" (kept as is, with
    /// <c>ev.info</c> giving the data record); empty for plain values.
    /// </summary>
    public string Refers { get; }

    public string Name { get; }
    public FieldType Type { get; }
    public Type ClrType { get; }
    public bool Editable { get; }
    public bool Cosmetic { get; }
    public IReadOnlyList<string> EnumNames { get; }
    public string Doc { get; }

    /// <summary>Converts a value from a handler to the field's CLR type, or throws FieldTypeException.</summary>
    public object? Coerce(object? value)
    {
        switch (Type)
        {
            case FieldType.String:
                if (value == null || value is string) { return value; }
                throw new FieldTypeException(Name, "str or None", value);
            case FieldType.Bool:
                if (value is bool) { return value; }
                throw new FieldTypeException(Name, "bool", value);
            case FieldType.Integer:
                if (value == null || value is bool || !IsIntegral(value)) { throw new FieldTypeException(Name, "int", value); }
                try { return Convert.ChangeType(value, ClrType, System.Globalization.CultureInfo.InvariantCulture); }
                catch (OverflowException) { throw new FieldTypeException(Name, $"int in range of {ClrType.Name}", value); }
            case FieldType.Float:
                if (value == null || value is bool || !(IsIntegral(value) || value is double || value is float))
                {
                    throw new FieldTypeException(Name, "float", value);
                }
                return Convert.ChangeType(value, ClrType, System.Globalization.CultureInfo.InvariantCulture);
            case FieldType.Enum:
                if (value is string s && EnumNames.Contains(s))
                {
                    return ClrType.IsEnum ? Enum.Parse(ClrType, s) : s;
                }
                if (value != null && !(value is bool) && IsIntegral(value) && ClrType.IsEnum)
                {
                    var e = Enum.ToObject(ClrType, value);
                    if (Enum.IsDefined(ClrType, e)) { return e; }
                }
                throw new FieldTypeException(Name, "one of " + string.Join(", ", EnumNames), value);
            default:
                throw new FieldTypeException(Name, "nothing (read-only)", value);
        }
    }

    private static bool IsIntegral(object v) =>
        v is sbyte || v is byte || v is short || v is ushort || v is int || v is uint || v is long || v is ulong;
}
