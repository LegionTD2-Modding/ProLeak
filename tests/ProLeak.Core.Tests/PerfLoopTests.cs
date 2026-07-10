using ProLeak.Core.Diagnostics;
using Xunit;

namespace ProLeak.Core.Tests;

public class PerfLoopTests
{
    [Fact]
    public void EveryPhaseAndStepMetricIsALedgerMetric()
    {
        foreach (var phase in new[] { "Initialization", "EarlyUpdate", "FixedUpdate", "PreUpdate", "Update", "PreLateUpdate", "PostLateUpdate" })
        {
            Assert.Contains(PerfLoop.PhaseMetric(phase), PerfLedger.Metrics);
        }
        Assert.Contains(PerfLoop.Outside, PerfLedger.Metrics);
        foreach (var (phase, step) in new[] { ("Update", "ScriptRunBehaviourUpdate"), ("PostLateUpdate", "FinishFrameRendering"), ("PostLateUpdate", "PresentAfterDraw"), ("PreLateUpdate", "DirectorUpdateAnimationBegin") })
        {
            Assert.Contains(PerfLoop.StepMetric(phase, step)!, PerfLedger.Metrics);
        }
    }

    [Fact]
    public void AStepCountsOnlyInItsOwnPhase()
    {
        Assert.Equal("render_ms", PerfLoop.StepMetric("PostLateUpdate", "FinishFrameRendering"));
        Assert.Null(PerfLoop.StepMetric("Update", "FinishFrameRendering"));
        Assert.Null(PerfLoop.StepMetric("PostLateUpdate", "UpdateAudio"));
    }

    [Fact]
    public void PhaseNamesBecomeSnakeCase() => Assert.Equal("loop_pre_late_update_ms", PerfLoop.PhaseMetric("PreLateUpdate"));
}
