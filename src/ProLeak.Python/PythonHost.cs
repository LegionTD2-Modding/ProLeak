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

    /// <summary>The plugin the current call into Python runs for.</summary>
    public CallerScope Caller { get; } = new();

    /// <summary>
    /// pythonnet references the System.Reflection.Emit facades, which Unity's Mono does not ship;
    /// the types live in the core library there, so answer those names with it. Never name an
    /// Emit type here: in this netstandard2.0 assembly that would itself need the facade.
    /// </summary>
    public static System.Reflection.Assembly? ResolveFacade(System.Reflection.AssemblyName name) =>
        name.Name == "System.Reflection.Emit" || name.Name == "System.Reflection.Emit.ILGeneration"
        || name.Name == "System.Reflection.Emit.Lightweight"
            ? typeof(object).Assembly
            : null;

    public static PythonHost Start(PythonOptions options)
    {
        if (_instance != null)
        {
            throw new InvalidOperationException("Python is already started in this process");
        }
        AppDomain.CurrentDomain.AssemblyResolve += (_, e) => ResolveFacade(new System.Reflection.AssemblyName(e.Name));
        Boot(options);
        return _instance!;
    }

    // Separate method: pythonnet types are loaded when this is compiled, after the resolver is in place.
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    private static void Boot(PythonOptions options)
    {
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
