using System;
using System.Collections.Generic;
using ProLeak.Core.Diagnostics;
using UnityEngine.LowLevel;

namespace ProLeak.Game.Diagnostics;

/// <summary>
/// Times each step of Unity's player loop: a mark goes before every step of every top-level phase
/// and after each phase's last step, and the time between two marks is the step's. The first mark
/// of a frame closes the frame before, whose times <see cref="Fill"/> then gives. Main thread.
/// </summary>
internal static class LoopClock
{
    private static readonly double TickMs = 1000.0 / System.Diagnostics.Stopwatch.Frequency;

    private static PlayerLoopSystem _saved;
    private static bool _installed;
    private static string[] _names = Array.Empty<string>();
    private static string[] _phaseMetrics = Array.Empty<string>();
    private static int[] _phaseOf = Array.Empty<int>();
    private static string?[] _stepMetrics = Array.Empty<string?>();
    private static long[] _running = Array.Empty<long>();
    private static long[] _last = Array.Empty<long>();
    private static long _mark;
    private static long _loopEnd;
    private static long _outside;
    private static long _lastOutside;

    /// <summary>Each step's name, <c>Phase.Step</c>, in the order <see cref="LastFrame"/> holds them.</summary>
    public static IReadOnlyList<string> Steps => _names;

    /// <summary>Each step's time in the frame before, in milliseconds.</summary>
    public static double LastFrame(int step) => _last[step] * TickMs;

    /// <summary>Puts the marks into the player loop; false when it has no phases to mark.</summary>
    public static bool Install()
    {
        if (_installed) { return true; }
        var loop = PlayerLoop.GetCurrentPlayerLoop();
        if (loop.subSystemList == null || loop.subSystemList.Length == 0) { return false; }
        _saved = loop;
        var names = new List<string>();
        var phaseMetrics = new List<string>();
        var phaseOf = new List<int>();
        var stepMetrics = new List<string?>();
        var phases = new PlayerLoopSystem[loop.subSystemList.Length];
        for (var p = 0; p < phases.Length; p++)
        {
            var phase = loop.subSystemList[p];
            var phaseName = phase.type?.Name ?? "Phase" + p;
            phaseMetrics.Add(PerfLoop.PhaseMetric(phaseName));
            var steps = phase.subSystemList ?? Array.Empty<PlayerLoopSystem>();
            var marked = new List<PlayerLoopSystem>();
            for (var s = 0; s <= steps.Length; s++)
            {
                // The mark before step s ends step s - 1; the first of the first phase also ends the frame.
                var ends = s == 0 ? -1 : names.Count - 1;
                var frameStarts = p == 0 && s == 0;
                var loopEnds = p == phases.Length - 1 && s == steps.Length;
                marked.Add(new PlayerLoopSystem { type = typeof(LoopClock), updateDelegate = () => Mark(ends, frameStarts, loopEnds) });
                if (s == steps.Length) { break; }
                var stepName = steps[s].type?.Name ?? "Step" + s;
                names.Add(phaseName + "." + stepName);
                phaseOf.Add(p);
                stepMetrics.Add(PerfLoop.StepMetric(phaseName, stepName));
                marked.Add(steps[s]);
            }
            phase.subSystemList = marked.ToArray();
            phases[p] = phase;
        }
        _names = names.ToArray();
        _phaseMetrics = phaseMetrics.ToArray();
        _phaseOf = phaseOf.ToArray();
        _stepMetrics = stepMetrics.ToArray();
        _running = new long[_names.Length];
        _last = new long[_names.Length];
        var tuned = loop;
        tuned.subSystemList = phases;
        PlayerLoop.SetPlayerLoop(tuned);
        _installed = true;
        return true;
    }

    /// <summary>Gives the player loop back as it was.</summary>
    public static void Uninstall()
    {
        if (!_installed) { return; }
        PlayerLoop.SetPlayerLoop(_saved);
        _installed = false;
    }

    private static void Mark(int ends, bool frameStarts, bool loopEnds)
    {
        var now = System.Diagnostics.Stopwatch.GetTimestamp();
        if (frameStarts)
        {
            if (_loopEnd != 0) { _outside = now - _loopEnd; }
            (_last, _running) = (_running, _last);
            Array.Clear(_running, 0, _running.Length);
            _lastOutside = _outside;
        }
        else if (ends >= 0)
        {
            _running[ends] += now - _mark;
        }
        if (loopEnds) { _loopEnd = now; }
        _mark = now;
    }

    /// <summary>The frame before's phase and step times, as ledger metrics.</summary>
    public static void Fill(IDictionary<string, double> values)
    {
        if (!_installed) { return; }
        foreach (var metric in _phaseMetrics) { values[metric] = 0; }
        for (var i = 0; i < _names.Length; i++)
        {
            var ms = _last[i] * TickMs;
            values[_phaseMetrics[_phaseOf[i]]] += ms;
            if (_stepMetrics[i] is { } step) { values[step] = (values.TryGetValue(step, out var sum) ? sum : 0) + ms; }
        }
        values[PerfLoop.Outside] = _lastOutside * TickMs;
    }
}
