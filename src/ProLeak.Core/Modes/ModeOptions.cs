using System;
using System.Collections.Generic;
using System.Linq;
using ProLeak.Core.Config;
using ProLeak.Core.Manifest;
using ProLeak.Core.Text;

namespace ProLeak.Core.Modes;

/// <summary>One option of a mode: a setting, the values of other options that show its row, and how the row looks.</summary>
public sealed class ModeOption
{
    public ModeOption(SettingSpec spec, IReadOnlyDictionary<string, object?> activeIf)
    {
        Spec = spec;
        ActiveIf = activeIf;
    }

    public SettingSpec Spec { get; }

    /// <summary>Other options' values (as text) that must all hold for the row to be shown; empty: always.</summary>
    public IReadOnlyDictionary<string, object?> ActiveIf { get; }

    /// <summary>The text shown for each choice, by its value.</summary>
    public IReadOnlyDictionary<string, string> ChoiceLabels { get; internal set; } = new Dictionary<string, string>(StringComparer.Ordinal);

    /// <summary>What a number counts, shown after it ("s", "%").</summary>
    public string Unit { get; internal set; } = "";

    /// <summary>How much the row's minus and plus change a number.</summary>
    public double Step { get; internal set; } = 1;

    /// <summary>The heading the row stands under; empty: the one of the row before.</summary>
    public string Group { get; internal set; } = "";

    /// <summary>A number's most for the values of other options: option key, its value as text, the most.</summary>
    public IReadOnlyDictionary<string, IReadOnlyDictionary<string, double>> MaxIf { get; internal set; } =
        new Dictionary<string, IReadOnlyDictionary<string, double>>(StringComparer.Ordinal);
}

/// <summary>
/// The options a mode declares, which the player sets in the mode's settings window before the
/// game. They use the plugin settings' types and checks, and their values are saved per mode.
/// </summary>
public sealed class ModeOptions
{
    private static readonly SettingType[] Allowed = { SettingType.Bool, SettingType.Int, SettingType.Float, SettingType.Choice };

    private ModeOptions(IReadOnlyList<ModeOption> options) => Options = options;

    public static readonly ModeOptions None = new(Array.Empty<ModeOption>());

    public IReadOnlyList<ModeOption> Options { get; }

    public IReadOnlyList<SettingSpec> Specs => Options.Select(o => o.Spec).ToList();

