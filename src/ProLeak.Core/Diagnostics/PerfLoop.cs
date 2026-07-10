using System.Text;

namespace ProLeak.Core.Diagnostics;

/// <summary>
/// The performance monitor's names for Unity's player loop: each top-level phase (Initialization,
/// EarlyUpdate, FixedUpdate, PreUpdate, Update, PreLateUpdate, PostLateUpdate) has a metric, and so
/// do the steps inside them that tell where a frame's time goes (scripts, animation, particles,
/// skinning, canvases, rendering, presenting, physics).
/// </summary>
public static class PerfLoop
{
    /// <summary>The time between the end of one frame's loop and the start of the next.</summary>
    public const string Outside = "loop_outside_ms";

    /// <summary>The metric of a top-level phase: <c>PreLateUpdate</c> gives <c>loop_pre_late_update_ms</c>.</summary>
    public static string PhaseMetric(string phase) => "loop_" + Snake(phase) + "_ms";

    /// <summary>The metric a step of <paramref name="phase"/> adds to, or null for a step only its phase counts.</summary>
    public static string? StepMetric(string phase, string step) => (phase, step) switch
    {
        ("Update", "ScriptRunBehaviourUpdate") => "scripts_update_ms",
        ("PreLateUpdate", "ScriptRunBehaviourLateUpdate") => "scripts_late_update_ms",
        ("Update", "DirectorUpdate") => "animation_ms",
        ("PreLateUpdate", "DirectorUpdateAnimationBegin") => "animation_ms",
        ("PreLateUpdate", "DirectorUpdateAnimationEnd") => "animation_ms",
        ("PreLateUpdate", "LegacyAnimationUpdate") => "animation_ms",
        ("PreLateUpdate", "ParticleSystemBeginUpdateAll") => "particles_ms",
        ("PostLateUpdate", "ParticleSystemEndUpdateAll") => "particles_ms",
        ("PostLateUpdate", "UpdateAllSkinnedMeshes") => "skinning_ms",
        ("PostLateUpdate", "PlayerUpdateCanvases") => "canvases_ms",
        ("PostLateUpdate", "PlayerEmitCanvasGeometry") => "canvases_ms",
        ("PostLateUpdate", "UpdateRectTransform") => "canvases_ms",
        ("PostLateUpdate", "UpdateCanvasRectTransform") => "canvases_ms",
        ("PostLateUpdate", "FinishFrameRendering") => "render_ms",
        ("PostLateUpdate", "PresentAfterDraw") => "present_ms",
        ("FixedUpdate", "PhysicsFixedUpdate") => "physics_ms",
        ("PreUpdate", "PhysicsUpdate") => "physics_ms",
        _ => null,
    };

    /// <summary>A CamelCase name in snake_case: <c>EarlyUpdate</c> gives <c>early_update</c>.</summary>
    public static string Snake(string camel)
    {
        var sb = new StringBuilder();
        for (var i = 0; i < camel.Length; i++)
        {
            var c = camel[i];
            if (char.IsUpper(c) && i > 0) { sb.Append('_'); }
            sb.Append(char.ToLowerInvariant(c));
        }
        return sb.ToString();
    }
}
