using System;
using System.Collections.Generic;
using ProLeak.Core.GameAssets;
using Xunit;

namespace ProLeak.Core.Tests;

public class AssetKindsTests
{
    [Fact]
    public void AReplacementOfTheGamesKindIsTaken()
    {
        var asked = new List<Type>();
        Assert.Equal("model", AssetKinds.Fit<object>("model", typeof(string), t => { asked.Add(t); return null; }));
        Assert.Empty(asked);
    }

    [Fact]
    public void AnotherKindIsLookedUpAsTheGamesKindOrRefused()
    {
        // The path's first asset is not a model; the model under it is.
        Assert.Equal("model", AssetKinds.Fit<object>(42, typeof(string), t => t == typeof(string) ? "model" : null));
        Assert.Null(AssetKinds.Fit<object>(42, typeof(string), _ => null));
        Assert.Null(AssetKinds.Fit<object>(42, typeof(string), _ => 7));
        Assert.Null(AssetKinds.Fit<object>(null, typeof(string), _ => null));
    }

    [Fact]
    public void WhereTheGameHasNothingWhateverWasFoundIsTaken()
    {
        Assert.Equal(42, AssetKinds.Fit<object>(42, null, _ => throw new InvalidOperationException()));
    }
}
