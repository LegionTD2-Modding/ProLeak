using System;
using ProLeak.Core.Logging;
using ProLeak.Core.Ui;
using Python.Runtime;

namespace ProLeak.Python;

/// <summary>Carries UI messages between plugins and the game page, checking ownership both ways.</summary>
public sealed class UiChannel
{
    private readonly PythonHost _host;
    private readonly IGameServices _game;
    private readonly LogHub _log;
    private readonly Func<string, bool> _isActive;   // core, or a loaded plugin that is running
    private readonly Action<string, string, string, bool> _reportError;

    public UiChannel(PythonHost host, IGameServices game, LogHub log, Func<string, bool> isActive,
        Action<string, string, string, bool> reportError)
    {
        _host = host;
        _game = game;
        _log = log;
        _isActive = isActive;
        _reportError = reportError;
    }

    /// <summary>Returns null when sent, or why it was refused.</summary>
    public string? Send(string owner, string json)
    {
        var refusal = UiProtocol.CheckOutgoing(owner, json);
        if (refusal != null) { return refusal; }
        _game.UiSend(json);
        return null;
    }

    /// <summary>Main thread: one message from the game page.</summary>
    public void FromGame(string json)
    {
        var m = UiProtocol.Incoming(json);
        if (m == null)
        {
            _log.Log(LogHub.CoreSource, LogLevel.Warning, "UI message dropped: " + UiProtocol.LastRefusal);
            return;
        }
        if (m.Owner.Length == 0 || !_isActive(m.Owner))
        {
            _log.Log(LogHub.CoreSource, LogLevel.Warning, $"UI message dropped: {m.Op} for {(m.Owner.Length == 0 ? "no owner" : m.Owner)}, which is not running");
            return;
        }
        _host.Run(() =>
        {
            using var caller = _host.Caller.Enter(m.Owner);
            try { _host.Runtime.InvokeMethod("ui_event", m.Owner.ToPython(), json.ToPython()).Dispose(); }
            catch (PythonException e)
            {
                var ex = PythonHandler.Translate(m.Owner, e);
                _reportError(m.Owner, "ui", ex is PluginErrorException pe ? pe.PythonTraceback : ex.Message,
                    ex is PluginTimeoutException);
            }
        });
    }
}
