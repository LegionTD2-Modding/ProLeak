using System;

namespace ProLeak.Core.Ui;

/// <summary>
/// When the cameras' motion blur stays off: for a few frames after a camera jumps, all the time
/// the game's clock stands (a paused replay), and all the time a replay jump loads and for a few
/// frames after. Paused, the blur of the last frame that moved stays on screen; a camera moved or
/// a unit placed while paused leaves a smear that never clears. A jump moves every unit at once,
/// then plays on at the fastest rate to its point, where every unit walking smears.
/// </summary>
public sealed class BlurHold
{
    /// <summary>Frames the blur stays off once a jump has loaded: the frame the rate drops back, and the next.</summary>
    public const int AfterJump = 2;

    private int _frames;
    private bool _jumping;

    /// <summary>The game's clock stands.</summary>
    public bool Still { get; set; }

    /// <summary>A replay jump loads.</summary>
    public bool Jumping
    {
        get => _jumping;
        set
        {
            if (_jumping && !value) { Hold(AfterJump); }
            _jumping = value;
        }
    }

    /// <summary>The blur stays off this frame and the next <paramref name="frames"/> - 1.</summary>
    public void Hold(int frames) => _frames = Math.Max(_frames, frames);

    /// <summary>At a frame's end: whether the blur stays off for the next frame.</summary>
    public bool Next()
    {
        if (_frames > 0) { _frames--; }
        return Still || _jumping || _frames > 0;
    }
}
