using Bloomfall.Sim.Core;

namespace Bloomfall.Sim.Grid;

/// <summary>
/// Integer tile grid loaded from map JSON (ARCHITECTURE §3.2).
/// MVP Heartwood: flat, one ring of 8 Root Nodes, two lanes, 2 vents.
/// Designed for an optional z-axis (The Crown) — implemented flat for MVP.
/// Geometry is data-driven via <see cref="MapGridLoader"/>; the parameterless
/// constructor keeps the empty 24×16 default for Sim.cs's `grid ?? new MapGrid()`.
/// </summary>
public sealed class MapGrid
{
    public int Width { get; }
    public int Height { get; }

    /// <summary>Wall set: branch segments grown/pruned + Maw tiles.</summary>
    public bool[,] Blocked { get; }

    public IReadOnlyList<RootNode> RootNodes { get; }
    public IReadOnlyList<Vent> Vents { get; }
    public IReadOnlyList<Lane> Lanes { get; }

    /// <summary>The trunk; null on the empty default map.</summary>
    public Heartwood? Heartwood { get; }

    /// <summary>Candidate branch-wall segments (orthogonal pairs).</summary>
    public IReadOnlyList<BranchLatticeSegment> Lattice { get; }

    public MapGrid(int width = 24, int height = 16)
        : this(width, height, Array.Empty<RootNode>(), Array.Empty<Vent>(),
               Array.Empty<Lane>(), null, Array.Empty<BranchLatticeSegment>())
    {
    }

    public MapGrid(int width, int height, IReadOnlyList<RootNode> rootNodes,
                   IReadOnlyList<Vent> vents, IReadOnlyList<Lane> lanes,
                   Heartwood? heartwood, IReadOnlyList<BranchLatticeSegment> lattice)
    {
        Width = width;
        Height = height;
        Blocked = new bool[width, height];
        RootNodes = rootNodes;
        Vents = vents;
        Lanes = lanes;
        Heartwood = heartwood;
        Lattice = lattice;
    }

    public bool IsInside(Vec2i tile) =>
        tile.X >= 0 && tile.X < Width && tile.Y >= 0 && tile.Y < Height;
}