    /// <summary>
    /// The options as the plugin declared them: a JSON list of objects with <c>key</c>,
    /// <c>type</c> (bool, int, float or choice), <c>default</c>, and optional <c>label</c>,
    /// <c>subtitle</c>, <c>help</c>, <c>min</c>, <c>max</c>, <c>choices</c>, <c>choice_labels</c>,
    /// <c>unit</c>, <c>step</c>, <c>group</c>, <c>active_if</c> and <c>max_if</c>.
    /// Throws <see cref="ArgumentException"/> on a declaration the settings would refuse.
    /// </summary>
    public static ModeOptions Parse(string json)
    {
        if (JsonTree.Parse(json) is not IReadOnlyList<object?> list) { throw new ArgumentException("mode options: expected a list"); }
        var options = new List<ModeOption>();
        foreach (var item in list)
        {
            if (item is not IReadOnlyDictionary<string, object?> o) { throw new ArgumentException("mode options: each option is an object"); }
            var key = JsonTree.Str(o, "key") ?? "";
            if (!System.Text.RegularExpressions.Regex.IsMatch(key, "^[a-z][a-z0-9_]*$"))
            {
                throw new ArgumentException($"option key '{key}' must be lowercase letters, digits and underscores");
            }
            if (options.Any(x => x.Spec.Key == key)) { throw new ArgumentException($"{key}: declared twice"); }
            if (!Enum.TryParse<SettingType>(JsonTree.Str(o, "type") ?? "", ignoreCase: true, out var type) || !Allowed.Contains(type))
            {
                throw new ArgumentException($"{key}: an option is a bool, int, float or choice");
            }
            var choices = o.TryGetValue("choices", out var c) && c is IReadOnlyList<object?> cs ? cs.Select(x => x as string ?? "").ToList() : new List<string>();
            if (type == SettingType.Choice && choices.Count == 0) { throw new ArgumentException($"{key}: a choice option needs choices"); }
            var label = JsonTree.Str(o, "label") is { Length: > 0 } l ? l : Titled(key);
            var spec = new SettingSpec(key, type, label, o.TryGetValue("default", out var d) ? d : null,
                Number(o, "min"), Number(o, "max"), choices, JsonTree.Str(o, "subtitle") ?? "", JsonTree.Str(o, "help") ?? "");
            if (!spec.TryCoerce(spec.Default, out var fallback, out var bad)) { throw new ArgumentException($"{key}: default {bad}"); }
            spec = new SettingSpec(key, type, label, fallback, spec.Min, spec.Max, choices, spec.Subtitle, spec.Help);
            var activeIf = o.TryGetValue("active_if", out var a) && a is IReadOnlyDictionary<string, object?> when
                ? when : new Dictionary<string, object?>(StringComparer.Ordinal);
            var named = o.TryGetValue("choice_labels", out var cl) ? cl as IReadOnlyDictionary<string, object?> : null;
            var step = Number(o, "step") ?? 1;
            if (!(step > 0)) { throw new ArgumentException($"{key}: step is above 0"); }
            options.Add(new ModeOption(spec, activeIf)
            {
                ChoiceLabels = choices.ToDictionary(v => v, v => named != null && JsonTree.Str(named, v) is { Length: > 0 } text ? text : Titled(v), StringComparer.Ordinal),
                Unit = JsonTree.Str(o, "unit") ?? "", Step = step, Group = JsonTree.Str(o, "group") ?? "", MaxIf = Limits(key, type, o),
            });
        }
        foreach (var o in options)
        {
            foreach (var other in o.ActiveIf.Keys.Where(k => k == o.Spec.Key || options.All(x => x.Spec.Key != k)))
            {
                throw new ArgumentException($"{o.Spec.Key}: active_if names {other}, which is no other option of the mode");
            }
            foreach (var limit in o.MaxIf)
            {
                if (limit.Key == o.Spec.Key || options.FirstOrDefault(x => x.Spec.Key == limit.Key) is not { } other)
                {
                    throw new ArgumentException($"{o.Spec.Key}: max_if names {limit.Key}, which is no other option of the mode");
                }
                if (limit.Value.Keys.FirstOrDefault(v => !other.Spec.TryCoerce(v, out _, out _)) is { } wrong)
                {
                    throw new ArgumentException($"{o.Spec.Key}: max_if names the value {wrong}, which {limit.Key} never has");
                }
                if (limit.Value.Values.Any(most => most < o.Spec.Min)) { throw new ArgumentException($"{o.Spec.Key}: max_if is below min"); }
            }
        }
        return new ModeOptions(options);
    }

    // A key or a choice as the window shows it when the mode names no label: "wave_seconds" as "Wave seconds".
    private static string Titled(string text)
    {
        var spaced = text.Replace('_', ' ');
        return spaced.Length == 0 ? spaced : char.ToUpperInvariant(spaced[0]) + spaced.Substring(1);
    }

    private static IReadOnlyDictionary<string, IReadOnlyDictionary<string, double>> Limits(string key, SettingType type, IReadOnlyDictionary<string, object?> o)
    {
        var limits = new Dictionary<string, IReadOnlyDictionary<string, double>>(StringComparer.Ordinal);
        if (!o.TryGetValue("max_if", out var raw) || raw is not IReadOnlyDictionary<string, object?> { Count: > 0 } given) { return limits; }
        if (type is not (SettingType.Int or SettingType.Float)) { throw new ArgumentException($"{key}: max_if is for a number"); }
        foreach (var kv in given)
        {
            if (kv.Value is not IReadOnlyDictionary<string, object?> byValue) { throw new ArgumentException($"{key}: max_if gives the most for each value of {kv.Key}"); }
            limits[kv.Key] = byValue.Keys.ToDictionary(v => v, v => Number(byValue, v) ?? throw new ArgumentException($"{key}: max_if gives a number for {kv.Key} {v}"), StringComparer.Ordinal);
        }
        return limits;
    }

