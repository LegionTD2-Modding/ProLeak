using System;
using ProLeak.Core.Events;
using Python.Runtime;

namespace ProLeak.Python;

public sealed class PythonHandler : IHandler
{
    private readonly PythonHost _host;
    private readonly PyObject _fn;
    private readonly Func<int> _budgetMs;
    private readonly Func<bool>? _isActive;

    public PythonHandler(PythonHost host, string owner, int priority, PyObject fn, Func<int> budgetMs,
        Func<bool>? isActive = null)
    {
        _host = host;
        Owner = owner;
        Priority = priority;
        _fn = fn;
        _budgetMs = budgetMs;
        _isActive = isActive;
    }

    public string Owner { get; }
    public int Priority { get; }

    public void Invoke(EventContext ev)
    {
        if (_isActive != null && !_isActive())
        {
            return;
        }
        using (Py.GIL())
        {
            try
            {
                using var caller = _host.Caller.Enter(Owner);
                _host.Runtime.InvokeMethod("handle_event", Owner.ToPython(), _budgetMs().ToPython(), _fn, ev.ToPython()).Dispose();
            }
            catch (Exception e) when (e is not PluginTimeoutException && e is not PluginErrorException)
            {
                throw Translate(Owner, e);
            }
        }
    }

    /// <summary>
    /// A plugin's failure as ProLeak reports it. A .NET exception the plugin's code let through
    /// (Python.NET hands it back as it was, such as the game's own) is the plugin's failure too.
    /// </summary>
    public static Exception Translate(string owner, Exception e) =>
        e is PythonException py ? Translate(owner, py) : new PluginErrorException(owner, e.StackTrace + "\n" + e.GetType().FullName + ": " + e.Message);

    public static Exception Translate(string owner, PythonException e)
    {
        var typeName = e.Type.Name;
        var tb = e.Format();
        return typeName switch
        {
            "PluginTimeout" => new PluginTimeoutException(owner),
            "CallerTimeout" => new PluginTimeoutException(owner, byCaller: true),
            _ => new PluginErrorException(owner, tb),
        };
    }
}
