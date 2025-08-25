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

    /// <summary>Set by the plugin at startup.</summary>
    public Ui.Nameplates? Plates { get; set; }

    public System.Collections.Generic.IDictionary<string, object?>? Unit(int id) => World.GameWorld.Describe((short)id);

    public System.Collections.Generic.IReadOnlyList<System.Collections.Generic.IDictionary<string, object?>> Units()
    {
        var list = new System.Collections.Generic.List<System.Collections.Generic.IDictionary<string, object?>>();
        foreach (var id in World.GameWorld.LiveUnits())
        {
            var d = World.GameWorld.Describe(id);
            if (d != null) { list.Add(d); }
        }
        return list;
    }

    public int LocalPlayer() => World.GameWorld.LocalPlayer();

    public long Nameplate(string owner, int unit, string text, string color, double size) =>
        Plates?.Add(owner, (short)unit, text, color, (float)size) ?? 0;

    public long WorldText(string owner, double x, double z, string text, string color, double size) =>
        Plates?.AddWorld(owner, (float)x, (float)z, text, color, (float)size) ?? 0;

    public void NameplateText(long handle, string text) => Plates?.SetText(handle, text);

    public void NameplateRemove(long handle) => Plates?.Remove(handle);

    public long AdvancedPatch(string owner, string target, PyObject? pre, PyObject? post) =>
        (_advanced ?? throw new System.InvalidOperationException("advanced API unavailable")).Patch(owner, target, pre, post);
}
