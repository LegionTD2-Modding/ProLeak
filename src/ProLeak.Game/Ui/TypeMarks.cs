using System;
using System.Collections.Generic;
using Assets.Api;
using ProLeak.Core.Ui;
using aag.Natives.Api;
using aag.Natives.Lib.Misc;

namespace ProLeak.Game.Ui;

/// <summary>
/// The attack and armor types of a fighter shown on the ground while Ctrl is held, each with how
/// it fares against the wave the game's unit tooltip compares it with (its next wave, the wave
/// under way in a fight): the type's icon, and over it the signed percent, from red through white
/// to green (<see cref="TypeEdges"/>). A unit that deals no damage shows no attack, as the tooltip has it.
/// Main thread.
/// </summary>
internal static class TypeMarks
{
    /// <summary>The marks of a unit of <paramref name="unitType"/>, or null when the game knows no wave or no such type.</summary>
    public static Dictionary<string, object?>? Of(string unitType)
    {
        if (string.IsNullOrEmpty(unitType)) { return null; }
        try
        {
            var wave = HudApi.GetNextWaveNumber();
            var creature = wave >= 1 ? WaveInfo.GetWaveInfo(wave)?.UnitType : null;
            if (string.IsNullOrEmpty(creature)) { return null; }
            var armor = MapApi.GetUnitArmorType(unitType);
            var defense = TypeEdges.Defense(MapApi.GetAttackTypeMultiplier(MapApi.GetUnitAttackType(creature), armor));
            var marks = new Dictionary<string, object?>
            {
                ["armor"] = "icons/" + armor + ".png", ["armorText"] = defense.Text, ["armorColor"] = defense.Color,
            };
            float dps = MapApi.Get("units", unitType, "dps");
            if (dps > 0f)
            {
                var attack = MapApi.GetUnitAttackType(unitType);
                var edge = TypeEdges.Attack(MapApi.GetAttackTypeMultiplier(attack, MapApi.GetUnitArmorType(creature)));
                marks["attack"] = "icons/" + attack + ".png";
                marks["attackText"] = edge.Text;
                marks["attackColor"] = edge.Color;
            }
            return marks;
        }
        catch (Exception e) when (e is ArgumentException || e is KeyNotFoundException || e is NullReferenceException || e is InvalidCastException)
        {
            return null;
        }
    }
}
