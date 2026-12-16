using System;
using System.Linq;
using ProLeak.Core.Events;
using ProLeak.Core.World;

namespace ProLeak.Core.Requests;

/// <summary>
/// The checks of edited choices: the legion spell, the Mastermind playstyle and the send mode. An
/// edit names another choice the HUD offers this player now.
/// </summary>
public static class ChoiceChecks
{
    public static readonly RequestCheckFactory Spell = (ev, m) => new SpellChoice(ev, m);
    public static readonly RequestCheckFactory Mastermind = (ev, m) => new MastermindChoice(ev, m);
    public static readonly RequestCheckFactory SendMode = (ev, m) => new SendModeChoice(ev, m);

    private const string MastermindSuffix = "_mastermind_id";

    /// <summary>The game's MastermindVariant name of a playstyle id: cash_out_mastermind_id becomes CashOut.</summary>
    public static string Variant(string mastermind) =>
        GameIds.Pascal(mastermind.EndsWith(MastermindSuffix, StringComparison.Ordinal)
            ? mastermind.Substring(0, mastermind.Length - MastermindSuffix.Length) : mastermind);

    // game-sources client: HudPowerups
    // events: spell.choosing
    private sealed class SpellChoice : RequestCheck
    {
        private readonly string _clicked;
        private readonly bool _sub;

        public SpellChoice(string ev, IEventPayload message) : base(ev, message, RequestFacts.Current)
        {
            _clicked = PurchaseChecks.Text(message, "powerupType");
            _sub = Equals(message.Get("isSubpowerup"), true);
        }

        // A second choice comes from the window of the spell chosen first, so it stays among its siblings.
        protected override string? Refusal(RequestView after)
        {
            var spell = PurchaseChecks.Text(after, "powerupType");
            if (!_sub) { return Facts.SpellChoices().Contains(spell) ? null : $"{spell} is not offered"; }
            var siblings = Facts.SpellChoices().Select(Facts.SubSpells).Where(subs => subs.Contains(_clicked));
            return siblings.Any(subs => subs.Contains(spell)) ? null : $"{spell} is not a second choice of the chosen spell";
        }
    }

    // game-sources client: HudPregame
    // events: mastermind.choosing
    private sealed class MastermindChoice : RequestCheck
    {
        private readonly string _clicked;

        public MastermindChoice(string ev, IEventPayload message) : base(ev, message, RequestFacts.Current) =>
            _clicked = PurchaseChecks.Text(message, "variant");

        // Every playstyle but Megamind and Lock-in is sent without excluded playstyles or fighters.
        protected override void Dependants(RequestView after, string field)
        {
            after.Set("excludedVariants", Array.Empty<int>());
            after.Set("unitTypes", Array.Empty<string>());
        }

        protected override string? Refusal(RequestView after)
        {
            if (_clicked == "LockIn") { return "a lock-in pick names its fighters and stays as clicked"; }
            var variant = PurchaseChecks.Text(after, "variant");
            var id = GameIds.Mastermind(variant);
            if (variant is "LockIn" or "Megamind") { return $"{id} carries choices made in its own window"; }
            return Facts.MastermindChoices().Contains(id) ? null : $"{id} is not offered";
        }
    }

    // game-sources client: HudAutosend
    // events: send_mode.changing
    private sealed class SendModeChoice : RequestCheck
    {
        public SendModeChoice(string ev, IEventPayload message) : base(ev, message, RequestFacts.Current) { }

        protected override string? Refusal(RequestView after)
        {
            var decision = PurchaseChecks.Text(after, "decision");
            return decision is "Save" or "Income" or "Power" ? null : $"{GameIds.Snake(decision)} is not a send mode the HUD offers";
        }
    }
}
