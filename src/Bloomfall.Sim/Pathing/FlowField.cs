namespace Bloomfall.Sim.Pathing;

/// <summary>
/// BFS distance field from the Heartwood over walkable tiles, recomputed
/// when the obstacle set changes (ARCHITECTURE §3.3). Walls redirect,
/// they never freeze an enemy — sealed lanes beeline to the Heartwood.
/// </summary>
public sealed class FlowField
{
    private readonly int[] _distance = System.Array.Empty<int>();

    public void Recompute()
    {
        // TODO (§3.3): BFS over MapGrid; unreachable tiles fall back to straight-line.
    }
}