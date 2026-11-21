using System.Linq;
using ProLeak.Core.Curated;
using Xunit;

namespace ProLeak.Core.Tests;

public class CuratedRefersTests
{
    private static string RefersOf(string ev, string field) =>
        CuratedEvents.Specs.Single(s => s.Name == ev).Fields.Single(f => f.Name == field).Refers;

    [Theory]
    [InlineData("unit.built", "player", "player")]
    [InlineData("unit.built", "unit", "unit")]
    [InlineData("unit.built", "type", "unit_type")]
    [InlineData("unit.sold", "unit", "unit")]
    [InlineData("unit.died", "killer", "unit")]
    [InlineData("unit.died", "placed", "unit")]
    [InlineData("fighter.died", "player", "player")]
    [InlineData("wave.started", "wave", "wave")]
    [InlineData("team.leaked", "team", "team")]
    [InlineData("team.leaked", "players", "player")]
    [InlineData("king.damaged", "king", "unit")]
    [InlineData("mercenary.sent", "target", "player")]
    [InlineData("mercenary.sent", "type", "unit_type")]
    [InlineData("spell.chosen", "spell", "spell")]
    [InlineData("mastermind.chosen", "mastermind", "mastermind")]
    [InlineData("player.afk", "player", "player")]
    [InlineData("chat.received", "sender", "player")]
    [InlineData("mercenary.sent", "sender", "player")]
    [InlineData("ping.received", "sender", "player")]
    [InlineData("input.click", "unit", "unit")]
    [InlineData("mercenary.buying", "builder", "unit")]
    [InlineData("king.upgraded", "team", "team")]
    [InlineData("mode.told", "data", "json")]
    [InlineData("model.clicked", "model", "model")]
    public void CuratedFieldsNameWhatTheyReferTo(string ev, string field, string refers) =>
        Assert.Equal(refers, RefersOf(ev, field));

    [Fact]
    public void PlainFieldsReferToNothing() => Assert.Equal("", RefersOf("king.damaged", "amount"));
}
