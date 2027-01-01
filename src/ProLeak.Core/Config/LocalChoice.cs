using System;
using System.Collections.Generic;
using System.Linq;
using ProLeak.Core.Text;

namespace ProLeak.Core.Config;

/// <summary>
/// What the player sets on the ProLeak Local card before a local game: the players a side, the
/// sandbox's cheats, the experimental features, and the game's own special mode, arcade modes, Gold Rush
/// and Income and Chill. It is the <c>local_*</c> keys of the same names, so the card opens on the last choice.
/// </summary>
public sealed class LocalChoice
{
    private static readonly string[] Keys = { "teams", "cheats", "experimental", "special_mode", "arcade_modes", "gold_rush", "income_and_chill" };

    private LocalChoice(int? teams, bool cheats, IReadOnlyList<string> experimental, string? specialMode, IReadOnlyList<string> arcadeModes, bool goldRush, bool incomeAndChill)
    {
        Teams = teams;
        Cheats = cheats;
        Experimental = experimental;
        SpecialMode = specialMode;
        ArcadeModes = arcadeModes;
        GoldRush = goldRush;
        IncomeAndChill = incomeAndChill;
    }

    /// <summary>Players a side, 1 to 4; none, the player alone.</summary>
    public int? Teams { get; }
    /// <summary>The game plays as the sandbox: its grant, its hour-long first build and its chat commands.</summary>
    public bool Cheats { get; }
    public IReadOnlyList<string> Experimental { get; }
    public string? SpecialMode { get; }
    public IReadOnlyList<string> ArcadeModes { get; }
    public bool GoldRush { get; }
    public bool IncomeAndChill { get; }

    /// <summary>The choice the config holds.</summary>
    public static LocalChoice Of(CoreConfig c) =>
        new(c.LocalTeams, c.LocalSandbox, c.LocalExperimental.ToList(), c.LocalSpecialMode, c.LocalArcadeModes.ToList(), c.LocalGoldRush, c.LocalIncomeAndChill);

    /// <summary>
    /// A choice as the card sends it, every key present: the choice, or null and the reason. A
    /// value the config would refuse refuses the whole choice.
    /// </summary>
    public static (LocalChoice? Choice, string? Error) Parse(string json)
    {
        IReadOnlyDictionary<string, object?> o;
        try
        {
            if (JsonTree.Parse(json) is not IReadOnlyDictionary<string, object?> obj) { return (null, "the choice is a JSON object"); }
            o = obj;
        }
        catch (ArgumentException e)
        {
            return (null, e.Message);
        }
        var odd = o.Keys.FirstOrDefault(k => !Keys.Contains(k)) ?? Keys.FirstOrDefault(k => !o.ContainsKey(k));
        if (odd != null) { return (null, $"the choice has the keys {string.Join(", ", Keys)}: {odd}"); }
        int? teams = null;
        if (o["teams"] != null)
        {
            if (o["teams"] is not string t || t.Length != 1 || t[0] < '1' || t[0] > '4') { return (null, "teams: expected 1 to 4, or null"); }
            teams = t[0] - '0';
        }
        string? special = null;
        if (o["special_mode"] != null)
        {
            special = o["special_mode"] as string;
            if (special == null || !CoreConfig.LocalSpecialModes.Contains(special))
            {
                return (null, "special_mode: expected one of " + string.Join(", ", CoreConfig.LocalSpecialModes) + ", or null");
            }
        }
        if (o["arcade_modes"] is not IReadOnlyList<object?> list || list.Any(m => m is not string name || !CoreConfig.LocalArcadeModeNames.Contains(name))
            || list.Distinct().Count() != list.Count)
        {
            return (null, "arcade_modes: expected a list of " + string.Join(", ", CoreConfig.LocalArcadeModeNames));
        }
        if (o["experimental"] is not IReadOnlyList<object?> features || features.Any(m => m is not string name || !CoreConfig.LocalExperimentalNames.Contains(name))
            || features.Distinct().Count() != features.Count)
        {
            return (null, "experimental: expected a list of " + string.Join(", ", CoreConfig.LocalExperimentalNames));
        }
        var flags = new Dictionary<string, bool>(StringComparer.Ordinal);
        foreach (var key in new[] { "cheats", "gold_rush", "income_and_chill" })
        {
            if (o[key] is not ("true" or "false")) { return (null, key + ": expected true or false"); }
            flags[key] = o[key] as string == "true";
        }
        return (new LocalChoice(teams, flags["cheats"], features.Cast<string>().ToList(), special, list.Cast<string>().ToList(), flags["gold_rush"], flags["income_and_chill"]), null);
    }

    /// <summary>Sets the config's <c>local_*</c> keys to this choice.</summary>
    public void ApplyTo(CoreConfig c)
    {
        c.LocalTeams = Teams;
        c.LocalSandbox = Cheats;
        c.LocalExperimental.Clear();
        foreach (var m in Experimental) { c.LocalExperimental.Add(m); }
        c.LocalSpecialMode = SpecialMode;
        c.LocalArcadeModes.Clear();
        foreach (var m in ArcadeModes) { c.LocalArcadeModes.Add(m); }
        c.LocalGoldRush = GoldRush;
        c.LocalIncomeAndChill = IncomeAndChill;
    }

    /// <summary>The choice as the card reads it, with the modes it can pick from.</summary>
    public IDictionary<string, object?> ToCard() => new Dictionary<string, object?>
    {
        ["teams"] = Teams, ["cheats"] = Cheats, ["experimental"] = Experimental.ToList(), ["special_mode"] = SpecialMode, ["arcade_modes"] = ArcadeModes.ToList(),
        ["gold_rush"] = GoldRush, ["income_and_chill"] = IncomeAndChill,
        ["special_modes"] = CoreConfig.LocalSpecialModes.ToList(), ["arcade_mode_names"] = CoreConfig.LocalArcadeModeNames.ToList(),
        ["experimental_names"] = CoreConfig.LocalExperimentalNames.ToList(),
    };
}
