using System;
using System.Collections.Generic;
using System.Linq;

namespace ProLeak.Core.Config;

/// <summary>
/// Keys that act as Shift, Ctrl or Alt (<c>shift_key:</c>, <c>ctrl_key:</c>, <c>alt_key:</c>):
/// while one is held the game reads its modifier as held, pressed as it is pressed and released as
/// it is released, as if the player held the left one; the real modifier keys still work.
/// </summary>
public static class ModifierBinds
{
    /// <summary>The modifiers a key can act as, by their config name.</summary>
    public static readonly IReadOnlyList<string> Modifiers = new[] { "shift", "ctrl", "alt" };

    /// <summary>The Unity key each modifier presses: the left one.</summary>
    public static string KeyOf(string modifier) => modifier switch
    {
        "shift" => "LeftShift",
        "ctrl" => "LeftControl",
        "alt" => "LeftAlt",
        _ => throw new ArgumentException("no modifier " + modifier),
    };

    // The keys a bind may not take: the modifiers themselves (a modifier acting as another would
    // hold both).
    private static readonly HashSet<string> ModifierKeys = new(StringComparer.Ordinal)
    {
        "LeftShift", "RightShift", "LeftControl", "RightControl", "LeftAlt", "RightAlt", "AltGr",
        "LeftCommand", "RightCommand", "LeftApple", "RightApple", "LeftMeta", "RightMeta", "LeftWindows", "RightWindows",
    };

    /// <summary>
    /// Why <paramref name="key"/> cannot act as <paramref name="modifier"/>, or null: a modifier
    /// ProLeak knows, and a key that <paramref name="isKey"/> knows and is no modifier key. A null or
    /// empty key clears the bind.
    /// </summary>
    public static string? Refusal(string modifier, string? key, Func<string, bool> isKey)
    {
        if (!Modifiers.Contains(modifier)) { return "a key acts as shift, ctrl or alt"; }
        if (string.IsNullOrEmpty(key)) { return null; }
        if (!isKey(key!)) { return key + " is no key"; }
        return ModifierKeys.Contains(key!) ? "a modifier key cannot act as another" : null;
    }

    /// <summary>A key name as a config file may hold it: letters and digits.</summary>
    public static bool IsKeyName(string name) => name.Length > 0 && name.All(char.IsLetterOrDigit);

    /// <summary>The modifier is held: its own key or the key acting as it.</summary>
    public static bool Held(bool real, bool bound) => real || bound;

    /// <summary>
    /// The modifier goes down this frame: its own key went down, or the key acting as it went down
    /// while its own was up.
    /// </summary>
    public static bool Down(bool realDown, bool boundDown, bool realHeld) => realDown || (boundDown && !realHeld);

    /// <summary>
    /// The modifier comes up this frame: one of the two came up while the other is not held.
    /// </summary>
    public static bool Up(bool realUp, bool boundUp, bool realHeld, bool boundHeld) =>
        (realUp && !boundHeld) || (boundUp && !realHeld);
}
