using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using aag.Natives;
using aag.Natives.Api;
using aag.Natives.Lib.Misc;
using aag.Natives.Lib.Networking.Common;
using aag.Natives.Lib.Networking.Messages;
using aag.Natives.Lib.Primitives;
using aag.Natives.Lib.Properties;
using Assets.Api;
using Assets.Features.Hud;
using ProLeak.Core.Requests;

namespace ProLeak.Game.Requests;

/// <summary>
/// The request checks' facts, read from the client when a check asks: the units, shops and
/// purchases the HUD offers this player, and the HUD's own lists of spells, playstyles and emotes.
/// A fact whose state the client lacks (no game running, a unit gone) throws, and the check
/// refuses the edit.
/// </summary>
// game-sources client: HudApi, HudActions, PlayerApi, HudPowerups, HudPregame, PingWheel, HudOptions, MapApi, BannedWords
internal sealed class ClientRequestFacts : IRequestFacts
{
    // Both are private to the game, read through the surface on first use.
    private static FieldInfo? _emoteItems;
    private static MethodInfo? _emoteAnimationType;

    private static List<PingWheel.EmoteItem> EmoteItems()
    {
        _emoteItems ??= GameSurface.Field("request-edits.emote-items") ?? throw new InvalidOperationException("PingWheel.emoteItems is gone");
        return _emoteItems.GetValue(null) as List<PingWheel.EmoteItem> ?? throw new InvalidOperationException("the emote wheel is not built");
    }

    private static string EmoteAnimationType(string image)
    {
        _emoteAnimationType ??= GameSurface.Method("request-edits.emote-animation")
            ?? throw new InvalidOperationException("HudOptions.GetEmoteAnimationType is gone");
        return _emoteAnimationType.Invoke(null, new object[] { image }) as string ?? "";
    }

    // The last playstyle window the server opened: each playstyle's status and the special mode.
    private static (MastermindPlaystyleStatus[] Statuses, int Mode)? _playstyles;

    private readonly Func<string?> _off;

    public ClientRequestFacts(Func<string?> off) => _off = off;

    /// <summary>Keeps what the client needs later from a message the server sent.</summary>
    public static void Received(GenericMessage message)
    {
        if (message is ShowMastermindVariantWindowMessage window)
        {
            _playstyles = (window.mastermindPlaystyleStatuses.ToArray(), window.classicSpecialModeIndex);
        }
    }

    public int LocalPlayer => ClientApi.GetLocalPlayer();

    public string? Off => _off();

    private static ushort Me => ClientApi.GetLocalPlayer();

    private static UnitProperties Unit(int unit) =>
        ValidationApi.UnitExists(Convert.ToInt16(unit)) ? Snapshot.UnitProperties[unit] : throw new InvalidOperationException($"unit {unit} is gone");

    public bool UnitExists(int unit) => unit >= short.MinValue && unit <= short.MaxValue && ValidationApi.UnitExists(Convert.ToInt16(unit));

    public int OwnerOf(int unit) => Unit(unit).Owner.Get();

    public string TypeOf(int unit) => Unit(unit).UnitType.Get() ?? "";

    public IReadOnlyList<string> UnitsSold(int unit) => Unit(unit).UnitsSold.Get().ToList();

    public IReadOnlyList<string> UnitsTrained(int unit) => Unit(unit).UnitsTrained.Get().ToList();

    // The units the HUD shows buttons for: one per section (dashboard, kings, glovebox, ...).
    private static IEnumerable<UnitProperties> HudSources() =>
        Enum.GetValues(typeof(HudSection)).Cast<HudSection>()
            .Where(s => s != HudSection.None)
            .Select(HudApi.GetHudSourceUnit)
            .Where(u => u != -1 && ValidationApi.UnitExists(u))
            .Distinct()
            .Select(u => Snapshot.UnitProperties[u]);

    public IReadOnlyList<string> ResearchesOffered() => HudSources().SelectMany(p => p.Researches).Distinct().ToList();

    public IReadOnlyList<int> OwnUnits()
    {
        var me = Me;
        var units = new List<int>();
        for (var id = 0; id < Snapshot.UnitProperties.Length; id++)
        {
            if (ValidationApi.UnitExists(Convert.ToInt16(id)) && Snapshot.UnitProperties[id].Owner.Get() == me) { units.Add(id); }
        }
        return units;
    }

    public string CanAffordUnit(int builder, string type) =>
        PlayerApi.CanPlayerAffordUnit(Me, Convert.ToInt16(builder), type, raiseRequirementFailedEvent: false).ToString();

    public string CanAffordResearch(string research, int level) =>
        PlayerApi.CanPlayerAffordResearch(Me, research, level, HudApi.GetWaveNumber(), raiseRequirementFailedEvent: false).ToString();

    public int ResearchLevel(string research) => Snapshot.PlayerProperties[Me].GetResearchLevel(research);

    // The client orders only units this player controls; the order's ability is checked in core.
    private static bool Controllable(int unit) => (Unit(unit).Flags.Get() & TargetFilter.Uncontrollable) == 0;

    public bool CanSell(int unit) => Controllable(unit);

    public bool CanDowngrade(int unit) => Controllable(unit);

    public bool CanTakeSpell(int unit) => Controllable(unit);

    public IReadOnlyList<string> AbilitiesOf(int unit) => Unit(unit).Kit.Abilities.Select(a => a.AbilityType).ToList();

