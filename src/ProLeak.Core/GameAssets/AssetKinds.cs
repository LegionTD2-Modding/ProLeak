using System;

namespace ProLeak.Core.GameAssets;

/// <summary>
/// What may take the place of the game's asset at a path. The game casts what it finds there to
/// the kind it loads (a model to its object, a sound to its clip), so a replacement of another
/// kind breaks every use of the path.
/// </summary>
public static class AssetKinds
{
    /// <summary>
    /// The replacement for a path whose own asset is a <paramref name="kind"/>:
    /// <paramref name="found"/> when it is one, else what <paramref name="asKind"/> finds of that
    /// kind at the source; null when neither fits. Without a <paramref name="kind"/> (the game has
    /// nothing there), whatever was found.
    /// </summary>
    public static T? Fit<T>(T? found, Type? kind, Func<Type, T?> asKind) where T : class
    {
        if (kind == null || (found != null && kind.IsInstanceOfType(found))) { return found; }
        var typed = asKind(kind);
        return typed != null && kind.IsInstanceOfType(typed) ? typed : null;
    }
}
