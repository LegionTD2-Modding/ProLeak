using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using ProLeak.Server;
using ProLeak.Server.Data;

namespace ProLeak.Game.World;

/// <summary>
/// The ways units walk around the map's walls, found by the search the local server's orders use
/// (<see cref="WallGrid.Path"/>). Reading the map's walls takes several frames, so each search runs
/// away from the frame, one at a time. A way asks for its next one once its last is found.
/// </summary>
internal sealed class WalkPaths
{
    // How far an end moves before the way is looked for again, in map units.
    private const float Moved = 0.1f;

    /// <summary>One line's way, the last one found.</summary>
    public sealed class Way
    {
        private volatile IReadOnlyList<(float X, float Z)>? _points;
        internal volatile bool Looking;
        internal (float X, float Z, float Radius, bool Air, float GoalX, float GoalZ)? Asked;

        /// <summary>The turns, the end last, none for an end out of the unit's reach, or null until the first search is over.</summary>
        public IReadOnlyList<(float X, float Z)>? Points
        {
            get => _points;
            internal set => _points = value;
        }
    }

    private readonly Lazy<WallGrid> _walls;
    private readonly Action<string> _failed;
    private Task _last = Task.CompletedTask;

    /// <summary><paramref name="walls"/> is read on the first search, away from the frame. <paramref name="failed"/> hears why a search failed, also away from it.</summary>
    public WalkPaths(Func<WallGrid> walls, Action<string> failed)
    {
        _walls = new Lazy<WallGrid>(walls);
        _failed = failed;
    }

    /// <summary>Looks for <paramref name="way"/> again when an end has moved since its last search and none is running.</summary>
    public void Look(Way way, float x, float z, float radius, bool air, float goalX, float goalZ)
    {
        if (way.Looking) { return; }
        if (way.Asked is { } last && last.Radius == radius && last.Air == air
            && Near(last.X, x) && Near(last.Z, z) && Near(last.GoalX, goalX) && Near(last.GoalZ, goalZ)) { return; }
        way.Asked = (x, z, radius, air, goalX, goalZ);
        way.Looking = true;
        _last = _last.ContinueWith(_ =>
        {
            try { way.Points = Reaches(x, z, radius, air, goalX, goalZ) ? _walls.Value.Path(x, z, radius, air, goalX, goalZ) : Array.Empty<(float, float)>(); }
            catch (Exception e) { _failed($"{e.GetType().Name}: {e.Message}"); }
            finally { way.Looking = false; }
        }, TaskScheduler.Default);
    }

    /// <summary>Whether a unit can walk to a point (<see cref="WallGrid.Reaches"/>). Any thread.</summary>
    public bool Reaches(float x, float z, float radius, bool air, float goalX, float goalZ) => _walls.Value.Reaches(x, z, radius, air, goalX, goalZ);

    /// <summary>The searches asked for so far.</summary>
    internal Task Settled => _last;

    private static bool Near(float a, float b) => Math.Abs(a - b) < Moved;

    private const float Scale = 0.5f;
    private const int Columns = 360;
    private const int Rows = 320;

    /// <summary>The wall grid of a map whose squares of 0.5 block walking and flying units as given, each square asked by its middle.</summary>
    public static WallGrid Grid(Func<float, float, bool> blocksGround, Func<float, float, bool> blocksAir) =>
        new(Walls(blocksGround), Walls(blocksAir));

    // The blocked squares, each column's runs as one wall.
    private static IReadOnlyList<RegionInfo> Walls(Func<float, float, bool> blocks)
    {
        var walls = new List<RegionInfo>();
        for (var i = 0; i < Columns; i++)
        {
            var from = -1;
            for (var j = 0; j <= Rows; j++)
            {
                var blocked = j < Rows && blocks((i + 0.5f) * Scale, (j + 0.5f) * Scale);
                if (blocked && from < 0) { from = j; }
                if (blocked || from < 0) { continue; }
                walls.Add(new RegionInfo("", i * Scale, from * Scale, (i + 1) * Scale, j * Scale));
                from = -1;
            }
        }
        return walls;
    }
}
