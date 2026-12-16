using System;
using System.Collections.Generic;
using System.Linq;
using ProLeak.Core.Events;
using ProLeak.Core.Requests;
using Xunit;

namespace ProLeak.Core.Tests;

[Collection("curated state")]
public class RequestCheckTests
{
    // Hires only what the builder sells, and keeps a note of the type beside it.
    private sealed class SoldOnly : RequestCheck
    {
        public SoldOnly(IEventPayload message, IRequestFacts facts) : base("test.buying", message, facts) { }

        protected override void Dependants(RequestView after, string field)
        {
            if (field == "type") { after.Set("note", "for " + after.Get("unitType")); }
        }

        protected override string? Refusal(RequestView after)
        {
            var builder = Convert.ToInt32(after.Get("builder"));
            if (Facts.OwnerOf(builder) != Facts.LocalPlayer) { return $"unit {builder} is not yours"; }
            return Facts.UnitsSold(builder).Contains(after.Get("unitType") as string ?? "")
                ? null : $"{after.Get("unitType")} is not in this builder's shop";
        }
    }

    private readonly FakeRequestFacts _facts = new();
    private readonly Dictionary<string, object?> _message = new() { ["unitType"] = "snail_unit_id", ["builder"] = 4, ["note"] = "" };

    public RequestCheckTests() => _facts.Units[4] = (3, "king_unit_id");

    private void Edit(string field, object? value)
    {
        var check = new SoldOnly(new DictionaryPayload(_message), _facts);
        var source = field == "type" ? "unitType" : field;
        check.Write(new DictionaryPayload(_message), field, m => m.Set(source, value));
    }

    [Fact]
    public void OffFactsRefuseEveryEdit()
    {
        _facts.Off = "request checks are off for this game version";
        var e = Assert.Throws<EditRefusedException>(() => Edit("type", "imp_unit_id"));
        Assert.Equal("test.buying: type: request checks are off for this game version", e.Message);
        Assert.Equal("snail_unit_id", _message["unitType"]);
    }

    [Fact]
    public void ThrowingFactBecomesEditRefused()
    {
        var e = Assert.Throws<EditRefusedException>(() => Edit("builder", 99));
        Assert.Equal("test.buying: builder: game state unavailable", e.Message);
        Assert.Equal(4, _message["builder"]);
    }

    // A game method reached by reflection throws TargetInvocationException, and a game cast
    // InvalidCastException: both mean the state the check reads is gone.
    [Theory]
    [InlineData("invocation")]
    [InlineData("cast")]
    public void AFailingGameCallBecomesEditRefused(string kind)
    {
        _facts.Failure = kind == "invocation"
            ? new System.Reflection.TargetInvocationException(new InvalidOperationException("gone"))
            : new InvalidCastException();
        var e = Assert.Throws<EditRefusedException>(() => Edit("type", "imp_unit_id"));
        Assert.Equal("test.buying: type: game state unavailable", e.Message);
        Assert.Equal("snail_unit_id", _message["unitType"]);
    }

    [Fact]
    public void PassingCheckWritesTheFieldAndItsDependants()
    {
        _facts.Sold[4] = new List<string> { "snail_unit_id", "imp_unit_id" };
        Edit("type", "imp_unit_id");
        Assert.Equal("imp_unit_id", _message["unitType"]);
        Assert.Equal("for imp_unit_id", _message["note"]);
    }

    [Fact]
    public void RefusalNamesEventFieldAndReason()
    {
        _facts.Sold[4] = new List<string> { "snail_unit_id" };
        var e = Assert.Throws<EditRefusedException>(() => Edit("type", "imp_unit_id"));
        Assert.Equal("test.buying: type: imp_unit_id is not in this builder's shop", e.Message);
        Assert.Equal(("snail_unit_id", ""), (_message["unitType"], _message["note"]));
    }

    [Fact]
    public void RequestEditsOffRefusesEverything()
    {
        RequestFacts.Current = _facts;
        ProLeak.Core.Curated.GameLookups.LocalPlayer = () => 3;
        try
        {
            _facts.Off = "the game changed ChoosePowerupMessage";
            _facts.Spells.AddRange(new[] { "titan_powerup_id", "hero_powerup_id" });
            var m = new Dictionary<string, object?> { ["powerupType"] = "titan_powerup_id", ["isSubpowerup"] = false };
            var e = RequestEdits.Edit("ChoosePowerupMessage", m, "spell.choosing", ev => ev.SetString("spell", "hero_powerup_id"));
            Assert.Equal("spell.choosing: spell: the game changed ChoosePowerupMessage", e!.Message);
            Assert.Equal("titan_powerup_id", m["powerupType"]);
            _facts.Off = null;
            Assert.Null(RequestEdits.Edit("ChoosePowerupMessage", m, "spell.choosing", ev => ev.SetString("spell", "hero_powerup_id")));
        }
        finally
        {
            RequestFacts.Current = RequestFacts.Off;
            ProLeak.Core.Curated.GameLookups.LocalPlayer = () => -1;
        }
    }

    [Fact]
    public void WithoutAGameEveryEditIsRefused()
    {
        Assert.Equal("no game is running", RequestFacts.Off.Off);
        Assert.Same(RequestFacts.Off, RequestFacts.Current);
    }
}
