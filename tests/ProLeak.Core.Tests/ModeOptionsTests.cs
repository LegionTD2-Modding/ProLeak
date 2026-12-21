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