    public IReadOnlyList<string> SpellChoices() => Snapshot.PlayerProperties[Me].PowerupChoices.Get().ToList();

    public IReadOnlyList<string> SubSpells(string spell) => MapApi.Get("powerups", spell, "subpowerups").ToStringList();

    // HudPregame enables a playstyle when its status is Selectable and no special mode rules it out.
    public IReadOnlyList<string> MastermindChoices()
    {
        var (statuses, mode) = _playstyles ?? throw new InvalidOperationException("no playstyle window was opened");
        var hybrid = LobbyApi.MatchInfo.QueueType == aag.Natives.Lib.Matchmaking.Common.QueueType.Normal
            || (LobbyApi.CustomGameSettings != null && (LobbyApi.CustomGameSettings.customGameModes & CustomGameModes.mastermind) != 0);
        var offered = new List<string>();
        foreach (MastermindVariant variant in Enum.GetValues(typeof(MastermindVariant)))
        {
            var i = Convert.ToInt32(variant);
            if (i < 1 || i >= statuses.Length) { continue; }
            if ((mode == 0 && i == 7) || (mode == 2 && i == 1) || (mode == 1 && i == 5)
                || Extensions.IsMastermindDisabledForMode(variant, mode, hybrid)
                || (LobbyApi.MissionId == "tutorial_3_mission_id" && i == 1)
                || statuses[i] != MastermindPlaystyleStatus.Selectable)
            {
                continue;
            }
            offered.Add(ProLeak.Core.World.GameIds.Mastermind(variant.ToString()));
        }
        return offered;
    }

    // HudActions: the right-click signal of a deploy, hire, train or research button.
    public (string Key, IReadOnlyList<string> Args)? HudSignal(string module, string id)
    {
        var me = Snapshot.PlayerProperties[Me];
        if (module == "researches")
        {
            if (!ResearchesOffered().Contains(id)) { return null; }
            var research = new ResearchProperties(Me, id, me.GetResearchLevel(id) + 1);
            string researchDescription = MapApi.Get("researches", id, "description");
            return Signal("wants_to_research", "_need_mythium", research.IconPath, researchDescription, research.MythiumCostComputed - me.Mythium.Get());
        }
        string description = MapApi.Get("units", id, "description");
        var icon = CosmeticInfo.GetCosmeticInfo(id).Icon;
        foreach (var source in HudSources())
        {
            if (source.UnitsSold.Get().Contains(id))
            {
                int mythium = MapApi.Get("units", id, "mythiumcost");
                return Signal("wants_to_hire", "_need_mythium", icon, description, mythium - me.Mythium.Get());
            }
            if (source.UnitsTrained.Get().Contains(id) && source.TrainingQueue.Empty)
            {
                int gold = MapApi.Get(Me, "units", id, "goldcost");
                return Signal("wants_to_train", "_need_gold", icon, description, gold - me.Gold.Get());
            }
            if (source.BuildingsBuilt.Get().Contains(id))
            {
                int gold = MapApi.Get("units", id, "goldcost");
                return Signal("wants_to_deploy", "_need_gold", icon, description, gold - me.Gold.Get());
            }
        }
        return null;
    }

    // A shortfall adds the "need" suffix and its amount, else the amount stays empty.
    private static (string, IReadOnlyList<string>) Signal(string key, string need, string icon, string description, int shortfall) =>
        (shortfall > 0 ? key + need : key,
            new[] { icon, "|proper(" + description + ")", shortfall > 0 ? shortfall.ToString(System.Globalization.CultureInfo.InvariantCulture) : "" });

    /// <summary>The icon and description key the HUD shows for a unit type or a research, or null.</summary>
    public static (string Icon, string Description)? HudItem(string module, string id)
    {
        try
        {
            if (module == "researches")
            {
                string researchDescription = MapApi.Get("researches", id, "description");
                var research = new ResearchProperties(Me, id, 1);
                return string.IsNullOrEmpty(researchDescription) ? null : (research.IconPath ?? "", researchDescription);
            }
            string description = MapApi.Get("units", id, "description");
            return string.IsNullOrEmpty(description) ? null : (CosmeticInfo.GetCosmeticInfo(id).Icon ?? "", description);
        }
        catch (Exception e) when (e is KeyNotFoundException or ArgumentException or NullReferenceException or InvalidOperationException)
        {
            return null;
        }
    }

    public bool OnMap(float x, float z) => !MapApi.IsPointOutOfBounds(new Point(x, z));

    // PingWheel: the wheel shows the emotes switched on that this player owns, and the client
    // sends its game coach's emote by itself on wave 1.
    public IReadOnlyList<int> EmotesOffered()
    {
        var items = EmoteItems();
        var offered = Enumerable.Range(0, items.Count).Where(i => items[i].enabled && items[i].on).ToList();
        if (PingWheel.GameCoachTypeToEmoteIndex != null && PingWheel.GameCoachTypeToEmoteIndex.TryGetValue(ConfigApi.GameCoach, out var coach)) { offered.Add(coach); }
        return offered;
    }

    public string EmoteAnimation(int index)
    {
        if (PingWheel.GameCoachTypeToEmoteIndex != null && PingWheel.GameCoachTypeToEmoteIndex.TryGetValue(ConfigApi.GameCoach, out var coach) && coach == index)
        {
            return "simple";
        }
        return EmoteAnimationType(Path.GetFileName(EmoteItems()[index].image));
    }

    public string ChatFiltered(string text) => BannedWords.GetFilteredString(text);
}
