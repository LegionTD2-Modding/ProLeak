using ProLeak.Core.Streaming;
using Xunit;

namespace ProLeak.Core.Tests;

public class ServerViewTests
{
    private static readonly float[] Camera = { 5f, 60f, 40f, 104f };
    private static readonly float[] Map = { 0f, 30f, 140f, 104f };

    [Fact]
    public void TheCamerasAreaGoesAsItIsWhileNoClientWatchesTheWorld()
    {
        var view = new ServerView();
        Assert.Null(view.Tick(false, Camera, Map));
        Assert.Equal(Camera, view.Outgoing(Camera, Map));
        Assert.Equal(Camera, view.Sent);
    }

    [Fact]
    public void WhileAClientWatchesTheWorldTheServerIsAskedForTheWholeMap()
    {
        var view = new ServerView();
        Assert.Equal(Map, view.Tick(true, Camera, Map));
        Assert.Equal(Map, view.Sent);
        Assert.Null(view.Tick(true, Camera, Map));
        // The camera moving asks again: the message goes with the whole map.
        Assert.Equal(Map, view.Outgoing(new[] { 50f, 60f, 90f, 104f }, Map));
    }

    [Fact]
    public void OnceNoClientWatchesTheCamerasAreaIsSentBack()
    {
        var view = new ServerView();
        view.Tick(true, Camera, Map);
        Assert.Equal(Camera, view.Tick(false, Camera, Map));
        Assert.Equal(Camera, view.Outgoing(Camera, Map));
        Assert.Null(view.Tick(false, Camera, Map));
    }

    [Fact]
    public void WithoutAMapTheCamerasAreaGoes()
    {
        var view = new ServerView();
        Assert.Null(view.Tick(true, Camera, System.Array.Empty<float>()));
        Assert.Equal(Camera, view.Outgoing(Camera, System.Array.Empty<float>()));
    }

    [Fact]
    public void ANewGameAsksAgain()
    {
        var view = new ServerView();
        view.Tick(true, Camera, Map);
        view.Reset();
        Assert.Null(view.Sent);
        Assert.Equal(Map, view.Tick(true, Camera, Map));
    }

    [Fact]
    public void TheMapIsTheRegionsTogether()
    {
        var regions = new System.Collections.Generic.Dictionary<string, System.Collections.Generic.IReadOnlyList<float>>
        {
            ["Lane1"] = new[] { 8f, 77.5f, 17f, 91.5f }, ["LKing"] = new[] { 18f, 38f, 27f, 46f }, ["Bad"] = new[] { 1f, 2f },
        };
        Assert.Equal(new[] { 8f, 38f, 27f, 91.5f }, ServerView.MapOf(regions));
        Assert.Empty(ServerView.MapOf(new System.Collections.Generic.Dictionary<string, System.Collections.Generic.IReadOnlyList<float>>()));
    }
}
