namespace ProLeak.Core.Ui;

/// <summary>What the steering inspector's panels need on a frame.</summary>
public enum InspectorPanelChange
{
    None,
    Open,
    Close,
}

/// <summary>
/// When the game's steering inspector panels (Property Inspector and Legend) open and close. They
/// open as the inspector shows and close as it hides. In between, the backquote key cycles the
/// game's debug views, so a frame with the inspector still showing changes nothing.
/// </summary>
public sealed class InspectorPanels
{
    private bool _open;

    /// <summary>The change this frame asks for, given whether the inspector shows.</summary>
    public InspectorPanelChange Step(bool shown)
    {
        if (shown == _open) { return InspectorPanelChange.None; }
        _open = shown;
        return shown ? InspectorPanelChange.Open : InspectorPanelChange.Close;
    }

    /// <summary>The panels were closed from outside (the local game ended).</summary>
    public void Closed() => _open = false;
}
