using System;
using System.Collections.Generic;
using System.Threading;
using Python.Runtime;

namespace ProLeak.Python;

public sealed class PythonOptions
{
    public string PythonDll { get; set; } = "";
    public string? PythonHome { get; set; }
    public IReadOnlyList<string> ExtraPaths { get; set; } = Array.Empty<string>();
    public bool RouteStdio { get; set; } = true;
}

/// <summary>The one embedded interpreter. Started on the main thread; every entry takes the GIL.</summary>
public sealed class PythonHost
{
    private static PythonHost? _instance;
    private readonly int _mainThread;
    private readonly PythonOptions _options;
    private PyObject? _runtime;

    private PythonHost(PythonOptions options)
    {
        _options = options;
        _mainThread = Thread.CurrentThread.ManagedThreadId;
    }

    public bool IsMainThread => Thread.CurrentThread.ManagedThreadId == _mainThread;

    public PyObject Runtime => _runtime ?? throw new InvalidOperationException("Install has not run");

    public static PythonHost Start(PythonOptions options)
    {
        if (_instance != null)
        {
            throw new InvalidOperationException("Python is already started in this process");
        }
        global::Python.Runtime.Runtime.PythonDLL = options.PythonDll;
        if (options.PythonHome != null)
        {
            PythonEngine.PythonHome = options.PythonHome;
        }
        PythonEngine.Initialize();
        var host = new PythonHost(options);
        using (Py.GIL())
        {
            dynamic sys = Py.Import("sys");
            foreach (var p in options.ExtraPaths)
            {
                sys.path.insert(0, p);
            }
        }
        PythonEngine.BeginAllowThreads();
        _instance = host;
        return host;
    }

    /// <summary>Imports proleak._runtime and installs the bridge. Called once, on the main thread.</summary>
    public void Install(object bridge)
    {
        Run(() =>
        {
            _runtime = Py.Import("proleak._runtime");
            _runtime.InvokeMethod("install", bridge.ToPython(), _options.RouteStdio.ToPython());
        });
    }

    public T Run<T>(Func<T> f)
    {
        using (Py.GIL())
        {
            return f();
        }
    }

    public void Run(Action a)
    {
        using (Py.GIL())
        {
            a();
        }
    }
}
