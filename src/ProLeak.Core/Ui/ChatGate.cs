namespace ProLeak.Core.Ui;

/// <summary>
/// What reaches the chat while a game is watched. Hidden (the watching HUD's chat switch), the chat
/// takes no line, so it stays empty and out of sight, but its input still works and the answer to a
/// command typed there still shows.
/// </summary>
public static class ChatGate
{
    /// <summary>Whether a line reaches the chat: <paramref name="reply"/> is ProLeak's answer to a command typed there.</summary>
    public static bool Writes(bool muted, bool reply) => !muted || reply;
}
