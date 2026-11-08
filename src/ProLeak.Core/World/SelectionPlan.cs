using System;
using System.Collections.Generic;
using System.Linq;

namespace ProLeak.Core.World;

/// <summary>
/// A selection made from code, as the game's own click makes it: the selection is replaced unless
/// the call adds to it, and a unit the game would not select (unselectable, hidden, dead or gone)
/// is left out. Nothing at all to select leaves the selection as it is, as a click on such a unit does.
/// </summary>
public static class SelectionPlan
{
    public static (bool Clear, IReadOnlyList<short> Select) For(IReadOnlyList<short> current, IEnumerable<short> wanted, bool add, Func<short, bool> selectable)
    {
        var picked = wanted.Distinct().Where(selectable).ToList();
        if (picked.Count == 0) { return (false, picked); }
        var clear = !add && !(picked.Count == current.Count && picked.All(current.Contains));
        return (clear, picked.Where(u => clear || !current.Contains(u)).ToList());
    }
}
