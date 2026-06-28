using System;
using System.Collections.Generic;
using Assets.Api;
using Assets.States.Objects;
using Coherent.UIGT;
using aag.Natives;
using aag.Natives.Api;

namespace ProLeak.Game.Ui;

/// <summary>
/// The game's unit panel (its target popout, top left) for a unit as it was: what the game sends
/// the panel for a unit (HudUnits: its properties, buffs, life, mana, bonus damage and defence
/// texts), taken while the unit is in the game and shown again later, the unit gone or not. The
/// game skips a panel update equal to the last one it sent, so showing a taken panel clears those
/// memories: the next unit the player selects shows in full. Main thread.
/// </summary>
internal static class UnitPanels
{
    /// <summary>A unit's panel as the game made it.</summary>
    internal sealed class Taken
    {
        public object Properties = null!;
        public object Buffs = null!;
        public int Life;
        public float Mana;
        public float MaxMana;
        public float BonusDamage;
        public string Reduction = "";
        public string Defense = "";
    }

    /// <summary>The HUD's view, once the game bound it.</summary>
    public static View? HudView { get; set; }

    /// <summary>Whether the panel shows one taken here now.</summary>
    public static bool Showing { get; private set; }

    // The panel memories HudUnits keeps, by surface id, and the value that makes each refresh again.
    private static readonly (string Id, object Value)[] Forgotten =
    {
        ("ui.panel.last-bonus-unit", Convert.ToInt16(-1)), ("ui.panel.last-reduction-unit", Convert.ToInt16(-1)),
        ("ui.panel.last-regen-unit", Convert.ToInt16(-1)), ("ui.panel.last-attack-unit", Convert.ToInt16(-1)),
        ("ui.panel.last-targeted-unit", Convert.ToInt16(-1)), ("ui.panel.last-buffs-unit", Convert.ToInt16(-1)),
    };

    /// <summary>
    /// The unit's panel as the game would show it now; null before the game started or for a unit
    /// the game does not hold.
    /// </summary>
    public static Taken? Take(short unit, bool started)
    {
        if (!started || unit < 0 || !ValidationApi.UnitExists(unit) || !Snapshot.UnitProperties[unit].Active) { return null; }
        var buffs = GameSurface.Method("ui.panel.buffs") ?? throw new InvalidOperationException("the game has no unit panel buffs on this version");
        var p = Snapshot.UnitProperties[unit];
        return new Taken
        {
            Properties = HudUnitProperties.Create(unit),
            Buffs = buffs.Invoke(null, new object[] { unit }) ?? throw new InvalidOperationException("the game made no buffs for the panel"),
            Life = Convert.ToInt32(Math.Ceiling(p.Hp.CurrentLife)),
            Mana = p.Mana.CurrentLife,
            MaxMana = p.Mana.GetMaxLife(Snapshot.RenderTime),
            BonusDamage = p.BonusDamage.Get().RoundToNearestHalf(),
            Reduction = StyledText.CreateDamageReductionText(unit).ToString(),
            Defense = StyledText.CreateDefenseTooltip(unit).ToString(),
        };
    }

    /// <summary>Shows a taken panel in the game's unit panel, as the game shows a selected unit's.</summary>
    public static void Show(Taken t)
    {
        var view = HudView ?? throw new InvalidOperationException("the game's HUD is not bound yet");
        view.TriggerEvent<object>("setTargetProperties", t.Properties);
        view.TriggerEvent<object>("refreshTargetBuffs", t.Buffs);
        view.TriggerEvent("refreshUnitHp", 1, t.Life);
        if (t.MaxMana > 0f) { view.TriggerEvent("refreshUnitMana", 1, t.Mana); }
        view.TriggerEvent("refreshTargetBonusDamage", t.BonusDamage);
        view.TriggerEvent("refreshTargetDamageReduction", t.Reduction);
        view.TriggerEvent("refreshTargetArmorTypeTooltip", t.Defense);
        view.TriggerEvent("refreshTargetAttackTarget", -1, "");
        view.TriggerEvent("refreshTargetAttackTargetedBy", new List<string>());
        view.TriggerEvent("enablePopout", true);
        Forget();
        Showing = true;
    }

    /// <summary>Closes the panel when it shows one taken here and the player has selected nothing since.</summary>
    public static void Hide()
    {
        if (!Showing) { return; }
        Showing = false;
        if (HudView is { } view && HudApi.GetHudSourceUnit(HudSection.Target) == -1) { view.TriggerEvent("enablePopout", false); }
    }

    private static void Forget()
    {
        if (GameSurface.Field("ui.panel.last-life")?.GetValue(null) is int[] life && life.Length > 1) { life[1] = int.MinValue; }
        if (GameSurface.Field("ui.panel.last-mana")?.GetValue(null) is float[] mana && mana.Length > 1) { mana[1] = float.NaN; }
        foreach (var (id, value) in Forgotten) { GameSurface.Field(id)?.SetValue(null, value); }
    }
}
