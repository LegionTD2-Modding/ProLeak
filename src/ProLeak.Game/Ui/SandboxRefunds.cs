using System;
using aag.Natives;
using aag.Natives.Lib.Networking.Common;
using aag.Natives.Lib.Networking.Messages;
using Assets.Api;
using Assets.Features.Hud;
using ProLeak.Core.Ui;
using UnityEngine;

namespace ProLeak.Game.Ui;

/// <summary>
/// Free purchases in the sandbox (<see cref="SandboxFunds"/>), and the answers to ProLeak's own
/// commands kept out of the chat (<see cref="QuietAnswers"/>). Main thread.
/// </summary>
internal static class SandboxRefunds
{
    private static readonly SandboxFunds Funds = new();
    private static readonly QuietAnswers Answers = new();

    /// <summary>The sandbox_refunds setting.</summary>
    public static Func<bool> Setting { get; set; } = () => true;

    private static bool On => Setting() && LobbyApi.CustomGameSettings?.sandboxMode == true && !ClientApi.IsSpectator();

    /// <summary>A message on its way to the server: the send mode the client starts the game with becomes Save.</summary>
    public static void Sending(GenericMessage message)
    {
        if (message is not RefreshAutosendEnabledMessage mode || !On) { return; }
        // A click on a send mode shows it before sending it. The client's own choice at the start does not.
        var picked = HudAutosend.SendDecisionStatus[ClientApi.GetLocalPlayer()] == mode.decision;
        if (Funds.StartsSaving(picked)) { mode.decision = SendDecision.Save; }
    }

    /// <summary>A message went to the server.</summary>
    public static void Sent(GenericMessage message)
    {
        var buys = message is BuildMessage or UpgradeBatchMessage or HireMessage or ResearchMessage or QueueActionMessage { isCancel: false };
        if (buys && On) { Funds.Bought(); }
    }

    /// <summary>A command was sent whose answer, starting with <paramref name="start"/>, stays out of the chat.</summary>
    public static void Quiet(string start) => Answers.Expect(start);

    /// <summary>A message from the server: whether it is an answer the chat must not show.</summary>
    public static bool Takes(GenericMessage message) => message is ConsoleLogMessage line && Answers.Takes(line.output);

    /// <summary>Each frame.</summary>
    public static void Tick()
    {
        var paused = Snapshot.RefreshRate <= 0f;
        Answers.Pass(Time.unscaledDeltaTime, paused);
        if (!On || !WatchHud.DebugMode) { return; }
        var me = Snapshot.PlayerProperties[ClientApi.GetLocalPlayer()];
        foreach (var command in Funds.Pass(Time.unscaledDeltaTime, paused, me.Gold.GetMostRecentValue(), me.Mythium.GetMostRecentValue()))
        {
            // "-gold 10000" is answered with "Set gold to 10000".
            Quiet("Set " + command.Substring(1).Replace(" ", " to ") + "|r");
            HudApi.SendInGameChatMessage(command);
        }
    }

    /// <summary>The game was left.</summary>
    public static void Forget()
    {
        Funds.Forget();
        Answers.Forget();
    }
}
