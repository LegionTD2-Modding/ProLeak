using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using ProLeak.Core.Curated;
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

    /// <summary>The game's number of a playstyle id (2 for greed_mastermind_id), as its messages carry it, or -1.</summary>
    public static int Number(string mastermind) => GameLookups.PlaystyleNumber(Variant(mastermind));

    /// <summary>The playstyle ids a Megamind pick leaves out, read from the message's playstyle numbers.</summary>
    public static object? Excluded(IEventPayload m) =>
        OrderChecks.Ids(m.Get("excludedVariants")).Select(GameLookups.Playstyle).Where(name => name.Length > 0).Select(GameIds.Mastermind).ToList();

    /// <summary>Writes edited Megamind exclusions as the game's playstyle numbers, -1 for an id that names none.</summary>
    public static void SetExcluded(IEventPayload m, object? value)
    {
        var ids = Strings(value);
        if (m is RequestView view) { view.Intend("excluded", ids); }
        m.Set("excludedVariants", ids.Select(id => GameLookups.PlaystyleNumber(Variant(id))).ToArray());
    }

    private static List<string> Strings(object? value) =>
        value is IEnumerable items && value is not string ? items.Cast<object?>().Select(i => i?.ToString() ?? "").ToList() : new List<string>();

    // game-sources client: HudPregame, HudModeVoting, ConfigApi, MastermindGroupsEvaluator
    // game-sources hud: iconselection-views.js, legion-select-views.js
    // events: mastermind.choosing
    private sealed class MastermindChoice : RequestCheck
    {
        // The most playstyles that roll the Megamind window leaves out (HudPregame setMegamindMaxExclusions).
        private const int MegamindExclusionLimit = 2;

        public MastermindChoice(string ev, IEventPayload message) : base(ev, message, RequestFacts.Current) { }

        // A new playstyle is sent as its own button sends it: Lock-in with a random fighter (the
        // window's random button), Megamind with the saved exclusions the window keeps, the others
        // with neither. Naming fighters makes the pick Lock-in, and naming exclusions makes it Megamind.
        protected override void Dependants(RequestView after, string field)
        {
            var before = after.Before("variant")?.ToString() ?? "";
            if (field == "fighters" && Strings(after.Get("unitTypes")).Count > 0 && before != "LockIn")
            {
                after.Set("variant", "LockIn");
                after.Set("excludedVariants", Array.Empty<int>());
                return;
            }
            if (field == "excluded" && OrderChecks.Ids(after.Get("excludedVariants")).Count > 0 && before != "Megamind")
            {
                after.Set("variant", "Megamind");
                after.Set("unitTypes", Array.Empty<string>());
                return;
            }
            var variant = PurchaseChecks.Text(after, "variant");
            if (field != "mastermind" || variant == before) { return; }
            after.Set("unitTypes", variant == "LockIn" ? new[] { "random" } : Array.Empty<string>());
            after.Set("excludedVariants", variant == "Megamind" ? Kept(Facts.MegamindExclusions(), Facts.PlaystyleStatuses()) : Array.Empty<int>());
        }

        // The saved exclusions as the Megamind window keeps them: the first two that roll, then
        // those the mode bans. The window drops the others.
        private static int[] Kept(IReadOnlyList<int> saved, IReadOnlyDictionary<string, int> statuses)
        {
            var rolling = new List<int>();
            var banned = new List<int>();
            foreach (var number in saved.Distinct())
            {
                var name = GameLookups.Playstyle(number);
                if (name is "" or "Megamind" || !statuses.TryGetValue(GameIds.Mastermind(name), out var status)) { continue; }
                if (MastermindStatus.Rolls(status) && rolling.Count < MegamindExclusionLimit) { rolling.Add(number); }
                else if (MastermindStatus.ModeBanned(status)) { banned.Add(number); }
            }
            return rolling.Concat(banned).ToArray();
        }

        protected override string? Refusal(RequestView after)
        {
            var variant = PurchaseChecks.Text(after, "variant");
            var offered = Facts.MastermindChoices();
            var id = GameIds.Mastermind(variant);
            if (!offered.Contains(id)) { return $"{id} is not offered"; }
            var fighters = Strings(after.Get("unitTypes"));
            if (variant == "LockIn")
            {
                if (LockInRefusal(fighters) is { } refusal) { return refusal; }
            }
            else if (fighters.Count > 0)
            {
                return "only a Lock-in pick names fighters";
            }
            var excluded = Exclusions(after);
            if (variant == "Megamind") { return MegamindRefusal(excluded, Facts.PlaystyleStatuses()); }
            return excluded.Count > 0 ? "only a Megamind pick leaves playstyles out" : null;
        }

        // The window submits exactly as many different fighters as it takes, and offers random when it takes one.
        private string? LockInRefusal(List<string> fighters)
        {
            var picks = Facts.LockInPicks();
            if (picks == 1 && fighters.Count == 1 && fighters[0] == "random") { return null; }
            var listed = Facts.LockInFighters();
            if (fighters.Count == picks && fighters.Distinct().Count() == picks && fighters.All(listed.Contains)) { return null; }
            return picks == 1 ? "a Lock-in pick names one fighter from its window, or random" : $"a Lock-in pick names {picks} different fighters from its window";
        }

        // The Megamind window saves at most two playstyles that roll, plus those the mode bans.
        private static string? MegamindRefusal(List<(string Id, int Number)> excluded, IReadOnlyDictionary<string, int> statuses)
        {
            var seen = new HashSet<int>();
            var rolling = 0;
            foreach (var (id, number) in excluded)
            {
                if (number < 1 || GameLookups.Playstyle(number) is "" or "Megamind") { return $"{id} is not a playstyle a Megamind pick can leave out"; }
                if (!seen.Add(number)) { return $"{id} is left out twice"; }
                if (!statuses.TryGetValue(GameIds.Mastermind(GameLookups.Playstyle(number)), out var status) || !MastermindStatus.Listed(status))
                {
                    return $"{id} is not in the Megamind window";
                }
                if (MastermindStatus.Rolls(status)) { rolling++; }
            }
            return rolling > MegamindExclusionLimit ? $"a Megamind pick leaves out at most {MegamindExclusionLimit} playstyles that can roll" : null;
        }

        // The exclusions by number, each named by the id the edit gave, else by the game's name.
        private static List<(string Id, int Number)> Exclusions(RequestView after)
        {
            var numbers = OrderChecks.Ids(after.Get("excludedVariants"));
            var ids = after.Intended("excluded", out var intended) ? Strings(intended) : null;
            return numbers.Select((n, i) => (ids != null && i < ids.Count ? ids[i] : GameIds.Mastermind(GameLookups.Playstyle(n)), n)).ToList();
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
