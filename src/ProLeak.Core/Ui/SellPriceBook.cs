using System;
using System.Collections.Generic;
using System.Globalization;

namespace ProLeak.Core.Ui;

/// <summary>
/// The sale prices a game mode sets, as the local server reports them (core/sell_prices): the price
/// of each fighter the player can sell, and the mode's text for the Sell tooltip.
/// </summary>
public sealed class SellPriceBook
{
    // Where the game's own lines (the gold, the total, the selected units) start on a Sell tooltip.
    private const string GoldLine = "|n|n|c(ffcc00):";

    private readonly Dictionary<short, int> _prices = new();
    private bool _told;

    /// <summary>The mode's text for the tooltip, or null for the game's.</summary>
    public string? Text { get; private set; }

    /// <summary>
    /// The server's changes (JSON <c>{"text":null,"prices":[[21,7],[22,-1]]}</c>, below 0 for a fighter
    /// that is gone). Returns the units whose price changed.
    /// </summary>
    public IReadOnlyCollection<short> Told(string data)
    {
        object? tree;
        try { tree = Core.Text.JsonTree.Parse(data); }
        catch (ArgumentException) { return Array.Empty<short>(); }
        if (tree is not IReadOnlyDictionary<string, object?> map || !map.TryGetValue("prices", out var list) || list is not IEnumerable<object?> prices) { return Array.Empty<short>(); }
        _told = true;
        Text = map.TryGetValue("text", out var text) ? text as string : null;
        var changed = new List<short>();
        foreach (var item in prices)
        {
            if (item is not IReadOnlyList<object?> { Count: 2 } pair
                || !short.TryParse(pair[0] as string, NumberStyles.Integer, CultureInfo.InvariantCulture, out var unit)
                || !int.TryParse(pair[1] as string, NumberStyles.Integer, CultureInfo.InvariantCulture, out var gold))
            {
                continue;
            }
            if (gold < 0) { _prices.Remove(unit); }
            else { _prices[unit] = gold; }
            changed.Add(unit);
        }
        return changed;
    }

    /// <summary>
    /// What a unit sells for: 0 for one that cannot be sold (a mercenary in the selection), or null
    /// while no mode sets the prices.
    /// </summary>
    public int? Of(short unit) => !_told ? null : _prices.TryGetValue(unit, out var gold) ? gold : 0;

    /// <summary>The game's Sell tooltip with the mode's text above its gold.</summary>
    public string Describe(string tooltip)
    {
        if (Text == null) { return tooltip; }
        var gold = tooltip.IndexOf(GoldLine, StringComparison.Ordinal);
        return gold < 0 ? tooltip : Text + tooltip.Substring(gold);
    }

    /// <summary>The game ended: nothing is kept for the next one.</summary>
    public void Forget()
    {
        _prices.Clear();
        _told = false;
        Text = null;
    }
}