    // Each number at most what the other options' values allow (max_if).
    private Dictionary<string, object?> Limited(Dictionary<string, object?> values)
    {
        foreach (var o in Options.Where(o => o.MaxIf.Count > 0))
        {
            foreach (var limit in o.MaxIf)
            {
                var other = Options.First(x => x.Spec.Key == limit.Key).Spec;
                var most = limit.Value.Where(kv => other.TryCoerce(kv.Key, out var v, out _) && Equals(v, values[limit.Key])).Select(kv => kv.Value).DefaultIfEmpty(double.MaxValue).Min();
                if (Convert.ToDouble(values[o.Spec.Key], System.Globalization.CultureInfo.InvariantCulture) <= most) { continue; }
                if (o.Spec.Type == SettingType.Int) { values[o.Spec.Key] = Convert.ToInt64(Math.Floor(most)); }
                else { values[o.Spec.Key] = most; }
            }
        }
        return values;
    }

    private static double? Number(IReadOnlyDictionary<string, object?> o, string key) =>
        o.TryGetValue(key, out var v) && v is string s
        && double.TryParse(s, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var d) ? d : null;

    /// <summary>
    /// Each option's value from <paramref name="raw"/>: a value the option would refuse, or a
    /// missing one, gives its default; a key of no option is dropped. Warnings name each. A number
    /// over what another option's value allows is lowered to it.
    /// </summary>
    public (IReadOnlyDictionary<string, object?> Values, IReadOnlyList<string> Warnings) Resolve(IReadOnlyDictionary<string, object?> raw)
    {
        var values = new Dictionary<string, object?>(StringComparer.Ordinal);
        var warnings = new List<string>();
        foreach (var o in Options)
        {
            values[o.Spec.Key] = o.Spec.Default;
            if (!raw.TryGetValue(o.Spec.Key, out var given)) { continue; }
            if (o.Spec.TryCoerce(given, out var v, out var reason)) { values[o.Spec.Key] = v; }
            else { warnings.Add($"{o.Spec.Key}: {reason}, using default"); }
        }
        warnings.AddRange(raw.Keys.Where(k => Options.All(o => o.Spec.Key != k)).Select(k => $"{k}: no such option, dropped"));
        return (Limited(values), warnings);
    }

    /// <summary>The values saved at <paramref name="path"/>, defaults where none or wrong.</summary>
    public (IReadOnlyDictionary<string, object?> Values, IReadOnlyList<string> Warnings) Load(string path)
    {
        var loaded = PluginSettingsStore.Load(path, Specs);
        var warnings = loaded.Warnings.Concat(loaded.Unknown.Keys.Select(k => $"{k}: no such option, dropped")).ToList();
        return (Limited(new Dictionary<string, object?>(loaded.Values, StringComparer.Ordinal)), warnings);
    }

    public void Save(string path, IReadOnlyDictionary<string, object?> values) =>
        PluginSettingsStore.Save(path, values.ToDictionary(kv => kv.Key, kv => kv.Value, StringComparer.Ordinal));

    /// <summary>The settings window's rows: each option's declaration and its current value.</summary>
    public IReadOnlyList<IReadOnlyDictionary<string, object?>> Rows(IReadOnlyDictionary<string, object?> values) =>
        Options.Select(o => Row(o, values)).ToList();

    private static IReadOnlyDictionary<string, object?> Row(ModeOption o, IReadOnlyDictionary<string, object?> values) =>
        new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["key"] = o.Spec.Key, ["type"] = o.Spec.Type.ToString().ToLowerInvariant(), ["label"] = o.Spec.Label,
            ["subtitle"] = o.Spec.Subtitle, ["help"] = o.Spec.Help, ["min"] = o.Spec.Min, ["max"] = o.Spec.Max,
            ["choices"] = o.Spec.Values.ToList(), ["active_if"] = o.ActiveIf,
            ["choice_labels"] = o.ChoiceLabels, ["unit"] = o.Unit, ["step"] = o.Step, ["group"] = o.Group, ["max_if"] = o.MaxIf, ["default"] = o.Spec.Default,
            ["value"] = values.TryGetValue(o.Spec.Key, out var v) ? v : o.Spec.Default,
        };
}
