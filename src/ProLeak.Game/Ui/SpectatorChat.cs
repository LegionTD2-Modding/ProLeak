using System;
using System.Linq;
using System.Reflection;
using ProLeak.Core.Ui;
using ProLeak.Game.GameAssets;

namespace ProLeak.Game.Ui;

/// <summary>
/// While the watching HUD hides the chat (its switch), the chat takes no line (<see cref="ChatGate"/>):
/// nothing appears in it, so it stays out of sight, while its input still works and the answer to a
/// command typed there still shows (<see cref="Say"/>). A chat message makes no sound either: the
/// game's two sounds for one (HudSounds' handlers of the chat's rendered message: the click, and
/// the chat wheel's pings) stand aside.
/// </summary>
internal static class SpectatorChat
{
    private static readonly FieldInfo? Rendered = GameSurface.Field("watch.chat-rendered");
    private static readonly Type? Sounds = GameSurface.Type("watch.ping-sounds");

    /// <summary>The page hides the chat.</summary>
    public static bool Muted { get; set; }

    /// <summary>Main thread. Each line on its way to the chat (HudApi.WriteGameChatOutput), shown or not.</summary>
    public static event Action<string>? Written;

    // ProLeak's own answer is being written.
    private static bool _saying;

    /// <summary>Main thread. Writes ProLeak's answer to a command in the chat, hidden or not.</summary>
    public static void Say(string line)
    {
        _saying = true;
        try { Assets.Api.HudApi.WriteChatOutput("|c(ffcc00):ProLeak|r: " + line); }
        finally { _saying = false; }
    }

    /// <summary>The game's chat sounds, stepped in front of once the game has started.</summary>
    public static void Patch(LatePatches late)
    {
        late.Found("chat click sound handler", () => Handler(0), "camera", typeof(SpectatorChat), nameof(Prefix));
        late.Found("chat wheel sound handler", () => Handler(1), "camera", typeof(SpectatorChat), nameof(Prefix));
        late.Prefix("watch.chat-output", "camera", typeof(SpectatorChat), nameof(LinePrefix));
    }

    // The handlers HudSounds subscribed to the chat's rendered message, in the order it subscribed them.
    private static MethodBase? Handler(int index) =>
        Sounds == null || Rendered?.GetValue(null) is not Delegate rendered
            ? null
            : rendered.GetInvocationList().Select(h => h.Method)
                .Where(m => m.DeclaringType == Sounds || m.DeclaringType?.DeclaringType == Sounds).ElementAtOrDefault(index);

    // A line on its way to the chat: none while the chat is hidden, but ProLeak's answer.
    [PatchBody]
    private static bool LinePrefix(string output, MethodBase __originalMethod)
    {
        if (!PatchGuard.Active(__originalMethod)) { return true; }
        try
        {
            if (output != null) { Written?.Invoke(output); }
            return ChatGate.Writes(Muted, _saying);
        }
        catch (Exception e)
        {
            PatchGuard.Fail(__originalMethod, e);
            return true;
        }
    }

    [PatchBody]
    private static bool Prefix(MethodBase __originalMethod)
    {
        if (!PatchGuard.Active(__originalMethod)) { return true; }
        try { return !Muted; }
        catch (Exception e)
        {
            PatchGuard.Fail(__originalMethod, e);
            return true;
        }
    }
}
