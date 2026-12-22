using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ProLeak.Core.Modes;
using Xunit;

namespace ProLeak.Core.Tests;

public class ModeOptionsTests
{
    private const string Declared = "["
        + "{\"key\": \"game\", \"type\": \"choice\", \"default\": \"versus\", \"choices\": [\"survival\", \"versus\"], \"label\": \"Game\"},"
        + "{\"key\": \"wave_seconds\", \"type\": \"int\", \"default\": 30, \"min\": 5, \"max\": 300, \"label\": \"Wave every\"},"
        + "{\"key\": \"share\", \"type\": \"float\", \"default\": 0.2, \"label\": \"Share\", \"active_if\": {\"game\": \"versus\"}},"
        + "{\"key\": \"fast\", \"type\": \"bool\", \"default\": false}"
        + "]";

    private static Dictionary<string, object?> Saved(params (string Key, object? Value)[] pairs) =>
        pairs.ToDictionary(p => p.Key, p => p.Value, StringComparer.Ordinal);

    [Fact]
    public void ParseReadsEachOption()
    {
        var o = ModeOptions.Parse(Declared);
        Assert.Equal(new[] { "game", "wave_seconds", "share", "fast" }, o.Options.Select(x => x.Spec.Key));
        Assert.Equal("versus", o.Options[2].ActiveIf["game"]);
        Assert.Equal(5.0, o.Options[1].Spec.Min);
    }

    [Fact]
    public void ParseRefusesAnActiveIfOnAnUnknownOption()
    {
        var bad = "[{\"key\": \"a\", \"type\": \"bool\", \"default\": true, \"active_if\": {\"nope\": true}}]";
        Assert.Throws<ArgumentException>(() => ModeOptions.Parse(bad));
    }

    [Fact]
    public void ParseRefusesADefaultOutOfRange()
    {
        var bad = "[{\"key\": \"a\", \"type\": \"int\", \"default\": 1, \"min\": 5}]";
        Assert.Throws<ArgumentException>(() => ModeOptions.Parse(bad));
    }

    [Fact]
    public void ResolveUsesDefaultForMissingKey()
    {
        var (values, warnings) = ModeOptions.Parse(Declared).Resolve(Saved(("game", "survival")));
        Assert.Equal("survival", values["game"]);
        Assert.Equal(30L, values["wave_seconds"]);
        Assert.Equal(false, values["fast"]);
        Assert.Empty(warnings);
    }

    [Fact]
    public void ResolveOutOfRangeFallsBackWithWarning()
    {
        var (values, warnings) = ModeOptions.Parse(Declared).Resolve(Saved(("wave_seconds", 2)));
        Assert.Equal(30L, values["wave_seconds"]);
        Assert.Contains(warnings, w => w.StartsWith("wave_seconds", StringComparison.Ordinal));
    }

    [Fact]
    public void ResolveDropsUnknownKeyWithWarning()
    {
        var (values, warnings) = ModeOptions.Parse(Declared).Resolve(Saved(("gone", 3)));
        Assert.False(values.ContainsKey("gone"));
        Assert.Contains(warnings, w => w.StartsWith("gone", StringComparison.Ordinal));
    }

    private const string Limited = "["
        + "{\"key\": \"map\", \"type\": \"choice\", \"default\": \"2v2\", \"choices\": [\"2v2\", \"4v4\"]},"
        + "{\"key\": \"lanes_each\", \"type\": \"int\", \"default\": 1, \"min\": 1, \"max\": 4, \"max_if\": {\"map\": {\"2v2\": 2}}}"
        + "]";

    [Theory]
    [InlineData("2v2", 4, 2L)]
    [InlineData("2v2", 2, 2L)]
    [InlineData("4v4", 4, 4L)]
    public void ANumberIsLoweredToWhatAnotherOptionAllows(string map, int lanes, long kept)
    {
        var (values, warnings) = ModeOptions.Parse(Limited).Resolve(Saved(("map", map), ("lanes_each", lanes)));
        Assert.Equal(kept, values["lanes_each"]);
        Assert.Empty(warnings);
    }

    [Fact]
    public void ASavedNumberIsLoweredToWhatAnotherOptionAllows()
    {
        var path = Path.Combine(Path.GetTempPath(), "proleak-mode-options-" + Guid.NewGuid().ToString("N") + ".yml");
        try
        {
            File.WriteAllText(path, "map: 2v2\nlanes_each: 4\n");
            Assert.Equal(2L, ModeOptions.Parse(Limited).Load(path).Values["lanes_each"]);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Theory]
    [InlineData("{\"nope\": {\"2v2\": 2}}")]
    [InlineData("{\"map\": {\"8v8\": 2}}")]
    [InlineData("{\"map\": {\"2v2\": 0}}")]
    [InlineData("{\"map\": 2}")]
    public void ParseRefusesAWrongMaxIf(string limits) =>
        Assert.Throws<ArgumentException>(() => ModeOptions.Parse(Limited.Replace("{\"map\": {\"2v2\": 2}}", limits)));

    [Fact]
    public void ARowSaysHowItLooksWithReadableNamesByDefault()
    {
        var o = ModeOptions.Parse("[{\"key\": \"kill_gold\", \"type\": \"choice\", \"default\": \"1\", \"choices\": [\"1\", \"very_high\"], \"choice_labels\": {\"1\": \"x1\"}},"
            + "{\"key\": \"pace\", \"type\": \"int\", \"default\": 30, \"unit\": \"s\", \"step\": 5, \"group\": \"Pace\"}]");
        var rows = o.Rows(o.Resolve(Saved()).Values);
        Assert.Equal("Kill gold", rows[0]["label"]);
        var labels = Assert.IsAssignableFrom<IReadOnlyDictionary<string, string>>(rows[0]["choice_labels"]);
        Assert.Equal(new[] { "x1", "Very high" }, new[] { labels["1"], labels["very_high"] });
        Assert.Equal(new object?[] { "s", 5.0, "Pace", 30L }, new[] { rows[1]["unit"], rows[1]["step"], rows[1]["group"], rows[1]["default"] });
    }

    [Fact]
    public void LoadAndSaveKeepValuesBetweenSessions()
    {
        var path = Path.Combine(Path.GetTempPath(), "proleak-mode-options-" + Guid.NewGuid().ToString("N") + ".yml");
        try
        {
            var o = ModeOptions.Parse(Declared);
            var (values, _) = o.Resolve(Saved(("game", "survival"), ("wave_seconds", 45)));
            o.Save(path, values);
            var (loaded, warnings) = o.Load(path);
            Assert.Equal("survival", loaded["game"]);
            Assert.Equal(45L, loaded["wave_seconds"]);
            Assert.Empty(warnings);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void LoadWithoutAFileGivesDefaults()
    {
        var (values, warnings) = ModeOptions.Parse(Declared).Load(Path.Combine(Path.GetTempPath(), "proleak-no-such-" + Guid.NewGuid().ToString("N") + ".yml"));
        Assert.Equal("versus", values["game"]);
        Assert.Empty(warnings);
    }

    [Fact]
    public void RowsCarryTheValuesForTheWindow()
    {
        var o = ModeOptions.Parse(Declared);
        var (values, _) = o.Resolve(Saved(("wave_seconds", 45)));
        var rows = o.Rows(values);
        var wave = rows.Single(r => r["key"] as string == "wave_seconds");
        Assert.Equal(45L, wave["value"]);
        Assert.Equal("int", wave["type"]);
        Assert.Equal("Wave every", wave["label"]);
    }
}
