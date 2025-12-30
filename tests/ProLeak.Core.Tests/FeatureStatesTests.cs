using System;
using System.Collections.Generic;
using System.Linq;
using ProLeak.Core.Drift;
using Xunit;

namespace ProLeak.Core.Tests;

public class FeatureStatesTests
{
    private static DriftItem Item(string name, ItemStatus status, params string[] features) => new(name, "method", status, "its code or signature changed", features);

    private static FeatureStates States(params DriftItem[] items) =>
        new(new DriftReport("26.10a", "26.10b", items.Length > 0, items), ev => EventSources.For(ev, new[] { ("chat.received", "ChatMessage") }));

    [Fact]
    public void NothingChangedIsReady()
    {
        var s = States();
        Assert.Equal(FeatureState.Ready, s.State("world"));
        Assert.True(s.Allowed("world"));
        Assert.Equal("", s.Reason("world"));
    }

    [Fact]
    public void AChangedFeatureIsOffWithItsReasonUntilForced()
    {
        var s = States(Item("A::B():System.Void", ItemStatus.Changed, "world"));
        Assert.Equal(FeatureState.Changed, s.State("world"));
        Assert.False(s.Allowed("world"));
        Assert.Contains("A::B():System.Void", s.Reason("world"));
        Assert.Null(s.Force("world"));
        Assert.Equal(FeatureState.Forced, s.State("world"));
        Assert.True(s.Allowed("world"));
    }

    [Fact]
    public void AMissingFeatureCannotBeForced()
    {
        var s = States(Item("A::Gone():System.Void", ItemStatus.Missing, "recorder"));
        Assert.Equal(FeatureState.Missing, s.State("recorder"));
        Assert.NotNull(s.Force("recorder"));
        Assert.False(s.Allowed("recorder"));
    }

    [Fact]
    public void AFailedFeatureStaysOffUntilRestart()
    {
        var s = States();
        var changed = new List<string>();
        s.Changed += changed.Add;
        s.Fail("hook.unit.kill", "UnitHooks threw: boom");
        Assert.Equal(FeatureState.Failed, s.State("hook.unit.kill"));
        Assert.NotNull(s.Force("hook.unit.kill"));
        // An event behind the hook fails with it.
        Assert.Equal(FeatureState.Failed, s.State("unit.died"));
        Assert.Contains("boom", s.Reason("unit.died"));
        Assert.Equal(new[] { "hook.unit.kill" }, changed);
    }

    [Fact]
    public void ARefusalIsNeverForceable()
    {
        var s = States();
        s.Refuse(FeatureStates.RecorderSecurity, "the session ticket message is not where it was");
        Assert.Equal(FeatureState.Missing, s.State(FeatureStates.RecorderSecurity));
        Assert.NotNull(s.Force(FeatureStates.RecorderSecurity));
    }

    [Fact]
    public void AnEventFollowsItsMessageAndHook()
    {
        var s = States(Item("aag.SetWaveNumberMessage", ItemStatus.Changed, "net.in.SetWaveNumberMessage"),
            Item("Assets.Services.Multiplayer::ReceiveData", ItemStatus.Changed, "hook.net.receive"));
        Assert.Equal(FeatureState.Changed, s.State("net.in.SetWaveNumberMessage"));
        Assert.Equal(FeatureState.Changed, s.State("net.in.MapMessage"));
        // A curated event follows the message it comes from.
        Assert.Equal(FeatureState.Changed, s.State("chat.received"));
        Assert.Null(s.Force("net.in.MapMessage"));
        Assert.True(s.Allowed("net.in.MapMessage"));
        Assert.False(s.Allowed("net.in.SetWaveNumberMessage"));
    }

    [Fact]
    public void ChangesToProLeaksOwnHooksReachEveryFeature()
    {
        var s = States(Item("Assets.Api.NetworkTimeApi::get_Now", ItemStatus.Changed, "core"));
        Assert.Equal(FeatureState.Changed, s.State("world"));
        Assert.Equal(FeatureState.Changed, s.State("unit.died"));
        Assert.Contains("get_Now", s.Reason("world"));
        Assert.Contains(s.All, f => f.Id == "core" && f.State == FeatureState.Changed);
    }
}
