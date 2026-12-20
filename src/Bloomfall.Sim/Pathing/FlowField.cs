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
                if (!_grid.IsInside(next) || _grid.Blocked[next.X, next.Y])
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

    /// <summary>
    /// Absolute next tile toward <paramref name="goal"/> from <paramref name="from"/>.
    /// Gradient step: lowest finite-distance in-grid unblocked neighbor; ties break
    /// to <see cref="Vec2i.Orthogonals"/> array order (+X, −X, +Y, −Y). If the
    /// neighbor field gives no direction (sealed lane / no Heartwood), beeline:
    /// |dx| ≥ |dy| steps in X (X wins ties), else Y.
    /// </summary>
    public Vec2i NextStep(Vec2i from, Vec2i goal)
    {
        Vec2i best = Vec2i.Zero;
        int bestDistance = Unreachable;
        foreach (Vec2i direction in Vec2i.Orthogonals)
        {
            Vec2i next = from + direction;
            if (!_grid.IsInside(next) || _grid.Blocked[next.X, next.Y])
                continue;
            int d = Distance(next);
            if (d < bestDistance)
            {
                bestDistance = d;
                best = next;
            }
        }
        if (bestDistance != Unreachable)
            return best;

        // Beeline fallback (walls redirect, never freeze).
        Vec2i delta = goal - from;
        if (Math.Abs(delta.X) >= Math.Abs(delta.Y))
            return from + new Vec2i(delta.X >= 0 ? 1 : -1, 0);
        return from + new Vec2i(0, delta.Y >= 0 ? 1 : -1);
    }
}