using System.Collections.Generic;
using System.Linq;
using ProLeak.Core.Events;

namespace ProLeak.Core.Curated;

/// <summary>Every curated event the core ships, in one list for registration and the catalog.</summary>
public static class CuratedEvents
{
    public static readonly IReadOnlyList<EventSpec> Specs = new[] { ChatSpecs.Send, ChatSpecs.Received }
        .Concat(GameplaySpecs.Specs)
        .Concat(new[] { UnitSpecs.Spawned, UnitSpecs.Died, UnitSpecs.TowerBuilt, UnitSpecs.TowerSold, UnitSpecs.FighterDied })
        .Concat(InputSpecs.All)
        .Concat(WorldSpecs.All)
        .Concat(PlayerActionSpecs.All)
        .ToList();

    public static readonly IReadOnlyList<CuratedMapping> Mappings = ChatSpecs.Mappings.Concat(GameplaySpecs.Mappings).Concat(PlayerActionSpecs.Mappings).ToList();
}
