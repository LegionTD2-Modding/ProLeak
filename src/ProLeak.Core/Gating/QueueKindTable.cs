using System;
using System.Collections.Generic;

namespace ProLeak.Core.Gating;

/// <summary>
/// Maps the game's QueueType names to server kinds. Matchmade games against people are
/// OfficialRanked; games against bots, custom lobbies and missions are OfficialCasual.
/// A name missing here classifies as Unknown.
/// </summary>
public static class QueueKindTable
{
    public const string LocalBuildPrefix = "proleak-local:";

    public static readonly IReadOnlyDictionary<string, ServerKind> Entries =
        new Dictionary<string, ServerKind>(StringComparer.Ordinal)
        {
            ["Normal"] = ServerKind.OfficialRanked,
            ["Casual"] = ServerKind.OfficialRanked,
            ["CasualNoob"] = ServerKind.OfficialRanked,
            ["Classic"] = ServerKind.OfficialRanked,
            ["ClassicNoob"] = ServerKind.OfficialRanked,
            ["ClassicSortaNoob"] = ServerKind.OfficialRanked,
            ["Arcade"] = ServerKind.OfficialRanked,
            ["QuickMatch"] = ServerKind.OfficialRanked,
            ["Challenge"] = ServerKind.OfficialRanked,
            ["Practice"] = ServerKind.OfficialCasual,
            ["Custom"] = ServerKind.OfficialCasual,
            ["Sandbox"] = ServerKind.OfficialCasual,
            ["Pve"] = ServerKind.OfficialCasual,
            ["BeginnerBots"] = ServerKind.OfficialCasual,
            ["VeryEasyBots"] = ServerKind.OfficialCasual,
            ["EasyBots"] = ServerKind.OfficialCasual,
            ["MediumBots"] = ServerKind.OfficialCasual,
            ["HardBots"] = ServerKind.OfficialCasual,
            ["InsaneBots"] = ServerKind.OfficialCasual,
            ["ExpertBots"] = ServerKind.OfficialCasual,
            ["MasterBots"] = ServerKind.OfficialCasual,
            ["SeniorMasterBots"] = ServerKind.OfficialCasual,
            ["GrandmasterBots"] = ServerKind.OfficialCasual,
            ["None"] = ServerKind.Unknown,
        };

    public static ServerKind Classify(ConnectionSnapshot s)
    {
        if (!s.InGameServer)
        {
            return ServerKind.Menu;
        }
        if (!s.Welcomed || s.QueueType == null)
        {
            return ServerKind.Unknown;
        }
        var marker = s.BuildId != null && s.BuildId.StartsWith(LocalBuildPrefix, StringComparison.Ordinal);
        if (s.DirectConnection && marker)
        {
            return ServerKind.Local;
        }
        if (s.DirectConnection)
        {
            return ServerKind.Unknown;   // a direct connection without the marker is no known official server
        }
        return Entries.TryGetValue(s.QueueType, out var kind) ? kind : ServerKind.Unknown;
    }
}
