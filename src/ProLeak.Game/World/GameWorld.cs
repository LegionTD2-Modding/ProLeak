using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;
using aag.Natives;

namespace ProLeak.Game.World;

/// <summary>Reads the client's units. Game thread only; never called during startup.</summary>
internal static class GameWorld
{
    private static readonly Type? GameType = AccessTools.TypeByName("Assets.Services.Game");
    private static readonly System.Reflection.PropertyInfo? Instance = GameType == null ? null : AccessTools.Property(GameType, "Z");
    private static readonly System.Reflection.FieldInfo? Units = GameType == null ? null : AccessTools.Field(GameType, "Units");

    public static Dictionary<string, object?>? Describe(short id)
    {
        if (id < 0 || id >= Snapshot.UnitProperties.Length) { return null; }
        var p = Snapshot.UnitProperties[id];
        if (p == null) { return null; }
        var pos = p.Position.CurrentPosition;
        return new Dictionary<string, object?>
        {
            ["id"] = (int)id,
            ["type"] = p.UnitType.Get(),
            ["owner"] = (int)p.Owner.Get(),
            ["x"] = pos.x,
            ["z"] = pos.z,
            ["alive"] = p.UnitType.Get().Length > 0 && UnitTransform(id) != null,
        };
    }

    public static IEnumerable<short> LiveUnits()
    {
        for (short i = 0; i < Snapshot.UnitProperties.Length; i++)
        {
            var p = Snapshot.UnitProperties[i];
            if (p != null && p.UnitType.Get().Length > 0 && UnitTransform(i) != null) { yield return i; }
        }
    }

    public static Transform? UnitTransform(short id)
    {
        var game = Instance?.GetValue(null);
        if (game == null || Units?.GetValue(game) is not Array units || id < 0 || id >= units.Length) { return null; }
        if (units.GetValue(id) is not Assets.States.Objects.Unit unit || !unit.Container.activeInHierarchy) { return null; }
        var head = unit.AttachmentPoints.Head;
        return head != null ? head : unit.Container.transform;
    }

    public static ushort LocalPlayer() => Assets.Api.ClientApi.GetLocalPlayer();
}
