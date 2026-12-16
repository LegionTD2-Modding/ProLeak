using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using ProLeak.Core.Events;

namespace ProLeak.Core.Requests;

/// <summary>
/// The checks of edited unit orders: selling, downgrading, placing the legion spell and using an
/// ability. The client orders only this player's units that carry the order's ability, and a
/// sell or a downgrade only while the HUD offers it.
/// </summary>
public static class OrderChecks
{
    public static readonly RequestCheckFactory Sell = (ev, m) => new UnitOrder(ev, m, Kind.Sell);
    public static readonly RequestCheckFactory Downgrade = (ev, m) => new UnitOrder(ev, m, Kind.Downgrade);
    public static readonly RequestCheckFactory PlaceSpell = (ev, m) => new UnitOrder(ev, m, Kind.Spell);
    public static readonly RequestCheckFactory Ability = (ev, m) => new UnitOrder(ev, m, Kind.Ability);

    private enum Kind { Sell, Downgrade, Spell, Ability }

    /// <summary>The unit ids of a message's unit list, in order.</summary>
    internal static List<int> Ids(object? units) =>
        units is IEnumerable items && units is not string
            ? items.Cast<object>().Select(u => Convert.ToInt32(u, CultureInfo.InvariantCulture)).ToList()
            : new List<int>();

    // game-sources client: HudApi, MouseActions, HudActions, SingleTargetAbilityAimer, PointAbilityAimer
    // events: unit.selling, unit.downgrading, spell.placing, ability.using
    private sealed class UnitOrder : RequestCheck
    {
        private readonly Kind _kind;
        private readonly HashSet<int> _clicked;

        public UnitOrder(string ev, IEventPayload message, Kind kind) : base(ev, message, RequestFacts.Current)
        {
            _kind = kind;
            _clicked = new HashSet<int>(Ids(message.Get("units")));
        }

        protected override string? Refusal(RequestView after)
        {
            var units = Ids(after.Get("units"));
            if (units.Count == 0) { return "no units"; }
            var ability = PurchaseChecks.Text(after, "abilityType");
            var seen = new HashSet<int>();
            foreach (var unit in units)
            {
                if (!seen.Add(unit)) { return $"unit {unit} is named twice"; }
                if (PurchaseChecks.Owned(Facts, unit) is { } notYours) { return notYours; }
                var refusal = _kind switch
                {
                    Kind.Sell when !Facts.CanSell(unit) => $"unit {unit} cannot be sold now",
                    Kind.Downgrade when !Facts.CanDowngrade(unit) => $"unit {unit} cannot be downgraded now",
                    Kind.Spell when !Facts.CanTakeSpell(unit) => $"unit {unit} cannot take the spell",
                    Kind.Ability when !_clicked.Contains(unit) => $"unit {unit} was not ordered by the click",
                    _ => null,
                };
                if (refusal != null) { return refusal; }
                if (ability.Length > 0 && !Facts.AbilitiesOf(unit).Contains(ability)) { return $"unit {unit} has no {ability}"; }
            }
            return null;
        }
    }
}
