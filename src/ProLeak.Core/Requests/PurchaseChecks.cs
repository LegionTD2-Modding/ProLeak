using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using ProLeak.Core.Events;

namespace ProLeak.Core.Requests;

/// <summary>
/// The checks of edited purchases: hires, workers and upgrades, sent at once or queued. Each copies
/// what the client requires before it sends the request (HudApi.TryHireUnit, TryTrainUnit,
/// TryLearnResearch, the purchase queues and PlayerApi's own checks).
/// </summary>
public static class PurchaseChecks
{
    public static readonly RequestCheckFactory Mercenary = (ev, m) => new UnitPurchase(ev, m, "builder", "unitType", sold: true, queued: false);
    public static readonly RequestCheckFactory QueuedMercenary = (ev, m) => new UnitPurchase(ev, m, "sourceUnit", "id", sold: true, queued: true);
    public static readonly RequestCheckFactory Worker = (ev, m) => new UnitPurchase(ev, m, "builder", "unitType", sold: false, queued: false);
    public static readonly RequestCheckFactory QueuedWorker = (ev, m) => new UnitPurchase(ev, m, "sourceUnit", "id", sold: false, queued: true);
    public static readonly RequestCheckFactory KingUpgrade = (ev, m) => new ResearchPurchase(ev, m, "researchType", king: true, queued: false);
    public static readonly RequestCheckFactory QueuedKingUpgrade = (ev, m) => new ResearchPurchase(ev, m, "id", king: true, queued: true);
    public static readonly RequestCheckFactory Upgrade = (ev, m) => new ResearchPurchase(ev, m, "researchType", king: false, queued: false);

    internal static int Id(IEventPayload m, string field) => Convert.ToInt32(m.Get(field), CultureInfo.InvariantCulture);

    internal static string Text(IEventPayload m, string field) => m.Get(field)?.ToString() ?? "";

    /// <summary>Null when the unit is this player's, else why not.</summary>
    internal static string? Owned(IRequestFacts facts, int unit) =>
        facts.UnitExists(unit) && facts.OwnerOf(unit) == facts.LocalPlayer ? null : $"unit {unit} is not yours";

    // game-sources client: HudApi, PlayerApi, UnitPurchasingQueues, HudActions
    // events: mercenary.buying, worker.buying
    private sealed class UnitPurchase : RequestCheck
    {
        private readonly string _builder;
        private readonly string _type;
        private readonly bool _sold;
        private readonly bool _queued;

        public UnitPurchase(string ev, IEventPayload message, string builder, string type, bool sold, bool queued)
            : base(ev, message, RequestFacts.Current)
        {
            _builder = builder;
            _type = type;
            _sold = sold;
            _queued = queued;
        }

        protected override string? Refusal(RequestView after)
        {
            var builder = Id(after, _builder);
            var type = Text(after, _type);
            if (Owned(Facts, builder) is { } notYours) { return notYours; }
            if (_sold && !Facts.UnitsSold(builder).Contains(type)) { return $"{type} is not in the shop of unit {builder}"; }
            if (!_sold && !Facts.UnitsTrained(builder).Contains(type)) { return $"unit {builder} does not train {type}"; }
            if (_queued && _sold) { return null; }
            var requirement = Facts.CanAffordUnit(builder, type);
            if (_queued) { return requirement == "NeedGold" ? null : $"the client queues a worker only when gold is short ({requirement})"; }
            return requirement == "Ready" ? null : $"not affordable ({requirement})";
        }
    }

    // game-sources client: HudApi, PlayerApi, UnitPurchasingQueues, HudActions
    // events: king.upgrading, upgrade.buying
    private sealed class ResearchPurchase : RequestCheck
    {
        private readonly string _research;
        private readonly bool _king;
        private readonly bool _queued;

        public ResearchPurchase(string ev, IEventPayload message, string research, bool king, bool queued)
            : base(ev, message, RequestFacts.Current)
        {
            _research = research;
            _king = king;
            _queued = queued;
        }

        // The client sends the level a research reaches: one past the player's.
        protected override void Dependants(RequestView after, string field)
        {
            if (!_queued) { after.Set("level", Facts.ResearchLevel(Text(after, _research)) + 1); }
        }

        protected override string? Refusal(RequestView after)
        {
            var research = Text(after, _research);
            var isKing = research.StartsWith("king_", StringComparison.Ordinal);
            if (_king && !isKing) { return $"{research} is not a king upgrade"; }
            if (!_king && (isKing || research.IndexOf("reroll", StringComparison.Ordinal) >= 0))
            {
                return $"{research} is not an upgrade other than a king upgrade or a reroll";
            }
            if (!Facts.ResearchesOffered().Contains(research)) { return $"{research} is not offered"; }
            var level = _queued ? Facts.ResearchLevel(research) + 1 : Id(after, "level");
            var requirement = Facts.CanAffordResearch(research, level);
            if (_queued)
            {
                return requirement is "Ready" or "AlreadyMaxLevel"
                    ? $"the client queues an upgrade only while it cannot buy it ({requirement})" : null;
            }
            return requirement == "Ready" ? null : $"not affordable ({requirement})";
        }
    }
}
