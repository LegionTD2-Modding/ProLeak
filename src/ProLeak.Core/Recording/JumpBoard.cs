namespace ProLeak.Core.Recording;

/// <summary>
/// What the game does on its own while a replay jump loads. A keyframe jump takes every model
/// away, sends the units at the point, then makes the board again from them. While it loads, the
/// game plays no sound in the world and shows each unit without its fade. Between the models
/// taken away and the board made again, it makes no model of its own (the board makes each one
/// once), and while the board waits or is being made, it files no tower on the scoreboard (the
/// scoreboard is filed again after). Once the jump has loaded, or playback stops, all of it is
/// back.
/// </summary>
public sealed class JumpBoard
{
    /// <summary>A jump is loading.</summary>
    public bool Loading { get; private set; }

    /// <summary>The models were taken away, and the board is not made again yet.</summary>
    public bool Cleared { get; private set; }

    /// <summary>The board is being made again (part of a frame).</summary>
    public bool Making { get; set; }

    /// <summary>A jump began to load, or has loaded (or playback stopped).</summary>
    public void Load(bool on)
    {
        Loading = on;
        if (!on) { Cleared = false; }
    }

    /// <summary>Every model was taken away for the jump.</summary>
    public void Clear() => Cleared = true;

    /// <summary>The board has been made again.</summary>
    public void Made() => Cleared = false;

    public bool SoundsPlay => !Loading;

    public bool UnitsFadeIn => !Loading && !Making;

    public bool GameMakesModels => Making || !Waiting;

    public bool GameFilesTowers => !Making && !Waiting;

    private bool Waiting => Cleared && Loading;
}
