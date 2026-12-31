using System.Linq;
using ProLeak.Core.Curated;
using Xunit;

namespace ProLeak.Core.Tests;

// Every curated event is built the same way, whichever family it belongs to.
public class CuratedConsistencyTests
{
    [Fact]
    public void AnEventHasAPrePhaseExactlyWhenAMessageOrTheClickHookRaisesIt()
    {
        // InputHooks.Press raises the click before the game takes it.
        var mapped = CuratedEvents.Mappings.Select(m => m.Event).Append("input.click").ToHashSet();
        foreach (var s in CuratedEvents.Specs)
        {
            Assert.True(s.PostOnly != mapped.Contains(s.Name), $"{s.Name}: post only {s.PostOnly}, mapped {mapped.Contains(s.Name)}");
        }
    }

    [Fact]
    public void EveryFieldNamingAGameObjectIsHandedAsThatObject()
    {
        foreach (var s in CuratedEvents.Specs)
        {
            foreach (var f in s.Fields)
            {
                Assert.True(f.Refers == CuratedFields.RefersOf(f.Name), $"{s.Name}.{f.Name} refers to '{f.Refers}'");
            }
        }
    }

    [Fact]
    public void EveryMappingFillsEveryFieldOfItsEvent()
    {
        foreach (var m in CuratedEvents.Mappings)
        {
            var spec = CuratedEvents.Specs.Single(s => s.Name == m.Event);
            foreach (var f in spec.Fields)
            {
                Assert.True(m.Map.ContainsKey(f.Name) || m.Constants.ContainsKey(f.Name) || m.Derived.ContainsKey(f.Name),
                    $"{m.Event} from {m.MessageName} leaves {f.Name} empty");
            }
        }
    }
}
