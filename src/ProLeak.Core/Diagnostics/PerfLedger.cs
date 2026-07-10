using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace ProLeak.Core.Diagnostics;

/// <summary>
/// The frames the performance monitor measured, grouped by what the game was doing (a group's key:
/// the wave, build or fight, and the view). Each frame holds one value per metric; a group sums up
/// as percentiles for the times and as averages and maxima for the counts, and every frame goes to
/// a CSV row.
/// </summary>
public sealed class PerfLedger
{
    /// <summary>The metrics a frame holds, in the CSV's column order. Names ending in _ms are times.</summary>
    public static readonly IReadOnlyList<string> Metrics = new[]
    {
        "frame_ms", "main_thread_ms", "render_thread_ms", "gpu_ms",
        "batches", "setpass", "draw_calls", "triangles", "shadow_casters", "gc_alloc_kb",
        "game_main_ms", "snapshot_refresh_ms", "game_logic_ms", "network_ms", "hud_system_ms", "hud_view_ms",
        "health_bars_ms", "health_bar_updates", "bar_canvases_ms", "bar_canvas_updates",
        "cameras_ms", "cameras", "proleak_ms",
        "proleak_plugins_ms", "proleak_ui_ms", "proleak_world_ms", "proleak_assets_ms", "proleak_panes_ms", "proleak_other_ms", "proleak_late_ms",
        "loop_initialization_ms", "loop_early_update_ms", "loop_fixed_update_ms", "loop_pre_update_ms", "loop_update_ms",
        "loop_pre_late_update_ms", "loop_post_late_update_ms", "loop_outside_ms",
        "scripts_update_ms", "scripts_late_update_ms", "animation_ms", "particles_ms", "skinning_ms", "canvases_ms",
        "render_ms", "present_ms", "physics_ms",
        "units", "active_bar_canvases", "active_health_bars", "realtime_lights", "pixel_lights", "directional_lights", "shadow_lights",
    };

    private readonly List<(string Group, double[] Values)> _pending = new();
    private readonly Dictionary<string, List<double[]>> _groups = new(StringComparer.Ordinal);
    private readonly List<string> _order = new();

    /// <summary>The CSV header line.</summary>
    public static string Header => "group," + string.Join(",", Metrics);

    /// <summary>One frame of group <paramref name="group"/>; a metric it lacks counts as missing (NaN).</summary>
    public void Frame(string group, IReadOnlyDictionary<string, double> values)
    {
        var row = Metrics.Select(m => values.TryGetValue(m, out var v) ? v : double.NaN).ToArray();
        if (!_groups.TryGetValue(group, out var frames))
        {
            frames = new List<double[]>();
            _groups[group] = frames;
            _order.Add(group);
        }
        frames.Add(row);
        _pending.Add((group, row));
    }

    /// <summary>The frames since the last call, as CSV rows (no header).</summary>
    public string TakeRows()
    {
        var sb = new StringBuilder();
        foreach (var (group, row) in _pending)
        {
            sb.Append(group);
            foreach (var v in row) { sb.Append(',').Append(double.IsNaN(v) ? "" : v.ToString("0.###", CultureInfo.InvariantCulture)); }
            sb.Append('\n');
        }
        _pending.Clear();
        return sb.ToString();
    }

    /// <summary>The groups seen, in the order they began.</summary>
    public IReadOnlyList<string> Groups => _order;

    /// <summary>
    /// One line summing up a group: its frame count, then for each time its p50/p95/p99 and for each
    /// count its average/maximum, leaving out metrics it never measured.
    /// </summary>
    public string Summary(string group)
    {
        if (!_groups.TryGetValue(group, out var frames) || frames.Count == 0) { return group + ": no frames"; }
        var parts = new List<string> { frames.Count.ToString(CultureInfo.InvariantCulture) + " frames" };
        for (var i = 0; i < Metrics.Count; i++)
        {
            var values = frames.Select(f => f[i]).Where(v => !double.IsNaN(v)).OrderBy(v => v).ToList();
            if (values.Count == 0) { continue; }
            var name = Metrics[i];
            parts.Add(name.EndsWith("_ms", StringComparison.Ordinal)
                ? $"{name} {Fmt(Percentile(values, 50))}/{Fmt(Percentile(values, 95))}/{Fmt(Percentile(values, 99))}"
                : $"{name} {Fmt(values.Average())}/{Fmt(values[values.Count - 1])}");
        }
        return group + ": " + string.Join(", ", parts);
    }

    /// <summary>The nearest-rank percentile of sorted <paramref name="sorted"/>.</summary>
    public static double Percentile(IReadOnlyList<double> sorted, double percent)
    {
        if (sorted.Count == 0) { return double.NaN; }
        var rank = Convert.ToInt32(Math.Ceiling(percent / 100.0 * sorted.Count));
        return sorted[Math.Min(sorted.Count, Math.Max(1, rank)) - 1];
    }

    private static string Fmt(double v) => v.ToString(v >= 100 ? "0" : "0.0", CultureInfo.InvariantCulture);
}
