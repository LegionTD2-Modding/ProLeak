using System;
using Assets.Api;
using ProLeak.Python;
using Python.Runtime;

namespace ProLeak.Game;

internal sealed class GameServices : IGameServices
{
    private ProLeakRuntime? _runtime;
    private Advanced.AdvancedApi? _advanced;

    public void Attach(ProLeakRuntime runtime, Advanced.AdvancedApi? advanced)
    {
        _runtime = runtime;
        _advanced = advanced;
    }

    public long Frame => _runtime?.Frame ?? 0;

    public void ChatSay(string text) => HudApi.WriteGameChatOutput(text);

    public void ChatSend(string text) => HudApi.SendInGameChatMessage(text);

    public string AdvancedType(string owner, string name) =>
        (_advanced ?? throw new System.InvalidOperationException("advanced API unavailable")).ResolveType(owner, name);

    /// <summary>Set by the plugin once the UI host is installed.</summary>
    public Action<string>? UiSink { get; set; }

    public void UiSend(string json) => UiSink?.Invoke(json);

    public long AdvancedPatch(string owner, string target, PyObject? pre, PyObject? post) =>
        (_advanced ?? throw new System.InvalidOperationException("advanced API unavailable")).Patch(owner, target, pre, post);
}
