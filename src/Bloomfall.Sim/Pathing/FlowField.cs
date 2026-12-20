using Bloomfall.Sim.Core;
using Bloomfall.Sim.Grid;

namespace Bloomfall.Sim.Pathing;

/// <summary>
/// BFS distance field from the Heartwood over walkable tiles, recomputed
/// when the obstacle set changes (ARCHITECTURE §3.3). Walls redirect,
/// they never freeze an enemy — sealed lanes beeline to the Heartwood.
/// </summary>
public sealed class FlowField
{
    /// <summary>Sentinel for blocked / out-of-grid / unreachable tiles.</summary>
    public const int Unreachable = int.MaxValue;

    private readonly MapGrid _grid;
    private int[] _distance = Array.Empty<int>();

    public FlowField(MapGrid grid)
    {
        _grid = grid ?? throw new ArgumentNullException(nameof(grid));
    }

    /// <summary>
    /// BFS from the Heartwood tile over in-grid tiles in <see cref="Vec2i.Orthogonals"/>
    /// order (+X, −X, +Y, −Y). No-op when the map has no Heartwood (all distances
    /// stay sentinel). Reads the current <see cref="MapGrid.Blocked"/> each call —
    /// the manual recompute trigger pinned for M0 (automatic invalidation lands
    /// with the branch grow/prune stories).
    /// </summary>
    public void Recompute()
    {
        int width = _grid.Width;
        int height = _grid.Height;
        _distance = new int[width * height];
        Array.Fill(_distance, Unreachable);
        if (_grid.Heartwood is null)
            return;

        Vec2i goal = _grid.Heartwood.Tile;
        var queue = new Queue<Vec2i>();
        _distance[goal.Y * width + goal.X] = 0;
        queue.Enqueue(goal);

        while (queue.Count > 0)
        {
            Vec2i current = queue.Dequeue();
            int currentDistance = _distance[current.Y * width + current.X];
            foreach (Vec2i direction in Vec2i.Orthogonals)
            {
                Vec2i next = current + direction;
                if (!_grid.IsInside(next))
                    continue;
                int index = next.Y * width + next.X;
                if (_distance[index] != Unreachable)
                    continue;
                _distance[index] = currentDistance + 1;
                queue.Enqueue(next);
            }
        }
    }

    /// <summary>
    /// BFS distance from the Heartwood; <see cref="Unreachable"/> for
    /// out-of-grid / blocked / unreachable tiles. Heartwood is 0 by definition.
    /// </summary>
    public int Distance(Vec2i tile)
    {
        if (_distance.Length == 0 || !_grid.IsInside(tile))
            return Unreachable;
        return _distance[tile.Y * _grid.Width + tile.X];
    }

    public bool IsReachable(Vec2i tile) => Distance(tile) != Unreachable;
}