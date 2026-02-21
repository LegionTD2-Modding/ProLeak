using System;
using ProLeak.Core.Drift;
using ProLeak.Core.Events;
using ProLeak.Core.Gating;
using Xunit;

namespace ProLeak.Python.Tests;

// The bridge refuses what changed in the running game until the user forces it.
[Collection("python")]
public class FeatureGateTests
{
    private readonly PythonFixture _f;
    public FeatureGateTests(PythonFixture f) => _f = f;

    private static FeatureStates Changed(string feature) =>
        new(new DriftReport("26.10a", "26.10b", true, new[] { new DriftItem("Assets.Api.HudApi::TryHireUnit", "method", ItemStatus.Changed, "its code or signature changed", new[] { feature }) }),
            id => new[] { id });

    private void Local()
    {
        var m = new ConnectionStateMachine();
        m.OnWelcome("Custom", true, "proleak-local:1");
        _f.Conn.Current = m.Current;
    }

    [Fact]
    public void AChangedActionIsRefusedUntilForced()
    {
        const string args = "{\"unit\": 3, \"type\": \"kraken_unit_id\"}";
        Local();
        var states = Changed("actions.hire");
        _f.Game.Features = states;
        try
        {
            var e = Assert.Throws<ActionUnavailableException>(() => _f.Main.Run(() => _f.Runtime.Bridge.Action("t.gate", "hire", args)));
            Assert.Contains("TryHireUnit", e.Message);
            Assert.Null(_f.Game.LastAction);
            Assert.True(_f.Main.Run(() => _f.Runtime.Bridge.Action("t.gate", "train", args)));
            Assert.Null(states.Force("actions.hire"));
            Assert.True(_f.Main.Run(() => _f.Runtime.Bridge.Action("t.gate", "hire", args)));
            Assert.Equal("hire", _f.Game.LastAction!.Value.Name);
        }
        finally
        {
            _f.Game.Features = null;
            _f.Game.LastAction = null;
            _f.Conn.Current = ConnectionSnapshot.Menu;
        }
    }

    [Fact]
    public void WorldReadsAreRefusedWhenTheWorldChanged()
    {
        _f.Game.Features = Changed("world");
        try
        {
            Assert.Throws<FeatureUnavailableException>(() => _f.Main.Run(() => _f.Runtime.Bridge.UnitsJson()));
            _f.Game.Features = Changed("camera");
            Assert.Equal("[]", _f.Main.Run(() => _f.Runtime.Bridge.UnitsJson()));
        }
        finally { _f.Game.Features = null; }
    }

    private string? AsCore(Func<string?> call) => _f.Main.Run(() => _f.Host.Run(() =>
    {
        using (_f.Host.Caller.Enter(ProLeak.Core.Logging.LogHub.CoreSource)) { return call(); }
    }));

    [Fact]
    public void TheMenuSeesWhatIsOffAndRunsItAnyway()
    {
        var states = Changed("world");
        _f.Game.Features = states;
        try
        {
            var json = _f.Main.Run(() => _f.Runtime.Bridge.DriftJson());
            Assert.Contains("\"running\":\"26.10b\"", json);
            Assert.Contains("\"id\":\"world\",\"state\":\"Changed\"", json);
            Assert.Throws<ArgumentException>(() => _f.Main.Run(() => _f.Runtime.Bridge.ForceFeature("world")));
            Assert.Null(AsCore(() => _f.Runtime.Bridge.ForceFeature("world")));
            Assert.Equal(FeatureState.Forced, states.State("world"));
            Assert.Equal("", _f.Main.Run(() => _f.Runtime.Bridge.Available("world")));
        }
        finally { _f.Game.Features = null; }
    }
}
