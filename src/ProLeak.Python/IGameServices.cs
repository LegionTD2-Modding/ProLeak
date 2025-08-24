using System;
using Python.Runtime;

namespace ProLeak.Python;

public interface IGameServices
{
    long Frame { get; }
    void ChatSay(string text);
    void ChatSend(string text);
    string AdvancedType(string owner, string name);
    long AdvancedPatch(string owner, string target, PyObject? pre, PyObject? post);
    void UiSend(string json);
}

public sealed class NullGameServices : IGameServices
{
    public long Frame => 0;
    public void ChatSay(string text) => throw new InvalidOperationException("not in game");
    public void ChatSend(string text) => throw new InvalidOperationException("not in game");
    public string AdvancedType(string owner, string name) => throw new InvalidOperationException("not in game");
    public void UiSend(string json) { }

    public long AdvancedPatch(string owner, string target, PyObject? pre, PyObject? post) =>
        throw new InvalidOperationException("not in game");
}

public sealed class WrongThreadException : InvalidOperationException
{
    public WrongThreadException(string api) : base($"{api} must be called from the game's main thread") { }
}

public sealed class PluginTimeoutException : Exception
{
    public PluginTimeoutException(string owner) : base($"{owner} ran past its time budget") => Owner = owner;
    public string Owner { get; }
}

public sealed class PluginErrorException : Exception
{
    public PluginErrorException(string owner, string traceback) : base($"{owner}: {FirstLine(traceback)}")
    {
        Owner = owner;
        PythonTraceback = traceback;
    }

    public string Owner { get; }
    public string PythonTraceback { get; }

    private static string FirstLine(string tb)
    {
        var lines = tb.TrimEnd().Split('\n');
        return lines[lines.Length - 1];
    }
}
