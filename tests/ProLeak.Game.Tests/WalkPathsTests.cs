using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using ProLeak.Game.World;
using ProLeak.Server;
using ProLeak.Server.Data;
using Xunit;

namespace ProLeak.Game.Tests;

public class WalkPathsTests
{
    private const float Radius = 0.25f;
    private static readonly RegionInfo[] Ground = { new("a", 9f, 78f, 16f, 79f), new("b", 15.5f, 70f, 16f, 79f), new("edge", 0f, 0f, 3f, 160f) };
    private static readonly RegionInfo[] Air = { new("c", 20f, 40f, 30f, 60f) };
    private static readonly WallGrid Server = new(Ground, Air);

    // The client reads its walls square by square, the server from the map's rows.
    private static WallGrid Client() => WalkPaths.Grid((x, z) => Server.IsWallCollision(x, z, 0f, air: false), (x, z) => Server.IsWallCollision(x, z, 0f, air: true));

    [Fact]
    public void TheClientsSquaresGiveTheServersWalls()
    {
        var client = Client();
        for (var x = 0.25f; x < 180f; x += 0.5f)
        {
            for (var z = 0.25f; z < 160f; z += 0.5f)
            {
                Assert.Equal(Server.IsWallCollision(x, z, 0f, air: false), client.IsWallCollision(x, z, 0f, air: false));
                Assert.Equal(Server.IsWallCollision(x, z, 0f, air: true), client.IsWallCollision(x, z, 0f, air: true));
            }
        }
    }

    [Fact]
    public async Task AWayIsTheOneTheServersOrderTakes()
    {
        var paths = new WalkPaths(Client, problem => Assert.Fail(problem));
        var (around, flying) = (new WalkPaths.Way(), new WalkPaths.Way());
        paths.Look(around, 12.5f, 80f, Radius, false, 12.5f, 75.5f);
        paths.Look(flying, 12.5f, 80f, Radius, true, 12.5f, 75.5f);
        await paths.Settled;
        Assert.Equal(Server.Path(12.5f, 80f, Radius, false, 12.5f, 75.5f), around.Points);
        Assert.True(around.Points!.Count > 1);
        Assert.Equal(new[] { (12.5f, 75.5f) }, flying.Points);
    }

    [Fact]
    public async Task AnEndInAWallHasNoWay()
    {
        var paths = new WalkPaths(Client, problem => Assert.Fail(problem));
        var way = new WalkPaths.Way();
        paths.Look(way, 12.5f, 80f, Radius, false, 12.5f, 78.5f);
        await paths.Settled;
        Assert.Empty(way.Points!);
        Assert.False(paths.Reaches(12.5f, 80f, Radius, false, 12.5f, 78.5f));
        Assert.True(paths.Reaches(12.5f, 80f, Radius, false, 12.5f, 75.5f));
    }

    [Fact]
    public async Task AWayIsLookedForAgainOnlyOnceAnEndMoves()
    {
        var paths = new WalkPaths(Client, problem => Assert.Fail(problem));
        var way = new WalkPaths.Way();
        paths.Look(way, 40f, 80f, Radius, false, 50f, 80f);
        await paths.Settled;
        var first = way.Points;
        paths.Look(way, 40.05f, 80f, Radius, false, 50f, 80.05f);
        await paths.Settled;
        Assert.Same(first, way.Points);
        paths.Look(way, 40f, 80f, Radius, false, 52f, 80f);
        await paths.Settled;
        Assert.Equal(new[] { (52f, 80f) }, way.Points);
    }

    [Fact]
    public async Task AFailedSearchIsReportedAndLeavesNoWay()
    {
        var problems = new List<string>();
        var paths = new WalkPaths(() => throw new InvalidOperationException("no map"), problems.Add);
        var way = new WalkPaths.Way();
        paths.Look(way, 40f, 80f, Radius, false, 50f, 80f);
        await paths.Settled;
        Assert.Null(way.Points);
        Assert.Contains("no map", Assert.Single(problems));
        Assert.False(way.Looking);
    }
}
